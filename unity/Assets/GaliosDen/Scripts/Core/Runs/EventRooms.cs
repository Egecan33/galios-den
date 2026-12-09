using System;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Minigames;

namespace GaliosDen.Core.Runs
{
    /// <summary>What an event room paid or cost, after the hero's gold scales and potion rules.</summary>
    public sealed class RoomResult
    {
        internal RoomResult(MinigameId room, ChallengeVerdict verdict)
        {
            Room = room;
            Judgement = verdict.Judgement;
            Score = verdict.Score;
            Hits = verdict.Hits;
        }

        public MinigameId Room { get; }

        public StrikeJudgement Judgement { get; }

        public bool Cleared => Judgement.Lands();

        public bool Perfect => Judgement == StrikeJudgement.Perfect;

        /// <summary>0 to 1: coins collected, catches made.</summary>
        public double Score { get; }

        /// <summary>Spikes that hit the hero in a Spike Run.</summary>
        public int Hits { get; }

        /// <summary>Gold carried away, after the run's gold scales.</summary>
        public int Gold { get; internal set; }

        /// <summary>Potions put in the bag (Glutton's extras are already gold).</summary>
        public int HealthPotions { get; internal set; }

        public int RagePotions { get; internal set; }

        /// <summary>Temper: attack added to both ends of the hero's roll for the rest of the run.</summary>
        public int AttackBonus { get; internal set; }

        /// <summary>HP lost: the chest's bite, the spikes, the darts.</summary>
        public int Damage { get; internal set; }
    }

    /// <summary>
    /// The prizes and penalties of the nine rooms (unity/DESIGN.md, Minigames).
    /// A verdict with <see cref="ChallengeVerdict.IncomingScale"/> 1 is a
    /// failed room: its penalty applies. Gold here is before the run's gold scales.
    /// </summary>
    public static class RoomRewards
    {
        /// <summary>Treasure Chest: gold per floor, Perfect adds a potion; a failed pick is bitten for 10% max HP.</summary>
        public const int LockpickGoldPerFloor = 40;

        public const double ChestBiteHpShare = 0.10;

        /// <summary>Trap Corridor: every coin collected is worth this share of 40 gold per floor; no hits add 20 per floor.</summary>
        public const int SpikeRunCoinGoldPerFloor = 40;

        public const int SpikeRunCleanGoldPerFloor = 20;

        /// <summary>A failed run is hit by every spike for 8% of max HP.</summary>
        public const double SpikeHitHpShare = 0.08;

        /// <summary>Rune Door: gold per floor, Perfect adds a rage potion.</summary>
        public const int RuneDoorGoldPerFloor = 60;

        /// <summary>Alchemist's Table: health potions for Perfect and Good.</summary>
        public const int BrewPerfectPotions = 2;

        public const int BrewGoodPotions = 1;

        /// <summary>Rat Hole: gold per floor for all five catches; Good pays the share caught.</summary>
        public const int RatChaseGoldPerFloor = 80;

        /// <summary>Forge Anvil: attack for the rest of the run.</summary>
        public const int TemperPerfectAttack = 6;

        public const int TemperGoodAttack = 3;

        /// <summary>Gambler's Table: gold per floor for all three rounds found, and for two.</summary>
        public const int SkullCupsPerfectGoldPerFloor = 80;

        public const int SkullCupsGoodGoldPerFloor = 40;

        /// <summary>Sunken Chest: a whetstone's worth of attack for the run; a clean haul also brings up a health potion.</summary>
        public const int ChainHaulPerfectAttack = 3;

        public const int ChainHaulGoodAttack = 1;
        public const int ChainHaulPerfectPotions = 1;

        /// <summary>Dart Gallery: gold per floor, Perfect adds a rage potion; a failed gallery charges 4% of max HP for every dart that landed.</summary>
        public const int DartHallGoldPerFloor = 50;

        public const double DartHitHpShare = 0.04;

