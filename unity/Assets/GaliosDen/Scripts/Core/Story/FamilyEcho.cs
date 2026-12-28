using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Story
{
    /// <summary>
    /// One sentence about the last fall, where it matters: beside the person
    /// who may go down next, at the door of the boss who did it, on the summary
    /// of the run that settled it (or did not), and in the house's chronicle.
    /// Every sentence comes from the tree; which of two is told goes by the
    /// people's own numbers, so it does not change while it is being read.
    /// </summary>
    public static class FamilyEcho
    {
        /// <summary>
        /// About <paramref name="person"/> on "Who goes down?", when someone
        /// close to them fell last: a parent, a brother or sister, a child.
        /// Null when there is nothing to say.
        /// </summary>
        public static string ForPicker(Progression family, Heir person)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var fallen = LastFallen(family.Bloodline);
            if (fallen == null || person == null || person.Id == fallen.Id || !person.IsAlive) return null;
            bool even = person.Id % 2 == 0;
            if (person.ParentId == fallen.Id || person.OtherParentId == fallen.Id)
            {
                return even
                    ? Loc.Format("{kin}'s child. The bag is already packed.", ("kin", fallen.Name))
                    : Loc.Format("Asks every evening how far {kin} got", ("kin", fallen.Name));
            }

            if (SameParent(person, fallen))
            {
                return even
                    ? Loc.Format("Will not sit in {kin}'s chair", ("kin", fallen.Name))
                    : Loc.Format("Has {kin}'s old gloves on", ("kin", fallen.Name));
            }

            if (fallen.ParentId == person.Id || fallen.OtherParentId == person.Id)
            {
                return Loc.Format("Says {kin} should never have gone first", ("kin", fallen.Name));
            }

            return null;
        }

        /// <summary>At the stairs, when the next floor's boss took a parent of the heir or the last of the house to fall. Null otherwise.</summary>
        public static string AtTheDoor(Progression family, BossId boss, Heir heir)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            var kin = TakenBy(family.Bloodline, boss, heir);
            if (kin == null) return null;
            return (kin.Id + (heir?.Id ?? 0)) % 2 == 0
                ? Loc.Format("{kin} stopped at this door", ("kin", kin.Name))
                : Loc.Format("{kin} got as far as this", ("kin", kin.Name));
        }

        /// <summary>
        /// The run summary's line: the boss who took a parent (or the last of
        /// the house) has been beaten, or has done it again; or the heir went
        /// deeper than the parent who fell. Read before the run is written
        /// into the tree. Null when the run has nothing to do with a fall.
        /// </summary>
        public static string OnSummary(Progression family, Heir heir, RunReport report)
        {
            if (family == null) throw new ArgumentNullException(nameof(family));
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (heir == null) return null;
            bool fell = report.Outcome == RunOutcome.Fallen;
            if (fell)
            {
                foreach (var info in BossCatalog.All)
                {
                    if (info.Name != report.KillerName) continue;
                    var before = TakenBy(family.Bloodline, info.Id, heir);
                    if (before != null) return Loc.Format("{kin} stopped at the same door", ("kin", before.Name));
                }
            }

            // The last boss beaten counts for most.
            var beaten = report.Stats.BossesDefeated;
            for (int i = beaten.Count - 1; i >= 0; i--)
            {
                var kin = TakenBy(family.Bloodline, beaten[i], heir);
                if (kin == null) continue;
                return Loc.Format("{kin} never got past {boss}. {heir} did.",
                    ("kin", kin.Name), ("boss", Prose.MidSentence(BossCatalog.Get(beaten[i]).Name)), ("heir", heir.Name));
            }

            var parent = FallenParent(family.Bloodline, heir);
            if (parent == null) return null;
            int deeper = report.Floor - parent.FateFloor;
            if (deeper == 1) return Loc.Format("One floor deeper than {kin} got", ("kin", parent.Name));
            if (deeper > 1) return Loc.Format("{floors} floors deeper than {kin} got", ("floors", deeper), ("kin", parent.Name));
            return deeper == 0 && fell ? Loc.Format("{kin} fell on this floor too", ("kin", parent.Name)) : null;
        }

        /// <summary>What the house's chronicle says in the year someone did not come home. <paramref name="count"/> is how many had fallen before.</summary>
        public static string ForChronicle(Heir fallen, int count)
        {
            if (fallen == null) throw new ArgumentNullException(nameof(fallen));
            var name = ("heir", (object)fallen.Name);
            switch (Math.Abs(count) % 6)
            {
                case 0: return Loc.Format("{heir} did not come home. Nobody has moved the boots by the door.", name);
                case 1: return Loc.Format("A place was laid for {heir} until the first snow.", name);
                case 2: return Loc.Format("The dog still waits for {heir} at the bend in the road.", name);
                case 3: return Loc.Format("Someone smaller was given {heir}'s room.", name);
                case 4: return Loc.Format("A child asked what {heir} was like. There were four answers.", name);
                default: return Loc.Format("The bell was rung for {heir}. It was quicker than last time.", name);
            }
        }

        /// <summary>The last of the house to fall and not yet laid to rest; null when no one is down there.</summary>
        public static Heir LastFallen(Bloodline house)
        {
            Heir last = null;
            foreach (var person in house.All)
            {
                if (person.Fate != HeirFate.Fell || person.IsLaidToRest) continue;
                if (last == null || StoryFacts.FallenOn(person) >= StoryFacts.FallenOn(last)) last = person;
            }

            return last;
        }

        /// <summary>Whose fall a boss answers for in this heir's eyes: a parent, else the last of the house if it was this boss.</summary>
        private static Heir TakenBy(Bloodline house, BossId boss, Heir heir)
        {
            string name = BossCatalog.Get(boss).Name;
            var parent = FallenParent(house, heir);
            if (parent != null && parent.Killer == name) return parent;
            var last = LastFallen(house);
            return last != null && last.Killer == name && (heir == null || last.Id != heir.Id) ? last : null;
        }

        private static Heir FallenParent(Bloodline house, Heir heir)
        {
            if (heir == null || !house.TryGet(heir.Id, out var known)) return null;
            Heir fallen = null;
            foreach (int id in new List<int> { known.ParentId, known.OtherParentId })
            {
                if (house.TryGet(id, out var parent) && parent.Fate == HeirFate.Fell && (fallen == null || StoryFacts.FallenOn(parent) > StoryFacts.FallenOn(fallen))) fallen = parent;
            }

            return fallen;
        }

        private static bool SameParent(Heir a, Heir b) =>
            Shared(a.ParentId, b) || Shared(a.OtherParentId, b);

        private static bool Shared(int parent, Heir other) =>
            parent != Heir.NoParent && (parent == other.ParentId || parent == other.OtherParentId);
    }
}
