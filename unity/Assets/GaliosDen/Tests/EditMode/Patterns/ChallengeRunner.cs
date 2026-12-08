using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>
    /// Plays a challenge the way the game does: fixed 1/120 s frames, each
    /// planned action delivered on the first frame at or after its time. So
    /// every plan is tested with up to a frame of input latency, as on a device.
    /// </summary>
    internal static class ChallengeRunner
    {
        public const double Step = 1.0 / 120;

        /// <summary>No challenge lasts this long; reaching it means one never finishes.</summary>
        private const double GiveUpSeconds = 60;

        private const double Epsilon = 1e-9;

        private const double TapY = -0.3;
        private const double TapHoldSeconds = 0.04;
        private const double SwipeLeadSeconds = 0.06;

        public static IReadOnlyList<ChallengeVerdict> Run(Challenge challenge, IReadOnlyList<ScheduledAction> plan)
        {
            var ordered = plan.OrderBy(a => a.At).ToList();
            int next = 0;
            Deliver(challenge, ordered, ref next);
            while (!challenge.IsDone)
            {
                if (challenge.Elapsed > GiveUpSeconds) throw new InvalidOperationException($"{challenge.GetType().Name} never finished.");
                challenge.Advance(Step);
                Deliver(challenge, ordered, ref next);
            }

            return challenge.Verdicts;
        }

        public static IReadOnlyList<ChallengeVerdict> Play(Challenge challenge, PilotSkill skill, ulong seed) =>
            Run(challenge, challenge.PlanSolution(skill, new SeededRandom(seed)));

        public static IReadOnlyList<ChallengeVerdict> Idle(Challenge challenge) => Run(challenge, Array.Empty<ScheduledAction>());

        /// <summary>Advances to exactly <paramref name="time"/>, in frames no longer than <see cref="Step"/>.</summary>
        public static void AdvanceTo(Challenge challenge, double time)
        {
            while (!challenge.IsDone && challenge.Elapsed < time - Epsilon) challenge.Advance(Math.Min(Step, time - challenge.Elapsed));
        }

        /// <summary>Advances to <paramref name="time"/>, then delivers <paramref name="action"/>.</summary>
        public static void At(Challenge challenge, double time, PlayerAction action)
        {
            AdvanceTo(challenge, time);
            challenge.Handle(action);
        }

        /// <summary>A quick tap: the finger goes down at <paramref name="time"/> and lifts a moment later.</summary>
        public static void Tap(Challenge challenge, double time, double x = 0, double y = TapY)
        {
            At(challenge, time, PlayerAction.Press(x, y));
            At(challenge, time + TapHoldSeconds, PlayerAction.Release(x, y));
        }

        /// <summary>A whole swipe gesture whose swipe registers at <paramref name="time"/>.</summary>
        public static void Swipe(Challenge challenge, double time, SwipeDirection direction, double x = 0, double y = TapY)
        {
            At(challenge, Math.Max(challenge.Elapsed, time - SwipeLeadSeconds), PlayerAction.Press(x, y));
            At(challenge, time, PlayerAction.Swipe(direction, x, y));
            At(challenge, time + TapHoldSeconds, PlayerAction.Release(x, y));
        }

        /// <summary>Advances until the challenge ends on its own.</summary>
        public static IReadOnlyList<ChallengeVerdict> Finish(Challenge challenge)
        {
            AdvanceTo(challenge, GiveUpSeconds);
            if (!challenge.IsDone) throw new InvalidOperationException($"{challenge.GetType().Name} never finished.");
            return challenge.Verdicts;
        }

        private static void Deliver(Challenge challenge, IReadOnlyList<ScheduledAction> plan, ref int next)
        {
            while (next < plan.Count && plan[next].At <= challenge.Elapsed + Epsilon)
            {
                challenge.Handle(plan[next].Action);
                next++;
            }
        }
    }

    /// <summary>Pattern contexts as a run would build them.</summary>
    internal static class Contexts
    {
        /// <summary>DESIGN: <c>speed = 1 + 0.02 * (depth - 1)</c>, capped at 1.6.</summary>
        public static double Speed(int depth) => Math.Min(1.6, 1 + 0.02 * (depth - 1));

        public static PatternContext AtDepth(int depth, TimingProfile timing = null) =>
            new PatternContext(Balance.WindupSeconds(depth), Speed(depth), timing ?? TimingProfile.Default, depth);

        /// <summary>Depth 1 with the default profile: the first fight of a new family.</summary>
        public static PatternContext Basic(TimingProfile timing = null) => AtDepth(1, timing);

        /// <summary>Spreads statistics over the first four biomes (depths 1 to 12).</summary>
        public static int DepthForSeed(int seed) => 1 + seed % 12;

        public static TimingProfile Profile(Action<TimingProfile> change)
        {
            var timing = TimingProfile.Default;
            change(timing);
            return timing;
        }
    }
}
