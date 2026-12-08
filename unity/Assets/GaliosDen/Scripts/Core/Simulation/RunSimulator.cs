using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Simulation
{
    /// <summary>
    /// Plays whole runs headless with a fixed time step. Used by the balance
    /// tests and by the in-game autopilot that the browser playtest can switch on.
    /// </summary>
    public static class RunSimulator
    {
        public const double Step = 1.0 / 60.0;

        public static RunResult Play(ulong seed, IPilot pilot, IRunPolicy policy, HeroLoadout? loadout = null, double maxSeconds = 1800)
        {
            if (pilot == null) throw new ArgumentNullException(nameof(pilot));
            if (policy == null) throw new ArgumentNullException(nameof(policy));

            var run = new Run(loadout ?? HeroLoadout.Default, new SeededRandom(seed));
            var duel = new Duel(run);
            duel.WindupStarted += _ => pilot.OnWindup(duel);
            run.Start();

            double clock = 0;
            while (!run.IsOver)
            {
                if (clock > maxSeconds)
                {
                    throw new InvalidOperationException($"Seed {seed} did not finish within {maxSeconds} s.");
                }

                switch (run.Phase)
                {
                    case RunPhase.EnemyDefeated:
                        run.NextEncounter();
                        continue;
                    case RunPhase.FloorCleared:
                        if (policy.ShouldDescend(run)) run.Descend();
                        else run.Escape();
                        continue;
                }

                if (policy.ShouldDrinkHealth(run)) run.DrinkHealthPotion();
                if (policy.ShouldDrinkRage(run)) run.DrinkRagePotion();

                duel.Advance(Step);
                clock += Step;
                if (duel.State == DuelState.WindingUp && pilot.ShouldTap(duel))
                {
                    duel.Tap();
                }
            }

            return run.Result;
        }
    }
}
