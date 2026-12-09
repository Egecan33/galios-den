using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// Turns a family tree saved before the living family into a living
    /// family (unity/DESIGN.md, "Old saves"). Every heir and fate is kept and
    /// the current heir stays current. Birth years come from the generation
    /// (<see cref="YearsPerGeneration"/> apart, siblings a year apart);
    /// the calendar stands where the youngest of the last generation is
    /// twenty, so the last generation or two are alive at home and older ones
    /// died of old age at their rolled lifespan. Children still on offer join
    /// the family alive. Every parent gets an invented spouse, so everyone
    /// shows two parents. Deeds and blood are read from the old runs. The
    /// same tree always migrates the same way.
    /// </summary>
    public static class FamilyMigration
    {
        /// <summary>Years between two generations of an old tree.</summary>
        public const int YearsPerGeneration = 25;

        /// <summary>Age of the youngest generation when an old save is opened.</summary>
        public const int YoungestAge = 20;

        /// <summary>Age a fallen heir of an old tree went down at.</summary>
        public const int AgeAtDescent = 22;

        public static void Apply(Bloodline bloodline, NamePack names = null)
        {
            if (bloodline == null) throw new ArgumentNullException(nameof(bloodline));
            var random = new SeededRandom(SeedOf(bloodline));
            bloodline.AdoptOffer();

            var people = new List<Heir>(bloodline.All);
            var siblingIndex = new Dictionary<int, int>();
            int deepest = LineageTuning.FirstGeneration;
            foreach (var heir in people)
            {
                if (!heir.IsBlood) continue;
                int place = 0;
                if (heir.HasParent)
                {
                    foreach (var sibling in bloodline.Children(heir.ParentId))
                    {
                        if (sibling == heir) break;
                        place++;
                    }
                }

                siblingIndex[heir.Id] = place;
                deepest = Math.Max(deepest, heir.Generation);
            }

            int youngestPlace = 0;
            foreach (var heir in people)
            {
                if (heir.IsBlood && heir.Generation == deepest) youngestPlace = Math.Max(youngestPlace, siblingIndex[heir.Id]);
            }

            int founderBirth = FamilyTuning.FoundingYear - FamilyTuning.FounderAge;
            int year = founderBirth + (deepest - 1) * YearsPerGeneration + YoungestAge + youngestPlace;
            bloodline.SetYear(Math.Max(FamilyTuning.FoundingYear, year));

            foreach (var heir in people)
            {
                if (!heir.IsBlood) continue;
                heir.BirthYear = founderBirth + (heir.Generation - 1) * YearsPerGeneration + siblingIndex[heir.Id];
                heir.Lifespan = FamilyBreeding.RollLifespan(heir.Genes, random);
                heir.InferDeeds();
                var parent = bloodline.ParentOf(heir);
                if (parent != null)
                {
                    int blood = Math.Max(0, parent.BloodMight) + (parent.IsProven ? FamilyTuning.BloodPerProvenParent : 0);
                    heir.BloodMight = Math.Min(FamilyTuning.BloodCap, blood);
                }
            }

            // Fates: a fall is dated to the descent, the old die at their lifespan, the current heir lives.
            foreach (var heir in people)
            {
                if (!heir.IsBlood) continue;
                if (heir.Fate == HeirFate.Fell)
                {
                    heir.MarkFallen(heir.BirthYear + AgeAtDescent);
                }
                else if (heir != bloodline.Current && bloodline.Year - heir.BirthYear >= heir.Lifespan)
                {
                    heir.DieOfAge(heir.BirthYear + heir.Lifespan);
                }
            }

            // Every parent gets the spouse the old tree never showed.
            foreach (var heir in people)
            {
                if (!heir.IsBlood || heir.IsWed || bloodline.Children(heir.Id).Count == 0) continue;
                var spouse = FamilyBreeding.Outsider(bloodline.NextId, heir, heir.BirthYear + YoungestAge + 4, bloodline.FamilyName, random, names, null);
                spouse.BirthYear = heir.BirthYear + random.Range(-FamilyTuning.SuitorAgeSpread, FamilyTuning.SuitorAgeSpread);
                spouse.Lifespan = FamilyBreeding.RollLifespan(spouse.Genes, random);
                if (bloodline.Year - spouse.BirthYear >= spouse.Lifespan) spouse.DieOfAge(spouse.BirthYear + spouse.Lifespan);
                bloodline.WedMigrated(heir, spouse);
                foreach (var child in bloodline.Children(heir.Id))
                {
                    if (child.OtherParentId == Heir.NoParent) child.OtherParentId = spouse.Id;
                }
            }

            bloodline.EnsureCandidate(random, names);
        }

        private static ulong SeedOf(Bloodline bloodline)
        {
            unchecked
            {
                ulong seed = 1469598103934665603UL;
                foreach (char c in bloodline.FamilyName) seed = (seed ^ c) * 1099511628211UL;
                foreach (var heir in bloodline.All)
                {
                    seed = (seed ^ (uint)heir.Id) * 1099511628211UL;
                    foreach (char c in heir.Name) seed = (seed ^ c) * 1099511628211UL;
                }

                return seed;
            }
        }
    }
}
