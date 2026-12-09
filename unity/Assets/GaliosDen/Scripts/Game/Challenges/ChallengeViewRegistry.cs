using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Challenges.Views;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Which view draws which challenge. Every pattern and minigame in Core
    /// has one; anything else falls back to <see cref="GenericChallengeView"/>
    /// (a timer and the input icon), so a new challenge is playable on
    /// screen before it gets its own art.
    /// </summary>
    public static class ChallengeViewRegistry
    {
        private static readonly Dictionary<Type, Func<ChallengeView>> Factories = new Dictionary<Type, Func<ChallengeView>>
        {
            { typeof(RingStrike), () => new RingStrikeView() },
            { typeof(ChargeAttack), () => new ChargeView() },
            { typeof(SweepAttack), () => new SweepView() },
            { typeof(FlurryAttack), () => new FlurryView() },
            { typeof(GrappleAttack), () => new GrappleView() },
            { typeof(BombAttack), () => new BombView() },
            { typeof(WeakSpotAttack), () => new WeakSpotView() },
            { typeof(SigilAttack), () => new SigilView() },
            { typeof(ChantAttack), () => new ChantView() },
            { typeof(VolleyAttack), () => new VolleyView() },
            { typeof(AttackChain), () => new SlashChainView() },
            { typeof(Stagger), () => new StaggerView() },
            { typeof(Lockpick), () => new LockpickView() },
            { typeof(SpikeRun), () => new SpikeRunView() },
            { typeof(RuneDoor), () => new RuneDoorView() },
            { typeof(Brew), () => new BrewView() },
            { typeof(RatChase), () => new RatChaseView() },
            { typeof(Temper), () => new TemperView() },
            { typeof(SkullCups), () => new SkullCupsView() },
            { typeof(DartHall), () => new DartHallView() },
            { typeof(ChainHaul), () => new ChainHaulView() },
        };

        /// <summary>Draws <typeparamref name="T"/> with views from <paramref name="factory"/> (replaces any earlier one).</summary>
        public static void Register<T>(Func<ChallengeView> factory) where T : Challenge => Factories[typeof(T)] = factory;

        public static bool HasView(Type challengeType) => challengeType != null && Factories.ContainsKey(challengeType);

        internal static ChallengeView Create(Challenge challenge) =>
            Factories.TryGetValue(challenge.GetType(), out var factory) ? factory() : new GenericChallengeView();
    }
}
