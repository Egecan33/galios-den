using System;
using System.Collections.Generic;
using GaliosDen.Core.Randomness;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// Makes the people of the living family: outsiders who marry in, and
    /// children of two parents. Pure: every roll comes from the given
    /// <see cref="IRandom"/> in a fixed order, so a seed always yields the
    /// same people. Built on <see cref="HeirGenerator"/>'s rolls (class,
    /// gene count, genes by rarity, looks), so the odds stay the ones the
    /// Codex teaches.
    /// </summary>
    public static class FamilyBreeding
    {
        /// <summary>
        /// Someone from another house who could marry <paramref name="partner"/>:
        /// a name, a house (never the family's own), a class flavour, a look
        /// with their own crest, 0 to 2 genes (never Haunted: their ghosts
        /// stay home), a renown and the dowry it asks. Born near the partner,
        /// and never younger than <see cref="FamilyTuning.MarriageAge"/>.
        /// </summary>
        public static Heir Outsider(int id, Heir partner, int year, string familyName, IRandom random, NamePack names, ICollection<string> takenNames = null)
        {
            if (partner == null) throw new ArgumentNullException(nameof(partner));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var pack = names ?? Names.Classic;
            var classes = HeroClassCatalog.All;
            var heroClass = classes[random.Range(0, classes.Count - 1)].Id;
            int count = Weighted(FamilyTuning.SpouseGeneWeights, random);
            var genes = new List<GeneId>(count);
            while (genes.Count < count)
            {
                var gene = HeirGenerator.RollGene(genes, false, random);
                if (!gene.HasValue) break;
                genes.Add(gene.Value);
            }

            var look = HeirGenerator.RandomLook(random, random.Range(0, Look.CrestColors - 1));
            string name = PickName(pack, random, takenNames);
            string house = pack.PickFamily(random, familyName);
            int age = partner.AgeIn(year) + random.Range(-FamilyTuning.SuitorAgeSpread, FamilyTuning.SuitorAgeSpread);
            age = Math.Max(FamilyTuning.MarriageAge, age);
            int renown = random.Percent(FamilyTuning.RenownPercent) ? (random.Percent(FamilyTuning.RenownPercent) ? 2 : 1) : 0;
            int lifespan = RollLifespan(genes, random);

            var outsider = new Heir(id, Heir.NoParent, partner.Generation, name, heroClass, genes, Array.Empty<GeneId>(), look, Kin.MarriedIn, house: house)
            {
                BirthYear = year - age,
                Lifespan = Math.Max(lifespan, age + 1),
                Renown = renown,
            };
            return outsider;
        }

        /// <summary>
        /// A suitor of the house (unity/DESIGN.md, "Family choices"): a distant
        /// cousin of a cadet branch, never anyone already in the tree. They
        /// carry the house's own genes: each of <paramref name="partner"/>'s at
        /// <see cref="FamilyTuning.HouseSuitorSharePercent"/>, then genes of the
        /// partner's forebears (<paramref name="pool"/>), so children run true
        /// more often, flaws included, and nothing new comes in. No renown of
        /// another house; the house's crest; married in, never playable.
        /// </summary>
        public static Heir HouseCousin(int id, Heir partner, int year, string familyName, IReadOnlyList<GeneId> pool, int crest, IRandom random, NamePack names, ICollection<string> takenNames = null)
        {
            if (partner == null) throw new ArgumentNullException(nameof(partner));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var pack = names ?? Names.Classic;
            var classes = HeroClassCatalog.All;
            var heroClass = random.Percent(50) ? partner.Class : classes[random.Range(0, classes.Count - 1)].Id;
            int count = Math.Max(1, Weighted(FamilyTuning.SpouseGeneWeights, random));
            var genes = new List<GeneId>(LineageTuning.MaxGenes);
            foreach (var gene in partner.Genes)
            {
                if (genes.Count >= LineageTuning.MaxGenes) break;
                if (random.Percent(FamilyTuning.HouseSuitorSharePercent) && gene != GeneId.Haunted && GeneCatalog.CanJoin(gene, genes, false)) genes.Add(gene);
            }

            var from = new List<GeneId>(pool ?? Array.Empty<GeneId>());
            for (int tries = 0; genes.Count < count && from.Count > 0 && tries < 8; tries++)
            {
                var gene = from[random.Range(0, from.Count - 1)];
                if (gene != GeneId.Haunted && !Has(genes, gene) && GeneCatalog.CanJoin(gene, genes, false)) genes.Add(gene);
            }

            var look = HeirGenerator.RandomLook(random, crest);
            string name = PickName(pack, random, takenNames);
            int age = Math.Max(FamilyTuning.MarriageAge, partner.AgeIn(year) + random.Range(-FamilyTuning.SuitorAgeSpread, FamilyTuning.SuitorAgeSpread));
            int lifespan = RollLifespan(genes, random);
            return new Heir(id, Heir.NoParent, partner.Generation, name, heroClass, genes, Array.Empty<GeneId>(), look, Kin.MarriedIn, house: familyName)
            {
                BirthYear = year - age,
                Lifespan = Math.Max(lifespan, age + 1),
                Match = MatchKind.House,
            };
        }

        /// <summary>Gold a suitor's house asks to arrange the match: for each Gift they carry and each point of renown.</summary>
        public static int DowryOf(Heir suitor)
        {
            if (suitor == null) throw new ArgumentNullException(nameof(suitor));
            int gifts = 0;
            foreach (var gene in suitor.Genes)
            {
                if (GeneCatalog.Get(gene).Kind == GeneKind.Gift) gifts++;
            }

            return gifts * FamilyTuning.DowryPerGift + suitor.Renown * FamilyTuning.DowryPerRenown;
        }

        /// <summary>
        /// A child of <paramref name="blood"/> and <paramref name="other"/>,
        /// born in <paramref name="year"/>. Class: either parent's leaning (the
        /// usual 40% follow, else any unlocked class). Genes: a gene both
        /// parents carry runs true 70% of the time; then one gene from each
        /// parent at 50%; the rest of the rolled gene count is new. Looks blend
        /// both parents and keep the house's crest. Blood might: the blood
        /// parent's, two more when that parent was proven, plus the other
        /// parent's renown and two for every true-bred gene, capped.
        /// </summary>
        public static Heir Child(Heir blood, Heir other, int id, int year, IReadOnlyList<HeroClassId> unlockedClasses, IRandom random, NamePack names, ICollection<string> takenNames = null)
        {
            if (blood == null) throw new ArgumentNullException(nameof(blood));
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (random == null) throw new ArgumentNullException(nameof(random));

            var leaning = random.Percent(50) ? blood.Class : other.Class;
            var heroClass = HeirGenerator.RollClass(leaning, unlockedClasses, random);

            int count = HeirGenerator.RollGeneCount(random);
            var genes = new List<GeneId>();
            var trueBred = new List<GeneId>();
            foreach (var gene in blood.Genes)
            {
                if (!Has(other.Genes, gene) || genes.Count >= LineageTuning.MaxGenes) continue;
                if (!random.Percent(FamilyTuning.TrueBredPercent) || !GeneCatalog.CanJoin(gene, genes, true)) continue;
                genes.Add(gene);
                trueBred.Add(gene);
            }

            count = Math.Max(count, genes.Count);
            TakeOne(blood.Genes, genes, count, random);
            TakeOne(other.Genes, genes, count, random);
            while (genes.Count < count)
            {
                var gene = HeirGenerator.RollGene(genes, true, random);
                if (!gene.HasValue) break;
                genes.Add(gene.Value);
            }

            var fromBlood = new List<GeneId>();
            var fromOther = new List<GeneId>();
            foreach (var gene in genes)
            {
                if (Has(blood.Genes, gene)) fromBlood.Add(gene);
                if (Has(other.Genes, gene)) fromOther.Add(gene);
            }

            var look = BlendLook(blood.Look, other.Look, random);
            string name = PickName(names ?? Names.Classic, random, takenNames);
            int lifespan = RollLifespan(genes, random);

            int might = Math.Max(0, blood.BloodMight)
                + (blood.IsProven ? FamilyTuning.BloodPerProvenParent : 0)
                + other.Renown
                + trueBred.Count * FamilyTuning.BloodPerTrueBred;

            return new Heir(id, blood.Id, blood.Generation + 1, name, heroClass, genes, fromBlood, look, Kin.Blood, other.Id, fromOther, trueBred)
            {
                BirthYear = year,
                Lifespan = lifespan,
                BloodMight = Math.Min(FamilyTuning.BloodCap, might),
            };
        }

        /// <summary>
        /// A cousin of a cadet branch, summoned when no one of the blood is
        /// left: <see cref="FamilyTuning.CadetAge"/>, any unlocked class, up to
        /// two genes, the house's crest, no parents in the tree.
        /// </summary>
        public static Heir Cadet(int id, int generation, int year, int crest, IReadOnlyList<HeroClassId> unlockedClasses, IRandom random, NamePack names, ICollection<string> takenNames = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (unlockedClasses == null || unlockedClasses.Count == 0) throw new ArgumentException("At least one class must be unlocked.", nameof(unlockedClasses));
            var heroClass = unlockedClasses[random.Range(0, unlockedClasses.Count - 1)];
            int count = Math.Min(2, HeirGenerator.RollGeneCount(random));
            var genes = new List<GeneId>(count);
            while (genes.Count < count)
            {
                var gene = HeirGenerator.RollGene(genes, false, random);
                if (!gene.HasValue) break;
                genes.Add(gene.Value);
            }

            var look = HeirGenerator.RandomLook(random, crest);
            string name = PickName(names ?? Names.Classic, random, takenNames);
            return new Heir(id, Heir.NoParent, Math.Max(LineageTuning.FirstGeneration, generation), name, heroClass, genes, Array.Empty<GeneId>(), look, Kin.Cadet)
            {
                BirthYear = year - FamilyTuning.CadetAge,
                Lifespan = RollLifespan(genes, random),
            };
        }

        /// <summary>60 to 80 years, moved by the genes that lengthen or shorten a life, kept within 50 and 90.</summary>
        public static int RollLifespan(IReadOnlyList<GeneId> genes, IRandom random)
        {
            int years = random.Range(FamilyTuning.LifespanMin, FamilyTuning.LifespanMax);
            if (genes != null)
            {
                foreach (var gene in genes) years += FamilyTuning.LifespanShift(gene);
            }

            return Math.Max(FamilyTuning.LifespanFloor, Math.Min(FamilyTuning.LifespanCeiling, years));
        }

        /// <summary>Skin between the parents' (nudged), hair from one parent or rolled, style, beard and eyes rolled, the blood parent's crest.</summary>
        public static Look BlendLook(Look blood, Look other, IRandom random)
        {
            int baseSkin = random.Percent(50) ? blood.skinTone : other.skinTone;
            int nudge = random.Range(-LineageTuning.SkinToneNudge, LineageTuning.SkinToneNudge);
            int skin = Math.Max(0, Math.Min(Look.SkinTones - 1, baseSkin + nudge));
            int hairRoll = random.Range(1, 100);
            int hair = hairRoll <= 40 ? blood.hairColor : hairRoll <= 80 ? other.hairColor : random.Range(0, Look.HairColors - 1);
            return new Look(
                skin,
                hair,
                random.Range(0, Look.HairStyles - 1),
                random.Range(0, Look.Beards - 1),
                random.Range(0, Look.EyeColors - 1),
                blood.crestColor);
        }

        /// <summary>A given name no one living has; when every name is taken, any name.</summary>
        internal static string PickName(NamePack pack, IRandom random, ICollection<string> taken)
        {
            if (taken != null && taken.Count >= pack.Given.Count / 2)
            {
                try
                {
                    return pack.PickGiven(random, taken);
                }
                catch (InvalidOperationException)
                {
                    return pack.PickGiven(random);
                }
            }

            return pack.PickGiven(random, taken);
        }

        private static void TakeOne(IReadOnlyList<GeneId> parent, List<GeneId> genes, int count, IRandom random)
        {
            if (genes.Count >= count || parent.Count == 0 || !random.Percent(FamilyTuning.GeneFromParentPercent)) return;
            var gene = parent[random.Range(0, parent.Count - 1)];
            if (GeneCatalog.CanJoin(gene, genes, true)) genes.Add(gene);
        }

        private static bool Has(IReadOnlyList<GeneId> genes, GeneId gene)
        {
            for (int i = 0; i < genes.Count; i++)
            {
                if (genes[i] == gene) return true;
            }

            return false;
        }

        private static int Weighted(IReadOnlyList<int> weights, IRandom random)
        {
            int total = 0;
            foreach (int weight in weights) total += weight;
            int roll = random.Range(1, total);
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0) return i;
            }

            return weights.Count - 1;
        }
    }
}
