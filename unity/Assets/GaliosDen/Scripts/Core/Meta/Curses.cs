using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Core.Meta
{
    /// <summary>The eight Den Curses; see unity/DESIGN.md.</summary>
    public enum CurseId
    {
        SwiftFoes,
        IronHides,
        HeavyHands,
        DryFlasks,
        Fog,
        LeanTimes,
        NoRest,
        RestlessDead,
    }

    /// <summary>
    /// One curse: what it does to the den, what it does to the hero, and the
    /// gold it pays for the trouble. The hero side is a <see cref="HeroModifier"/>,
    /// folded like a gene; the den side is plain numbers for the run.
    /// </summary>
    public sealed class CurseInfo
    {
        internal CurseInfo(CurseId id, string name, string effectText, int goldBonusPercent, HeroModifier heroEffects = null,
            double enemyHpScale = 1, double enemyDamageScale = 1, double attackSpeedScale = 1, bool noEvents = false, int bossStartPhase = 1)
        {
            Id = id;
            Name = name;
            EffectText = effectText;
            GoldBonusPercent = goldBonusPercent;
            var effects = (heroEffects ?? HeroModifier.None).Clone();
            effects.RunGoldPercent += goldBonusPercent;
            HeroEffects = effects;
            EnemyHpScale = enemyHpScale;
            EnemyDamageScale = enemyDamageScale;
            AttackSpeedScale = attackSpeedScale;
            NoEvents = noEvents;
            BossStartPhase = bossStartPhase;
        }

        public CurseId Id { get; }

        public string Name { get; }

        public string EffectText { get; }

        /// <summary>Extra gold for every run played under this curse, in percent.</summary>
        public int GoldBonusPercent { get; }

        /// <summary>The curse's effect on the hero, gold bonus included.</summary>
        public HeroModifier HeroEffects { get; }

        public double EnemyHpScale { get; }

        public double EnemyDamageScale { get; }

        /// <summary>Tempo of every attack; above 1 is faster.</summary>
        public double AttackSpeedScale { get; }

        public bool NoEvents { get; }

        public int BossStartPhase { get; }
    }

    public static class CurseCatalog
    {
        private static readonly CurseInfo[] Curses =
        {
            new CurseInfo(CurseId.SwiftFoes, "Swift Foes", "Attacks 15% faster", 20, attackSpeedScale: 1.15),
            new CurseInfo(CurseId.IronHides, "Iron Hides", "Enemy HP +25%", 20, enemyHpScale: 1.25),
            new CurseInfo(CurseId.HeavyHands, "Heavy Hands", "Enemy damage +25%", 20, enemyDamageScale: 1.25),
            new CurseInfo(CurseId.DryFlasks, "Dry Flasks", "Potions heal 30% less", 15, new HeroModifier { PotionHealScale = 0.7 }),
            new CurseInfo(CurseId.Fog, "Fog", "Every ring fades halfway", 25, new HeroModifier { FadeRings = true }),
            new CurseInfo(CurseId.LeanTimes, "Lean Times", "Potion drop chance halved", 15, new HeroModifier { PotionDropScale = 0.5 }),
            new CurseInfo(CurseId.NoRest, "No Rest", "No event rooms", 10, noEvents: true),
            new CurseInfo(CurseId.RestlessDead, "Restless Dead", "Bosses start in their second phase", 30, bossStartPhase: 2),
        };

        public static IReadOnlyList<CurseInfo> All => Curses;

        public static CurseInfo Get(CurseId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Curses.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Curses[index];
        }
    }

    /// <summary>
    /// Which curses the family plays under. They unlock once the Shade
    /// Knight has fallen, and each one is opted into.
    /// </summary>
    public sealed class Curses
    {
        private readonly HashSet<CurseId> _active = new HashSet<CurseId>();

        public bool Unlocked { get; private set; }

        /// <summary>Active curses in catalog order.</summary>
        public IReadOnlyList<CurseId> Active
        {
            get
            {
                var active = new List<CurseId>();
                foreach (var info in CurseCatalog.All)
                {
                    if (_active.Contains(info.Id)) active.Add(info.Id);
                }

                return active;
            }
        }

        public bool IsActive(CurseId id) => _active.Contains(id);

        /// <summary>The gold bonus of the active curses, added up.</summary>
        public int TotalGoldBonusPercent
        {
            get
            {
                int total = 0;
                foreach (var id in _active) total += CurseCatalog.Get(id).GoldBonusPercent;
                return total;
            }
        }

        /// <summary>Opens the curses. Returns false when they already were.</summary>
        public bool Unlock()
        {
            if (Unlocked) return false;
            Unlocked = true;
            return true;
        }

        /// <summary>Turns a curse on or off. Returns false, changing nothing, while curses are locked.</summary>
        public bool SetActive(CurseId id, bool active)
        {
            CurseCatalog.Get(id);
            if (!Unlocked) return false;
            if (active) _active.Add(id);
            else _active.Remove(id);
            return true;
        }
    }
}
