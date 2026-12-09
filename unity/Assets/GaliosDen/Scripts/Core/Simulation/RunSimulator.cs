using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Simulation
{
    /// <summary>One fight as the simulator saw it, for the enemy tables.</summary>
    public sealed class EncounterLog
    {
        internal EncounterLog(Encounter encounter)
        {
            Encounter = encounter;
        }

        public Encounter Encounter { get; }

        public string EnemyId => Encounter.Enemy.Definition.Id;

        public EnemyKind Kind => Encounter.Enemy.Kind;

        public BiomeId Biome => BiomeCatalog.BiomeFor(Encounter.Floor);

        public bool IsBoss => Encounter.IsBoss;

        public bool IsElite => Encounter.IsElite;

        public int Exchanges => Encounter.Exchanges;

        public int DamageToHero => Encounter.DamageToHero;

        /// <summary>The enemy fell (not walked past, not the hero's grave).</summary>
        public bool Won => Encounter.Enemy.IsDead;
    }

    /// <summary>A whole simulated run: where it ended, what it earned, how it was played.</summary>
    public sealed class SimulatedRun
    {
        internal SimulatedRun(Run run, double seconds, List<EncounterLog> encounters, string killerId)
        {
            Report = run.Report;
            Outcome = run.Result.Outcome;
            Floor = run.Floor;
            StartFloor = run.Setup?.StartFloor ?? 1;
            Seconds = seconds;
            Encounters = encounters;
            KillerId = killerId;
            Hero = run.Hero;
            EventGold = run.EventGold;
        }

        /// <summary>Gold den events paid in the den, less what they took.</summary>
        public int EventGold { get; }

        public RunReport Report { get; }

        public RunStats Stats => Report.Stats;

        public RunOutcome Outcome { get; }

        public bool Escaped => Outcome == RunOutcome.Escaped;

        /// <summary>The floor the run ended on.</summary>
        public int Floor { get; }

        public int StartFloor { get; }

        /// <summary>The deepest floor cleared: the floor of an escape, the one above a fall.</summary>
        public int DeepestCleared => Escaped ? Floor : Floor - 1;

        public int GoldCarried => Report.GoldCarried;

        /// <summary>Gold that reaches the wallet before the vault: all of it on an escape, none on a fall.</summary>
        public int GoldBanked => Escaped ? Report.GoldCarried : 0;

        /// <summary>Estimated wall time: challenge time, lead-ins, walking, banners and rooms.</summary>
        public double Seconds { get; }

        /// <summary>Id of whoever ended a fall (an enemy id, or the room's minigame); null on an escape.</summary>
        public string KillerId { get; }

        public Hero Hero { get; }

        public IReadOnlyList<EncounterLog> Encounters { get; }

        public bool Beat(BossId boss) => Stats.BossesDefeated.Contains(boss);
    }

    /// <summary>
    /// Plays whole runs headless. <see cref="Simulate"/> plays the Bloodline
    /// den through the duel's step API with a <see cref="ChallengePilot"/> and
    /// a <see cref="BotPolicy"/>: the balance tests and reports use it.
    /// <see cref="Play"/> is the first edition's tap-only run, kept for the
    /// in-game autopilot until the game moves to the step API.
    /// </summary>
    public static class RunSimulator
    {
        public const double Step = 1.0 / 60.0;

        /// <summary>A fight's walk-in and quote.</summary>
        public const double EncounterSeconds = 2.5;

        /// <summary>Banners and the result card of an event room.</summary>
        public const double RoomSeconds = 4;

        /// <summary>Walking to the stairs and the gate's choice.</summary>
        public const double GateSeconds = 4;

        /// <summary>Reading a den event's card and picking a choice.</summary>
        public const double EventSeconds = 5;

        /// <summary>A boss's entrance and each of its phase banners.</summary>
        public const double BossBannerSeconds = 3;

        /// <summary>Simulated seconds after which a run is abandoned as stuck.</summary>
        public const double StuckSeconds = 4 * 3600;

        /// <summary>
        /// Plays one Bloodline-era run to its end. <paramref name="watch"/>, if
        /// given, sees the run and its duel before the run starts, so tests and
        /// reports can listen to their events.
        /// </summary>
        public static SimulatedRun Simulate(RunSetup setup, PilotSkill skill, BotPolicy policy, ulong pilotSeed, bool logEncounters = false, Action<Run, Duel> watch = null)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (policy == null) throw new ArgumentNullException(nameof(policy));

            var run = new Run(setup);
            var duel = new Duel(run);
            var pilot = new ChallengePilot(skill, new SeededRandom(pilotSeed));
            var logs = logEncounters ? new List<EncounterLog>() : null;
            double overhead = 0;
            bool gatekeyUsed = false;
            int phaseBanners = 0;
            run.EncounterStarted += e =>
            {
                logs?.Add(new EncounterLog(e));
                overhead += EncounterSeconds + (e.IsBoss ? BossBannerSeconds : 0);
            };
            duel.EventRaised += e =>
            {
                if (e.Kind == DuelEventKind.PhaseChanged) phaseBanners++;
            };
            watch?.Invoke(run, duel);

            run.Start();
            while (!run.IsOver)
            {
                if (run.Stats.Seconds > StuckSeconds) throw new InvalidOperationException($"Run {setup.Seed} is stuck on floor {run.Floor}: {run.Current?.Enemy.Definition.Id} at {run.Current?.Enemy.Hp}/{run.Current?.Enemy.MaxHp} HP after {run.Current?.Exchanges} exchanges.");
                switch (run.Phase)
                {
                    case RunPhase.Fighting:
                        if (Decide(run, duel, policy, ref gatekeyUsed)) continue;
                        var step = duel.NextChallenge();
                        if (step == null) throw new InvalidOperationException("The duel has no step during a fight.");
                        pilot.Play(step.Challenge);
                        duel.Complete();
                        break;
                    case RunPhase.EventRoom:
                        var room = run.OpenRoom();
                        var verdicts = pilot.Play(room);
                        run.ResolveRoom(verdicts[0]);
                        overhead += RoomSeconds;
                        break;
                    case RunPhase.EnemyDefeated:
                    case RunPhase.RoomCleared:
                        run.NextEncounter();
                        break;
                    case RunPhase.Crossroads:
                        run.Choose(DenEventBot.Choose(run, skill, policy));
                        overhead += EventSeconds;
                        break;
                    case RunPhase.FloorCleared:
                        overhead += GateSeconds;
                        AtGate(run, policy);
                        break;
                    default:
                        throw new InvalidOperationException($"Unexpected phase {run.Phase}.");
                }
            }

            string killer = null;
            if (run.Result.Outcome == RunOutcome.Fallen)
            {
                killer = run.Phase == RunPhase.Fallen && run.CurrentRoom != null && run.CurrentRoom.Result != null && run.CurrentRoom.Result.Damage > 0 && run.Report.KillerName == run.CurrentRoom.Info.RoomName
                    ? "room:" + run.CurrentRoom.Id
                    : run.Current?.Enemy.Definition.Id;
            }

            double seconds = run.Stats.Seconds + overhead + phaseBanners * BossBannerSeconds;
            return new SimulatedRun(run, seconds, logs, killer);
        }

        /// <summary>The bot's choices between challenges. Returns true when it acted instead of playing a step.</summary>
        internal static bool Decide(Run run, Duel duel, BotPolicy policy, ref bool gatekeyUsed)
        {
            var hero = run.Hero;
            var encounter = run.Current;
            if (hero.HpShare < policy.DrinkThreshold(hero.HealthPotions) && hero.HealthPotions > 0 && run.DrinkHealthPotion().Accepted) return true;

            if (run.CanBargain && hero.HpShare < policy.BargainBelowHp)
            {
                run.Bargain();
                return true;
            }

            if (policy.GatekeyOnElites && !gatekeyUsed && encounter.IsElite && run.CanUseGatekey)
            {
                gatekeyUsed = true;
                run.UseGatekey();
                return true;
            }

            if (policy.RagesAtBosses && (encounter.IsBoss || encounter.IsElite) && !hero.IsRaging && hero.RagePotions > 0
                && duel.Turn == DuelTurn.Hero && run.DrinkRagePotion().Accepted)
            {
                return true;
            }

            if (policy.UsesAbility && duel.CanUseAbility && AbilityHelps(hero))
            {
                duel.UseAbility();
                return true;
            }

            return false;
        }

        /// <summary>The Alchemist brews only while the satchel is short; otherwise the chain is worth more.</summary>
        public const int TransmuteBelowPotions = 3;

        /// <summary>A sensible player does not re-arm what is still armed.</summary>
        private static bool AbilityHelps(Hero hero)
        {
            switch (hero.Profile.Ability)
            {
                case AbilityId.Bulwark: return hero.BulwarkBlocks == 0;
                case AbilityId.Riposte: return !hero.RiposteReady;
                case AbilityId.Lullaby: return hero.LullabyAttacks == 0;
                case AbilityId.Transmute: return hero.HealthPotions < TransmuteBelowPotions;
                default: return true;
            }
        }

        private static void AtGate(Run run, BotPolicy policy)
        {
            TopUp(run, policy);
            if (LeavesAtGate(run, policy)) run.Escape();
            else run.Descend();
        }

        /// <summary>The bot drinks at the gate while under its top-up line.</summary>
        internal static void TopUp(Run run, BotPolicy policy)
        {
            var hero = run.Hero;
            while (hero.HpShare < policy.TopUpBelowHp && hero.HealthPotions > 0)
            {
                if (!run.DrinkHealthPotion().Accepted) break;
            }
        }

        /// <summary>The bot's choice at the gate: true to escape, false for the stairs.</summary>
        internal static bool LeavesAtGate(Run run, BotPolicy policy)
        {
            var hero = run.Hero;

            // Under the Sealed Gate pact the gate after a boss stays shut, so the bot leaves at the next one.
            bool afterBoss = Balance.IsBossFloor(run.Floor)
                || (Meta.PactRules.GateSealedAfterBoss(run.Pact) && run.Floor > 1 && Balance.IsBossFloor(run.Floor - 1));
            return run.CanEscape && (
                run.Floor >= policy.TargetFloor
                || hero.HpShare < policy.EscapeBelowHp
                || (policy.EscapeAfterBossWithGold > 0 && afterBoss && run.Gold >= policy.EscapeAfterBossWithGold));
        }

        // ---------- The first edition's tap-only run ----------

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
