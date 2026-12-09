using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The real scene, the real director and the challenge autopilot, at
    /// speed: one full loop of the Bloodline turn loop. Rubric ids (R1-R10)
    /// name what each check covers.
    /// </summary>
    public sealed class IntegrationTests
    {
        private const float Speed = 6f;
        private readonly List<string> _errors = new List<string>();

        /// <summary>Errors and exceptions logged during the last full loop (the smoke test reports it).</summary>
        public static int LastLoopErrors { get; private set; } = -1;

        [SetUp]
        public void SetUp()
        {
            _errors.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LaunchOptions.Override = null;
            GameBootstrap.PrepareFamily = null;
            Time.timeScale = 1f;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors.Add(type + ": " + message);
        }

        /// <summary>
        /// Start, play, end, restart: a Bloodline floor with an event room
        /// (escape at its gate), the picker, a Manor purchase, a Boss Rush
        /// against Galio (intro, phases, crumble) that ends in a fall, and a
        /// restart into a room that fails. Every rubric check rides along.
        /// </summary>
        [UnityTest]
        public IEnumerator Full_loop_plays_a_floor_a_room_a_boss_and_records_the_reports()
        {
            float started = Time.realtimeSinceStartup;
            ulong roomSeed = 0;
            GameBootstrap.PrepareFamily = family =>
            {
                // A Galio kill on record (Boss Rush opens); the next heir is one of the children.
                var past = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = 600 };
                past.Stats.Kills = 10;
                past.Stats.BossesDefeated.Add(BossId.Galio);
                family.Record(past);
                family.OfferChildren(new SeededRandom(5));
                family.ChooseHeir(0);
                family.TutorialDone = true;
                roomSeed = RoomSeed(family, penalty: false);
            };
            LaunchOptions.Override = LaunchOptions.Create("perfect", speed: Speed, seed: 3);
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            while (GameDirector.Current == null) yield return null;

            var director = GameDirector.Current;
            var c = GameBootstrap.Current;
            var family = c.Progression;
            var perfect = director.Autopilot;
            perfect.Policy.TargetFloor = 1;
            perfect.Policy.UsesAbility = false; // the test presses the ability itself (R5)
            perfect.Policy.GatekeyOnElites = false;
            director.NextRunSeed = roomSeed;

            var w = new Watch(director, c);
            int stage = 0; // 0 Bloodline, 1 picker and hall, 2 Boss Rush, 3 after the fall, 4 restarted
            Heir chosen = null;
            int walletBeforeA = family.Wallet;
            int walletBeforeFall = 0;
            int forgeAttackBefore = 0, forgeAttackAfter = 0, forgeCost = 0, walletBeforeForge = 0, walletAfterForge = 0;
            int offerCount = 0, offerGenes = 0;
            RunReport reportA = null, reportB = null;
            RunSummary summaryA = null, summaryB = null;
            bool resultShownAfterFall = false;
            bool weakened = false;
            int roomHpBefore = 0;
            RoomResult penaltyRoom = null;
            Run runC = null;

            float until = Time.realtimeSinceStartup + 170f;
            while (Time.realtimeSinceStartup < until && penaltyRoom == null)
            {
                w.Frame();
                string screen = director.ScreenName;
                switch (stage)
                {
                    case 0:
                        if (director.LastReport != null)
                        {
                            reportA = director.LastReport;
                            summaryA = director.LastSummary;
                            stage = 1;
                        }

                        break;
                    case 1:
                        if (screen == "Picker" && offerCount == 0)
                        {
                            var offer = c.Picker.People;
                            offerCount = offer.Count;
                            offerGenes = offer.Sum(h => h.Genes.Count);
                        }

                        if (screen == "Hall" && !family.NeedsHeir && chosen == null)
                        {
                            chosen = family.Bloodline.Current;
                            // R10: buy the Forge from the Manor page; the next heir's profile hits harder.
                            forgeAttackBefore = family.BuildProfile(chosen, GameModeId.BossRush).AttackBonus;
                            walletBeforeForge = family.Wallet;
                            forgeCost = family.Manor.NextCost(BuildingId.Forge) ?? 0;
                            ForgeButton(c).Press();
                            walletAfterForge = family.Wallet;
                            forgeAttackAfter = family.BuildProfile(chosen, GameModeId.BossRush).AttackBonus;
                            c.Hall.DescendPage.Choose(GameModeId.BossRush);
                        }

                        if (chosen != null && director.Run != null && director.Run.Mode == GameModeId.BossRush) stage = 2;
                        break;
                    case 2:
                        var run = director.Run;
                        if (run != null && !weakened && run.Current != null && run.Current.Boss == BossId.Hexmother && run.Phase == RunPhase.Fighting)
                        {
                            // Galio is down: a weak hand, no potions, a sliver of health, so the heir falls (R6).
                            weakened = true;
                            walletBeforeFall = family.Wallet;
                            var novice = Autopilot.Create("novice", 9);
                            novice.Policy.DrinkBelowHp = 0;
                            novice.Policy.DrinkPerSparePotion = 0;
                            novice.Policy.UsesAbility = false;
                            novice.Policy.RagesAtBosses = false;
                            novice.Policy.BargainBelowHp = 0;
                            director.Autopilot = novice;
                            run.Hero.TakeDamage(run.Hero.Hp - Math.Max(1, run.Hero.MaxHp / 12));
                        }

                        if (weakened && director.LastReport != null && director.LastReport != reportA)
                        {
                            reportB = director.LastReport;
                            summaryB = director.LastSummary;
                            stage = 3;
                        }

                        break;
                    case 3:
                        resultShownAfterFall |= screen == "Result" && c.Summary.Visible;
                        if (screen == "Hall" && runC == null && director.NextRunSeed == null && director.Run == null)
                        {
                            director.Autopilot = perfect;
                            director.NextRunSeed = RoomSeed(family, penalty: true);
                            c.Hall.DescendPage.Choose(GameModeId.Bloodline);
                        }

                        if (director.Run != null && director.Run.Mode == GameModeId.Bloodline)
                        {
                            runC = director.Run;
                            runC.RoomResolved += r => penaltyRoom = r;
                            stage = 4;
                        }

                        break;
                    case 4:
                        if (runC.Phase == RunPhase.EventRoom && director.Autopilot != null)
                        {
                            // Nobody plays the room: it times out and bites (R9).
                            roomHpBefore = runC.Hero.Hp;
                            director.Autopilot = null;
                        }

                        break;
                }

                yield return null;
            }

            director.Autopilot = perfect;
            float seconds = Time.realtimeSinceStartup - started;
            LastLoopErrors = _errors.Count;
            Debug.Log($"Integration loop: {seconds:0.0}s real, errors {_errors.Count}, steps {director.StepsPlayed}, rooms {director.RoomsPlayed}, {w}");

            // The loop itself.
            Assert.That(reportA, Is.Not.Null, "Run A (Bloodline) should end and record a RunReport.");
            Assert.That(reportB, Is.Not.Null, "Run B (Boss Rush) should end in a fall and record a RunReport.");
            Assert.That(penaltyRoom, Is.Not.Null, "Run C should restart and reach its event room.");
            Assert.That(_errors, Is.Empty, string.Join("\n", _errors));

            // A full floor, a room, an escape (R6, R9 success).
            Assert.That(reportA.Outcome, Is.EqualTo(RunOutcome.Escaped));
            Assert.That(reportA.Floor, Is.EqualTo(1));
            Assert.That(reportA.Stats.Kills, Is.GreaterThanOrEqualTo(Balance.FloorSize - 1), "every fight of floor 1 won");
            Assert.That(reportA.Stats.MinigamesPlayed.Count, Is.EqualTo(1), "floor 1's event room played");
            Assert.That(w.FirstRoom, Is.Not.Null);
            Assert.That(w.FirstRoom.Cleared, Is.True, "R9: the perfect hand clears the room");
            Assert.That(w.FirstRoom.Gold + w.FirstRoom.HealthPotions + w.FirstRoom.RagePotions + w.FirstRoom.AttackBonus, Is.GreaterThan(0), "R9: success pays");
            Assert.That(w.FirstRoomGoldDelta, Is.EqualTo(w.FirstRoom.Gold), "R9: the room's gold is in the purse");
            Assert.That(summaryA, Is.Not.Null);
            Assert.That(reportA.GoldCarried, Is.GreaterThan(0));
            Assert.That(summaryA.GoldBanked, Is.EqualTo(reportA.GoldCarried), "R6: an escape banks everything carried");
            Assert.That(walletBeforeForge - walletBeforeA, Is.GreaterThanOrEqualTo(reportA.GoldCarried), "R6: the carried gold is in the wallet");
            Assert.That(family.Runs, Is.GreaterThanOrEqualTo(3), "the past run, run A and run B are on the record");

            // The picker (R7) and the Manor (R10).
            Assert.That(offerCount, Is.GreaterThanOrEqualTo(2), "R7: the picker shows the living family");
            Assert.That(offerGenes, Is.GreaterThan(0), "R7: the family carries genes");
            Assert.That(chosen, Is.Not.Null);
            Assert.That(w.BossRushHeir, Is.SameAs(chosen), "R7: the chosen child is the next run's heir");
            Assert.That(walletAfterForge, Is.EqualTo(walletBeforeForge - forgeCost), "R10: building spends the gold");
            Assert.That(forgeAttackAfter, Is.GreaterThan(forgeAttackBefore), "R10: the Forge raises the heir's attack");
            Assert.That(w.BossRushAttack, Is.EqualTo(forgeAttackAfter), "R10: the next run plays with the new profile");

            // The boss (R8 and the Galio clips).
            Assert.That(w.PhaseBanners, Is.GreaterThanOrEqualTo(1), "R8: Galio crossed 66% and changed phase");
            Assert.That(w.PhaseBannerTitle, Is.EqualTo(BossCatalog.Get(BossId.Galio).Name.ToUpperInvariant()), "R8: the banner names the boss");
            Assert.That(w.PhaseHpShare, Is.LessThanOrEqualTo(0.67), "R8: the first phase change comes at 66% or below");
            Assert.That(w.WingsPhase2, Is.GreaterThan(w.WingsPhase1), "R8: Galio's wings spread wider in phase 2");
            Assert.That(w.GalioIntroduced, Is.True, "Galio rises (Intro) on his first encounter");
            Assert.That(w.GalioCrumbled, Is.True, "Galio's death plays the crumble");

            // The fall (R6).
            Assert.That(reportB.Outcome, Is.EqualTo(RunOutcome.Fallen));
            Assert.That(reportB.KillerName, Is.EqualTo(BossCatalog.Get(BossId.Hexmother).Name));
            Assert.That(summaryB, Is.Not.Null);
            Assert.That(reportB.GoldCarried, Is.GreaterThan(0), "Galio's purse was carried");
            Assert.That(summaryB.GoldBanked, Is.EqualTo(family.Manor.VaultShare(reportB.GoldCarried)), "R6: a fall keeps only the vault's share");
            Assert.That(resultShownAfterFall, Is.True, "R6: the fall shows the run summary");

            // The room that bites (R9).
            Assert.That(penaltyRoom.Cleared, Is.False);
            Assert.That(penaltyRoom.Damage, Is.GreaterThan(0), "R9: failure applies the penalty");
            Assert.That(roomHpBefore - runC.Hero.Hp, Is.EqualTo(penaltyRoom.Damage), "R9: the penalty comes off the heir's health");

            // The challenges (R1-R5).
            Assert.That(w.Attacks, Is.GreaterThan(5));
            Assert.That(w.AttacksWithoutPill, Is.Empty, "R1: every attack shows its verb pill before it lands");
            Assert.That(w.DefendedVerdicts, Is.GreaterThan(5));
            Assert.That(w.DefendedProblems, Is.Empty, "R2: a parry or dodge in the window takes no damage and says so");
            Assert.That(w.HitsTaken, Is.GreaterThan(0), "R2: the weak hand gets hit");
            Assert.That(w.HitProblems, Is.Empty, "R2: a miss lowers the HP bar and shows a number");
            Assert.That(w.Staggers, Is.GreaterThan(0), "R3: a fully parried combo staggers");
            Assert.That(w.StaggerArrowProblems, Is.Empty, "R3: the stagger is the three-arrow finisher");
            Assert.That(w.FinisherDamage, Is.GreaterThan(0), "R3: the finisher deals damage");
            Assert.That(w.PerfectBeats, Is.GreaterThan(0));
            Assert.That(w.PerfectBeatProblems, Is.Empty, "R4: a Perfect beat shows PERFECT");
            Assert.That(w.FocusGained, Is.GreaterThan(0), "R5: Focus fills");
            Assert.That(w.AbilityLit, Is.True, "R5: the ability button lights when Focus is full");
            Assert.That(w.AbilityUsedAfterPress, Is.True, "R5: pressing it on the hero's turn fires AbilityUsed");
            Assert.That(w.AbilityHelpRead, Is.True, "R5: holding the ability button shows what it does");
            Assert.That(w.AbilityHelpLingered, Is.False, "R5: letting go of the button hides its words");
            Assert.That(w.AbilityUsedByHold, Is.False, "R5: a hold to read does not use the ability");
            Assert.That(seconds, Is.LessThan(150f), "the loop should stay quick");
        }

        /// <summary>R4: a Perfect slash beat deals about twice a Good one (the duel's own damage, a human hand over a whole run).</summary>
        [Test]
        public void A_perfect_slash_beat_deals_about_twice_a_good_one()
        {
            var perfect = new List<int>();
            var good = new List<int>();
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var family = new Progression();
                var setup = RunSetup.ForFamily(family, GameModeId.Bloodline, seed);
                var policy = BotPolicy.Sensible();
                policy.RagesAtBosses = false;
                policy.UsesAbility = false;
                RunSimulator.Simulate(setup, PilotSkill.Human, policy, seed * 13, watch: (run, duel) =>
                {
                    // A plain crit only: Gentle never crits and Virtuoso crits harder.
                    if (run.Profile.NeverCrits || Math.Abs(run.Profile.ChainCritMultiplier - 2.0) > 0.01) return;
                    duel.EventRaised += e =>
                    {
                        // A chain beat that lands is a crit when Perfect, a plain hit when Good (a miss deals nothing).
                        if (e.Kind != DuelEventKind.EnemyHit || e.Source != BlowSource.Chain || run.Hero.IsRaging) return;
                        if (e.Critical) perfect.Add(e.Amount);
                        else good.Add(e.Amount);
                    };
                });
            }

            Assert.That(perfect.Count, Is.GreaterThan(10));
            Assert.That(good.Count, Is.GreaterThan(10));
            double ratio = perfect.Average() / good.Average();
            Assert.That(ratio, Is.InRange(1.6, 2.4), $"Perfect {perfect.Average():0.0} vs Good {good.Average():0.0}");
        }

        // ---------- Helpers ----------

        /// <summary>A seed whose first Bloodline floor has an event room (one that bites on failure with <paramref name="penalty"/>).</summary>
        private static ulong RoomSeed(Progression family, bool penalty)
        {
            for (ulong seed = 1; seed < 4000; seed++)
            {
                var run = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, seed, 1));
                run.Start();
                var plan = run.FloorPlan;
                if (!plan.HasEvent) continue;
                var failed = RoomRewards.For(plan.EventRoom.Value, new ChallengeVerdict(StrikeJudgement.Late, 1), 1, run.Hero.MaxHp);
                if (penalty && failed.Damage <= 0) continue;
                if (!penalty && plan.EventRoom.Value == MinigameId.RatChase) continue; // the rat can run off with nothing
                return seed;
            }

            Assert.Fail("No seed gives floor 1 an event room.");
            return 0;
        }

        private static CarvedButton ForgeButton(GameContext c)
        {
            var row = c.Hall.ManorPage.GetComponentsInChildren<RectTransform>(true).First(t => t.name == ManorCatalog.Get(BuildingId.Forge).Name);
            return row.GetComponentsInChildren<CarvedButton>(true).First(b => b.name == "Buy");
        }

        /// <summary>Everything the loop checks, gathered from the director, the duel's events and the screen as they happen.</summary>
        private sealed class Watch
        {
            private readonly GameDirector _director;
            private readonly GameContext _c;
            private readonly JudgementPopups _words;
            private readonly VerbPill _pill;
            private readonly FillBar _heroBar;
            private Duel _duel;
            private Run _run;
            private float _bar = 1f;
            private bool _hitSinceVerdict;
            private bool _pressed;
            private GalioModel _galio;
            private int _goldBeforeRoom;
            private bool _expectStagger;

            public Watch(GameDirector director, GameContext c)
            {
                _director = director;
                _c = c;
                _words = director.Challenges.GetComponentInChildren<JudgementPopups>(true);
                _pill = director.Challenges.GetComponentInChildren<VerbPill>(true);
                _heroBar = c.Hud.GetComponentsInChildren<FillBar>(true).First(b => b.name == "HeroBar");
                director.Challenges.Started += OnStarted;
                director.Challenges.Judged += OnJudged;
            }

            public int Attacks;
            public readonly List<string> AttacksWithoutPill = new List<string>();
            public int DefendedVerdicts;
            public readonly List<string> DefendedProblems = new List<string>();
            public int HitsTaken;
            public readonly List<string> HitProblems = new List<string>();
            public int Staggers;
            public readonly List<string> StaggerArrowProblems = new List<string>();
            public int FinisherDamage;
            public int PerfectBeats;
            public readonly List<string> PerfectBeatProblems = new List<string>();
            public int FocusGained;
            public bool AbilityLit;
            public bool AbilityUsedAfterPress;
            public bool AbilityHelpRead;
            public bool AbilityHelpLingered;
            public bool AbilityUsedByHold;
            private float _holdStart = -1f;
            private bool _held;
            private int _abilityPresses;
            public int PhaseBanners;
            public string PhaseBannerTitle;
            public double PhaseHpShare = 1;
            private readonly List<float> _wings1 = new List<float>();
            private readonly List<float> _wings2 = new List<float>();

            /// <summary>The wings' mean spread in phase 1 (-1 when never seen).</summary>
            public float WingsPhase1 => _wings1.Count > 0 ? _wings1.Average() : -1f;

            /// <summary>Their mean spread from phase 2 on (-1 when never seen).</summary>
            public float WingsPhase2 => _wings2.Count > 0 ? _wings2.Average() : -1f;
            public bool GalioIntroduced;
            public bool GalioCrumbled;
            public RoomResult FirstRoom;
            public int FirstRoomGoldDelta;
            public Heir BossRushHeir;
            public int BossRushAttack;

            public void Frame()
            {
                var run = _director.Run;
                if (run != _run && run != null)
                {
                    _run = run;
                    _bar = 1f;
                    if (run.Mode == GameModeId.BossRush && BossRushHeir == null)
                    {
                        BossRushHeir = _director.RunHeir;
                        BossRushAttack = run.Profile.AttackBonus;
                    }

                    run.RoomEntered += _ => _goldBeforeRoom = run.Gold;
                    run.RoomResolved += r =>
                    {
                        if (FirstRoom != null) return;
                        FirstRoom = r;
                        FirstRoomGoldDelta = run.Gold - _goldBeforeRoom;
                    };
                }

                var duel = _director.Duel;
                if (duel != _duel && duel != null)
                {
                    _duel = duel;
                    duel.EventRaised += OnEvent;
                }

                // R5: the button lights when Focus is full; press it on the hero's turn.
                if (_c.Hud.AbilityReady && _c.Hud.AbilityTarget.gameObject.activeInHierarchy) AbilityLit = true;
                // Hold the button first (as a finger would) to read it: the words show, go on letting go, and that press uses nothing.
                if (!_held && _c.Hud.AbilityTarget.gameObject.activeInHierarchy && _run != null && _run.Phase == RunPhase.Fighting)
                {
                    var hold = _c.Hud.AbilityTarget.GetComponent<ResetProgressSheet.HoldSensor>();
                    if (_holdStart < 0f)
                    {
                        _c.Hud.AbilityPressed += () => _abilityPresses++;
                        hold.Press();
                        _holdStart = Time.unscaledTime;
                    }
                    else if (Time.unscaledTime - _holdStart > 0.6f)
                    {
                        AbilityHelpRead = _c.Hud.AbilityHelpShown;
                        hold.Release();
                        AbilityHelpLingered = _c.Hud.AbilityHelpShown;
                        int before = _abilityPresses;
                        _c.Hud.AbilityTarget.GetComponent<Button>().onClick.Invoke();
                        AbilityUsedByHold = _abilityPresses != before;
                        _held = true;
                    }
                }

                if (!_pressed && _held && _c.Hud.AbilityReady && _duel != null && _duel.Turn == DuelTurn.Hero && _run != null && _run.Phase == RunPhase.Fighting)
                {
                    _pressed = true;
                    _c.Hud.AbilityTarget.GetComponent<Button>().onClick.Invoke();
                }

                // Galio: the intro, the wings by phase, the crumble.
                var view = _director.Presenter.Enemy;
                var model = view != null && view.Rig != null ? GalioModel.Of(view.Rig) : null;
                if (model != null) _galio = model;
                if (_galio != null)
                {
                    GalioIntroduced |= _galio.Clip == GalioActions.Clip.Intro;
                    // The wings through each phase (the rise from the rubble and the death aside): folded in phase 1, open from phase 2.
                    var clip = _galio.Clip;
                    if (!_galio.Crumbled && clip != GalioActions.Clip.Intro && clip != GalioActions.Clip.Death)
                    {
                        if (_galio.Phase == 1) _wings1.Add(_galio.WingSpread);
                        else _wings2.Add(_galio.WingSpread);
                    }
                    GalioCrumbled |= _galio.Crumbled;
                }
            }

            private void OnStarted(Challenge challenge)
            {
                _hitSinceVerdict = false;
                var step = _duel != null ? _duel.Current : null;
                if (step == null || step.Challenge != challenge) return;
                if (step.Kind == DuelStepKind.Attack)
                {
                    Attacks++;
                    bool hidden = _director.Challenges.Perception.HideVerbs;
                    if (!hidden && (!_pill.Visible || string.IsNullOrEmpty(_pill.Text) || challenge.Verdicts.Count > 0)) AttacksWithoutPill.Add(step.ToString());
                }

                if (challenge is Stagger stagger)
                {
                    if (stagger.FinisherArrows.Count != 3) StaggerArrowProblems.Add($"{stagger.FinisherArrows.Count} arrows");
                    if (!_expectStagger) StaggerArrowProblems.Add("a stagger without a StaggerStarted");
                    _expectStagger = false;
                }
            }

            private void OnJudged(ChallengeVerdict verdict)
            {
                var step = _duel != null ? _duel.Current : null;
                if (step == null || step.Challenge != _director.Challenges.Current) return;
                if (step.Kind == DuelStepKind.Attack && verdict.Landed)
                {
                    DefendedVerdicts++;
                    string word = _words.LastWord;
                    if (_hitSinceVerdict && verdict.Hits == 0) DefendedProblems.Add($"{step}: hit through a {verdict.Judgement} {verdict.Defense}");
                    if (word != "PERFECT" && word != "PARRY" && word != "DODGE" && word != "GOOD" && word != "DODGED") DefendedProblems.Add($"{step}: said {word}");
                }

                if (step.Kind == DuelStepKind.Chain && verdict.Judgement == StrikeJudgement.Perfect)
                {
                    PerfectBeats++;
                    if (_words.LastWord != "PERFECT" && _words.LastSub != "PERFECT") PerfectBeatProblems.Add($"{step}: said {_words.LastWord}/{_words.LastSub}");
                }

                _hitSinceVerdict = false;
            }

            private void OnEvent(DuelEvent e)
            {
                switch (e.Kind)
                {
                    case DuelEventKind.HeroHit:
                        if (e.Source != BlowSource.Thorns && e.Source != BlowSource.Chip)
                        {
                            _hitSinceVerdict = true;
                            HitsTaken++;
                            if (!(_heroBar.Value < _bar)) HitProblems.Add($"bar {_heroBar.Value:0.00} after {_bar:0.00}");
                            if (_c.Popups.LastFloat != "-" + e.Amount) HitProblems.Add($"showed {_c.Popups.LastFloat} for {e.Amount}");
                        }

                        break;
                    case DuelEventKind.StaggerStarted:
                        Staggers++;
                        _expectStagger = true;
                        break;
                    case DuelEventKind.EnemyHit:
                        if (e.Source == BlowSource.Finisher) FinisherDamage += e.Amount;
                        break;
                    case DuelEventKind.FocusGained:
                        FocusGained++;
                        break;
                    case DuelEventKind.AbilityUsed:
                        if (_pressed) AbilityUsedAfterPress = true;
                        break;
                    case DuelEventKind.PhaseChanged:
                        if (PhaseBanners == 0)
                        {
                            PhaseBannerTitle = _director.Presenter.LastBanner;
                            var enemy = _run != null && _run.Current != null ? _run.Current.Enemy : null;
                            if (enemy != null) PhaseHpShare = enemy.HpShare;
                        }

                        PhaseBanners++;
                        break;
                }

                _bar = _heroBar.Value;
            }

            public override string ToString() =>
                $"attacks {Attacks}, defended {DefendedVerdicts}, hits {HitsTaken}, staggers {Staggers}, finisher dmg {FinisherDamage}, perfect beats {PerfectBeats}, focus {FocusGained}, phases {PhaseBanners}, wings {WingsPhase1:0.00}/{WingsPhase2:0.00}";
        }
    }
}