        /// <summary>The room's prizes in raw numbers: gold before scales, potions before the hero's rules.</summary>
        public static RoomResult For(MinigameId room, ChallengeVerdict verdict, int floor, int maxHp)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            var result = new RoomResult(room, verdict);
            bool perfect = verdict.Judgement == StrikeJudgement.Perfect;
            bool failed = !verdict.Landed;
            switch (room)
            {
                case MinigameId.Lockpick:
                    if (failed) result.Damage = Share(maxHp, ChestBiteHpShare);
                    else
                    {
                        result.Gold = LockpickGoldPerFloor * floor;
                        result.HealthPotions = perfect ? 1 : 0;
                    }

                    break;
                case MinigameId.SpikeRun:
                    result.Gold = (int)Math.Round(SpikeRunCoinGoldPerFloor * floor * verdict.Score, MidpointRounding.AwayFromZero);
                    if (perfect) result.Gold += SpikeRunCleanGoldPerFloor * floor;
                    if (failed) result.Damage = Math.Max(1, verdict.Hits) * Share(maxHp, SpikeHitHpShare);
                    break;
                case MinigameId.RuneDoor:
                    if (!failed)
                    {
                        result.Gold = RuneDoorGoldPerFloor * floor;
                        result.RagePotions = perfect ? 1 : 0;
                    }

                    break;
                case MinigameId.Brew:
                    result.HealthPotions = perfect ? BrewPerfectPotions : failed ? 0 : BrewGoodPotions;
                    break;
                case MinigameId.RatChase:
                    if (!failed) result.Gold = perfect ? RatChaseGoldPerFloor * floor : (int)Math.Round(RatChaseGoldPerFloor * floor * verdict.Score, MidpointRounding.AwayFromZero);
                    break;
                case MinigameId.Temper:
                    result.AttackBonus = perfect ? TemperPerfectAttack : failed ? 0 : TemperGoodAttack;
                    break;
                case MinigameId.SkullCups:
                    if (!failed) result.Gold = (perfect ? SkullCupsPerfectGoldPerFloor : SkullCupsGoodGoldPerFloor) * floor;
                    break;
                case MinigameId.ChainHaul:
                    if (!failed)
                    {
                        result.AttackBonus = perfect ? ChainHaulPerfectAttack : ChainHaulGoodAttack;
                        result.HealthPotions = perfect ? ChainHaulPerfectPotions : 0;
                    }

                    break;
                case MinigameId.DartHall:
                    if (failed) result.Damage = Math.Max(1, verdict.Hits) * Share(maxHp, DartHitHpShare);
                    else
                    {
                        result.Gold = DartHallGoldPerFloor * floor;
                        result.RagePotions = perfect ? 1 : 0;
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(room), room, null);
            }

            return result;
        }

        /// <summary>
        /// The room's stakes in this floor's numbers, one short line for the HUD before the minigame starts:
        /// what Perfect and Good pay and what a failure costs (gold before the hero's scales).
        /// </summary>
        public static string Stakes(MinigameId room, int floor, int maxHp)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            switch (room)
            {
                case MinigameId.Lockpick:
                    int chest = LockpickGoldPerFloor * floor;
                    return $"Perfect: {chest} gold and a potion. Good: {chest} gold. Fail: -{Share(maxHp, ChestBiteHpShare)} HP";
                case MinigameId.SpikeRun:
                    return $"Coins: up to {SpikeRunCoinGoldPerFloor * floor} gold, +{SpikeRunCleanGoldPerFloor * floor} with no hits. Each spike: -{Share(maxHp, SpikeHitHpShare)} HP";
                case MinigameId.RuneDoor:
                    int door = RuneDoorGoldPerFloor * floor;
                    return $"Perfect: {door} gold and a rage potion. Good: {door} gold. Fail: nothing";
                case MinigameId.Brew:
                    return $"Perfect: {BrewPerfectPotions} health potions. Good: {BrewGoodPotions}. Fail: nothing";
                case MinigameId.RatChase:
                    return $"All five: {RatChaseGoldPerFloor * floor} gold. Fewer: a share. Fail: nothing";
                case MinigameId.Temper:
                    return $"Perfect: +{TemperPerfectAttack} attack. Good: +{TemperGoodAttack} attack. Fail: nothing";
                case MinigameId.SkullCups:
                    return $"Perfect: {SkullCupsPerfectGoldPerFloor * floor} gold. Good: {SkullCupsGoodGoldPerFloor * floor} gold. Fail: nothing";
                case MinigameId.ChainHaul:
                    return $"Perfect: +{ChainHaulPerfectAttack} attack and a potion. Good: +{ChainHaulGoodAttack} attack. Fail: nothing";
                case MinigameId.DartHall:
                    int gallery = DartHallGoldPerFloor * floor;
                    return $"Perfect: {gallery} gold, rage potion. Good: {gallery} gold. Fail: -{Share(maxHp, DartHitHpShare)} HP a dart";
                default:
                    throw new ArgumentOutOfRangeException(nameof(room), room, null);
            }
        }

        private static int Share(int maxHp, double share) => Math.Max(1, (int)Math.Round(maxHp * share, MidpointRounding.AwayFromZero));
    }

    /// <summary>An event room the run has reached: its minigame, built when the hero walks in.</summary>
    public sealed class EventRoom
    {
        internal EventRoom(MinigameId id, int floor, int slot)
        {
            Id = id;
            Floor = floor;
            Slot = slot;
        }

        public MinigameId Id { get; }

        public int Floor { get; }

        public int Slot { get; }

        public MinigameInfo Info => MinigameCatalog.Info(Id);

        /// <summary>The minigame, once <see cref="Run.OpenRoom"/> built it.</summary>
        public Challenge Challenge { get; internal set; }

        /// <summary>What the room paid; null until <see cref="Run.ResolveRoom"/>.</summary>
        public RoomResult Result { get; internal set; }
    }
}
