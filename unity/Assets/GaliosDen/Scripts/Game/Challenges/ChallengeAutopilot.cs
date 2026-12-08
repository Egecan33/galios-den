using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Plays a challenge the way the balance tests do, but through the
    /// screen: it asks the challenge for its <see cref="Challenge.PlanSolution"/>
    /// and hands each scheduled action to the gesture input at its exact
    /// time, so the views animate (ripples, trails, the ghost finger) just as
    /// they would under a person's thumb.
    /// </summary>
    public sealed class ChallengeAutopilot
    {
        private IReadOnlyList<ScheduledAction> _plan;
        private int _next;

        public bool Active => _plan != null;

        public int Remaining => _plan == null ? 0 : _plan.Count - _next;

        public void Begin(Challenge challenge, PilotSkill skill, IRandom random)
        {
            _plan = challenge.PlanSolution(skill, random ?? new SeededRandom((ulong)System.DateTime.UtcNow.Ticks));
            _next = 0;
        }

        public void Stop()
        {
            _plan = null;
            _next = 0;
        }

        /// <summary>The next action due at or before <paramref name="time"/>, in plan order.</summary>
        public bool Due(double time, out ScheduledAction action)
        {
            if (_plan != null && _next < _plan.Count && _plan[_next].At <= time + 1e-9)
            {
                action = _plan[_next++];
                return true;
            }

            action = default;
            return false;
        }

        /// <summary>When the next action is due; infinity when the plan is spent.</summary>
        public double NextAt => _plan != null && _next < _plan.Count ? _plan[_next].At : double.PositiveInfinity;
    }
}
