using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Simulation
{
    /// <summary>A scripted player: decides, frame by frame, whether to tap.</summary>
    public interface IPilot
    {
        /// <summary>Called when a new windup starts.</summary>
        void OnWindup(Duel duel);

        /// <summary>Called every step while the duel is winding up.</summary>
        bool ShouldTap(Duel duel);
    }

    /// <summary>Never touches the screen. It must lose, or the game asks nothing.</summary>
    public sealed class IdlePilot : IPilot
    {
        public void OnWindup(Duel duel)
        {
        }

        public bool ShouldTap(Duel duel) => false;
    }

    /// <summary>Taps the moment each windup starts: the classic button masher.</summary>
    public sealed class MasherPilot : IPilot
    {
        public void OnWindup(Duel duel)
        {
        }

        public bool ShouldTap(Duel duel) => true;
    }

    /// <summary>
    /// Plays the right way but like a human: it aims at the impact with a
    /// personal error. Error 0 gives a frame-perfect bot.
    /// </summary>
    public sealed class TimingPilot : IPilot
    {
        private readonly IRandom _random;
        private readonly double _bias;
        private readonly double _spread;
        private double _aim;

        /// <param name="bias">Average offset from the impact in seconds (negative is early).</param>
        /// <param name="spread">Half-width of the uniform error around the bias.</param>
        public TimingPilot(IRandom random, double bias = 0, double spread = 0)
        {
            _random = random;
            _bias = bias;
            _spread = spread;
        }

        public static TimingPilot Perfect() => new TimingPilot(new SeededRandom(0));

        /// <summary>A decent casual player: a little late on average, about +-130 ms of error.</summary>
        public static TimingPilot Human(ulong seed) => new TimingPilot(new SeededRandom(seed), 0.02, 0.13);

        public void OnWindup(Duel duel)
        {
            _aim = _bias + (_random.NextDouble() * 2 - 1) * _spread;
        }

        public bool ShouldTap(Duel duel) => -duel.TimeToImpact >= _aim;
    }

    /// <summary>When to drink, when to leave.</summary>
    public interface IRunPolicy
    {
        bool ShouldDrinkHealth(Run run);

        bool ShouldDrinkRage(Run run);

        bool ShouldDescend(Run run);
    }

    /// <summary>Drinks below 45% HP, rages at bosses, leaves after a target floor or when hurt.</summary>
    public sealed class SensiblePolicy : IRunPolicy
    {
        private readonly int _targetFloor;

        public SensiblePolicy(int targetFloor = 3)
        {
            _targetFloor = targetFloor;
        }

        public bool ShouldDrinkHealth(Run run) => run.Hero.HpFraction < 0.45f && run.Hero.HealthPotions > 0;

        public bool ShouldDrinkRage(Run run) =>
            run.Current != null && run.Current.IsBoss && !run.Hero.IsRaging && run.Hero.RagePotions > 0;

        public bool ShouldDescend(Run run) => run.Floor < _targetFloor && run.Hero.HpFraction >= 0.3f;
    }

    /// <summary>Never leaves and never drinks: shows how far raw play goes.</summary>
    public sealed class GreedyPolicy : IRunPolicy
    {
        public bool ShouldDrinkHealth(Run run) => false;

        public bool ShouldDrinkRage(Run run) => false;

        public bool ShouldDescend(Run run) => true;
    }
}
