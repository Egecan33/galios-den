using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Plays the real build with the same pilots the balance tests use, so a
    /// browser playtest (<c>?autopilot=human</c>) exercises every screen.
    /// </summary>
    public sealed class Autopilot
    {
        private readonly IPilot _pilot;
        private readonly IRunPolicy _policy;

        private Autopilot(IPilot pilot, IRunPolicy policy)
        {
            _pilot = pilot;
            _policy = policy;
        }

        public static Autopilot Create(string mode, ulong seed)
        {
            switch (mode)
            {
                case "perfect": return new Autopilot(TimingPilot.Perfect(), new SensiblePolicy(4));
                case "human": return new Autopilot(TimingPilot.Human(seed), new SensiblePolicy(3));
                case "masher": return new Autopilot(new MasherPilot(), new GreedyPolicy());
                default: return null;
            }
        }

        public void OnWindup(Duel duel) => _pilot.OnWindup(duel);

        public bool ShouldTap(Duel duel) => duel.State == DuelState.WindingUp && _pilot.ShouldTap(duel);

        public bool ShouldDrinkHealth(Run run) => _policy.ShouldDrinkHealth(run);

        public bool ShouldDrinkRage(Run run) => _policy.ShouldDrinkRage(run);

        public bool ShouldDescend(Run run) => _policy.ShouldDescend(run);

        public static ulong SeedFromClock() => (ulong)System.DateTime.UtcNow.Ticks;
    }
}
