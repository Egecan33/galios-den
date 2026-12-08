using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Core.Tests
{
    /// <summary>A nursery with fixed rules, so tree tests do not depend on the Manor.</summary>
    internal sealed class TestNursery : INursery
    {
        public TestNursery(int children = 3, int rerolls = 0, params HeroClassId[] classes)
        {
            ChildrenPerGeneration = children;
            RerollsPerGeneration = rerolls;
            UnlockedClasses = classes.Length > 0 ? classes : AllClasses;
        }

        public static HeroClassId[] AllClasses => (HeroClassId[])Enum.GetValues(typeof(HeroClassId));

        public int ChildrenPerGeneration { get; set; }

        public int RerollsPerGeneration { get; set; }

        public IReadOnlyList<HeroClassId> UnlockedClasses { get; set; }
    }

    internal static class LineageTestKit
    {
        public static readonly Look ParentLook = new Look(3, 2, 1, 0, 2, 5);

        /// <summary>A fourth-generation Duelist named Kaan, with the given genes.</summary>
        public static Heir Parent(params GeneId[] genes) =>
            new Heir(7, 3, 4, "Kaan", HeroClassId.Duelist, genes, Array.Empty<GeneId>(), ParentLook);

        /// <summary>A four-generation family whose current heir is Defne the Eagle-Eyed, a Duelist.</summary>
        public static Bloodline FourGenerations(INursery nursery = null)
        {
            var none = Array.Empty<GeneId>();
            var heirs = new[]
            {
                new Heir(1, Heir.NoParent, 1, "Aras", HeroClassId.Knight, none, none, ParentLook),
                new Heir(2, 1, 2, "Selin", HeroClassId.Knight, none, none, ParentLook),
                new Heir(3, 2, 3, "Bora", HeroClassId.Bard, new[] { GeneId.EagleEye }, none, ParentLook),
                new Heir(4, 3, 4, "Defne", HeroClassId.Duelist, new[] { GeneId.EagleEye }, new[] { GeneId.EagleEye }, ParentLook),
            };
            return Bloodline.Restore(nursery ?? new TestNursery(), "Demir", heirs, 4);
        }
    }
}
