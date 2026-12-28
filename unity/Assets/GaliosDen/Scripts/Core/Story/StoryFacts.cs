using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Story
{
    /// <summary>How well Gabalio knows the house. It only ever goes one way.</summary>
    public enum GateStanding
    {
        /// <summary>One more person in a long shift.</summary>
        Bored,

        /// <summary>He knows the nose and the footsteps.</summary>
        Known,

        /// <summary>He thinks about them when nobody is there.</summary>
        Regarded,

        /// <summary>He hopes it is one of them.</summary>
        Honoured,

        /// <summary>After the true end: family.</summary>
        Cousin,
    }

    /// <summary>
    /// What a warden knows when they open their mouth: read from the family's
    /// save and the run so far, never from the run's dice. A guest (the Daily
    /// Den's hero, say) is nobody's kin, so nothing about a house is known.
    /// </summary>
    public sealed class StoryFacts
    {
        /// <summary>Meetings and lost fights together that move Gabalio on to the next standing.</summary>
        public const int KnownFrom = 5, RegardedFrom = 14, HonouredFrom = 34;

        /// <summary>How many times the family has met this speaker before now.</summary>
        public int Met { get; set; }

        /// <summary>How many of the house have stood in front of them, the current heir too.</summary>
        public int HouseMet { get; set; }

        /// <summary>How many of the house went down before the current heir.</summary>
        public int HouseDown { get; set; }

        /// <summary>How many times the house has beaten them.</summary>
        public int Beaten { get; set; }

        /// <summary>Beaten already in this very descent, further up.</summary>
        public bool BeatenThisRun { get; set; }

        /// <summary>How many of the house fell to them.</summary>
        public int Taken { get; set; }

        /// <summary>The last of the house to fall to them; for a shade, the shade.</summary>
        public string KinName { get; set; } = string.Empty;

        /// <summary>Years since that fall.</summary>
        public int YearsSince { get; set; }

        /// <summary>That one was alive in the current heir's lifetime.</summary>
        public bool KnewKin { get; set; }

        /// <summary>A parent of the current heir fell to them; for a shade, the shade is the parent.</summary>
        public bool ParentFell { get; set; }

        /// <summary>The last descent of the house ended here, and here is the next one.</summary>
        public bool BackAtOnce { get; set; }

        /// <summary>The family owns the heirloom this boss dropped.</summary>
        public bool HasTheirHeirloom { get; set; }

        /// <summary>The First Keeper has fallen to this house.</summary>
        public bool KeeperFell { get; set; }

        /// <summary>Gabalio with the red eyes has fallen: the key is given up.</summary>
        public bool TrueEnd { get; set; }

        public int Phase { get; set; } = 1;

        public int Phases { get; set; } = 1;

        /// <summary>The boss's health left, 0 to 1 (for a fight that was nearly won).</summary>
        public double HealthLeft { get; set; } = 1;

        public string HeirName { get; set; } = string.Empty;

        public string HouseName { get; set; } = string.Empty;

        /// <summary>The hero's class; null for a hero with none.</summary>
        public HeroClassId? Class { get; set; }

        public IReadOnlyList<GeneId> Genes { get; set; } = Array.Empty<GeneId>();

        /// <summary>A shade that is the current heir's child.</summary>
        public bool IsTheirChild { get; set; }

        /// <summary>A shade that taught the current heir.</summary>
        public bool WasTheirTeacher { get; set; }

        /// <summary>The current heir's age when the shade fell; negative when not born yet.</summary>
        public int AgeThen { get; set; } = -1;

        public bool Has(GeneId gene)
        {
            for (int i = 0; i < Genes.Count; i++)
            {
                if (Genes[i] == gene) return true;
            }

            return false;
        }

        public GateStanding Standing
        {
            get
            {
                if (TrueEnd) return GateStanding.Cousin;
                int known = Met + Beaten;
                return known >= HonouredFrom ? GateStanding.Honoured
                    : known >= RegardedFrom ? GateStanding.Regarded
                    : known >= KnownFrom ? GateStanding.Known
                    : GateStanding.Bored;
            }
        }

        /// <summary>A hero of no house: the wardens treat them as one more visitor.</summary>
        public static StoryFacts Guest(Heir hero)
        {
            return new StoryFacts { Met = 1, HeirName = hero?.Name ?? string.Empty, Class = hero?.Class, Genes = hero?.Genes ?? Array.Empty<GeneId>() };
        }

        /// <summary>
        /// What <paramref name="boss"/> knows of the house and of
        /// <paramref name="heir"/>. <paramref name="run"/> is the descent so
        /// far (this meeting already counted in it), or null outside one.
        /// </summary>
        public static StoryFacts Of(Progression family, BossId boss, Heir heir, RunStats run = null)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var info = BossCatalog.Get(boss);
            var house = family.Bloodline;
            string key = CodexKnowledge.EnemyKey(info.EnemyId);
            int now = 0;
            if (run != null) run.Meetings.TryGetValue(key, out now);

            var facts = new StoryFacts
            {
                HeirName = heir?.Name ?? string.Empty,
                HouseName = house.FamilyName ?? string.Empty,
                Class = heir?.Class,
                Genes = heir?.Genes ?? Array.Empty<GeneId>(),
                HasTheirHeirloom = OwnsHeirloomOf(family, boss),
                KeeperFell = family.Stats.HasBeaten(BossId.FirstKeeper),
                TrueEnd = family.Stats.HasBeaten(BossId.UltimateGalio),
                BeatenThisRun = run != null && run.BossesDefeated.Contains(boss),
            };

            int home = HomeFloor(boss);
            Heir last = null;
            foreach (var person in house.All)
            {
                bool current = heir != null && person.Id == heir.Id;
                foreach (var beaten in person.BossesDefeated)
                {
                    if (beaten == boss) facts.Beaten++;
                }

                if (!WentDown(person)) continue;
                if (!current) facts.HouseDown++;
                bool fellHere = FellTo(person, info.Name);
                if (!current && (fellHere || Contains(person.BossesDefeated, boss) || (home > 0 && person.DeepestFloor > home))) facts.HouseMet++;
                if (!fellHere || current) continue;
                facts.Taken++;
                if (last == null || FallenOn(person) >= FallenOn(last)) last = person;
            }

            facts.HouseMet++;
            // The Codex counts whole runs; a family saved before it counted still has the people who stood there.
            int before = family.Codex.Meetings(key) + Math.Max(0, now - 1);
            facts.Met = Math.Max(before, Math.Max(facts.HouseMet - 1, family.Codex.HasMet(info.EnemyId) ? 1 : 0));

            if (last != null)
            {
                facts.KinName = last.Name;
                facts.YearsSince = Math.Max(0, house.Year - FallenOn(last));
                facts.BackAtOnce = facts.YearsSince == 0 && !facts.BeatenThisRun;
            }

            if (heir != null && house.TryGet(heir.Id, out var known))
            {
                facts.ParentFell = ParentFellTo(house, known, info.Name);
                facts.KnewKin = last != null && FallenOn(last) > known.BirthYear;
            }

            return facts;
        }

        /// <summary>What the shade of <paramref name="shade"/> knows of the heir who came down.</summary>
        public static StoryFacts OfShade(Progression family, Heir shade, Heir heir)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            if (shade == null) throw new ArgumentNullException(nameof(shade));
            var house = family.Bloodline;
            var facts = new StoryFacts
            {
                Met = 1,
                KinName = shade.Name,
                HeirName = heir?.Name ?? string.Empty,
                HouseName = house.FamilyName ?? string.Empty,
                YearsSince = Math.Max(0, house.Year - FallenOn(shade)),
            };

            if (heir == null || !house.TryGet(heir.Id, out var known)) return facts;
            facts.ParentFell = known.ParentId == shade.Id || known.OtherParentId == shade.Id;
            facts.IsTheirChild = shade.ParentId == known.Id || shade.OtherParentId == known.Id;
            facts.WasTheirTeacher = known.TeacherId == shade.Id;
            facts.AgeThen = FallenOn(shade) - known.BirthYear;
            return facts;
        }

        /// <summary>Someone who has been in the den, whatever came of it.</summary>
        public static bool WentDown(Heir person) =>
            person.Descents > 0 || person.DeepestFloor > 0 || person.Fate == HeirFate.Fell || person.Fate == HeirFate.Escaped;

        /// <summary>The person fell to the boss of that name.</summary>
        public static bool FellTo(Heir person, string bossName) => person.Fate == HeirFate.Fell && person.Killer == bossName;

        /// <summary>The year of a fall; an old tree without one counts as the year of birth.</summary>
        public static int FallenOn(Heir person) => person.DeathYear ?? person.BirthYear;

        /// <summary>A parent of <paramref name="person"/> fell to the boss of that name.</summary>
        public static bool ParentFellTo(Bloodline house, Heir person, string bossName) =>
            (house.TryGet(person.ParentId, out var parent) && FellTo(parent, bossName))
            || (house.TryGet(person.OtherParentId, out var other) && FellTo(other, bossName));

        /// <summary>The first floor a boss holds; 0 for the one who only wakes.</summary>
        public static int HomeFloor(BossId boss)
        {
            for (int floor = 1; floor <= BossCatalog.FinalBossFloor; floor++)
            {
                if (BossCatalog.IsBossFloor(floor) && BossCatalog.BossFor(floor) == boss) return floor;
            }

            return 0;
        }

        private static bool OwnsHeirloomOf(Progression family, BossId boss)
        {
            var heirloom = HeirloomCatalog.ForBoss(boss);
            return heirloom.HasValue && family.Heirlooms.Has(heirloom.Value);
        }

        private static bool Contains(IReadOnlyList<BossId> bosses, BossId boss)
        {
            for (int i = 0; i < bosses.Count; i++)
            {
                if (bosses[i] == boss) return true;
            }

            return false;
        }
    }
}
