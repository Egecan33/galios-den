using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Game.Tests
{
    /// <summary>An heir looks as old as they are: nobody is born grey, and the years do the rest (unity/DESIGN.md, "The heir's years").</summary>
    public sealed class HeroAgeTests
    {
        private static readonly Look Brown = new Look(1, 2, 0, 0, 0, 0);

        [Test]
        public void Nobody_is_born_grey()
        {
            for (int i = 0; i < Look.HairColors; i++)
            {
                Color.RGBToHSV(HeroLooks.Hair(new Look(0, i, 0, 0, 0, 0)), out _, out float saturation, out float value);
                Assert.That(value < 0.3f || saturation > 0.2f, Is.True, $"Hair colour {i} is grey (saturation {saturation:0.00}): a founder of twenty would look old.");
            }
        }

        [Test]
        public void The_years_grey_the_hair()
        {
            var young = HeroLooks.Hair(Brown);
            Assert.That(HeroLooks.HairFor(Brown, null, 0), Is.EqualTo(young), "No age given: the family's own colour.");
            Assert.That(HeroLooks.HairFor(Brown, null, 20), Is.EqualTo(young));
            Assert.That(HeroLooks.HairFor(Brown, null, 40), Is.EqualTo(young));
            Assert.That(ToGrey(55), Is.LessThan(ToGrey(40)));
            Assert.That(ToGrey(68), Is.LessThan(ToGrey(55)));
            Assert.That(HeroLooks.HairFor(Brown, null, 90), Is.EqualTo(HeroLooks.HairFor(Brown, new[] { GeneId.OldSoul }, 20)), "The very old and the Old Soul are the same grey.");
        }

        /// <summary>How far the hair still is from the grey of old age.</summary>
        private static float ToGrey(int age)
        {
            var c = HeroLooks.HairFor(Brown, null, age) - HeroLooks.GreyHair;
            return Mathf.Abs(c.r) + Mathf.Abs(c.g) + Mathf.Abs(c.b);
        }
    }
}
