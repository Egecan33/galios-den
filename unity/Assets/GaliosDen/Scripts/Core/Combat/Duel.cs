using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Combat
{
    public enum DuelState
    {
        /// <summary>No enemy to fight: between encounters, on a floor gate, or after the run.</summary>
        Idle,

        /// <summary>A new enemy walks in. Taps are ignored.</summary>
        Approaching,

        /// <summary>The ring is closing. A tap is judged now.</summary>
        WindingUp,

        /// <summary>Both fighters reset after a strike. Taps are ignored.</summary>
        Recovering,
    }

    /// <summary>
    /// The fights of a run. It follows the run's encounters and plays each
    /// one as DESIGN's exchange, as a step API the game and the simulator drive:
    /// <list type="number">
    /// <item><b>Enemy turn.</b> A combo of 1 to 4 attacks from the enemy's
    /// moves for the floor (or the boss's phase). Each attack is a pattern
    /// <see cref="Challenge"/>; parries build Focus and the combo, a dodge or
    /// a hit breaks it.</item>
    /// <item><b>Stagger.</b> If every attack was parried, the enemy reels:
    /// free slashes and a finisher.</item>
    /// <item><b>Hero turn.</b> The slash chain in the class's style, the
    /// enemy's weak spot (half the time for enemies that have one, always
    /// for the Monk), or the class ability when Focus is full.</item>
    /// </list>
    /// Loop: <see cref="NextChallenge"/> returns the step to play; the view
    /// runs its challenge (Advance, Handle) and may pass each verdict to
    /// <see cref="Resolve(ChallengeVerdict)"/> as it comes; once the
    /// challenge is done <see cref="Complete"/> applies what is left and moves
    /// the turn on. Every event is also raised on <see cref="EventRaised"/>.
    /// <para>
    /// The first edition's tap-only clock (<see cref="Advance"/>,
    /// <see cref="Tap"/>, <see cref="WindupStarted"/>…) still works for code
    /// that has not moved to the step API; it ignores patterns and profiles.
    /// </para>
    /// </summary>
    public sealed class Duel
    {
        /// <summary>DESIGN: each hit of the slash chain deals half an attack roll (before Perfect's 2x and the style's scale).</summary>
        public const double ChainHitShare = 0.5;

        /// <summary>DESIGN: a combo's attacks come 0.35 s apart.</summary>
        public const double ComboGapSeconds = 0.35;

        /// <summary>The pause as a turn changes hands: the enemy squares up, the beat markers appear.</summary>
        public const double TurnLeadSeconds = 0.6;

        /// <summary>A Sigil traced Perfect is reflected for this share of the hero's attack roll.</summary>
        public const double ReflectScale = 0.5;

        private readonly Run _run;
        private readonly List<DuelEvent> _opening = new List<DuelEvent>();
        private List<DuelEvent> _buffer = new List<DuelEvent>();
        private Encounter _encounter;
        private List<PatternId> _combo;
        private int _attackIndex;
        private int _comboAnswers;
        private bool _comboBroken;
        private bool _comboAllPerfect;
        private bool _staggerAllPerfect;
        private int _stepRage = 1;
        private bool _stepRiposte;
        private bool _riposteLanded;

        // The later genes and elite traits: what is left of each for this fight.
        private int _sleepParries;
        private int _sleepMisses;
        private DuelStep _sleepStep;
        private bool _sleepTold;
        private int _heroTurnsDone;
        private bool _blowTaken;
        private bool _grudge;
        private bool _quietTold;
        private bool _wardUp;
        private bool _frenzyTold;
        private bool _risen;
        private TimingProfile _bigFightTiming;

        public Duel(Run run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _run.EncounterStarted += OnEncounterStarted;
            if (_run.Phase == RunPhase.Fighting) OnEncounterStarted(_run.Current);
        }

        // =====================================================================
        // The step API
        // =====================================================================

        /// <summary>Every event of every fight, as it happens.</summary>
        public event Action<DuelEvent> EventRaised;

        public Run Run => _run;

        /// <summary>Whose move it is; None between fights.</summary>
        public DuelTurn Turn { get; private set; }

        /// <summary>The step being played, or the last one (check <see cref="DuelStep.IsComplete"/>).</summary>
        public DuelStep Current { get; private set; }

        /// <summary>1-based exchange of the current fight.</summary>
        public int Exchange { get; private set; }

        /// <summary>The attacks of the current combo; empty outside the enemy's turn.</summary>
        public IReadOnlyList<PatternId> Combo => (IReadOnlyList<PatternId>)_combo ?? Array.Empty<PatternId>();

        /// <summary>Events of the fight's opening: the Haunted ghost's strikes.</summary>
        public IReadOnlyList<DuelEvent> Opening => _opening;

        /// <summary>The ability button replaces the chain: on the hero's turn, before the chain has started.</summary>
        public bool CanUseAbility =>
            InFight && Turn == DuelTurn.Hero && _run.Hero.AbilityReady
            && (Current == null || Current.IsComplete || (Current.IsHeroTurn && Current.Untouched));

        private bool InFight => _encounter != null && _run.Phase == RunPhase.Fighting && _run.Current == _encounter;

        private HeroProfile Profile => _run.Profile;

        private Hero Hero => _run.Hero;

        private Enemy Foe => _encounter.Enemy;

        private int Depth => _encounter.Depth;

        /// <summary>
        /// The step to play now: the same one until it is completed, then the
        /// next. Null when there is no fight (between encounters, in a room,
        /// after the run).
        /// </summary>
        public DuelStep NextChallenge()
        {
            if (!InFight || Turn == DuelTurn.None) return null;
            if (Current != null && !Current.IsComplete) return Current;

            _buffer = new List<DuelEvent>();
            DuelStep step;
            switch (Turn)
            {
                case DuelTurn.Enemy: step = NextAttack(); break;
                case DuelTurn.Stagger: step = NewStagger(); break;
                default: step = NewHeroStep(); break;
            }

            step.OpeningEvents.AddRange(_buffer);
            Current = step;
            return step;
        }

        /// <summary>
        /// Applies one verdict of the current step's challenge: damage,
        /// Focus, parries and dodges, phase changes, a fall. Pass the
        /// challenge's verdicts in order; <see cref="Complete"/> applies any
        /// not passed yet.
        /// </summary>
        public DuelOutcome Resolve(ChallengeVerdict verdict)
        {
            var step = Current;
            if (step == null || step.IsComplete) throw new InvalidOperationException("No duel step is in progress: call NextChallenge first.");
            var outcome = Collect();
            step.Resolved++;
            if (InFight) Apply(step, verdict);
            return Flush(outcome);
        }

        /// <summary>
        /// Closes the current step once its challenge is done: applies the
        /// verdicts not resolved yet, then moves the turn on (the next attack
        /// of the combo, the Stagger after a fully parried combo, the hero's
        /// turn, or the next exchange).
        /// </summary>
        public DuelOutcome Complete()
        {
            var step = Current;
            if (step == null || step.IsComplete) return DuelOutcome.Empty;
            var outcome = Collect();
            var verdicts = step.Challenge.Verdicts;
            while (step.Resolved < verdicts.Count)
            {
                var verdict = verdicts[step.Resolved];
                step.Resolved++;
                if (InFight) Apply(step, verdict);
            }

            step.IsComplete = true;
            _run.Stats.Seconds += step.Challenge.Elapsed + step.LeadIn;
            if (InFight) MoveOn(step);
            return Flush(outcome);
        }

        /// <summary>The class ability, in place of the hero's chain. Spends the Focus and ends the hero's turn.</summary>
        public DuelOutcome UseAbility()
        {
            if (!CanUseAbility) throw new InvalidOperationException("The ability is not ready, or it is not the hero's turn.");
            var outcome = Collect();
            if (Current != null && !Current.IsComplete)
            {
                // The chain never started: put back the rage charge it took.
                if (Current.Raged) Hero.RefundRage();
                Current.IsComplete = true;
            }

            var ability = Profile.Ability;
            Hero.SpendFocusFor(ability);
            Emit(new DuelEvent(DuelEventKind.AbilityUsed, ability: ability, total: Hero.Focus));
            switch (ability)
            {
                case AbilityId.Quake:
                {
                    double share = Foe.IsBoss ? AbilityTuning.QuakeBossFraction : AbilityTuning.QuakeFraction;
                    int damage = Math.Max(1, Round(Foe.MaxHp * share * Profile.OutgoingScaleAt(_encounter.Floor, Hero.HpShare)));
                    int dealt = Foe.TakeDamage(damage);
                    Emit(new DuelEvent(DuelEventKind.EnemyHit, dealt, BlowSource.Quake, critical: true));
                    AfterEnemyDamage();
                    break;
                }

                case AbilityId.Transmute:
                {
                    var gift = _run.GivePotions(AbilityTuning.TransmuteHealthPotions, AbilityTuning.TransmuteRagePotions);
                    _run.AddGold(gift.Gold);
                    break;
                }
            }

            if (InFight) EndHeroTurn();
            return Flush(outcome);
        }

        private DuelStep NextAttack()
        {
            bool first = _combo == null;
            if (first)
            {
                int length = Math.Max(1, _encounter.RollComboLength(_run.Random));
                _combo = new List<PatternId>(length);
                for (int i = 0; i < length; i++) _combo.Add(_encounter.PickAttack(_run.Random));
                PactCombo();
                length = _combo.Count;
                _attackIndex = 0;
                _comboAnswers = 0;
                _comboBroken = false;
                _comboAllPerfect = true;
                Emit(new DuelEvent(DuelEventKind.ComboStarted, length));

                // Once per enemy turn: per attack, a four-attack combo out-heals even a perfect hero.
                int mended = Foe.Regenerate();
                if (mended > 0) Emit(new DuelEvent(DuelEventKind.EnemyRegenerated, mended));
            }

            var pattern = _combo[_attackIndex];
            bool slow = Hero.UseLullaby();
            var challenge = PatternFactory.Create(pattern, AttackContext(slow), _run.Random);
            if (!_run.Stats.PatternsMet.Contains(pattern)) _run.Stats.PatternsMet.Add(pattern);
            return new DuelStep(DuelStepKind.Attack, DuelTurn.Enemy, challenge, pattern, _attackIndex, _combo.Count, Exchange,
                first ? TurnLeadSeconds : ComboGapSeconds, Foe);
        }

        /// <summary>
        /// The pact's additions to a combo, on the pact's own dice: Wardens'
        /// Wrath ends a boss's combo with its learned move, and Forked Tongues
        /// may hide one more attack, a Feint, anywhere in it.
        /// </summary>
        private void PactCombo()
        {
            if (_encounter.WardenMove.HasValue) _combo.Add(_encounter.WardenMove.Value);
            double feint = PactRules.ExtraFeintChance(Profile.Pact);
            if (feint > 0 && _run.PactRandom != null && _run.PactRandom.NextDouble() < feint)
            {
                _combo.Insert(_run.PactRandom.Range(0, _combo.Count), PatternId.Feint);
            }
        }

        private DuelStep NewStagger()
        {
            var challenge = PatternFactory.CreateStagger(_staggerAllPerfect, HeroContext(), _run.Random);
            return new DuelStep(DuelStepKind.Stagger, DuelTurn.Stagger, challenge, null, 0, 0, Exchange, ComboGapSeconds, Foe);
        }

        private DuelStep NewHeroStep()
        {
            _stepRage = Hero.ConsumeRage();
            _stepRiposte = Hero.RiposteReady;
            _riposteLanded = false;
            _wardUp = Foe.Traits.Warded;
            _quietTold = false;
            bool weakSpot = _encounter.WeakSpotPercent > 0 && _run.Random.Percent(_encounter.WeakSpotPercent);
            DuelStep step;
            if (weakSpot)
            {
                var challenge = PatternFactory.Create(PatternId.WeakSpot, HeroContext(), _run.Random);
                if (!_run.Stats.PatternsMet.Contains(PatternId.WeakSpot)) _run.Stats.PatternsMet.Add(PatternId.WeakSpot);
                step = new DuelStep(DuelStepKind.WeakSpot, DuelTurn.Hero, challenge, PatternId.WeakSpot, 0, 0, Exchange, TurnLeadSeconds, Foe);
            }
            else
            {
                var challenge = PatternFactory.CreateAttackChain(ChainStyleFor(Profile), HeroContext(), _run.Random);
                step = new DuelStep(DuelStepKind.Chain, DuelTurn.Hero, challenge, null, 0, 0, Exchange, TurnLeadSeconds, Foe);
            }

            step.Raged = _stepRage > 1;
            return step;
        }

        /// <summary>The hero's slash chain for a profile: the Brute chops (Heavy), the Duelist swings light, others the standard 3 beats.</summary>
        public static AttackChainStyle ChainStyleFor(HeroProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            bool chops = profile.Class == HeroClassId.Brute;
            foreach (var preset in new[] { AttackChainStyle.Standard, AttackChainStyle.Light, AttackChainStyle.Heavy })
            {
                if (preset.Beats == profile.ChainBeats && Math.Abs(preset.HitScale - profile.ChainHitScale) < 1e-9 && preset.ChopsOnly == chops) return preset;
            }

            return new AttackChainStyle(profile.ChainBeats, profile.ChainHitScale, chops);
        }

        /// <summary>
        /// An enemy attack's context: the floor's windup times the enemy's
        /// own pace and erratic jitter, the den's tempo
        /// (<c>min(1.6, 1 + 0.02 * (depth - 1))</c>), the hero's and the
        /// curses' speed, and Lullaby's 70%.
        /// </summary>
        private PatternContext AttackContext(bool slow)
        {
            var traits = Foe.Traits;
            double jitter = traits.WindupJitter > 0 ? 1 + (_run.Random.NextDouble() * 2 - 1) * traits.WindupJitter : 1;
            return AttackContext(Profile, traits, Depth, jitter, slow, Timing());
        }

        /// <summary>The same, for any hero, enemy and depth: <paramref name="jitter"/> is the erratic enemy's roll (1 for a steady one).</summary>
        internal static PatternContext AttackContext(HeroProfile profile, EnemyTraits traits, int depth, double jitter, bool slow, TimingProfile timing)
        {
            double tempo = profile.PatternSpeedScale * (slow ? AbilityTuning.LullabySpeedScale : 1);
            double windup = Math.Max(Balance.MinSwingSeconds, Balance.WindupSeconds(depth) * traits.WindupScale * jitter / tempo);
            double speed = Run.TempoAt(depth) * tempo / jitter;
            return new PatternContext(windup, speed, slow ? Lulled(timing) : timing, depth);
        }

        /// <summary>Lullaby slows the whole attack, so its windows and time limits stretch with it.</summary>
        private static TimingProfile Lulled(TimingProfile timing)
        {
            var lulled = timing.Clone();
            double stretch = 1 / AbilityTuning.LullabySpeedScale;
            lulled.PerfectScale *= stretch;
            lulled.GoodScale *= stretch;
            lulled.DodgeScale *= stretch;
            lulled.ExtraTimeScale *= stretch;
            return lulled;
        }

        private PatternContext HeroContext() =>
            new PatternContext(Balance.WindupSeconds(Depth), Run.TempoAt(Depth) * Profile.PatternSpeedScale, Timing(), Depth);

        /// <summary>The hero's timing windows in the fight being fought.</summary>
        public TimingProfile HeroTiming => _encounter == null ? Profile.Timing : Timing();

        /// <summary>The hero's windows for this fight: Stage Fright narrows the Perfect window in front of a boss or an elite.</summary>
        private TimingProfile Timing()
        {
            if (Profile.BigFightPerfectScale == 1 || !(_encounter.IsBoss || _encounter.IsElite)) return Profile.Timing;
            if (_bigFightTiming == null)
            {
                _bigFightTiming = Profile.Timing.Clone();
                _bigFightTiming.PerfectScale *= Profile.BigFightPerfectScale;
            }

            return _bigFightTiming;
        }

        private void Apply(DuelStep step, ChallengeVerdict verdict)
        {
            switch (step.Kind)
            {
                case DuelStepKind.Attack: ApplyDefense(step, verdict); break;
                case DuelStepKind.Chain: ApplyChainBeat(verdict); break;
                case DuelStepKind.WeakSpot: ApplyWeakSpot(verdict); break;
                case DuelStepKind.Stagger: ApplyStaggerBlow(verdict); break;
            }
        }

        private void ApplyDefense(DuelStep step, ChallengeVerdict verdict)
        {
            var pattern = step.Pattern.Value;

            // Sleepwalker: the first attack of the fight cannot land, both rings of a Twin Strike
            // included. Answered badly or not at all, it is parried anyway, and told once.
            if (_sleepParries > 0 && _sleepStep != step)
            {
                _sleepParries--;
                _sleepStep = step;
                _sleepTold = false;
            }

            if (_sleepStep == step && (verdict.Defense == DefenseKind.None || verdict.IncomingScale > 0))
            {
                verdict = ChallengeVerdict.Parried(StrikeJudgement.Good, pattern == PatternId.Bomb ? BombAttack.ReturnDamageScale : 1);
                if (!_sleepTold) Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.Sleepwalk));
                _sleepTold = true;
            }

            var judgement = verdict.Judgement;
            bool perfect = judgement == StrikeJudgement.Perfect;
            var defense = verdict.Defense;
            // Scribe: a finished Sigil is always reflected, so it is a parry.
            bool scribe = pattern == PatternId.Sigil && Profile.SigilAlwaysReflects && verdict.Landed;
            if (scribe) defense = DefenseKind.Parry;

            _comboAnswers++;
            _run.CountJudgement(judgement);
            if (perfect && !_run.Stats.PatternsPerfected.Contains(pattern)) _run.Stats.PatternsPerfected.Add(pattern);

            if (defense == DefenseKind.Parry)
            {
                _run.Stats.Parries++;
                if (perfect) _run.Stats.PerfectParries++;
                else _comboAllPerfect = false;
                Emit(new DuelEvent(DuelEventKind.Parried, judgement: judgement, pattern: pattern));
                _run.NoteDeed(World.DenDeed.Parry);
                GainFocus(Profile.FocusForParry(perfect));
                if (perfect && Profile.EmberBurnFraction > 0) HeroBlow(Profile.EmberBurnFraction, judgement, BlowSource.Ember, false, false);
                if (pattern == PatternId.Bomb) HeroBlow(verdict.OutgoingScale, judgement, BlowSource.Return, false, false);
                if (pattern == PatternId.Sigil && (perfect || scribe)) HeroBlow(ReflectScale, judgement, BlowSource.Reflect, false, false);
                return;
            }

            _comboBroken = true;
            _comboAllPerfect = false;
            bool chipOrHeavy = pattern == PatternId.Heavy || pattern == PatternId.Volley || defense == DefenseKind.Dodge;
            if (defense == DefenseKind.Dodge)
            {
                _run.Stats.Dodges++;
                Emit(new DuelEvent(DuelEventKind.Dodged, judgement: judgement, pattern: pattern));
                GainFocus(Profile.FocusForDodge(perfect));
                if (verdict.IncomingScale > 0) EnemyHits(verdict.IncomingScale, pattern, failed: false, chipOrHeavy: true);
                return;
            }

            if (verdict.IncomingScale <= 0) return;
            _run.Stats.HitsTaken++;
            EnemyHits(verdict.IncomingScale, pattern, failed: true, chipOrHeavy: chipOrHeavy);
        }

        private void ApplyChainBeat(ChallengeVerdict verdict)
        {
            var judgement = verdict.Judgement;
            _run.CountJudgement(judgement);
            if (!verdict.Landed || verdict.OutgoingScale <= 0) return;
            if (LosesSlash()) return;
            double outgoing = verdict.OutgoingScale * ChainHitShare;
            bool perfect = judgement == StrikeJudgement.Perfect;
            if (perfect)
            {
                _run.Stats.PerfectChainBeats++;
                // The chain bakes a 2x crit in; Virtuoso swaps it for 2.5x, Gentle never crits.
                outgoing *= Profile.NeverCrits ? 1 / GeneTuning.ChainCritMultiplier : Profile.ChainCritMultiplier / GeneTuning.ChainCritMultiplier;
            }

            int dealt = HeroBlow(outgoing, judgement, BlowSource.Chain, true, true);
            if (perfect && dealt > 0) _run.NoteDeed(World.DenDeed.PerfectSlash);
            if (perfect && dealt > 0 && Profile.EchoSlashScale > 0 && InFight)
            {
                int echo = Foe.TakeDamage(Math.Max(1, Round(dealt * Profile.EchoSlashScale)));
                Emit(new DuelEvent(DuelEventKind.EnemyHit, echo, BlowSource.Echo));
                AfterEnemyDamage();
            }
        }

        /// <summary>Sleepwalker loses the first slash of a fight, Hiccups every fourth slash of the run.</summary>
        private bool LosesSlash()
        {
            if (_sleepMisses > 0)
            {
                _sleepMisses--;
                Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.SleepMiss));
                return true;
            }

            if (Profile.HiccupEverySlashes > 0 && ++_run.Slashes % Profile.HiccupEverySlashes == 0)
            {
                Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.Hiccup));
                return true;
            }

            return false;
        }

        private void ApplyWeakSpot(ChallengeVerdict verdict)
        {
            var judgement = verdict.Judgement;
            _run.CountJudgement(judgement);
            if (judgement == StrikeJudgement.Perfect && !_run.Stats.PatternsPerfected.Contains(PatternId.WeakSpot)) _run.Stats.PatternsPerfected.Add(PatternId.WeakSpot);
            if (!verdict.Landed || verdict.OutgoingScale <= 0) return;
            double outgoing = Profile.NeverCrits ? Math.Min(verdict.OutgoingScale, 1) : verdict.OutgoingScale;
            HeroBlow(outgoing, judgement, BlowSource.WeakSpot, true, true);
        }

        private void ApplyStaggerBlow(ChallengeVerdict verdict)
        {
            if (!verdict.Landed || verdict.OutgoingScale <= 0) return;
            bool finisher = verdict.Judgement == StrikeJudgement.Perfect;
            HeroBlow(verdict.OutgoingScale, verdict.Judgement, finisher ? BlowSource.Finisher : BlowSource.Slash, true, false);
            if (finisher && InFight) Emit(new DuelEvent(DuelEventKind.FinisherLanded));
        }

        /// <summary>
        /// One blow of the hero: an attack roll times the blow's scale and the
        /// profile's damage scales (rage on the hero's turn, Riposte once). The
        /// enemy has its say on Good blows: evasion may dodge them, armor cuts
        /// them, thorns prick back.
        /// </summary>
        private int HeroBlow(double outgoing, StrikeJudgement judgement, BlowSource source, bool evadable, bool thorny)
        {
            if (!InFight) return 0;
            var traits = Foe.Traits;
            bool good = judgement == StrikeJudgement.Good;
            bool ownTurn = source == BlowSource.Chain || source == BlowSource.WeakSpot;
            if (ownTurn && _heroTurnsDone < Profile.QuietTurns)
            {
                // Pacifist: the first turn's slashes touch nothing. Said once per turn.
                if (!_quietTold) Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.Quiet));
                _quietTold = true;
                return 0;
            }

            // The ward eats a slash. The weak spot is no slash: it is its turn's only blow, and a perfect one must count.
            if (source == BlowSource.Chain && _wardUp)
            {
                _wardUp = false;
                Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.Warded));
                return 0;
            }

            if (evadable && good && traits.DodgePercent > 0 && _run.Random.Percent(traits.DodgePercent))
            {
                Emit(new DuelEvent(DuelEventKind.Evaded, source: source));
                return 0;
            }

            double raw = Hero.RollAttack(_run.Random, Depth) * outgoing * Profile.OutgoingScaleAt(_encounter.Floor, Hero.HpShare) * Profile.ScoreAgainst(Foe.Name);
            if (good && traits.GoodDamagePercent < 100) raw *= traits.GoodDamagePercent / 100.0;
            if (good) raw *= Profile.GoodBlowScale;
            if (ownTurn)
            {
                if (_grudge)
                {
                    _grudge = false;
                    raw *= Profile.GrudgeSlashScale;
                    Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.Grudge));
                }

                raw *= _stepRage;
                if (_stepRiposte)
                {
                    raw *= AbilityTuning.RiposteMultiplier;
                    _riposteLanded = true;
                }
            }
            else if (Riposting(source) && Hero.UseRiposte())
            {
                raw *= AbilityTuning.RiposteMultiplier;
            }

            int dealt = Foe.TakeDamage(Math.Max(1, Round(raw)));
            Emit(new DuelEvent(DuelEventKind.EnemyHit, dealt, source, critical: judgement == StrikeJudgement.Perfect && !Profile.NeverCrits));

            if (thorny && good && traits.Thorns)
            {
                double prick = Balance.ThornsDamage(Depth) * Profile.ChipThornHeavyScale * Profile.IncomingScaleAt(Hero.HpShare);
                HurtHero(Math.Max(1, Round(prick)), BlowSource.Thorns, null);
                if (_run.IsOver) return dealt;
            }

            AfterEnemyDamage();
            return dealt;
        }

        /// <summary>Riposte outside the hero's turn: the next finisher, bomb return or reflected spell.</summary>
        private static bool Riposting(BlowSource source) =>
            source == BlowSource.Finisher || source == BlowSource.Return || source == BlowSource.Reflect;

        /// <summary>
        /// An enemy attack gets through, all or in part. A failed answer may
        /// whiff past (Tiny, Sparrow) or meet Bulwark; chip, thorns and heavy
        /// slams hurt Thin-Skinned more; life drain heals the enemy.
        /// </summary>
        private void EnemyHits(double scale, PatternId pattern, bool failed, bool chipOrHeavy)
        {
            int roll = Foe.RollAttack(_run.Random, DenBalance.AttackSpread);
            if (Foe.Kind == EnemyKind.Monk) roll = Math.Min(roll, DenBalance.MonkAttack(_encounter.Floor));
            if (failed)
            {
                if (Profile.WhiffPercent > 0 && _run.Random.Percent(Profile.WhiffPercent))
                {
                    Emit(new DuelEvent(DuelEventKind.WhiffedPast, pattern: pattern));
                    return;
                }
            }

            bool blocked = failed && Hero.UseBulwark();
            if (blocked) Emit(new DuelEvent(DuelEventKind.Blocked, pattern: pattern));

            double raw = roll * scale * Profile.EnemyDamageScale * Profile.IncomingScaleAt(Hero.HpShare) * (chipOrHeavy ? Profile.ChipThornHeavyScale : 1);
            if (_encounter.Enraged) raw *= PactRules.FuryDamageScale(Profile.Pact);
            if (blocked) raw *= AbilityTuning.BulwarkDamageScale;
            if (Foe.Traits.FrenzyPercent > 0 && Foe.HpShare < World.EliteRules.FrenzyBelowHp) raw *= 1 + Foe.Traits.FrenzyPercent / 100.0;
            if (!_blowTaken && Profile.FirstBlowScale < 1)
            {
                raw *= Profile.FirstBlowScale;
                Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.ThickSkull));
            }

            _blowTaken = true;
            if (Profile.GrudgeSlashScale > 0) _grudge = true;
            int taken = HurtHero(Math.Max(1, Round(raw)), failed ? BlowSource.Attack : BlowSource.Chip, pattern);
            if (taken > 0 && !_run.IsOver && Foe.Traits.StealPercent > 0)
            {
                int stolen = _run.Steal(_encounter, Foe.Traits.StealPercent);
                if (stolen > 0) Emit(new DuelEvent(DuelEventKind.Noted, stolen, note: DuelNote.Stolen));
            }

            if (taken > 0 && !_run.IsOver && Foe.Traits.Vampiric)
            {
                int drained = Foe.Drain(taken);
                if (drained > 0) Emit(new DuelEvent(DuelEventKind.Drained, drained));
            }
        }

        private int HurtHero(int damage, BlowSource source, PatternId? pattern)
        {
            bool cloakReady = !Hero.ShadeCloakUsed;
            bool windReady = !Hero.SecondWindUsed;
            int taken = Hero.TakeDamage(damage);
            if (cloakReady && Hero.ShadeCloakUsed) Emit(new DuelEvent(DuelEventKind.ShadeCloak));
            if (windReady && Hero.SecondWindUsed) Emit(new DuelEvent(DuelEventKind.SecondWind, Hero.Hp));
            // A blow the Second Wind answered may cost no HP, but it landed: the fight is not an untouched one.
            _encounter.DamageToHero += Math.Max(1, taken);
            Emit(new DuelEvent(DuelEventKind.HeroHit, taken, source, pattern: pattern));
            if (Hero.IsDead)
            {
                Emit(new DuelEvent(DuelEventKind.HeroDefeated));
                SetTurn(DuelTurn.None, false);
                _run.OnHeroFell();
                return taken;
            }

            var drunk = _run.AutoDrink();
            if (drunk.HasValue) Emit(new DuelEvent(DuelEventKind.PotionDrunk, drunk.Value.Amount));
            return taken;
        }

        private void GainFocus(int pips)
        {
            if (Profile.Ability == AbilityId.None || pips <= 0) return;
            bool wasReady = Hero.AbilityReady;
            int added = Hero.AddFocus(pips);
            if (added > 0) Emit(new DuelEvent(DuelEventKind.FocusGained, added, total: Hero.Focus));
            if (!wasReady && Hero.AbilityReady) Emit(new DuelEvent(DuelEventKind.AbilityReady, ability: Profile.Ability));
        }

        /// <summary>A boss walks through its phases as its HP falls; a dead enemy ends the fight.</summary>
        private void AfterEnemyDamage()
        {
            if (!InFight) return;
            if (Foe.IsDead)
            {
                if (Foe.Traits.RisesAtPercent > 0 && !_risen)
                {
                    // Deathless: the first fall is not the last.
                    _risen = true;
                    Emit(new DuelEvent(DuelEventKind.Noted, Foe.Rise(Foe.Traits.RisesAtPercent), note: DuelNote.Risen));
                    return;
                }

                _encounter.Exchanges = Exchange;
                Emit(new DuelEvent(DuelEventKind.EnemyDefeated));
                if (Profile.KillHealFraction > 0)
                {
                    int before = Hero.Hp;
                    Hero.Heal(Math.Max(1, Round(Hero.MaxHp * Profile.KillHealFraction)));
                    if (Hero.Hp > before) Emit(new DuelEvent(DuelEventKind.Noted, Hero.Hp - before, note: DuelNote.Fed));
                }

                SetTurn(DuelTurn.None, false);
                _run.OnEnemyDefeated();
                return;
            }

            if (Foe.Traits.FrenzyPercent > 0 && !_frenzyTold && Foe.HpShare < World.EliteRules.FrenzyBelowHp)
            {
                _frenzyTold = true;
                Emit(new DuelEvent(DuelEventKind.Noted, note: DuelNote.Frenzy));
            }

            if (_encounter.Boss.HasValue)
            {
                int phase = _encounter.PhaseForHp(Foe.HpShare);
                if (_encounter.EnterPhase(phase))
                {
                    Emit(new DuelEvent(DuelEventKind.PhaseChanged, _encounter.Phase));
                    if (_encounter.HasPactPhase && _encounter.Phase == _encounter.PhaseCount)
                    {
                        int rallied = Foe.Rally(Math.Max(1, Round(Foe.MaxHp * PactTuning.WardenRallyShare)));
                        if (rallied > 0) Emit(new DuelEvent(DuelEventKind.EnemyRegenerated, rallied));
                    }
                }
            }
            else if (Foe.Kind != EnemyKind.Monk && Foe.HpShare < PactTuning.FuryBelowHp && PactRules.Fury(Profile.Pact)
                && _encounter.Enrage(PactTuning.FuryComboBonus))
            {
                Emit(new DuelEvent(DuelEventKind.Enraged));
            }
        }

        /// <summary>
        /// Sands of the Floor (the pact): once the floor's sand has run out,
        /// every new exchange costs a share of max health. Returns true when
        /// that cost felled the hero.
        /// </summary>
        private bool SandBites()
        {
            if (!_run.SandRanOut) return false;
            int cost = Math.Max(1, Round(Hero.MaxHp * PactTuning.SandHpShare));
            HurtHero(cost, BlowSource.Sand, null);
            return _run.IsOver;
        }

        private void MoveOn(DuelStep step)
        {
            switch (step.Kind)
            {
                case DuelStepKind.Attack:
                    _attackIndex++;
                    if (_attackIndex < _combo.Count) return;
                    bool stagger = !_comboBroken && _comboAnswers > 0;
                    _staggerAllPerfect = _comboAllPerfect;
                    _combo = null;
                    if (stagger)
                    {
                        _run.Stats.Counters++;
                        _run.NoteDeed(World.DenDeed.Stagger);
                        SetTurn(DuelTurn.Stagger);
                        Emit(new DuelEvent(DuelEventKind.StaggerStarted, critical: _staggerAllPerfect));
                    }
                    else
                    {
                        SetTurn(DuelTurn.Hero);
                    }

                    return;
                case DuelStepKind.Stagger:
                    SetTurn(DuelTurn.Hero);
                    return;
                default:
                    EndHeroTurn();
                    return;
            }
        }

        private void EndHeroTurn()
        {
            // Riposte covers the whole turn it lands in: every beat of the chain, or the weak spot.
            if (_riposteLanded) Hero.UseRiposte();
            _stepRiposte = false;
            _riposteLanded = false;
            _heroTurnsDone++;
            Exchange++;
            _encounter.Exchanges = Exchange;
            _combo = null;
            if (SandBites()) return;
            SetTurn(DuelTurn.Enemy);
        }

        private void SetTurn(DuelTurn turn, bool announce = true)
        {
            if (Turn == turn) return;
            Turn = turn;
            if (announce) Emit(new DuelEvent(DuelEventKind.TurnChanged, turn: turn));
        }

        private void OnEncounterStarted(Encounter encounter)
        {
            Enter(DuelState.Approaching);
            _encounter = encounter;
            _combo = null;
            _attackIndex = 0;
            _stepRage = 1;
            _stepRiposte = false;
            _riposteLanded = false;
            Current = null;
            Exchange = 1;
            _sleepParries = Profile.SleepwalkParries;
            _sleepMisses = Profile.SleepwalkMisses;
            _sleepStep = null;
            _heroTurnsDone = 0;
            _blowTaken = false;
            _grudge = false;
            _quietTold = false;
            _wardUp = false;
            _frenzyTold = false;
            _risen = false;
            _bigFightTiming = null;
            if (encounter == null) return;
            encounter.Exchanges = 1;
            Turn = DuelTurn.Enemy;

            _opening.Clear();
            _buffer = _opening;
            GainFocus(Profile.OpeningFocus + _run.TakeEventFocus());
            HauntStrikes();
            ShadeStrike();
            _buffer = new List<DuelEvent>();
        }

        /// <summary>A shade bound at a den event opens the fight like the Haunted ghost: a share of the enemy's max HP, never the killing blow, and the Monk dodges it.</summary>
        private void ShadeStrike()
        {
            if (Foe.Kind == EnemyKind.Monk || Foe.Hp <= 1) return;
            double share = _run.TakeShadeStrike(_encounter);
            if (share <= 0) return;
            int damage = Math.Min(Foe.Hp - 1, Math.Max(1, Round(Foe.MaxHp * share)));
            Emit(new DuelEvent(DuelEventKind.EnemyHit, Foe.TakeDamage(damage), BlowSource.Shade));
            AfterEnemyDamage();
        }

        /// <summary>Haunted: the parent's ghost strikes as the fight starts, for a share of the enemy's max HP. It never lands the killing blow, and the Monk dodges it.</summary>
        private void HauntStrikes()
        {
            if (Profile.HauntStrikes <= 0 || Profile.HauntStrikeFraction <= 0 || Foe.Kind == EnemyKind.Monk) return;
            for (int i = 0; i < Profile.HauntStrikes && Foe.Hp > 1; i++)
            {
                int damage = Math.Min(Foe.Hp - 1, Math.Max(1, Round(Foe.MaxHp * Profile.HauntStrikeFraction)));
                int dealt = Foe.TakeDamage(damage);
                Emit(new DuelEvent(DuelEventKind.EnemyHit, dealt, BlowSource.Haunt));
                AfterEnemyDamage();
            }
        }

        private DuelOutcome Collect()
        {
            _buffer = new List<DuelEvent>();
            return new DuelOutcome();
        }

        private DuelOutcome Flush(DuelOutcome outcome)
        {
            foreach (var e in _buffer) outcome.Add(e);
            _buffer = new List<DuelEvent>();
            return outcome;
        }

        private void Emit(DuelEvent e)
        {
            _buffer.Add(e);
            EventRaised?.Invoke(e);
        }

        private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

        // =====================================================================
        // The first edition's tap-only clock
        // =====================================================================

        public event Action<SwingPlan> WindupStarted;

        public event Action<StrikeOutcome> Resolved;

        /// <summary>A feint broke off; a real windup starts right after.</summary>
        public event Action<SwingPlan> Feinted;

        public DuelState State { get; private set; } = DuelState.Idle;

        /// <summary>Seconds spent in the current state.</summary>
        public double StateTime { get; private set; }

        public SwingPlan Swing { get; private set; }

        /// <summary>Seconds until the swing lands; negative once it is overdue.</summary>
        public double TimeToImpact => State == DuelState.WindingUp ? Swing.WindupSeconds - StateTime : double.PositiveInfinity;

        /// <summary>0 when the windup starts, 1 at impact.</summary>
        public double WindupProgress => State == DuelState.WindingUp ? StateTime / Swing.WindupSeconds : 0;

        public void Advance(double deltaSeconds)
        {
            if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

            if (_run.Phase != RunPhase.Fighting)
            {
                State = DuelState.Idle;
                return;
            }

            StateTime += deltaSeconds;
            switch (State)
            {
                case DuelState.Approaching when StateTime >= Balance.ApproachSeconds:
                    StartWindup(StateTime - Balance.ApproachSeconds);
                    break;
                case DuelState.Recovering when StateTime >= Balance.RecoverSeconds:
                    StartWindup(StateTime - Balance.RecoverSeconds);
                    break;
                case DuelState.WindingUp when Swing.Feint && StateTime >= Swing.FeintSeconds:
                    var feint = Swing;
                    Feinted?.Invoke(feint);
                    StartWindup(StateTime - feint.FeintSeconds);
                    break;
                case DuelState.WindingUp when StateTime - Swing.WindupSeconds > Balance.GoodLateWindow:
                    ResolveSwing(StrikeJudgement.Late);
                    break;
            }
        }

        /// <summary>The player's one input. Returns the judgement, or null when a tap means nothing now.</summary>
        public StrikeJudgement? Tap()
        {
            if (State != DuelState.WindingUp) return null;
            var judgement = TimingJudge.Judge(StateTime - Swing.WindupSeconds);
            ResolveSwing(judgement);
            return judgement;
        }

        private void StartWindup(double carriedTime)
        {
            Swing = _run.BeginSwing();
            State = DuelState.WindingUp;
            StateTime = carriedTime;
            WindupStarted?.Invoke(Swing);
        }

        private void ResolveSwing(StrikeJudgement judgement)
        {
            var outcome = _run.ResolveStrike(judgement);
            Enter(_run.Phase == RunPhase.Fighting ? DuelState.Recovering : DuelState.Idle);
            Resolved?.Invoke(outcome);
        }

        private void Enter(DuelState state)
        {
            State = state;
            StateTime = 0;
        }
    }
}
