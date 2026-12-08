using System;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Runs
{
    /// <summary>One fight: which enemy, where in the run.</summary>
    public sealed class Encounter
    {
        public Encounter(int floor, int slot, int depth, Enemy enemy)
        {
            Floor = floor;
            Slot = slot;
            Depth = depth;
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
        }

        public int Floor { get; }

        /// <summary>1-based position on the floor, up to <see cref="Balance.FloorSize"/>.</summary>
        public int Slot { get; }

        public int Depth { get; }

        public Enemy Enemy { get; }

        public bool IsBoss => Enemy.IsBoss;

        public bool IsLastOnFloor => Slot == Balance.FloorSize;
    }

    /// <summary>Picks who fills a slot. The only place encounter odds live.</summary>
    public static class EncounterFactory
    {
        public static Enemy CreateEnemy(int floor, int slot, int depth, int servantsMet, IRandom random)
        {
            if (Balance.IsBossSlot(floor, slot))
            {
                return Boss.Create(Balance.BossFor(floor), floor, depth, servantsMet);
            }

            if (floor >= 2)
            {
                int roll = random.Range(1, 100);
                if (roll <= Balance.MonkEncounterPercent)
                {
                    return new OneHitMonk(floor, depth);
                }

                if (roll <= Balance.MonkEncounterPercent + Balance.ServantEncounterPercent)
                {
                    return new StandardEnemy(EnemyCatalog.Servant, floor, depth, random);
                }
            }

            var commons = EnemyCatalog.Commons;
            var definition = commons[random.Range(0, commons.Count - 1)];
            return new StandardEnemy(definition, floor, depth, random);
        }
    }
}
