using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// Plays any <see cref="Challenge"/> the way a bot of a given skill would:
    /// it asks the challenge for its <see cref="Challenge.PlanSolution"/> and
    /// feeds the planned actions through the real Advance and Handle path,
    /// each one at its planned time, with frames no longer than
    /// <see cref="Step"/> between them. The same pilot plays patterns, the
    /// slash chain, the stagger and the minigames.
    /// </summary>
    public sealed class ChallengePilot
    {
        /// <summary>The longest frame between two actions: a 60 fps device.</summary>
        public const double Step = 1.0 / 60;

        /// <summary>No challenge lasts this long; reaching it means one never finishes.</summary>
        public const double GiveUpSeconds = 60;

        private const double Epsilon = 1e-9;

        private readonly IRandom _random;
        private readonly List<ScheduledAction> _plan = new List<ScheduledAction>();

        public ChallengePilot(PilotSkill skill, IRandom random)
        {
            Skill = skill;
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public PilotSkill Skill { get; }

        /// <summary>Plays the challenge to its end; returns its verdicts.</summary>
        public IReadOnlyList<ChallengeVerdict> Play(Challenge challenge)
        {
            if (challenge == null) throw new ArgumentNullException(nameof(challenge));
            _plan.Clear();
            _plan.AddRange(challenge.PlanSolution(Skill, _random));
            SortStable(_plan);

            int next = 0;
            Deliver(challenge, ref next);
            while (!challenge.IsDone)
            {
                if (challenge.Elapsed > GiveUpSeconds) throw new InvalidOperationException($"{challenge.GetType().Name} never finished.");
                double target = challenge.Elapsed + Step;
                if (next < _plan.Count && _plan[next].At < target) target = Math.Max(challenge.Elapsed, _plan[next].At);
                double dt = target - challenge.Elapsed;
                if (dt > Epsilon) challenge.Advance(dt);
                Deliver(challenge, ref next);
            }

            return challenge.Verdicts;
        }

        private void Deliver(Challenge challenge, ref int next)
        {
            while (next < _plan.Count && _plan[next].At <= challenge.Elapsed + Epsilon)
            {
                challenge.Handle(_plan[next].Action);
                next++;
            }
        }

        /// <summary>Insertion sort by time: plans are short and nearly sorted, and ties keep their order (press before release).</summary>
        private static void SortStable(List<ScheduledAction> plan)
        {
            for (int i = 1; i < plan.Count; i++)
            {
                var item = plan[i];
                int j = i - 1;
                while (j >= 0 && plan[j].At > item.At)
                {
                    plan[j + 1] = plan[j];
                    j--;
                }

                plan[j + 1] = item;
            }
        }
    }
}
