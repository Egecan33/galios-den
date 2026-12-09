using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The game is called Gabalio's Den and its gatekeeper is Gabalio. Ids,
    /// keys, code and the save's own place keep the old "galio"; nothing a
    /// player reads does.
    /// </summary>
    public sealed class PlayerFacingNameTests
    {
        /// <summary>True when <paramref name="text"/> says "Galio" in any case. "Gabalio" never matches: its letters run "balio".</summary>
        private static bool SaysTheOldName(string text) => text != null && text.IndexOf("galio", StringComparison.OrdinalIgnoreCase) >= 0;

        [Test]
        public void No_display_text_says_the_old_name()
        {
            var catalogs = new Dictionary<string, IEnumerable>
            {
                { "enemies", EnemyCatalog.All().ToList() },
                { "bosses", BossCatalog.All },
                { "lessons", LessonCatalog.All },
                { "feats", FeatCatalog.All },
                { "modes", ModeCatalog.All },
                { "den events", DenEventCatalog.All },
                { "biomes", BiomeCatalog.All },
                { "heirlooms", HeirloomCatalog.All },
                { "pact conditions", PactCatalog.All },
                { "pact milestones", PactRules.AllMilestones },
                { "buildings", ManorCatalog.All },
                { "curses", CurseCatalog.All },
                { "genes", GeneCatalog.All },
                { "gene combos", GeneComboCatalog.All },
                { "classes", HeroClassCatalog.All },
                { "patterns", PatternCatalog.All },
                { "minigames", MinigameCatalog.All },
                { "gear", GearCatalog.All },
                { "packs", PackCatalog.All },
                { "mutators", Mutators.All },
                { "weekly themes", WeeklyThemes.All },
                { "cosmetics", CosmeticCatalog.All },
                { "credits", Credits.Build(new Progression(), CreditsKind.Ending) },
                { "codex facts", EnemyCatalog.All().SelectMany(e => CodexKnowledge.Facts(e, CodexKnowledge.Needed(e))).ToList() },
            };

            var found = new List<string>();
            int read = 0;
            foreach (var catalog in catalogs)
            {
                var seen = new HashSet<object>(ReferenceComparer.Instance);
                foreach (var item in catalog.Value)
                {
                    foreach (var text in Texts(item, 0, seen))
                    {
                        read++;
                        if (SaysTheOldName(text)) found.Add(catalog.Key + ": " + text);
                    }
                }
            }

            Assert.That(read, Is.GreaterThan(1000), "the walk read too little to mean anything");
            Assert.That(SaysTheOldName(Credits.Title), Is.False, Credits.Title);
            Assert.That(found, Is.Empty, string.Join("\n", found.Distinct().Take(30)));
        }

        [Test]
        public void The_gatekeeper_keeps_his_ids_and_changes_his_name()
        {
            Assert.That(EnemyCatalog.Galio.Id, Is.EqualTo("galio"), "the id is a key in saves and the Codex");
            Assert.That(EnemyCatalog.Galio.Name, Is.EqualTo("Gatekeeper Gabalio"));
            Assert.That(BossCatalog.Get(BossId.Galio).Name, Is.EqualTo("Gatekeeper Gabalio"));
            Assert.That(EnemyCatalog.UltimateGalio.Id, Is.EqualTo("ultimate-galio"));
            Assert.That(EnemyCatalog.Servant.Name, Is.EqualTo("Servant of Gabalio"));
            Assert.That(Credits.Title, Is.EqualTo("Gabalio's Den"));
        }

        [Test]
        public void An_old_save_reads_with_the_new_names()
        {
            Assert.That(Renames.Current("Gatekeeper Galio"), Is.EqualTo("Gatekeeper Gabalio"));
            Assert.That(Renames.Current("Aras fell to the Servant of Galio on floor 3."), Is.EqualTo("Aras fell to the Servant of Gabalio on floor 3."));
            Assert.That(Renames.Current("Only the blood goes down into Galio's Den."), Is.EqualTo("Only the blood goes down into Gabalio's Den."));
            Assert.That(Renames.Current("Gatekeeper Gabalio"), Is.EqualTo("Gatekeeper Gabalio"), "a new name stays as it is");
            Assert.That(Renames.Current("The Hexmother"), Is.EqualTo("The Hexmother"));
            Assert.That(Renames.Current(null), Is.Null);
            Assert.That(Renames.Current(string.Empty), Is.Empty);
        }

        /// <summary>Every string a catalog row shows: its string properties, lists of them and the rows inside it, but never an id or key.</summary>
        private static IEnumerable<string> Texts(object item, int depth, HashSet<object> seen)
        {
            if (item == null) yield break;
            if (item is string s)
            {
                yield return s;
                yield break;
            }

            var type = item.GetType();
            if (type.IsPrimitive || type.IsEnum || depth > 3) yield break;
            if (item is IEnumerable list)
            {
                foreach (var element in list)
                    foreach (var text in Texts(element, depth + 1, seen))
                        yield return text;
                yield break;
            }

            if (type.Namespace == null || !type.Namespace.StartsWith("GaliosDen", StringComparison.Ordinal)) yield break;
            if (!type.IsValueType && !seen.Add(item)) yield break;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || IsKey(property.Name)) continue;
                object value;
                try
                {
                    value = property.GetValue(item);
                }
                catch (TargetInvocationException)
                {
                    continue;
                }

                foreach (var text in Texts(value, depth + 1, seen)) yield return text;
            }
        }

        private static bool IsKey(string name) =>
            name.EndsWith("Id", StringComparison.Ordinal) || name.EndsWith("Ids", StringComparison.Ordinal)
            || name.EndsWith("Key", StringComparison.Ordinal) || name.EndsWith("Keys", StringComparison.Ordinal)
            || name == "Variant";

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public new bool Equals(object a, object b) => ReferenceEquals(a, b);

            public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
    }
}
