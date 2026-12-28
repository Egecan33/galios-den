using GaliosDen.Core.Locale;
using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Characters;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// Turns the rules' events into what the player sees and hears: walks,
    /// hits, numbers, coins, banners, shakes and sounds. The challenge views
    /// draw each attack and play the hero's answer to it; this presenter adds
    /// what the duel decides around them (damage, Focus, the stagger, boss
    /// phases, deaths) through <see cref="DuelEvent"/>s. It never changes game
    /// state; <see cref="GameDirector"/> owns the run.
    /// </summary>
    public sealed class CombatPresenter
    {
        private const float Stride = 3.2f;

        /// <summary>From the hero's spot in a floor's last room to the face of the gate that ends the floor (a boss has room to stand before it).</summary>
        private const float GateAhead = 7.5f;

        /// <summary>How far before the gate's face the hero stops to choose: clear of its steps.</summary>
        private const float GateStand = 2.7f;
        private const float WalkSeconds = 0.85f;
        private const float QuoteAt = 0.15f;
        private const float QuoteLife = 1.35f;
        private const float BossQuoteAt = 0.6f;

        /// <summary>The word of the last blow (FINISHER) is read before the banner says the boss fell: the two never stand on each other.</summary>
        private const float LastWordSeconds = 0.55f;
        private const float BossQuoteLife = 2.0f;

        /// <summary>Numbers closer together than this are one flurry: only its first says RAGE.</summary>
        private const float NumberSettle = 0.45f;
        private const float PhaseBannerHold = 1.8f;
        private const float RoomBannerHold = 0.9f;

        /// <summary>A banner's grow and fade around its hold (see <see cref="PopupLayer.Banner"/>).</summary>
        private const float BannerFades = 0.5f;

        /// <summary>How long a boss's name banner holds before it fades.</summary>
        private const float BossBannerHold = 1.4f;

        /// <summary>Realtime gap between two damage numbers that land together.</summary>
        public const float NumberSpacing = 0.15f;

        /// <summary>
        /// Realtime wait before a phase banner: the blow that crossed the line
        /// has its judgement word up in the middle of the screen, and the
        /// banner waits for it to clear.
        /// </summary>
        public const float PhaseBannerDelay = 0.75f;

        /// <summary>How far the fight camera pulls back for a Giant (or otherwise tall) heir, so the enemy stays in view.</summary>
        public const float TallHeroFrame = 0.55f;

        private readonly GameContext _c;
        private readonly MonoBehaviour _host;
        private Run _run;
        private Duel _duel;
        private Heir _heir;
        private Encounter _encounter;
        private int _shownGold;
        private bool _galioIntroduced;
        private float _holdUntil;
        private readonly List<BossSpoils> _spoilsToShow = new List<BossSpoils>();
        private int _spoilsHealHeld;
        private float _bannerUntil;
        private int _bannerTicket;
        private float _clipLock;
        private float _nextNumberAt;
        private float _lastNumberBorn = -10f;
        private bool _squeamish;
        private EliteMark _mark;
        private StandingNotes _standing;

        public CombatPresenter(GameContext context, MonoBehaviour host)
        {
            _c = context;
            _host = host;
            Speech = new WardenSpeech(context);
            _c.Fx.Remains.Landed += OnPieceLanded;
        }

        /// <summary>What the wardens and the family's dead say in this fight.</summary>
        public WardenSpeech Speech { get; }

        public EnemyView Enemy { get; private set; }

        public bool Tutorial { get; set; }

        /// <summary>First-meeting lesson cards (off while the autopilot plays).</summary>
        public bool LessonsOn { get; set; } = true;

        private LessonCard _lessonCard;

        /// <summary>The lesson card, once one has been shown (tests read it).</summary>
        public LessonCard LessonCard => _lessonCard;

        /// <summary>The mark on the elite in front (Warded, Frenzied, Thieving, Deathless), or null.</summary>
        public EliteMark Mark => _mark;

        /// <summary>The HUD's standing reminders (an open vow, a signed trial, a bound shade, a shut gate), once a run has drawn them.</summary>
        public StandingNotes Standing => _standing;

        /// <summary>The last word a gene, an elite trait or the den's promises put on screen ("HIC!", "VOW 2/3").</summary>
        public string LastNote { get; private set; }

        /// <summary>
        /// The first time the family meets <paramref name="lesson"/>: the game stops, dims around
        /// <paramref name="spot"/> and explains it; never again after that.
        /// </summary>
        public IEnumerator Teach(Lesson lesson, Rect? spot, string extra = null)
        {
            if (!LessonsOn || lesson == null || _c.Progression.HasLearned(lesson)) yield break;
            if (_lessonCard == null) _lessonCard = LessonCard.Create(_c.Ui);
            _c.Progression.MarkLearned(lesson);
            yield return _lessonCard.Show(lesson, spot, extra);
        }

        /// <summary>
        /// The gear lessons a kill brought: the first drop, pointing at the
        /// satchel it flew into, and the first recovery from a body. The flow
        /// calls this once the kill has played out, so a card never stops a blow.
        /// </summary>
        public IEnumerator TeachGear()
        {
            if (_dropToTeach)
            {
                _dropToTeach = false;
                yield return WaitForDrops();
                yield return Teach(LessonCatalog.For(GearLesson.FirstDrop), SatchelSpot());
            }

            if (_shinyToTeach)
            {
                _shinyToTeach = false;
                yield return WaitForDrops();
                yield return Teach(LessonCatalog.For(GearLesson.Shiny), SatchelSpot());
            }

            if (_recoveryToTeach)
            {
                _recoveryToTeach = false;
                yield return WaitForDrops();
                yield return Teach(LessonCatalog.For(GearLesson.Recovery), SatchelSpot());
            }
        }

        /// <summary>A lesson that points at the satchel waits until the item has landed in it.</summary>
        private IEnumerator WaitForDrops()
        {
            float until = Time.unscaledTime + 3f;
            while (_drops != null && _drops.Playing > 0 && Time.unscaledTime < until) yield return null;
        }

        private Rect? SatchelSpot() => _c.Hud.SatchelShown ? LessonCard.AroundUi(_c.Hud.SatchelTarget, 22f) : (Rect?)null;

        /// <summary>Every lesson a duel step brings the first time: the boss or elite, the enemy's traits, the turn, the attack.</summary>
        public IEnumerator TeachStep(DuelStep step)
        {
            if (!LessonsOn || step == null) yield break;
            var encounter = _run.Current;
            if (_run.Blight > 0) yield return Teach(LessonCatalog.For(PactLesson.Blight), LessonCard.AroundUi(_c.Hud.BlightBadge, 12f));
            if (encounter != null && encounter.IsBoss) yield return Teach(LessonCatalog.For(BasicLesson.Boss), EnemySpot());
            if (encounter != null && encounter.Boss.HasValue) yield return Teach(LessonCatalog.For(encounter.Boss.Value), EnemySpot());
            if (encounter != null && encounter.IsElite) yield return Teach(LessonCatalog.For(BasicLesson.Elite), EnemySpot());
            if (Enemy != null)
                foreach (var trait in LessonCatalog.TraitsOf(Enemy.Enemy.Traits)) yield return Teach(trait, EnemySpot());
            var hero = _run.Hero;
            if (hero.HpShare < 0.6 && hero.HealthPotions > 0) yield return Teach(LessonCatalog.For(BasicLesson.Potions), LessonCard.AroundUi(_c.Hud.HealthTarget, 18f));
            // The heir's class active, the first fight an heir who has it walks into (a good-to-know tip, never a card mid-fight).
            var active = LessonCatalog.For(_run.Profile.Ability);
            if (active != null) yield return Teach(active, LessonCard.AroundUi(_c.Hud.AbilityTarget, 18f));
            if (step.IsHeroTurn && hero.AbilityReady) yield return Teach(LessonCatalog.For(BasicLesson.Focus), LessonCard.AroundUi(_c.Hud.AbilityTarget, 18f));
            if (step.Kind == DuelStepKind.Stagger) yield return Teach(LessonCatalog.For(BasicLesson.Stagger), EnemySpot());
            if (step.Kind == DuelStepKind.Chain) yield return Teach(LessonCatalog.For(BasicLesson.YourTurn), LessonCard.AroundWorld(Camera.main, _c.Hero.Focus, Screen.height * 0.16f));
            if (step.Pattern.HasValue) yield return Teach(LessonCatalog.For(step.Pattern.Value), EnemySpot());
        }

        /// <summary>An event room's lesson, with its stakes in this floor's numbers.</summary>
        public IEnumerator TeachRoom(EventRoom room) =>
            Teach(LessonCatalog.For(room.Id), null, RoomRewards.Stakes(room.Id, room.Floor, _run.Hero.MaxHp));

        private Rect? EnemySpot() => Enemy != null ? LessonCard.AroundWorld(Camera.main, Enemy.Focus, Screen.height * 0.13f) : null;

        /// <summary>The flow waits until this (scaled) time before the next challenge: walk-ins, intros, phase shifts, deaths.</summary>
        public float HoldUntil => _holdUntil;

        /// <summary>True while a walk-in, an entrance, a phase shift or a death is still playing, or a phase or room banner is still up.</summary>
        public bool Holding => Time.time < _holdUntil || BannerHolds || Speech.Waits;

        /// <summary>A banner the flow waits for is due, waiting for its turn or up.</summary>
        private bool BannerHolds => Time.unscaledTime < _bannerUntil || !_c.Popups.BannerGone(_bannerTicket);

        /// <summary>Phase banners shown this run (tests and the playtest bridge read it).</summary>
        public int PhaseBanners { get; private set; }

        /// <summary>The last banner's title, for tests.</summary>
        public string LastBanner { get; private set; }

        private bool Reduced => _c.Progression.ReducedMotion;

        /// <summary>First half of binding: the run, before its <see cref="Duel"/> exists, so an encounter's view is built before the duel speaks about it.</summary>
        public void BindRun(Run run, Heir heir)
        {
            _run = run;
            _heir = heir;
            _duel = null;
            _encounter = null;
            _galioIntroduced = false;
            See(run.Profile);
            _spoilsToShow.Clear();
            _spoilsHealHeld = 0;
            _holdUntil = 0f;
            _bannerUntil = 0f;
            _clipLock = 0f;
            PhaseBanners = 0;
            LastBanner = null;
            LastNote = null;
            _bannerTicket = 0;
            _c.Popups.ForgetBanners();
            run.Noted += OnRunNote;
            run.EncounterStarted += OnEncounter;
            run.LootDropped += OnLoot;
            run.SpoilsTaken += OnSpoils;
            run.GearDropped += OnGear;
            run.GearRecovered += OnRecovered;
            _dropToTeach = false;
            _shinyToTeach = false;
            _recoveryToTeach = false;
            _drops?.Clear();
            _recovery?.Hide();
            _c.Hud.SetSatchel(0, false);
            LastQuote = null;
            Speech.Clear();
            run.HealthPotionDrunk += r => OnPotion(true, r);
            run.RagePotionDrunk += r => OnPotion(false, r);
            _shownGold = 0;
            _c.Hud.SetGold(0, false);
        }

        /// <summary>Second half: the duel's event stream.</summary>
        public void BindDuel(Duel duel)
        {
            _duel = duel;
            duel.EventRaised += OnDuelEvent;
            RefreshHero();
        }

        public void Clear()
        {
            DropEnemy();
            _encounter = null;
            _c.Fx.Remains.Clear();
            _c.Dungeon.ClearExit();
            Speech.Clear();
            _mark = null;
            if (_standing != null) _standing.Refresh(null);
            _c.Ring.Hide();
            _c.Hud.HideEnemy();
            _c.Hud.Hint(null);
            _c.Camera.Frame(0);
            _c.Camera.Fight(false);
            var rooms = _c.Dungeon.Rooms;
            if (rooms != null && rooms.Showing) rooms.Hide();
            _c.Hero.SetHidden(false);
            _drops?.Clear();
            _recovery?.Hide();
            _c.Popups.ForgetBanners();
        }

        /// <summary>Holds the flow for <paramref name="seconds"/> of game time (longer holds win).</summary>
        public void Hold(float seconds)
        {
            if (seconds <= 0f) return;
            _holdUntil = Mathf.Max(_holdUntil, Time.time + seconds);
        }

        // ---------- Steps ----------

        /// <summary>
        /// Everything a challenge view needs for one step of the duel: the
        /// actors, the heir's genes and the run's real timing profile (the one
        /// the challenge was built with), the services, and the autopilot when
        /// it plays. The first time the family meets a pattern its one-line
        /// rule rides under the verb pill.
        /// </summary>
        public ChallengeViewContext ContextFor(DuelStep step, PilotSkill? pilot, IRandom pilotRandom)
        {
            string rule = null;
            string byKeys = null;
            if (step.Pattern.HasValue && !_c.Progression.IsTaught(step.Pattern.Value))
            {
                rule = step.Info?.HowTo;
                byKeys = step.Info?.HowToByKeys;
                _c.Progression.MarkTaught(step.Pattern.Value);
            }

            return new ChallengeViewContext
            {
                Enemy = Enemy,
                Hero = _c.Hero,
                Genes = _heir != null ? _heir.Genes : null,
                Timing = _run.Profile.Timing,
                BeatPips = _run.Profile.ShowBeatPips,
                ReducedMotion = Reduced,
                Sound = _c.Sound,
                Time = _c.Time,
                Camera = _c.Camera,
                Fx = _c.Fx,
                Autopilot = pilot,
                AutopilotRandom = pilotRandom,
                RuleLine = rule,
                RuleByKeys = byKeys,
                PerfectsInARow = _run.PerfectsInARow,
                TellLead = (float)_run.Profile.TellLeadSeconds,
                FrameFight = true,
            };
        }

        /// <summary>The context of an event room's minigame.</summary>
        public ChallengeViewContext RoomContext(EventRoom room, PilotSkill? pilot, IRandom pilotRandom)
        {
            return new ChallengeViewContext
            {
                Hero = _c.Hero,
                Room = _c.Dungeon.Rooms,
                Genes = _heir != null ? _heir.Genes : null,
                Timing = _run.Profile.Timing,
                BeatPips = _run.Profile.ShowBeatPips,
                ReducedMotion = Reduced,
                Sound = _c.Sound,
                Time = _c.Time,
                Camera = _c.Camera,
                Fx = _c.Fx,
                Autopilot = pilot,
                AutopilotRandom = pilotRandom,
                RuleLine = room.Info.RuleLine,
                RuleByKeys = room.Info.RuleByKeys,
                PerfectsInARow = _run.PerfectsInARow,
                TellLead = (float)_run.Profile.TellLeadSeconds,
                FrameFight = false,
            };
        }

        /// <summary>A Training Yard challenge: the rule line always rides under the pill, and nothing is at stake.</summary>
        public ChallengeViewContext PracticeContext(PatternId? pattern, HeroProfile profile, PilotSkill? pilot, IRandom pilotRandom)
        {
            return new ChallengeViewContext
            {
                Enemy = Enemy,
                Hero = _c.Hero,
                Genes = _heir != null ? _heir.Genes : null,
                Timing = profile.Timing,
                BeatPips = profile.ShowBeatPips,
                ReducedMotion = Reduced,
                Sound = _c.Sound,
                Time = _c.Time,
                Camera = _c.Camera,
                Fx = _c.Fx,
                Autopilot = pilot,
                AutopilotRandom = pilotRandom,
                TellLead = (float)profile.TellLeadSeconds,
                RuleLine = pattern.HasValue ? PatternCatalog.Info(pattern.Value).HowTo : "Your turn: slash along each arrow",
                RuleByKeys = pattern.HasValue ? PatternCatalog.Info(pattern.Value).HowToByKeys : null,
                FrameFight = true,
            };
        }

        /// <summary>The Training Yard's sparring partner walks in like an encounter, with no run behind it.</summary>
        public void Spar(Enemy enemy, Heir heir, HeroProfile profile)
        {
            _run = null;
            _duel = null;
            _heir = heir;
            _encounter = null;
            _holdUntil = 0f;
            _mark = null;
            See(profile);
            ClearHud();
            DropEnemy();
            Enemy = new EnemyView(_c.Cast, _c.Fx, enemy);
            Enemy.Mover.SetParent(_c.Dungeon.transform.parent, true);
            float heroTarget = _c.Hero.Z + Stride;
            float meet = heroTarget + Enemy.Gap;
            Enemy.Place(meet + 7f);
            WalkIn(heroTarget, meet);
            _holdUntil = Time.time + WalkSeconds + 0.15f;
            _c.Dungeon.ApplyTheme(FloorTheme.For(1));
            _c.Dungeon.Follow(_c.Hero.Z);
            _c.Sound.Music?.PlayDescent(MusicKeys.Yard, MusicKeys.Hall);
            _c.Hud.SetFloor(1, 0, false, "Training Yard");
            _c.Hud.ShowEnemy(enemy, "<color=#FFD23F>Sparring partner</color>  No damage, no gold");
            _c.Hud.SetEnemyHp(enemy.Hp, enemy.MaxHp);
            _c.Hud.SetHero(profile.MaxHp, profile.MaxHp);
            _c.Hero.Tire(1.0);
            _c.Hud.SetFocus(0, 0);
            _c.Hud.SetAbility(null, null, 0f);
            _c.Camera.Fight(true);
            Banner("TRAINING YARD", "Practise what the den has shown you", Palette.Gold, 1.0f);
        }

        /// <summary>What the heir does not see: a Squeamish one no damage and no enemy health, an Optimist no wound of their own.</summary>
        private void See(HeroProfile profile)
        {
            _squeamish = profile.Perceives(Perception.Squeamish);
            _c.Hud.HideEnemyHealth = _squeamish;
            _c.Hud.AlwaysLooksFull = profile.Perceives(Perception.Optimist);
        }

        /// <summary>The Training Yard has no run: the last one's gold, potions, satchel, pact, sand and notes leave the HUD.</summary>
        private void ClearHud()
        {
            if (_standing != null) _standing.Refresh(null);
            _drops?.Clear();
            _recovery?.Hide();
            _shownGold = 0;
            _c.Hud.SetGold(0, false);
            _c.Hud.SetPotions(0, 0, 0, false);
            _c.Hud.SetSatchel(0, false);
            _c.Hud.SetPact(null);
            _c.Hud.SetSand(null);
            _c.Hud.Hint(null);
        }

        /// <summary>A step is about to play: a boss swings its own clip to meet the attack's impact.</summary>
        public void StepStarting(DuelStep step)
        {
            Speech.Clear();
            if (step.Kind == DuelStepKind.Stagger && step.Resolved == 0) _c.Popups.Damage.BeginRow();
            var view = Enemy;
            if (view == null || !view.Alive || step.Kind != DuelStepKind.Attack || !step.Pattern.HasValue) return;
            if (view.Clips is RigClips) return; // the views wind a plain rig up and swing it
            _host.StartCoroutine(SwingToMeet(view, step));
        }

        private IEnumerator SwingToMeet(EnemyView view, DuelStep step)
        {
            var challenge = step.Challenge;
            double start = ImpactOf(challenge) - BossMoves.LeadFor(step.Pattern.Value);
            while (view.Alive && !challenge.IsDone && challenge.Elapsed < start) yield return null;
            if (view.Alive && !challenge.IsDone && ClipFree(view)) BossMoves.Play(view.Clips, step.Pattern.Value);
        }

        /// <summary>
        /// True when a boss's own clip may start now: an entrance or a phase
        /// shift is not cut short by a flinch (Galio's phase only changes at
        /// the clip's break, so a flinch before it would lose the new look).
        /// </summary>
        private bool ClipFree(EnemyView view) => view.Clips is RigClips || (Time.time >= _clipLock && view.Enemy.Hp > 0);

        /// <summary>Plays a clip that nothing else may cut, and holds the flow for it.</summary>
        private void Lock(float clip)
        {
            if (clip <= 0f) return;
            _clipLock = Mathf.Max(_clipLock, Time.time + clip);
        }

        /// <summary>When the attack's blow lands on the challenge's clock (0 when it has no single impact).</summary>
        private static double ImpactOf(Challenge challenge)
        {
            switch (challenge)
            {
                case RingStrike ring: return ring.ImpactTime;
                case ChargeAttack charge: return charge.ImpactTime;
                case SweepAttack sweep: return sweep.ImpactTime;
                default: return 0;
            }
        }

        // ---------- Encounters ----------

        private Coroutine _heroWalk;
        private Coroutine _enemyWalk;

        /// <summary>A foe starts to walk in: the director has the two framed apart from their first step.</summary>
        public Action<HeroView, EnemyView> WalkingIn { get; set; }

        /// <summary>
        /// Hero and foe walk to meet. The walks run beside the flow, so they are kept: whatever takes the foe away
        /// (the next foe, a room, a gatekey, the run left or abandoned) stops them first (see <see cref="DropEnemy"/>).
        /// </summary>
        private void WalkIn(float heroTarget, float meet)
        {
            StopWalks();
            _c.Camera.Frame(FrameFor(Enemy));
            WalkingIn?.Invoke(_c.Hero, Enemy);
            _heroWalk = _host.StartCoroutine(_c.Hero.Walk(heroTarget, WalkSeconds));
            _enemyWalk = _host.StartCoroutine(Enemy.Walk(meet, WalkSeconds));
        }

        private void StopWalks()
        {
            if (_heroWalk != null)
            {
                _host.StopCoroutine(_heroWalk);
                _c.Hero.StopWalking();
            }

            if (_enemyWalk != null) _host.StopCoroutine(_enemyWalk);
            _heroWalk = null;
            _enemyWalk = null;
        }

        /// <summary>Takes the foe off the floor, its walk-in first: a walk left running would move a destroyed body.</summary>
        private void DropEnemy()
        {
            StopWalks();
            Enemy?.Destroy();
            Enemy = null;
        }

        private void OnEncounter(Encounter encounter)
        {
            DropEnemy();
            _encounter = encounter;
            _clipLock = 0f;
            var enemy = encounter.Enemy;
            Enemy = encounter.IsFallenKin
                ? new EnemyView(_c.Cast, _c.Fx, enemy, ShadeSpec(encounter.Shade))
                : new EnemyView(_c.Cast, _c.Fx, enemy);
            Enemy.Mover.SetParent(_c.Dungeon.transform.parent, true);
            if (encounter.IsElite) Enemy.MakeElite();
            _mark = encounter.IsElite && encounter.EliteTrait.HasValue ? EliteMark.Attach(Enemy, encounter.EliteTrait.Value, _c.Art) : null;

            float heroTarget = _c.Hero.Z + Stride;
            float meet = heroTarget + Enemy.Gap;
            PlanExit(encounter.Slot, heroTarget);
            Enemy.Place(meet + 7f);
            WalkIn(heroTarget, meet);
            _holdUntil = Time.time + WalkSeconds + 0.15f;

            if (_run != null && _run.Rules.Endless) _c.Hud.SetFight(encounter.Slot, Core.Modes.ModeCatalog.Get(_run.Mode).Name);
            else _c.Hud.SetFloor(encounter.Floor, encounter.Slot, IsBossFloor(encounter.Floor), _c.Dungeon.Theme.Name);
            var body = encounter.IsFallenKin ? _c.Progression.BodyOf(encounter.Shade.Id) : null;
            _c.Hud.ShowEnemy(enemy, NoteFor(encounter, body));
            _c.Hud.SetEnemyHp(enemy.Hp, enemy.MaxHp);
            _c.Camera.Fight(true);

            if (enemy.IsBoss)
            {
                BossMusic(encounter);
                if (encounter.Phase > 1) Enemy.Clips.SetPhase(encounter.Phase);
                _c.Sound.Play(Sfx.Roar, 0.9f, Enemy.VoicePitch * 0.9f, 0f);
                _c.Camera.Shake(0.35f);
                _bannerTicket = Banner(enemy.Name.ToUpperInvariant(), PactIntro(encounter, enemy.Traits.Tell), EnemyView.AuraColor(enemy.Kind), BossBannerHold);
                // The name banner runs on unscaled time; the first attack waits until it has faded, so its verdict
                // ("DISPELLED" and the like, printed at the same height) never lands under the name (the Hexmother's quick sigil did).
                _bannerUntil = Mathf.Max(_bannerUntil, Time.unscaledTime + BossBannerHold + BannerFades);
                _host.StartCoroutine(Entrance(Enemy));
            }
            else if (encounter.IsFallenKin)
            {
                Banner("SHADE OF " + Names.Upper(encounter.Shade.Name, _c.Progression.Language), encounter.Shade.Title + " walks the den again", Palette.MonkOnly, 1.1f);
            }
            else if (encounter.IsElite)
            {
                string trait = encounter.EliteTrait.HasValue ? EliteRules.NameOf(encounter.EliteTrait.Value) : string.Empty;
                if (encounter.SecondEliteTrait.HasValue) trait += " + " + EliteRules.NameOf(encounter.SecondEliteTrait.Value);
                Banner("ELITE " + enemy.Name.ToUpperInvariant(), trait, Palette.Gold, 0.9f);
            }
            else if (enemy.Kind == EnemyKind.Monk)
            {
                Banner("ONE-HIT MONK", enemy.Traits.Tell, Palette.MonkOnly, 1.0f);
            }

            // Every character says its line on the way in; the first attack waits until it has faded,
            // so the line never sits under the verb pill (a boss's entrance holds longer anyway).
            float quoteAt = enemy.IsBoss ? BossQuoteAt : QuoteAt;
            float quoteLife = enemy.IsBoss ? BossQuoteLife : QuoteLife;
            // A shade whose body still holds gear says so: that is what this fight is for.
            string quote = body != null && body.Count > 0 ? ShadeGearQuote : enemy.Traits.Quote;
            // The wardens and the family's dead speak on the plate; everybody else's line floats up as they come.
            float entrance = enemy.IsBoss ? BossBannerHold + BannerFades : quoteAt + quoteLife;
            string said = Speech.Greet(_run, _heir, encounter, Enemy, entrance, quote == ShadeGearQuote ? quote : null);
            if (said != null) quote = said;
            else _host.StartCoroutine(Say(quote, quoteAt, quoteLife, enemy.IsBoss));
            LastQuote = quote;
            if (!enemy.IsBoss && !string.IsNullOrEmpty(quote)) Hold(quoteAt + quoteLife);

            _c.Hud.Hint(Tutorial ? "Tap to parry, swipe to dodge, then slash on your turn" : null);
        }

        /// <summary>A boss's entrance once it has walked in: Galio rises the first time and roars after that.</summary>
        private IEnumerator Entrance(EnemyView view)
        {
            yield return new WaitForSeconds(WalkSeconds);
            if (view != Enemy || !view.Alive) yield break;
            bool first = view.Clips is GalioClips && !_galioIntroduced;
            if (view.Clips is GalioClips) _galioIntroduced = true;
            float clip = first ? view.Clips.Intro() : view.Clips.Roar();
            Lock(clip);
            clip = Mathf.Min(clip, first ? 3.4f : 1.8f);
            Hold(clip);
            Speech.Entrance(Mathf.Max(clip, _bannerUntil - Time.unscaledTime));
        }

        private static HeroSpec ShadeSpec(Heir shade) => new HeroSpec(shade.Class, shade.Genes, shade.Look, null, HeroLooks.AgeOf(shade));

        /// <summary>The fight's framing: wide for bosses and big enemies, and pulled back for a tall heir so the enemy is never hidden.</summary>
        private float FrameFor(EnemyView view)
        {
            float wide = view.Enemy.IsBoss ? 1f : view.Gap > 2.4f ? 0.45f : 0f;
            if (TallHero(_c.Hero)) wide = Mathf.Max(wide, TallHeroFrame);
            return FightFraming.WideFor(view, _c.Camera, wide);
        }

        /// <summary>The Giant gene, or any heir whose model stands well above the rest.</summary>
        public static bool TallHero(HeroView hero)
        {
            if (hero == null) return false;
            var genes = hero.Spec.Genes;
            if (genes != null)
            {
                for (int i = 0; i < genes.Count; i++)
                {
                    if (genes[i] == GeneId.Giant) return true;
                }
            }

            return hero.Rig != null && hero.Rig.transform.lossyScale.y > 1.15f;
        }

        private bool IsBossFloor(int floor) =>
            _run != null && (_run.IsBossRush || (!_run.Rules.Endless && Balance.IsBossFloor(floor)));

        /// <summary>What a shade says on the way in when its body still holds gear.</summary>
        public const string ShadeGearQuote = "Take back what my body holds.";

        /// <summary>The line the enemy said, or will say, on the way in (tests read it).</summary>
        public string LastQuote { get; private set; }

        private static string NoteFor(Encounter encounter, GearBody body)
        {
            var enemy = encounter.Enemy;
            string tag = $"<color=#FFD23F>{enemy.Traits.Trait}</color>  {enemy.Traits.Tell}";
            if (encounter.IsElite && encounter.EliteTrait.HasValue)
            {
                // The elite's extra trait gets its own line, in the colour of its mark (a second one under the pact's Gilded Host too).
                var extra = encounter.EliteTrait.Value;
                tag += $"\n<color=#{UiColors.HexOf(EliteMark.ColorOf(extra))}>{EliteRules.NameOf(extra)}</color>  {EliteRules.TellOf(extra)}";
                if (encounter.SecondEliteTrait.HasValue)
                {
                    var second = encounter.SecondEliteTrait.Value;
                    tag += $"\n<color=#{UiColors.HexOf(EliteMark.ColorOf(second))}>{EliteRules.NameOf(second)}</color>  {EliteRules.TellOf(second)}";
                }
            }

            if (body != null && body.Count > 0)
            {
                tag += "\nIts body still holds " + GearUi.BestAndMore(body.Items, tinted: false);
            }

            if (enemy is Boss boss && boss.ServantsMet > 0)
            {
                tag += $"\n<color=#FF5D73>+{boss.ServantsMet * Balance.GalioServantBonusHp} HP from servants</color>";
            }

            return tag;
        }

        private IEnumerator Say(string quote, float delay, float life, bool boss)
        {
            yield return new WaitForSeconds(delay);
            if (Enemy == null || !Enemy.Alive || string.IsNullOrEmpty(quote)) yield break;
            _c.Sound.Babble(Enemy.VoicePitch, quote.Split(' ').Length, 0.45f);
            _c.Popups.Float($"“{quote}”", Enemy.Focus + Vector3.up * (0.9f * Enemy.Mover.localScale.y + 0.5f), Palette.InkSoft, 40, 70f, life, default, boss || _c.Popups.BannerShowing, _c.Popups.BottomOf(_c.Hud.EnemyNoteLabel));
        }

        // ---------- The duel's events ----------

        private void OnDuelEvent(DuelEvent e)
        {
            switch (e.Kind)
            {
                case DuelEventKind.ComboStarted:
                            if (e.Amount > 1 && Enemy != null && Enemy.Alive)
                    {
                        // High under the enemy's trait line: the last verdict may still be fading where the words land.
                        float under = _c.Popups.BottomOf(_c.Hud.EnemyNoteLabel);
                        _c.Popups.Float($"COMBO x{e.Amount}", Enemy.Focus + Vector3.up * (under > 0f ? 8f : 1.5f), Palette.Heavy, 48, 40f, 1.0f, default, false, under);
                    }

                    break;
                case DuelEventKind.EnemyRegenerated:
                case DuelEventKind.Drained:
                    OnEnemyHealed(e.Amount);
                    break;
                case DuelEventKind.HeroHit:
                    OnHeroHit(e);
                    break;
                case DuelEventKind.WhiffedPast:
                    _c.Popups.Float("WHIFFED PAST", _c.Hero.Focus + Vector3.up * 0.7f, Palette.InkSoft, 48, 120f, 0.9f);
                    break;
                case DuelEventKind.Blocked:
                    _c.Fx.Parry(_c.Hero.ParrySpark, UiColors.Magic, false);
                    _c.Sound.Play(Sfx.Tink, 0.7f, 0.9f);
                    _c.Popups.Float("BULWARK", _c.Hero.Focus + Vector3.up * 0.7f, UiColors.Magic, 52, 120f, 0.9f);
                    break;
                case DuelEventKind.ShadeCloak:
                    _c.Fx.Sparkle(_c.Hero.Focus, Palette.MonkOnly, 0.9f, 22);
                    _c.Sound.Play(Sfx.Heal, 0.7f, 0.8f);
                    _c.Popups.Float("SHADE CLOAK", _c.Hero.Focus + Vector3.up * 0.8f, Palette.MonkOnly, 60, 140f, 1.1f);
                    break;
                case DuelEventKind.SecondWind:
                    _c.Fx.Sparkle(_c.Hero.Focus, UiColors.Heal, 1.1f, 26);
                    _c.Sound.Play(Sfx.Heal, 0.8f, 1.1f);
                    _c.Popups.Float("SECOND WIND", _c.Hero.Focus + Vector3.up * 0.8f, UiColors.Heal, 60, 140f, 1.1f);
                    RefreshHero();
                    break;
                case DuelEventKind.FocusGained:
                    RefreshFocus();
                    break;
                case DuelEventKind.AbilityReady:
                    RefreshFocus();
                    _c.Sound.Play(Sfx.Tink, 0.6f, 1.35f);
                    _c.Hud.Bump(_c.Hud.AbilityTarget);
                    break;
                case DuelEventKind.AbilityUsed:
                    OnAbility(e.Ability);
                    break;
                case DuelEventKind.EnemyHit:
                    OnEnemyHit(e);
                    break;
                case DuelEventKind.Evaded:
                    if (Enemy != null && Enemy.Alive)
                    {
                        Enemy.Dodge();
                        _c.Popups.Float("EVADED!", Enemy.Focus + Vector3.up * 1.2f, Palette.MonkOnly, 64, 150f, 0.8f);
                    }

                    break;
                case DuelEventKind.StaggerStarted:
                    OnStagger(e.Critical);
                    break;
                case DuelEventKind.FinisherLanded:
                    OnFinisher();
                    break;
                case DuelEventKind.PhaseChanged:
                    OnPhase(e.Amount);
                    break;
                case DuelEventKind.EnemyDefeated:
                    Defeat();
                    break;
                case DuelEventKind.HeroDefeated:
                    Fall();
                    break;
                case DuelEventKind.Enraged:
                    // Blood Fury: the wounded foe rages.
                    if (Enemy != null && Enemy.Alive)
                    {
                        _c.Popups.Float("ENRAGED!", Enemy.Focus + Vector3.up * 1.3f, UiColors.Danger, 64, 150f, 1.0f);
                        _c.Fx.Sparks(Enemy.Focus, UiColors.Danger, 16, 5f);
                        _c.Sound.Play(Sfx.Roar, 0.5f, Enemy.VoicePitch * 1.2f);
                        _c.Camera.Shake(0.15f);
                    }

                    break;
                case DuelEventKind.TurnChanged:
                    if (e.Turn == DuelTurn.Hero && _run.Hero.AbilityReady) _c.Hud.Bump(_c.Hud.AbilityTarget);
                    break;
                case DuelEventKind.Noted:
                    OnNote(e);
                    break;
            }

            RefreshHero();
        }

        private void OnHeroHit(DuelEvent e)
        {
            var hero = _c.Hero;
            var heroAt = hero.Focus;
            bool heavy = e.Pattern == PatternId.Heavy;
            switch (e.Source)
            {
                case BlowSource.Thorns:
                    // Thorns: a Good hit on a spiky enemy pricks back.
                    hero.Hit(false);
                    if (!_squeamish) _c.Popups.Float($"-{e.Amount} THORNS", heroAt + Vector3.left * 0.5f, Palette.Miss, 56, 150f, 0.9f);
                    _c.Fader.Hurt(0.3f);
                    _c.Sound.Play(Sfx.Hurt, 0.6f, 1.2f);
                    break;
                case BlowSource.Chip:
                    if (!_squeamish) _c.Popups.Float("-" + e.Amount, heroAt + Vector3.left * 0.5f, Palette.Miss, 56, 150f, 0.8f);
                    _c.Fader.Hurt(0.3f);
                    break;
                case BlowSource.Sand:
                    // Sands of the Floor: the floor ran long, and every exchange now costs.
                    if (!_squeamish) _c.Popups.Float($"-{e.Amount} SAND", heroAt + Vector3.left * 0.5f + Vector3.up * 0.4f, UiColors.Gold, 52, 130f, 0.9f);
                    _c.Fader.Hurt(0.25f);
                    _c.Sound.Play(Sfx.Swear, 0.45f, 1.2f);
                    break;
                default:
                    _c.Fx.Wound(heroAt, Palette.Miss, heavy);
                    if (heavy) _c.Fx.Shockwave(hero.Mover.position + Vector3.up * 0.05f, Palette.Heavy, 3.2f);
                    if (!_squeamish) _c.Popups.Float("-" + e.Amount, heroAt + Vector3.left * 0.5f, Palette.Miss, heavy ? 92 : 72, 180f, 0.9f);
                    _c.Fader.Hurt(heavy ? 0.9f : 0.55f);
                    break;
            }
        }

        private void OnEnemyHit(DuelEvent e)
        {
            var view = Enemy;
            if (view == null) return;
            bool heroBlow = e.Source == BlowSource.Chain || e.Source == BlowSource.Slash || e.Source == BlowSource.Finisher
                || e.Source == BlowSource.WeakSpot || e.Source == BlowSource.Echo;
            bool raged = heroBlow && _duel != null && _duel.Current != null && _duel.Current.Raged;
            float delay = heroBlow ? Mathf.Clamp(_c.Hero.Impact, 0f, 0.4f) : 0f;
            if (heroBlow) _wordsUntil = Time.unscaledTime + LastWordSeconds + delay;
            _host.StartCoroutine(Later(delay, () => ShowEnemyHit(view, e, heroBlow, raged)));
        }

        private void ShowEnemyHit(EnemyView view, DuelEvent e, bool heroBlow, bool raged)
        {
            if (view == null || view.Rig == null) return;
            var at = view.Focus;
            bool crit = e.Critical;
            string suffix = SourceLabel(e.Source);
            string number = e.Amount + (raged ? string.Empty : suffix);
            var color = raged ? Palette.Rage : crit ? Palette.Perfect : e.Source == BlowSource.Haunt || e.Source == BlowSource.Shade ? Palette.MonkOnly : Palette.Ink;
            bool big = e.Source == BlowSource.Finisher || e.Source == BlowSource.WeakSpot;
            float size = DamageNumbers.SizeOf(e.Amount, view.Enemy.MaxHp, heroBlow, crit, big);
            ShowDamage(e.Source, e.Amount, number, at + Vector3.right * 0.7f, color, size, raged ? "  RAGE" : string.Empty);
            if (view.Alive)
            {
                bool heavy = crit || e.Source == BlowSource.Finisher || e.Source == BlowSource.Quake;
                // The views spark and flinch a plain rig on their own blows; a model with its own clips flinches here.
                if ((!heroBlow || !(view.Clips is RigClips)) && ClipFree(view)) view.Clips.Hit(heavy);
                if (!heroBlow)
                {
                    _c.Fx.Sparks(at, color, crit ? 22 : 12, 6f);
                    _c.Sound.Play(crit ? Sfx.Crit : Sfx.Hit, 0.7f);
                }
            }

            _c.Hud.SetEnemyHp(view.Enemy.Hp, view.Enemy.MaxHp);
        }

        private static string SourceLabel(BlowSource source)
        {
            switch (source)
            {
                case BlowSource.Return: return "  BOMB";
                case BlowSource.Reflect: return "  REFLECT";
                case BlowSource.Ember: return "  EMBER";
                case BlowSource.Haunt: return "  HAUNT";
                case BlowSource.Quake: return "  QUAKE";
                case BlowSource.Echo: return "  ECHO";
                case BlowSource.Shade: return "  SHADE";
                default: return string.Empty;
            }
        }

        private void OnStagger(bool allPerfect)
        {
            var view = Enemy;
            if (view == null || !view.Alive) return;
            // The whole combo was read: the hero lunges into the opening and the enemy reels.
            _c.Hero.Counter();
            float clip = ClipFree(view) ? view.Clips.Stagger() : 0f;
            _c.Sound.Play(Sfx.Crit, 0.8f, 0.9f);
            _c.Fx.Shockwave(view.Focus, allPerfect ? Palette.Perfect : Palette.Good, 2.4f);
            if (!Reduced) _c.Camera.Punch(allPerfect ? 3f : 2f);
            _c.Time.SlowMotion(0.5f, 0.2f);
            Hold(Mathf.Min(clip, 0.6f));
        }

        private void OnFinisher()
        {
            var view = Enemy;
            if (view == null) return;
            var at = view.Focus;
            _c.Fx.Shockwave(at, Palette.Perfect, 3.2f);
            _c.Fx.Sparks(at, Palette.Perfect, 30, 9f);
            _c.Sound.Play(Sfx.Slam, 0.8f, 1.1f);
            _c.Camera.Shake(0.5f);
            _c.Time.SlowMotion(0.35f, 0.35f);
        }

        // ---------- Notes: genes, elite traits and the den's promises ----------

        /// <summary>A gene or an elite trait did something no number shows: one word says so, where it happened.</summary>
        private void OnNote(DuelEvent e)
        {
            var hero = _c.Hero;
            var overHero = hero.Focus + Vector3.up * 0.9f;
            var view = Enemy;
            bool foe = view != null && view.Rig != null;
            var overFoe = foe ? view.Focus + Vector3.up * 1.2f : overHero;
            switch (e.Note)
            {
                case DuelNote.Sleepwalk:
                    Word("SLEEPWALK", overHero, UiColors.Magic, 56);
                    _c.Sound.Play(Sfx.Tink, 0.5f, 0.8f);
                    break;
                case DuelNote.SleepMiss:
                    Word("DOZED OFF", overHero, Palette.InkSoft, 52);
                    break;
                case DuelNote.Hiccup:
                    Word("HIC!", overHero, Palette.InkSoft, 64);
                    _c.Sound.Play(Sfx.Tek, 0.6f, 1.6f);
                    break;
                case DuelNote.ThickSkull:
                    Word("THICK SKULL", overHero, UiColors.Magic, 52);
                    _c.Sound.Play(Sfx.Tink, 0.6f, 0.7f);
                    break;
                case DuelNote.Grudge:
                    Word("GRUDGE x" + (_run != null ? _run.Profile.GrudgeSlashScale : 2).ToString("0.#"), overHero, Palette.Heavy, 60);
                    _c.Sound.Play(Sfx.Crit, 0.5f, 0.8f);
                    break;
                case DuelNote.Quiet:
                    Word("QUIET TURN", overHero, Palette.InkSoft, 52);
                    break;
                case DuelNote.Fed:
                    Word("FED +" + e.Amount, overHero, Palette.Good, 60);
                    _c.Fx.Sparkle(hero.Focus, Palette.Good, 0.6f, 12);
                    _c.Sound.Play(Sfx.Heal, 0.6f, 1.1f);
                    break;
                case DuelNote.Warded:
                    Word("WARD", overFoe, EliteMark.ColorOf(EliteTrait.Warded), 64);
                    if (foe) _c.Fx.Sparks(view.Focus, EliteMark.ColorOf(EliteTrait.Warded), 12, 5f);
                    _c.Sound.Play(Sfx.Tink, 0.7f, 1.3f);
                    if (_mark != null) _mark.Pulse();
                    break;
                case DuelNote.Frenzy:
                    Word("FRENZY", overFoe, EliteMark.ColorOf(EliteTrait.Frenzied), 72);
                    if (foe)
                    {
                        view.SetAura(true, EliteMark.ColorOf(EliteTrait.Frenzied));
                        _c.Sound.Play(Sfx.Roar, 0.7f, view.VoicePitch * 1.1f, 0f);
                    }

                    _c.Camera.Shake(0.25f);
                    if (_mark != null) _mark.Flare();
                    break;
                case DuelNote.Stolen:
                    Word("ROBBED " + e.Amount, hero.Focus + Vector3.right * 0.5f + Vector3.up * 0.3f, Palette.Gold, 56);
                    _c.Sound.Play(Sfx.Coin, 0.7f, 0.7f);
                    _c.Hud.Bump(_c.Hud.GoldTarget);
                    if (_mark != null) _mark.Pulse();
                    break;
                case DuelNote.Risen:
                    Word("RISES", overFoe, EliteMark.ColorOf(EliteTrait.Deathless), 72);
                    if (foe)
                    {
                        _c.Fx.Shockwave(view.Mover.position + Vector3.up * 0.05f, EliteMark.ColorOf(EliteTrait.Deathless), 2.6f);
                        _c.Sound.Play(Sfx.Roar, 0.6f, view.VoicePitch * 0.8f, 0f);
                        _c.Hud.SetEnemyHp(view.Enemy.Hp, view.Enemy.MaxHp);
                    }

                    if (_mark != null) _mark.Spend();
                    Hold(0.5f);
                    break;
            }
        }

        /// <summary>The run's own notes: the Gambler's toss, stolen gold coming home, the vow's orders and the Ledger's line.</summary>
        private void OnRunNote(RunNote note)
        {
            var hero = _c.Hero;
            var overHero = hero.Focus + Vector3.up * 1.3f;
            switch (note.Kind)
            {
                case RunNoteKind.TossWon:
                    Word("TOSS WON  x" + GeneTuning.GamblerWinScale.ToString("0.#"), overHero, Palette.Gold, 56);
                    break;
                case RunNoteKind.TossLost:
                    Word("TOSS LOST", overHero, Palette.InkSoft, 52);
                    break;
                case RunNoteKind.GoldReturned:
                    Word("+" + note.Amount + " BACK", overHero, Palette.Gold, 56);
                    break;
                case RunNoteKind.VowStep:
                    Word("VOW " + note.Amount + "/" + DenEventTuning.VowDeeds, overHero, UiColors.Gold, 60);
                    _c.Sound.Play(Sfx.Tink, 0.6f, 1f + 0.15f * note.Amount);
                    break;
                case RunNoteKind.VowKept:
                    Announce("VOW KEPT", "+" + note.Amount + " gold", Palette.Gold, Sfx.FloorClear);
                    break;
                case RunNoteKind.VowBroken:
                    Announce("VOW BROKEN", note.Amount > 0 ? "The statues take " + note.Amount + " HP" : "The statues find nothing to take", Palette.Miss, Sfx.Hurt);
                    if (note.Amount > 0) _c.Fader.Hurt(0.5f);
                    break;
                case RunNoteKind.TrialWon:
                    Announce("THE LEDGER PAYS", "+" + note.Amount + " gold", Palette.Gold, Sfx.Coin);
                    break;
                case RunNoteKind.TrialLost:
                    Announce("LINE NOT MET", "The Ledger pays nothing", Palette.InkSoft, Sfx.Click);
                    break;
            }

            RefreshHero();
        }

        private void Word(string text, Vector3 at, Color color, float size)
        {
            LastNote = text;
            _c.Popups.Float(text, at, color, size, 130f, 1.0f);
        }

        /// <summary>A banner for the den's promises, with its sound as it appears. It is dropped if its run is over before its turn.</summary>
        private void Announce(string title, string subtitle, Color color, Sfx sound)
        {
            const float hold = 0.9f;
            LastNote = title;
            var run = _run;
            _c.Popups.Banner(title, subtitle, color, hold, () => run != null && _run == run, () =>
            {
                LastBanner = title;
                _c.Sound.Play(sound, 0.7f);
            });
        }

        /// <summary>
        /// A den event was settled while its card covered the fight: the HUD
        /// takes the new gold, HP and potions, and the heir flinches when the
        /// choice cost blood. The card itself lists what changed.
        /// </summary>
        public void EventResolved(DenEventResult result)
        {
            if (_run == null) return;
            if (result.Hp < 0)
            {
                _c.Hero.Hit(false);
                _c.Fader.Hurt(0.45f);
            }
            else if (result.Hp > 0)
            {
                _c.Hero.Drink(Palette.Health);
            }

            if (result.Gold != 0) _c.Hud.Bump(_c.Hud.GoldTarget);
            RefreshHero();
        }

        /// <summary>
        /// Several blows can land in one verdict (a finisher's beats, an echo).
        /// Their numbers come one after another, a beat apart, each on the lowest
        /// lane (<see cref="DamageNumbers"/>). A stagger's slashes wait for the
        /// finisher, which adds them up.
        /// </summary>
        /// <param name="opening">Said by the first number of a flurry only; the ones that follow share its colour.</param>
        private void ShowDamage(BlowSource source, int amount, string number, Vector3 at, Color color, float size, string opening = "")
        {
            if (_squeamish) return;
            float now = Time.unscaledTime;
            float wait = Mathf.Max(0f, _nextNumberAt - now);
            float born = now + wait;
            if (born - _lastNumberBorn >= NumberSettle) number += opening;
            _lastNumberBorn = born;
            _nextNumberAt = born + NumberSpacing;
            if (wait <= 0f) Print();
            else _host.StartCoroutine(LaterRealtime(wait, Print));

            void Print()
            {
                var damage = _c.Popups.Damage;
                if (source == BlowSource.Finisher) damage.Finish(number, amount, at, color, size);
                else damage.Show(number, amount, at, color, size, source == BlowSource.Slash);
            }
        }

        private void OnPhase(int phase)
        {
            var view = Enemy;
            if (view == null || _encounter == null) return;
            var enemy = view.Enemy;
            // A killing blow can cross a phase line: the death plays, not the shift, and the fall gets the only banner.
            bool alive = view.Alive && enemy.Hp > 0;
            if (alive)
            {
                string moves = PhaseMoves(_encounter.Boss, phase);
                string title = enemy.Name.ToUpperInvariant();
                string subtitle = moves.Length > 0 ? $"Phase {phase}: {moves}" : $"Phase {phase}";
                var color = EnemyView.AuraColor(enemy.Kind);
                LastBanner = title;
                PhaseBanners++;
                _bannerUntil = Mathf.Max(_bannerUntil, Time.unscaledTime + PhaseBannerDelay + PhaseBannerHold + BannerFades);
                _host.StartCoroutine(LaterRealtime(PhaseBannerDelay, () =>
                {
                    bool Standing() => Enemy == view && view.Enemy.Hp > 0;
                    if (Standing()) _bannerTicket = _c.Popups.Banner(title, subtitle, color, PhaseBannerHold, Standing);
                }));
                Speech.Turn(_run, _heir, _encounter, view, phase, PhaseBannerDelay + PhaseBannerHold + BannerFades);
            }

            _c.Sound.Play(Sfx.Roar, 1f, view.VoicePitch * 0.85f, 0f);
            _c.Camera.Shake(0.5f);
            if (!Reduced) _c.Camera.Punch(2.5f);
            float clip = alive ? view.Clips.PhaseShift(phase) : 0f;
            if (!(view.Clips is RigClips)) Lock(clip);
            Hold(Mathf.Max(1.2f, Mathf.Min(clip, 2.2f)));
        }

        /// <summary>The moves a boss's phase brings in, by name: "Charge", "Chant and Shadow".</summary>
        private static string PhaseMoves(BossId? boss, int phase)
        {
            if (!boss.HasValue) return string.Empty;
            var info = BossCatalog.Get(boss.Value);
            if (phase < 1 || phase > info.DefinedPhases) return string.Empty;
            var listed = info.Listed(phase);
            var names = new List<string>();
            foreach (var move in listed)
            {
                if (move == PatternId.WeakSpot) continue;
                names.Add(PatternCatalog.Info(move).Name);
                if (names.Count == 2) break;
            }

            return string.Join(" and ", names);
        }

        private void OnAbility(AbilityId ability)
        {
            var hero = _c.Hero;
            float clip = hero.Cast();
            var origin = hero.CastOrigin;
            _c.Fx.Sparkle(origin, UiColors.Magic, 0.9f, 24);
            _c.Sound.Play(Sfx.Rage, 0.7f, 1.2f);
            string name = _heir != null ? _heir.ClassInfo.AbilityName : ability.ToString();
            _c.Popups.Float(name.ToUpperInvariant(), hero.Focus + Vector3.up * 0.9f, UiColors.Magic, 72, 160f, 1.1f);
            if (ability == AbilityId.Quake)
            {
                _c.Fx.Shockwave(hero.Mover.position + Vector3.up * 0.05f, UiColors.Magic, 4f);
                _c.Sound.Play(Sfx.Slam, 0.9f, 0.8f);
                _c.Camera.Shake(0.6f);
            }

            RefreshFocus();
            Hold(Mathf.Clamp(clip, 0.4f, 1.2f));
        }

        private void Defeat()
        {
            var view = Enemy;
            if (view == null) return;
            var enemy = view.Enemy;
            var encounter = _encounter;
            _c.Hud.HideEnemy();
            Speech.Beaten(_run, _heir, encounter, view);
            // A boss somebody is about to hear out does not fly apart: it goes down, and the scene takes it from there.
            bool heardOut = enemy.IsBoss && encounter?.Boss != null && SceneFollows != null && SceneFollows(encounter.Boss.Value);
            float clip = !view.Clips.OwnsDeath ? 0f
                : heardOut && encounter.Boss == BossId.UltimateGalio ? view.Clips.Stagger()
                : view.Clips.Death();
            float fallsAfter = LastWordSeconds;
            if (heardOut && !view.Clips.OwnsDeath)
            {
                _host.StartCoroutine(SinkDown(view, encounter.Boss.Value));
                Hold(SinkSeconds + 0.7f);
            }
            else if (clip > 0f)
            {
                Lock(clip);
                // Galio crumbles himself: the key falls onto the heap.
                _c.Sound.Play(Sfx.Shatter, 0.8f, 0.7f);
                Hold(clip + 0.2f);
                _c.Time.SlowMotion(0.25f, 0.6f);
                _c.Camera.Shake(0.7f);
                _host.StartCoroutine(Crumble(view, clip, view.Clips.Impact));
                _spillAt = Time.time + Mathf.Min(view.Clips.Impact, clip);
            }
            else if (enemy.IsBoss)
            {
                float impact = Mathf.Clamp(_c.Hero.Impact, 0f, 0.4f);
                _host.StartCoroutine(FallApart(view, impact));
                Hold(impact + BossFallSeconds + BossRestSeconds);
                _spillAt = Time.time + impact + BossFallSeconds;
                fallsAfter = impact + BossFallSeconds + (Reduced ? 0f : SlowFallSeconds * 0.75f);
            }
            else
            {
                _host.StartCoroutine(Later(Mathf.Clamp(_c.Hero.Impact, 0f, 0.4f), () =>
                {
                    if (!view.Alive) return;
                    var at = view.Focus;
                    view.Shatter(Vector3.forward, 5f);
                    _c.Sound.Play(Sfx.Shatter, 1f);
                    _c.Fx.Poof(at, Palette.InkSoft, 0.8f);
                }));
                Hold(0.5f);
            }

            if (enemy.IsBoss)
            {
                Banner(BossShortName(encounter) + " FALLS", BossEpitaph(encounter), Palette.Gold, 1.1f, fallsAfter);
            }
            else if (encounter != null && encounter.IsFallenKin)
            {
                Banner("LAID TO REST", encounter.Shade.Title, Palette.MonkOnly, 1.0f);
            }
            else if (encounter != null && encounter.IsElite)
            {
                _c.Popups.Float("ELITE SLAIN", view.Focus + Vector3.up * 1.3f, Palette.Gold, 64, 150f, 1.0f);
            }
        }

        /// <summary>
        /// Asked as a boss falls: true when a scene of its fall plays before
        /// anything else (unity/DESIGN.md, "Scenes"), so the model must still be
        /// whole. Null while nothing plays scenes.
        /// </summary>
        public Func<BossId, bool> SceneFollows { get; set; }

        private const float SinkSeconds = 1.2f;

        /// <summary>A warden goes down in its own way (<see cref="WardenActing"/>) instead of shattering.</summary>
        private IEnumerator SinkDown(EnemyView view, BossId boss)
        {
            float wait = Mathf.Clamp(_c.Hero.Impact, 0f, 0.4f);
            while (wait > 0f)
            {
                wait -= Time.deltaTime;
                yield return null;
            }

            if (!view.Alive) yield break;
            var acting = new WardenActing(view.Rig, boss);
            _c.Sound.Play(Sfx.Slam, 0.9f, 0.6f);
            bool landed = false;
            for (float t = 0f; t < SinkSeconds && view.Alive; t += Time.deltaTime)
            {
                // It holds for a moment, and then all at once it does not.
                float u = t / SinkSeconds;
                acting.Fall = u * u * u * (4f - 3f * u);
                if (!landed && u > 0.72f)
                {
                    landed = true;
                    _c.Sound.Play(Sfx.Slam, 0.8f, 0.45f);
                    _c.Fx.Poof(view.Mover.position + Vector3.up * 0.15f, Palette.InkSoft, 1.6f);
                    _c.Camera.Shake(0.35f);
                }

                yield return null;
            }

            acting.Fall = 1f;
        }

        /// <summary>Behind the first black of a scene: the fallen boss and the fight's marks leave the floor to the scene's own set.</summary>
        public void MakeRoomForScene()
        {
            DropEnemy();
            _c.Ring.Hide();
            _c.Popups.ForgetBanners();
            _drops?.Clear();
        }

        /// <summary>The run has its floor back after a scene: its music, and the camera on the heir.</summary>
        public void ComeBackFromScene()
        {
            _c.Camera.Frame(0);
            _c.Camera.Fight(false);
            FloorMusic();
        }

        /// <summary>Each boss falls under its own name, not Galio's.</summary>
        private static string BossShortName(Encounter encounter)
        {
            var boss = encounter?.Boss;
            if (!boss.HasValue) return encounter != null ? encounter.Enemy.Name.ToUpperInvariant() : "THE BOSS";
            switch (boss.Value)
            {
                case BossId.Galio: return "GABALIO";
                case BossId.Colossus: return "THE COLOSSUS";
                default: return BossCatalog.Get(boss.Value).Name.ToUpperInvariant();
            }
        }

        private static string BossEpitaph(Encounter encounter)
        {
            var boss = encounter?.Boss;
            if (!boss.HasValue) return "The way is open";
            switch (boss.Value)
            {
                case BossId.Galio: return "The gate is yours";
                case BossId.Hexmother: return "Her pages scatter in the dark";
                case BossId.Colossus: return "The forge goes cold";
                case BossId.ShadeKnight: return "The court falls silent";
                case BossId.FirstKeeper: return "The founder's lantern is yours";
                case BossId.UltimateGalio: return "The last gate stands open";
                default: return "The way is open";
            }
        }

        private void Fall()
        {
            _c.Hero.Shatter(Vector3.back, 5f);
            _c.Sound.Play(Sfx.Fall, 1f);
            _c.Time.SlowMotion(0.3f, 0.8f);
            _c.Camera.Shake(0.8f);
            _c.Ring.Hide();
            _c.Hud.HideEnemy();
            Speech.Won(_run, _heir, _encounter, Enemy, Reduced ? FallSeconds : FallSeconds + 0.8f * 0.7f);
        }

        /// <summary>What the director gives a fall before the summary; the slow motion stretches it.</summary>
        public const float FallSeconds = 1.5f;

        private void OnEnemyHealed(int amount)
        {
            if (Enemy == null || !Enemy.Alive) return;
            _c.Popups.Float("+" + amount, Enemy.Focus + Vector3.right * 0.7f, Palette.Good, 56, 140f, 0.8f);
            _c.Sound.Play(Sfx.Heal, 0.45f, Enemy.VoicePitch);
            _c.Fx.Sparkle(Enemy.Focus, Palette.Good, 0.6f, 10);
            _c.Hud.SetEnemyHp(Enemy.Enemy.Hp, Enemy.Enemy.MaxHp);
        }

        /// <summary>The Gatekey or a bargain: the enemy steps aside, no kill and no loot.</summary>
        public void Passed(bool bargain, int cost)
        {
            var view = Enemy;
            _c.Hud.HideEnemy();
            if (bargain)
            {
                Banner("A BARGAIN STRUCK", $"{cost} gold for the way through", Palette.Gold, 1.0f);
                _c.Sound.Play(Sfx.Coin, 0.8f, 0.8f);
            }
            else
            {
                Banner("THE GATEKEY TURNS", "The way opens without a fight", Palette.Gold, 0.9f);
                _c.Sound.Play(Sfx.FloorClear, 0.6f, 1.2f);
            }

            if (view != null && view.Alive) _c.Fx.Poof(view.Focus, Palette.InkSoft, 1.4f);
            DropEnemy();
            Hold(0.9f);
            RefreshHero();
        }

        // ---------- Loot and potions ----------

        /// <summary>
        /// A felled boss left its spoils. They get a beat of their own (<see cref="ShowSpoils"/>), after the
        /// finisher's words and the boss's banner: until then the health bar keeps the heal back.
        /// </summary>
        private void OnSpoils(BossSpoils spoils)
        {
            _spoilsToShow.Add(spoils);
            _spoilsHealHeld += spoils.Healed;
            RefreshHero();
        }

        /// <summary>Spoils taken and not shown yet (tests read it).</summary>
        public int SpoilsWaiting => _spoilsToShow.Count;

        /// <summary>The last spoils line shown, for tests.</summary>
        public string LastSpoilsWord { get; private set; }

        /// <summary>
        /// The spoils' own beat, played by the director before anything else happens after the fight: it waits
        /// until <paramref name="wordsUp"/> (the challenge's judgement words) and every hold and banner have cleared,
        /// then shows the attack over the heir and lets the health bar fill.
        /// </summary>
        public IEnumerator ShowSpoils(Func<bool> wordsUp)
        {
            if (_spoilsToShow.Count == 0) yield break;
            float until = Time.unscaledTime + 4f;
            while (Time.unscaledTime < until && (Holding || (wordsUp != null && wordsUp()))) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
            while (_spoilsToShow.Count > 0)
            {
                var spoils = _spoilsToShow[0];
                _spoilsToShow.RemoveAt(0);
                _spoilsHealHeld = Math.Max(0, _spoilsHealHeld - spoils.Healed);
                var at = _c.Hero.Focus;
                LastSpoilsWord = Loc.Format("BOSS SPOILS +{0} ATTACK", ("0", spoils.AttackGained));
                _c.Fx.Sparkle(at, UiColors.Gold, 1.0f, 24);
                _c.Sound.Play(Sfx.Heal, 0.7f, 1.2f);
                _c.Popups.Float(LastSpoilsWord, at + Vector3.up * 1.0f, UiColors.Gold, 52, 140f, 1.3f);
                if (spoils.Healed > 0)
                {
                    _c.Popups.Float("+" + spoils.Healed, at + Vector3.up * 0.4f, UiColors.Heal, 44, 110f, 1.1f);
                    _c.Hud.Bump(_c.Hud.HealthTarget);
                }

                RefreshHero();
                yield return new WaitForSecondsRealtime(1.3f);
            }
        }

        /// <summary>Seconds of game time from the killing blow to a boss's bursting.</summary>
        private const float BossFallSeconds = 0.55f;

        /// <summary>Seconds after that in which its pieces settle and its spoils reach the heir.</summary>
        private const float BossRestSeconds = 1.7f;

        /// <summary>Real seconds of the slow motion the killing blow starts.</summary>
        private const float SlowFallSeconds = 0.7f;

        /// <summary>Sparks that carry a boss's spoils.</summary>
        private const int SpoilsSparks = 14;

        /// <summary>
        /// A boss without a death clip of its own: time slows on the killing blow, it reels while light breaks out
        /// of it, bursts into its own pieces, and what it leaves flies to the heir.
        /// </summary>
        private IEnumerator FallApart(EnemyView view, float impact)
        {
            if (impact > 0f) yield return new WaitForSeconds(impact);
            if (!view.Alive) yield break;
            var glow = EnemyView.AuraColor(view.Enemy.Kind);
            _c.Time.SlowMotion(0.25f, SlowFallSeconds);
            _c.Camera.Shake(0.5f);
            view.Rig.Reel(BossFallSeconds + 1f);
            const int leaks = 4;
            for (int i = 0; i < leaks; i++)
            {
                view.Rig.Flash(glow, 0.5f);
                view.Rig.Shudder(0.7f + 0.2f * i);
                _c.Fx.Leak(view.Focus + new Vector3(((i & 1) == 0 ? -0.35f : 0.35f), 0.3f * (i - 1), 0f), glow);
                _c.Sound.Play(Sfx.Tink, 0.35f, 0.7f + 0.1f * i);
                yield return new WaitForSeconds(BossFallSeconds / leaks);
                if (!view.Alive) yield break;
            }

            var at = view.Focus;
            view.Shatter(Vector3.forward, 7f, BossRestSeconds);
            _c.Sound.Play(Sfx.Shatter, 1f, 0.85f);
            _c.Fx.Burst(at, glow);
            _c.Camera.Shake(0.7f);
            yield return new WaitForSeconds(0.2f);
            SendSpoils(at);
        }

        /// <summary>Galio's own death: a flash as he collapses, then his spoils leave the heap.</summary>
        private IEnumerator Crumble(EnemyView view, float clip, float collapse)
        {
            yield return new WaitForSeconds(Mathf.Min(collapse, clip));
            if (Enemy != view) yield break;
            _c.Fx.Burst(view.Focus, EnemyView.AuraColor(view.Enemy.Kind));
            _c.Camera.Shake(0.7f);
            yield return new WaitForSeconds(Mathf.Max(0f, clip - collapse - Fx.SpoilsFlight.SecondsFor(SpoilsSparks)));
            if (Enemy == view) SendSpoils(view.Focus);
        }

        /// <summary>The spoils fly into the heir as light; their beat and the attack they give come after (<see cref="ShowSpoils"/>).</summary>
        private void SendSpoils(Vector3 at)
        {
            if (Reduced || _spoilsToShow.Count == 0 || !_c.Hero.Alive) return;
            _c.Fx.Spoils.Send(at, _c.Hero.Mover, Palette.Gold, SpoilsSparks, arrived =>
            {
                _c.Sound.Play(Sfx.Tink, 0.22f, 0.9f + 0.04f * arrived);
                if (arrived == SpoilsSparks) _c.Fx.Sparkle(_c.Hero.Focus, Palette.Gold, 0.7f, 14);
            });
        }

        private float _landedAt;

        /// <summary>Pieces of the fallen knock on the floor: softly, the harder the lower, and never two at once.</summary>
        private void OnPieceLanded(Vector3 at, float speed)
        {
            if (speed < 2.2f || Time.time - _landedAt < 0.08f) return;
            _landedAt = Time.time;
            _c.Sound.Play(Sfx.Tink, Mathf.Clamp(speed * 0.025f, 0.05f, 0.14f), Mathf.Lerp(0.75f, 0.5f, speed / 8f));
        }

        /// <summary>When a felled boss comes apart, in game time: its coins, potions and gear spill then, not while it still stands.</summary>
        private float _spillAt;

        /// <summary>Until when a hero's blow keeps its judgement word over the enemy, in real time.</summary>
        private float _wordsUntil;

        private void Spill(Action show)
        {
            float wait = _spillAt - Time.time;
            if (wait <= 0.01f)
            {
                show();
                return;
            }

            var run = _run;
            _host.StartCoroutine(Later(wait, () =>
            {
                if (_run == run) show();
            }));
        }

        private void OnLoot(LootDrop loot)
        {
            var at = Enemy != null ? Enemy.Focus : _c.Hero.Focus + Vector3.forward * 2f;
            Spill(() => ShowLoot(loot, at));
        }

        private void ShowLoot(LootDrop loot, Vector3 at)
        {
            int coins = Mathf.Clamp(loot.Gold / 10, 4, 14);
            _c.Fx.Coins(at, coins);
            int arrived = 0;
            _c.Popups.Fly(SpriteFactory.Coin, at, _c.Hud.GoldTarget, Mathf.Min(coins, 8), () =>
            {
                arrived++;
                _c.Sound.Play(arrived == 1 ? Sfx.Coin : Sfx.Tink, arrived == 1 ? 0.6f : 0.3f, 1f + arrived * 0.03f);
                if (arrived == 1) ShowGold();
                _c.Hud.Bump(_c.Hud.GoldTarget);
            });
            _c.Popups.Float($"+{loot.Gold}", at + Vector3.up * 1.2f, Palette.Gold, 70, 160f, 1f);

            if (loot.HealthPotion)
            {
                _c.Popups.Fly(SpriteFactory.HealthFlask, at, _c.Hud.HealthTarget, 1, () => { RefreshHero(); _c.Hud.Bump(_c.Hud.HealthTarget); });
                _c.Popups.Float("+1 HEALTH POTION", at + Vector3.up * 1.8f, Palette.Health, 48, 140f, 1.2f);
            }

            if (loot.RagePotion)
            {
                _c.Popups.Fly(SpriteFactory.RageFlask, at, _c.Hud.RageTarget, 1, () => { RefreshHero(); _c.Hud.Bump(_c.Hud.RageTarget); });
                _c.Popups.Float("+1 RAGE POTION", at + Vector3.up * 2.3f, Palette.Rage, 48, 140f, 1.2f);
            }
        }

        // ---------- Gear ----------

        private GearDropFx _drops;
        private RecoveryCard _recovery;
        private bool _dropToTeach;
        private bool _shinyToTeach;

        /// <summary>Shiny items that dropped in this presenter's runs (tests).</summary>
        public int ShinyDrops { get; private set; }
        private bool _recoveryToTeach;

        /// <summary>The drop effect, once gear has dropped (tests read it).</summary>
        public GearDropFx Drops => _drops;

        /// <summary>The recovery card, once a body has been searched (tests read it).</summary>
        public RecoveryCard Recovery => _recovery;

        /// <summary>
        /// Gear leaves the enemy: its model turns in a beam of its rarity's
        /// colour, its name floats up in that colour, and it flies into the
        /// satchel, which then counts one more. The chime is higher the rarer
        /// the item.
        /// </summary>
        private void OnGear(GearItem item)
        {
            var at = Enemy != null ? Enemy.Focus : _c.Hero.Focus + Vector3.forward * 2f;
            Spill(() => ShowGear(item, at));
        }

        private void ShowGear(GearItem item, Vector3 at)
        {
            var colour = GearUi.RarityColor(item.Rarity);
            int rarity = (int)item.Rarity;
            int carried = _run.Stats.GearFound.Count;
            if (_drops == null)
            {
                _drops = GearDropFx.Create(_c.Ui, _c.Popups, _c.Hud.SatchelTarget, _c.Dungeon.transform.parent, (parent, gear) => _c.Cast.Heroes.BuildGearProp(parent, gear));
                _drops.Paused = () => _c.Time.Stopped;
            }

            _c.Hud.ShowSatchel();
            _c.Ui.Play(UiCue.GearDrop, rarity);
            _c.Fx.Sparkle(at + Vector3.up * 0.8f, colour, 0.7f, 10 + 4 * rarity);
            if (item.IsShiny)
            {
                // A shiny: its own chime and a second shower in the gleam's gold; a Legendary shiny is the biggest moment a drop has.
                bool legendary = item.Rarity == GearRarity.Legendary;
                _c.Ui.Play(UiCue.Shiny, rarity);
                _c.Fx.Sparkle(at + Vector3.up * 1.1f, ShinyGleam.Colour, legendary ? 1.4f : 0.9f, legendary ? 60 : 28);
                if (legendary)
                {
                    _c.Fx.Sparkle(at + Vector3.up * 1.6f, colour, 1.2f, 40);
                    _c.Camera.Shake(0.25f);
                }

                ShinyDrops++;
                if (!_c.Progression.HasLearned(LessonCatalog.For(GearLesson.Shiny))) _shinyToTeach = true;
            }

            string kind = (GearUi.Rarity(item) + " " + GearUi.SlotName(item.Slot)).ToUpperInvariant();
            // The killing blow's own word stands where the name comes up: the name waits until it has gone.
            float words = Mathf.Max(0f, _wordsUntil - Time.unscaledTime);
            if (words > 0f) _host.StartCoroutine(LaterRealtime(words, Name));
            else Name();
            void Name() => _c.Popups.Float("<size=60%>" + GearUi.Tinted(kind, colour) + "</size>\n" + item.Name, at + Vector3.up * 2.1f, Color.Lerp(colour, Color.white, 0.25f), 46, 40f, 1.7f);
            _drops.Drop(item, at, () =>
            {
                _c.Hud.SetSatchel(carried, true, colour);
                _c.Sound.Play(Sfx.Tink, 0.5f, 1.1f);
            });

            // The next enemy waits until the item has been seen leaving this one.
            float shine = item.IsShiny ? (item.Rarity == GearRarity.Legendary ? 1.2f : 0.5f) : 0f;
            Hold((GearDropFx.PopSeconds + GearDropFx.HoverSeconds + shine) * (Reduced ? GearDropFx.ReducedShare : 1f));
            if (!_c.Progression.HasLearned(LessonCatalog.For(GearLesson.FirstDrop))) _dropToTeach = true;
        }

        /// <summary>
        /// A shade's body gave gear back: after the LAID TO REST banner a
        /// card says whose body it was, what came back and what stayed
        /// behind, and the satchel counts the recovered items.
        /// </summary>
        private void OnRecovered(GearRecovery recovery)
        {
            if (_recovery == null) _recovery = RecoveryCard.Create(_c.Ui, _c.Hud.transform);
            int carried = _run.Stats.GearFound.Count;
            var best = GearBodyRules.Best(recovery.Items);
            var colour = best != null ? GearUi.RarityColor(best.Rarity) : UiColors.Gold;
            int rarity = best != null ? (int)best.Rarity : 0;
            _c.Hud.ShowSatchel();
            var run = _run;
            _host.StartCoroutine(LaterRealtime(RecoveryDelay, () =>
            {
                // The run was left while the body was being searched: its card must not open in the next one.
                if (_run != run || _encounter == null) return;
                _recovery.Show(recovery);
                _c.Ui.Play(UiCue.GearDrop, rarity);
                _c.Hud.SetSatchel(Mathf.Max(carried, _c.Hud.SatchelCount), true, colour);
            }));
            Hold(RecoveryDelay + RecoveryCard.Life * 0.75f);
            if (!_c.Progression.HasLearned(LessonCatalog.For(GearLesson.Recovery))) _recoveryToTeach = true;
        }

        /// <summary>Real seconds the recovery card waits for the LAID TO REST banner.</summary>
        public const float RecoveryDelay = 1.1f;

        private void OnPotion(bool health, PotionResult result)
        {
            var hero = _c.Hero;
            _c.Sound.Play(health ? Sfx.Potion : Sfx.Rage, 0.9f);
            hero.Drink(health ? Palette.Health : Palette.Rage);
            if (health)
            {
                _c.Popups.Float("+" + result.Amount, hero.Focus + Vector3.left * 0.4f, Palette.Good, 76, 180f, 0.9f);
            }
            else
            {
                _c.Popups.Float("RAGE x2", hero.Focus + Vector3.up * 0.5f, Palette.Rage, 76, 180f, 0.9f);
                _c.Camera.Shake(0.15f);
            }

            RefreshHero();
        }

        public void Refused(PotionRefusal why)
        {
            _c.Hero.Refuse();
            _c.Sound.Play(Sfx.Click, 0.6f, 0.7f);
            string text = why == PotionRefusal.FullHealth ? "ALREADY FULL" : why == PotionRefusal.NoPotion ? "NO POTIONS" : "";
            if (text.Length > 0) _c.Popups.Float(text, _c.Hero.Focus + Vector3.up * 0.4f, Palette.InkSoft, 52, 120f, 0.8f);
        }

        /// <summary>The ability was pressed out of turn: it waits for the hero's turn.</summary>
        public void AbilityQueued()
        {
            _c.Sound.Play(Sfx.Tek, 0.5f, 1.2f);
            _c.Popups.Float("ON YOUR TURN", _c.Hero.Focus + Vector3.up * 0.9f, UiColors.Magic, 44, 100f, 0.8f);
        }

        public void RefreshHero()
        {
            if (_run == null) return;
            var h = _run.Hero;
            // Spoils not shown yet keep their heal off the bar until their own beat.
            _c.Hud.SetHero(_spoilsHealHeld > 0 ? Math.Max(1, h.Hp - _spoilsHealHeld) : h.Hp, h.MaxHp);
            _c.Hero.Tire(h.HpShare);
            _c.Hud.SetPotions(h.HealthPotions, h.RagePotions, h.RageCharges, h.Hp < h.MaxHp);
            _c.Hero.SetAura(h.IsRaging, Palette.Rage);
            RefreshFocus();
            ShowGold();
            if (_standing == null) _standing = StandingNotes.Create(_c.Ui, (RectTransform)_c.Hud.transform);
            _standing.Refresh(_run);
        }

        /// <summary>
        /// The counter always moves to what the heir carries now. Coins land a moment after the kill that threw them,
        /// and a vow or the Ledger may have paid in between, so an amount remembered at the kill would count backwards.
        /// </summary>
        private void ShowGold()
        {
            if (_run == null || _run.Gold == _shownGold) return;
            _shownGold = _run.Gold;
            _c.Hud.SetGold(_shownGold, true);
        }

        /// <summary>Focus pips and the ability button, from the hero's Focus and the class's ability.</summary>
        public void RefreshFocus()
        {
            if (_run == null) return;
            var profile = _run.Profile;
            var hero = _run.Hero;
            if (profile.Ability == AbilityId.None || hero.FocusNeeded <= 0)
            {
                _c.Hud.SetFocus(0, 0);
                _c.Hud.SetAbility(null, null, 0f);
                return;
            }

            _c.Hud.SetFocus(hero.Focus, hero.FocusNeeded);
            // The ability is a fight's: in an event room it cannot be used, so its button stays off the board.
            // (The run has left EventRoom while the result still shows, so the room's own state counts too.)
            var rooms = _c.Dungeon.Rooms;
            if (_run.Phase == RunPhase.EventRoom || (rooms != null && rooms.Showing))
            {
                _c.Hud.SetAbility(null, null, 0f);
                return;
            }

            string name = _heir != null ? _heir.ClassInfo.AbilityName : profile.Ability.ToString();
            float charge = hero.AbilityReady ? 1f : Mathf.Min(0.99f, hero.Focus / (float)hero.FocusNeeded);
            // Holding the button reads the same words as the ability's first-use tip.
            var tip = LessonCatalog.For(profile.Ability);
            string help = tip != null ? Loc.Join(" ", tip.Lines) : _heir?.ClassInfo.AbilityText;
            _c.Hud.SetAbility(profile.Class, name, charge, profile.Ability, help);
        }

        // ---------- Event rooms ----------

        /// <summary>The room is built ahead, the hero walks to its spot and the camera takes the room's pose.</summary>
        public IEnumerator EnterRoom(EventRoom room)
        {
            var rooms = _c.Dungeon.Rooms;
            DropEnemy();

            _encounter = null;
            _c.Hud.HideEnemy();
            RefreshFocus();
            _c.Hud.SetFloor(room.Floor, room.Slot, IsBossFloor(room.Floor), _c.Dungeon.Theme.Name);
            _c.Camera.Frame(0);
            _c.Camera.Fight(false);
            if (rooms == null) yield break;
            rooms.Show(room.Id);
            // The hero walks to the room's spot, but stops behind its camera so the minigame is never hidden behind them.
            float stand = rooms.CameraPose.IsSet ? Mathf.Min(rooms.HeroSpot.z, rooms.CameraPose.Position.z - 0.6f) : rooms.HeroSpot.z;
            PlanExit(room.Slot, stand);
            yield return _c.Hero.Walk(stand, 1.1f);
            if (rooms.CameraPose.IsSet)
            {
                // The room's camera takes the hero's place: the weapon, the head and the glows reach past 0.6 m and
                // would fill a corner of the board, lit white by the lamps that close. The hero stays, unseen, until the room is left.
                _c.Hero.SetHidden(true);
                _c.Camera.GoTo(rooms.CameraPose, Reduced ? 0.01f : 0.6f);
            }
            var info = room.Info;
            // A room named after its game says its name once.
            _bannerTicket = Banner(info.RoomName.ToUpperInvariant(), info.GameName == info.RoomName ? null : info.GameName, Palette.Gold, RoomBannerHold);
            _bannerUntil = Mathf.Max(_bannerUntil, Time.unscaledTime + RoomBannerHold + BannerFades);
            _c.Sound.Play(Sfx.Dum, 0.6f, 1.1f);
            yield return new WaitForSeconds(1.2f);
            // The banner runs on unscaled time: at any game speed the minigame waits until it has faded.
            while (BannerHolds) yield return null;
            // The stakes stay at the top edge while the minigame plays: what Perfect and Good pay, what a failure costs.
            _c.Hud.Hint(RoomRewards.Stakes(room.Id, room.Floor, _run.Hero.MaxHp), high: true);
        }

        /// <summary>The room pays out or bites: gold, potions, attack, or damage.</summary>
        public IEnumerator ShowRoomResult(RoomResult result)
        {
            var rooms = _c.Dungeon.Rooms;
            if (rooms != null && rooms.Showing) rooms.Resolve(result.Cleared);
            var hero = _c.Hero;
            var at = hero.Focus + Vector3.forward * 1.6f + Vector3.up * 0.4f;
            // In front of a room's own camera, far enough off that a coin is a coin and not a wall.
            var eye = _c.Camera.transform;
            if (hero.Hidden) at = eye.position + eye.forward * 3.4f - eye.up * 0.2f;
            float rise = 0f;
            if (result.Gold > 0)
            {
                _c.Fx.Coins(at, Mathf.Clamp(result.Gold / 10, 4, 14));
                _c.Popups.Fly(SpriteFactory.Coin, at, _c.Hud.GoldTarget, 6, () => { ShowGold(); _c.Hud.Bump(_c.Hud.GoldTarget); });
                _c.Popups.Float($"+{result.Gold} GOLD", at, Palette.Gold, 70, 160f, 1.2f);
                _c.Sound.Play(Sfx.Coin, 0.8f);
                rise += 0.6f;
            }

            if (result.HealthPotions > 0)
            {
                _c.Popups.Fly(SpriteFactory.HealthFlask, at, _c.Hud.HealthTarget, result.HealthPotions, () => { RefreshHero(); _c.Hud.Bump(_c.Hud.HealthTarget); });
                _c.Popups.Float($"+{result.HealthPotions} HEALTH POTION" + (result.HealthPotions > 1 ? "S" : ""), at + Vector3.up * rise, Palette.Health, 50, 140f, 1.3f);
                rise += 0.6f;
            }

            if (result.RagePotions > 0)
            {
                _c.Popups.Fly(SpriteFactory.RageFlask, at, _c.Hud.RageTarget, result.RagePotions, () => { RefreshHero(); _c.Hud.Bump(_c.Hud.RageTarget); });
                _c.Popups.Float(Loc.Format("+{n, plural, one {# RAGE POTION} other {# RAGE POTIONS}}", ("n", result.RagePotions)), at + Vector3.up * rise, Palette.Rage, 50, 140f, 1.3f);
                rise += 0.6f;
            }

            if (result.AttackBonus > 0)
            {
                _c.Popups.Float($"+{result.AttackBonus} ATTACK", at + Vector3.up * rise, Palette.Perfect, 60, 150f, 1.3f);
                // The hero is out of sight in a room (its weapon tip sits a hand's width from the camera): the sparkle rises with the words.
                _c.Fx.Sparkle(hero.Hidden ? at + Vector3.up * rise : hero.WeaponTip, Palette.Perfect, 0.6f, 16);
                _c.Sound.Play(Sfx.Crit, 0.6f, 1.2f);
            }

            // A failed room says so in words, above whatever it cost.
            if (!result.Cleared) _c.Popups.Float("FAILED", at + Vector3.up * (rise + 0.6f), Palette.Miss, 64, 140f, 1.2f);

            if (result.Damage > 0)
            {
                hero.Hit(result.Damage > _run.Hero.MaxHp / 8);
                _c.Popups.Float("-" + result.Damage, hero.Focus + Vector3.left * 0.5f, Palette.Miss, 80, 180f, 1.0f);
                _c.Fader.Hurt(0.7f);
                _c.Sound.Play(Sfx.Hurt, 0.9f);
                if (_run.IsOver)
                {
                    // The fall is seen from behind like any other, not from inside the helmet.
                    _c.Camera.FollowTarget(Reduced ? 0.01f : 0.4f);
                    yield return HeroBackInSight();
                    Fall();
                }
            }
            else if (!result.Cleared && result.Gold <= 0)
            {
                _c.Popups.Float("NOTHING", at, Palette.InkSoft, 56, 120f, 1.0f);
            }

            RefreshHero();
            yield return new WaitForSeconds(1.3f);
        }

        /// <summary>Back to the corridor: the room folds away and the camera follows the hero again.</summary>
        public IEnumerator LeaveRoom()
        {
            var rooms = _c.Dungeon.Rooms;
            if (rooms != null && rooms.Showing) rooms.Hide();
            _c.Hud.Hint(null);
            RefreshFocus();
            _c.Camera.FollowTarget(Reduced ? 0.01f : 0.6f);
            _c.Dungeon.Follow(_c.Hero.Z);
            yield return HeroBackInSight();
        }

        /// <summary>
        /// A room's camera stands where the hero does, and draws back through them when the room is left:
        /// they come into sight once it is behind them, or a helmet would fill the screen on the way.
        /// </summary>
        private IEnumerator HeroBackInSight()
        {
            float until = Time.time + 0.8f;
            while (Time.time < until && _c.Camera.transform.position.z > _c.Hero.Z - 1.6f) yield return null;
            _c.Hero.SetHidden(false);
        }

        // ---------- Floors ----------

        /// <summary>
        /// The floor is cleared: the gate that has stood at the end of the room
        /// since the first round opens, and the hero walks up to it.
        /// </summary>
        public IEnumerator WalkToStairs(string nextBoss)
        {
            var dungeon = _c.Dungeon;
            _c.Camera.Frame(0);
            _c.Camera.Fight(false);
            _c.Sound.Play(Sfx.FloorClear, 0.9f);
            string below = nextBoss != null ? nextBoss + " waits below..." : "Stairs lead down";
            if (_run.Blight > 0) below += $"  ·  Blight {_run.Blight}";
            Banner($"FLOOR {_run.Floor} CLEARED", below, Palette.Gold, 1.0f);
            FloorMusic();
            ClearTheWay();
            if (dungeon.Vista == null)
            {
                // A place with no far end to walk to: a stairway is raised ahead instead.
                float stairs = _c.Hero.Z + Stride + 1.5f;
                dungeon.ShowStairs(stairs);
                yield return _c.Hero.Walk(stairs - 1.2f, 1.1f);
                yield break;
            }

            float gate = dungeon.HasExit ? dungeon.ExitZ : _c.Hero.Z + GateAhead;
            gate = Mathf.Clamp(gate, _c.Hero.Z + GateStand + 0.8f, _c.Hero.Z + GateAhead + 2f * Stride);
            dungeon.SetExit(gate);
            dungeon.OpenExit();
            float walk = gate - GateStand - _c.Hero.Z;
            yield return _c.Hero.Walk(gate - GateStand, Mathf.Clamp(walk / 3.4f, 0.9f, 2.2f));
        }

        /// <summary>A boss that fell in one piece (Gabalio's heap) crumbles as the heir sets off: the way to the stairs leads through it.</summary>
        private void ClearTheWay()
        {
            if (Enemy == null || !Enemy.Alive) return;
            var at = Enemy.Focus;
            Enemy.Shatter(Vector3.forward, 2.2f, 0.6f); // slow and short: no great stone flies into the camera behind the heir
            _c.Fx.Poof(at, Palette.InkSoft, 1.6f);
            _c.Sound.Play(Sfx.Shatter, 0.55f, 0.7f);
        }

        /// <summary>
        /// Stands the floor's gate where the hero will reach it after the last
        /// room: in sight from the first round, a stride nearer after each one.
        /// A mode without an end to its floor (the Gauntlet) keeps the far end riding ahead.
        /// </summary>
        private void PlanExit(int slot, float heroZ, bool instant = false)
        {
            int last = _run != null ? _run.FloorSlots : 0;
            if (last <= 0 || last > 64)
            {
                _c.Dungeon.ClearExit();
                return;
            }

            int left = Mathf.Max(0, last - Mathf.Max(0, slot));
            _c.Dungeon.SetExit(heroZ + left * Stride + GateAhead, instant);
        }

        /// <summary>The floor's music: its biome's track, or the Crypt's for a biome without one.</summary>
        private void FloorMusic()
        {
            var biome = _c.Dungeon.Theme.Biome;
            _c.Sound.Music?.PlayDescent(MusicKeys.For(biome), MusicKeys.Borrowed(biome), MusicKeys.For(BiomeId.Crypt));
        }

        /// <summary>A boss's music: its own track if it has one, the boss track, or the floor's.</summary>
        private void BossMusic(Encounter encounter)
        {
            string own = encounter.Boss == BossId.FirstKeeper ? MusicKeys.Keeper
                : encounter.Enemy.Definition.Id == "ultimate-galio" ? MusicKeys.Ultimate
                : null;
            var biome = _c.Dungeon.Theme.Biome;
            _c.Sound.Music?.PlayDescent(own, MusicKeys.Boss, MusicKeys.For(biome), MusicKeys.Borrowed(biome), MusicKeys.For(BiomeId.Crypt));
        }

        public void EnterFloor(int floor)
        {
            _c.Dungeon.HideStairs();
            _c.Dungeon.CloseExit();
            // Down the stairs the screen is black: the new region stands there when it lifts, not the old one fogging out.
            _c.Dungeon.ApplyTheme(FloorTheme.For(floor), instant: _c.Fader.Dark);
            PlanExit(0, _c.Hero.Z, instant: true);
            FloorMusic();
            _c.Dungeon.Follow(_c.Hero.Z);
            _c.Hud.SetFloor(floor, 0, IsBossFloor(floor), _c.Dungeon.Theme.Name);
        }

        // ---------- Helpers ----------

        /// <summary>A boss's banner line under a pact: its tell, the Blight, and the move Wardens' Wrath taught it.</summary>
        private string PactIntro(Encounter encounter, string tell)
        {
            if (_run == null || _run.Blight <= 0) return tell;
            string line = $"Sworn at Blight {_run.Blight}";
            if (encounter.WardenMove.HasValue) line += $": it learned {Spaced(encounter.WardenMove.Value.ToString())}";
            return string.IsNullOrEmpty(tell) ? line : tell + "\n" + line;
        }

        private int Banner(string title, string subtitle, Color color, float hold, float delay = 0f)
        {
            LastBanner = title;
            return _c.Popups.Banner(title, subtitle, color, hold, null, null, delay);
        }

        private static IEnumerator Later(float seconds, Action action)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
            action();
        }

        private static IEnumerator LaterRealtime(float seconds, Action action)
        {
            if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    
        private static string Spaced(string name)
        {
            var sb = new System.Text.StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) sb.Append(' ');
                sb.Append(name[i]);
            }

            return sb.ToString();
        }
    }
}
