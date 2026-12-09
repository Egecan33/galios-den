using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Lazy players: one never touches the screen, the others repeat a single
    /// motion all run long. If any of them goes about as deep as a careful
    /// player, the den has no skill in it. They play the real Run and Duel
    /// with a new family's Knight, the same as the balance bands.
    /// </summary>
    public sealed class LazyPlayerTests
    {
        private const int Runs = 120;
        private const double Step = 1.0 / 60;
        private const double GiveUp = 60;

        private static double? _human;

        private static double HumanDepth => _human ?? (_human = MeanFloorsCleared(Careful(PilotSkill.Human))).Value;

        [Test]
        public void A_player_who_never_touches_the_screen_falls_on_the_first_floor()
        {
            double idle = MeanFloorsCleared(_ => Idle);
            TestContext.WriteLine($"idle clears {idle:F2} floors on average, a human {HumanDepth:F2}");
            Assert.That(idle, Is.LessThan(0.5));
        }

        [Test]
        public void Tapping_on_a_fixed_beat_goes_much_less_deep_than_playing()
        {
            double taps = MeanFloorsCleared(_ => Masher(Tap));
            TestContext.WriteLine($"tap masher clears {taps:F2} floors on average, a human {HumanDepth:F2}");
            Assert.That(taps, Is.LessThan(HumanDepth * 0.5));
        }

        [Test]
        public void Swiping_one_way_on_a_fixed_beat_goes_much_less_deep_than_playing()
        {
            double swipes = MeanFloorsCleared(_ => Masher(SwipeDown));
            TestContext.WriteLine($"swipe masher clears {swipes:F2} floors on average, a human {HumanDepth:F2}");
            Assert.That(swipes, Is.LessThan(HumanDepth * 0.5));
        }

        // ---------- Players ----------

        private static Func<ulong, Action<Challenge>> Careful(PilotSkill skill) => seed =>
        {
            var pilot = new ChallengePilot(skill, new SeededRandom(seed));
            return c => pilot.Play(c);
        };

        private static void Idle(Challenge challenge)
        {
            while (!challenge.IsDone)
            {
                if (challenge.Elapsed > GiveUp) throw new InvalidOperationException($"{challenge.GetType().Name} never finished without input.");
                challenge.Advance(Step);
            }
        }

        private static void Tap(Challenge challenge)
        {
            challenge.Handle(PlayerAction.Press());
            challenge.Advance(Step * 3);
            if (!challenge.IsDone) challenge.Handle(PlayerAction.Release());
        }

        private static void SwipeDown(Challenge challenge) => challenge.Handle(PlayerAction.Swipe(SwipeDirection.Down));

        /// <summary>Repeats one motion every 0.3 s, whatever the challenge asks for.</summary>
        private static Action<Challenge> Masher(Action<Challenge> motion) => challenge =>
        {
            double next = 0;
            while (!challenge.IsDone)
            {
                if (challenge.Elapsed > GiveUp) throw new InvalidOperationException($"{challenge.GetType().Name} never finished under a masher.");
                if (challenge.Elapsed >= next)
                {
                    motion(challenge);
                    next = challenge.Elapsed + 0.3;
                    continue;
                }

                challenge.Advance(Math.Min(Step, next - challenge.Elapsed + 1e-6));
            }
        };

        // ---------- Runs ----------

        private static double MeanFloorsCleared(Func<ulong, Action<Challenge>> player)
        {
            double total = 0;
            for (int i = 0; i < Runs; i++)
            {
                ulong seed = 9001UL + (ulong)i;
                total += FloorsCleared(player(seed), seed);
            }

            return total / Runs;
        }

        /// <summary>Plays a greedy run (never escapes) and returns how many floors it cleared.</summary>
        private static int FloorsCleared(Action<Challenge> play, ulong seed)
        {
            var run = new Run(new RunSetup(SimFamilies.Profile(HeroClassId.Knight), seed));
            var duel = new Duel(run);
            int cleared = 0;
            run.Start();
            while (!run.IsOver)
            {
                if (run.Stats.Seconds > RunSimulator.StuckSeconds) throw new InvalidOperationException($"Run {seed} is stuck on floor {run.Floor}.");
                switch (run.Phase)
                {
                    case RunPhase.Fighting:
                        var step = duel.NextChallenge();
                        play(step.Challenge);
                        duel.Complete();
                        break;
                    case RunPhase.EventRoom:
                        var room = run.OpenRoom();
                        play(room);
                        run.ResolveRoom(room.Verdicts[0]);
                        break;
                    case RunPhase.EnemyDefeated:
                    case RunPhase.RoomCleared:
                        run.NextEncounter();
                        break;
                    case RunPhase.Crossroads:
                        // A den event's card is a choice, not a motion: the lazy hands pick like any bot.
                        run.Choose(DenEventBot.Choose(run, PilotSkill.Human, BotPolicy.Greedy()));
                        break;
                    case RunPhase.FloorCleared:
                        cleared++;
                        if (cleared >= 15)
                        {
                            run.Escape();
                            break;
                        }

                        run.Descend();
                        break;
                    default:
                        throw new InvalidOperationException($"Unexpected phase {run.Phase}.");
                }
            }

            return cleared;
        }
    }
}
