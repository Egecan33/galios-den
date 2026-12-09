using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Minigames
{
    /// <summary>
    /// The nine event-room minigames; see unity/DESIGN.md. Saves keep these
    /// by name and the catalog lists them in this order, so new rooms go at the end.
    /// </summary>
    public enum MinigameId
    {
        Lockpick,
        SpikeRun,
        RuneDoor,
        Brew,
        RatChase,
        Temper,
        SkullCups,
        DartHall,
        ChainHaul,
    }

    public sealed class MinigameContext
    {
        public MinigameContext(int floor, double speed, TimingProfile timing)
        {
            if (speed <= 0) throw new ArgumentOutOfRangeException(nameof(speed));
            Floor = Math.Max(1, floor);
            Speed = speed;
            Timing = timing ?? throw new ArgumentNullException(nameof(timing));
        }

        public int Floor { get; }

        /// <summary>Tempo multiplier, as for patterns. Above 1 is faster.</summary>
        public double Speed { get; }

        public TimingProfile Timing { get; }

        public static MinigameContext Basic(int floor = 1) => new MinigameContext(floor, 1, TimingProfile.Default);
    }

    /// <summary>Builds the runtime challenge for a minigame. Each minigame ends in exactly one verdict.</summary>
    public static class MinigameFactory
    {
        public static Challenge Create(MinigameId id, MinigameContext context, IRandom random)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (random == null) throw new ArgumentNullException(nameof(random));
            switch (id)
            {
                case MinigameId.Lockpick: return new Lockpick(context, random);
                case MinigameId.SpikeRun: return new SpikeRun(context, random);
                case MinigameId.RuneDoor: return new RuneDoor(context, random);
                case MinigameId.Brew: return new Brew(context, random);
                case MinigameId.RatChase: return new RatChase(context, random);
                case MinigameId.Temper: return new Temper(context);
                case MinigameId.SkullCups: return new SkullCups(context, random);
                case MinigameId.ChainHaul: return new ChainHaul(context, random);
                case MinigameId.DartHall: return new DartHall(context, random);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }
    }
}
