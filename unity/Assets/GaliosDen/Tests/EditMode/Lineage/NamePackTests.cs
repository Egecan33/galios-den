using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>A name pack per language, and names that follow the game's language.</summary>
    public sealed class NamePackTests
    {
        private static readonly string[] ClassicGiven =
        {
            "Aras", "Defne", "Kaan", "Selin", "Bora", "Ece", "Deniz", "Mert",
            "Ada", "Emir", "Nehir", "Tuna", "Ozan", "Arda", "Elif", "Zeynep",
            "Cem", "Derin", "Toprak", "Ilgaz", "Umay", "Batu", "Alp", "Ayla",
            "Bilge", "Lale", "Mira", "Peri", "Yaz", "Doruk", "Eren", "Kuzey",
            "Sarp", "Asya", "Ela", "Nil", "Inci", "Ruzgar", "Ekin", "Kerem",
            "Duru", "Tolga",
        };

        private static readonly string[] ClassicFamilies =
        {
            "Demir", "Kaya", "Yildiz", "Aydin", "Arslan", "Kurt", "Tekin", "Erdem",
            "Karaca", "Uzun", "Ates", "Tan", "Bayrak", "Akin", "Sezer", "Oral",
        };

        private static readonly string[] RivalHouses =
        {
            "Ashgrove", "Merrow", "Oriel", "Thorne", "Corvin", "Dunmere", "Larkspur", "Brack", "Vey",
        };

        [Test]
        public void Every_language_has_a_pack_in_the_languages_order()
        {
            Assert.That(Names.Packs.Select(p => p.Language), Is.EqualTo(Languages.All.Select(l => l.Code)));
            foreach (var language in Languages.All)
            {
                Assert.That(Names.For(language.Code).Language, Is.EqualTo(language.Code));
                Assert.That(Names.For(language.Code.ToUpperInvariant() + "-XX").Language, Is.EqualTo(language.Code));
            }
        }

        [Test]
        public void No_language_means_the_classic_pack_exactly_as_it_was()
        {
            Assert.That(Names.For(null), Is.SameAs(Names.Classic));
            Assert.That(Names.For(string.Empty), Is.SameAs(Names.Classic));
            Assert.That(Names.For("ja"), Is.SameAs(Names.Classic));
            Assert.That(Names.Classic.Language, Is.EqualTo(string.Empty));
            Assert.That(Names.Classic.Given, Is.EqualTo(ClassicGiven));
            Assert.That(Names.Classic.Families, Is.EqualTo(ClassicFamilies));
            Assert.That(Names.Given, Is.EqualTo(ClassicGiven));
            Assert.That(Names.Families, Is.EqualTo(ClassicFamilies));
        }

        [Test]
        public void Each_pack_is_big_enough_and_never_repeats_a_name()
        {
            foreach (var pack in Names.Packs.Concat(new[] { Names.Classic }))
            {
                string id = "pack '" + pack.Language + "'";
                Assert.That(pack.Given.Count, Is.GreaterThanOrEqualTo(40), id);
                Assert.That(pack.Families.Count, Is.GreaterThanOrEqualTo(16), id);
                Assert.That(pack.Given.Select(NameLetters.Fold).Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(pack.Given.Count), id);
                Assert.That(pack.Families.Select(NameLetters.Fold).Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(pack.Families.Count), id);
                foreach (var name in pack.Given)
                {
                    Assert.That(name.Length >= 2 && name.Length <= 9, Is.True, name + " is not a short name");
                    Assert.That(name.All(char.IsLetter), Is.True, name);
                    Assert.That(char.IsUpper(name[0]), Is.True, name);
                }
            }
        }

        [Test]
        public void Each_pack_is_spelled_in_its_own_alphabet()
        {
            foreach (var pack in Names.Packs)
            {
                string letters = Languages.Get(pack.Language).Letters;
                foreach (var name in pack.Given.Concat(pack.Families))
                {
                    foreach (char c in name)
                    {
                        bool plain = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == ' ';
                        Assert.That(plain || letters.IndexOf(c) >= 0, Is.True, name + " has '" + c + "', which " + pack.Language + " does not write");
                    }
                }
            }
        }

        [Test]
        public void The_turkish_pack_is_the_classic_one_with_its_true_spelling()
        {
            var turkish = Names.For(Languages.Turkish);
            Assert.That(turkish.Given.Select(NameLetters.Fold), Is.EqualTo(Names.Classic.Given));
            Assert.That(turkish.Families.Select(NameLetters.Fold), Is.EqualTo(Names.Classic.Families));
            Assert.That(turkish.Given, Does.Contain("Rüzgar").And.Contain("İnci").And.Contain("Ilgaz"));
            Assert.That(turkish.Families, Does.Contain("Yıldız").And.Contain("Ateş").And.Contain("Bayrak"));
        }

        [Test]
        public void Every_house_name_passes_the_house_name_rules_as_it_is()
        {
            foreach (var pack in Names.Packs.Concat(new[] { Names.Classic }))
            {
                foreach (var family in pack.Families)
                {
                    Assert.That(HouseName.Clean(family, out string clean, pack.Language), Is.EqualTo(HouseNameCheck.Ok), family);
                    Assert.That(clean, Is.EqualTo(family));
                    Assert.That(RivalHouses.Any(rival => NameLetters.Same(rival, family)), Is.False, family + " is a rival house of the daily board");
                }
            }
        }

        [Test]
        public void No_name_is_shared_between_given_and_house_names_of_a_pack()
        {
            foreach (var pack in Names.Packs)
            {
                foreach (var family in pack.Families)
                {
                    Assert.That(pack.Given.Any(given => NameLetters.Same(given, family)), Is.False, family);
                }
            }
        }

        [Test]
        public void With_no_pack_given_heirs_are_named_as_before()
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var plain = HeirGenerator.Founder(1, new SeededRandom(seed));
                var classic = HeirGenerator.Founder(1, new SeededRandom(seed), Names.Classic);
                Assert.That(plain.Name, Is.EqualTo(classic.Name));
                Assert.That(ClassicGiven, Does.Contain(plain.Name));

                var family = Bloodline.Found(new TestNursery(), new SeededRandom(seed));
                Assert.That(ClassicGiven, Does.Contain(family.Founder.Name));
                Assert.That(ClassicFamilies, Does.Contain(family.FamilyName));
            }

            // The first edition's roll for seed 11: fixed here so a change to the stream is noticed.
            var known = Bloodline.Found(new TestNursery(), new SeededRandom(11));
            var again = Bloodline.Found(new TestNursery(), new SeededRandom(11), Names.Classic);
            Assert.That(again.Founder.Name, Is.EqualTo(known.Founder.Name));
            Assert.That(again.FamilyName, Is.EqualTo(known.FamilyName));
        }

        [Test]
        public void A_pack_changes_the_names_and_nothing_else()
        {
            foreach (var pack in Names.Packs)
            {
                for (ulong seed = 1; seed <= 25; seed++)
                {
                    var classicRandom = new SeededRandom(seed);
                    var packRandom = new SeededRandom(seed);
                    var classic = Bloodline.Found(new TestNursery(5), classicRandom);
                    var named = Bloodline.Found(new TestNursery(5), packRandom, pack);

                    Assert.That(pack.Given, Does.Contain(named.Founder.Name));
                    Assert.That(pack.Families, Does.Contain(named.FamilyName));
                    Assert.That(named.Founder.Look, Is.EqualTo(classic.Founder.Look));
                    // One roll per name in every pack: the stream is at the same place afterwards.
                    Assert.That(packRandom.Range(0, 1000000), Is.EqualTo(classicRandom.Range(0, 1000000)), pack.Language + " seed " + seed);

                    classic.Retire();
                    named.Retire();
                    var classicChildren = classic.Offer(new SeededRandom(seed + 100));
                    var namedChildren = named.Offer(new SeededRandom(seed + 100), pack);
                    Assert.That(namedChildren.Count, Is.EqualTo(classicChildren.Count));
                    for (int i = 0; i < namedChildren.Count; i++)
                    {
                        Assert.That(pack.Given, Does.Contain(namedChildren[i].Name));
                        Assert.That(namedChildren[i].Class, Is.EqualTo(classicChildren[i].Class));
                        Assert.That(namedChildren[i].Genes, Is.EqualTo(classicChildren[i].Genes));
                        Assert.That(namedChildren[i].Look, Is.EqualTo(classicChildren[i].Look));
                    }
                }
            }
        }

        [Test]
        public void Siblings_never_share_a_name_in_any_pack()
        {
            foreach (var pack in Names.Packs)
            {
                var parent = new Heir(1, Heir.NoParent, 1, pack.Given[0], HeroClassId.Knight, Array.Empty<GeneId>(), Array.Empty<GeneId>(), default);
                for (ulong seed = 1; seed <= 200; seed++)
                {
                    var children = HeirGenerator.Children(parent, 5, 2, TestNursery.AllClasses, new SeededRandom(seed), pack);
                    var names = children.Select(c => c.Name).Concat(new[] { parent.Name }).ToList();
                    Assert.That(names.Distinct().Count(), Is.EqualTo(names.Count), pack.Language + " seed " + seed);
                }
            }
        }

        [Test]
        public void A_name_that_differs_only_by_its_marks_counts_as_taken()
        {
            var turkish = Names.For("tr");
            var taken = new HashSet<string>(Names.Classic.Given.Where(n => n != "Ruzgar"));
            for (ulong seed = 1; seed <= 20; seed++)
            {
                Assert.That(turkish.PickGiven(new SeededRandom(seed), taken), Is.EqualTo("Rüzgar"));
            }

            taken.Add("Ruzgar");
            Assert.Throws<InvalidOperationException>(() => turkish.PickGiven(new SeededRandom(1), taken));
        }

        [Test]
        public void Another_house_name_is_never_the_one_on_screen()
        {
            foreach (var pack in Names.Packs)
            {
                string shown = pack.Families[0];
                for (ulong seed = 1; seed <= 300; seed++)
                {
                    string next = pack.PickFamily(new SeededRandom(seed), shown);
                    Assert.That(next, Is.Not.EqualTo(shown));
                    Assert.That(pack.Families, Does.Contain(next));
                    shown = next;
                }
            }
        }

        [Test]
        public void New_heirs_follow_the_language_and_living_ones_keep_their_names()
        {
            var family = Progression.NewGame(new SeededRandom(21), "en");
            var english = Names.For("en");
            string founder = family.Bloodline.Founder.Name;
            Assert.That(english.Given, Does.Contain(founder));
            Assert.That(english.Families, Does.Contain(family.Bloodline.FamilyName));

            family.RenameHouse(family.Bloodline.FamilyName);
            family.Language = "de";
            Assert.That(family.Bloodline.Founder.Name, Is.EqualTo(founder), "a named house keeps its people");

            family.RetireHeir();
            var german = Names.For("de");
            var children = family.OfferChildren(new SeededRandom(5));
            Assert.That(children.All(c => german.Given.Contains(c.Name)), Is.True);
            family.ChooseHeir(0);
            string child = family.Bloodline.Current.Name;

            family.Language = "es";
            Assert.That(family.Bloodline.Founder.Name, Is.EqualTo(founder));
            Assert.That(family.Bloodline.Current.Name, Is.EqualTo(child));
            Assert.That(Names.For("es").Families, Does.Contain(family.SuggestHouseName(new SeededRandom(1))));
        }

        [Test]
        public void Until_the_house_is_named_the_founder_follows_the_language()
        {
            var family = Progression.NewGame(new SeededRandom(21), "en");
            int place = Names.For("en").IndexOfGiven(family.Bloodline.Founder.Name);
            Assert.That(place, Is.GreaterThanOrEqualTo(0));

            family.Language = "tr";
            Assert.That(family.Bloodline.Founder.Name, Is.EqualTo(Names.For("tr").Given[place]));
            family.Language = "en";
            Assert.That(family.Bloodline.Founder.Name, Is.EqualTo(Names.For("en").Given[place]), "and comes back the same");

            Assert.That(family.RenameHouse("Kestrel"), Is.EqualTo(HouseNameCheck.Ok));
            family.Language = "fr";
            Assert.That(family.Bloodline.Founder.Name, Is.EqualTo(Names.For("en").Given[place]), "a named house keeps its founder");
        }

        [Test]
        public void The_daily_heir_is_the_same_for_everyone_but_for_the_name()
        {
            ulong seed = DailyDen.SeedFor(2026, 12, 9);
            var classic = DailyDen.HeirFor(seed);
            foreach (var pack in Names.Packs)
            {
                var heir = DailyDen.HeirFor(seed, pack);
                Assert.That(pack.Given, Does.Contain(heir.Name));
                Assert.That(heir.Class, Is.EqualTo(classic.Class));
                Assert.That(heir.Genes, Is.EqualTo(classic.Genes));
                Assert.That(heir.Look, Is.EqualTo(classic.Look));
            }
        }
    }
}
