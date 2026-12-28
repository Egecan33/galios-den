using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class SaveTests
    {
        /// <summary>
        /// A family with something in every corner of the save: a fallen
        /// founder laid to rest, an heir with heirlooms, curses, feats, a codex,
        /// daily bests and a pending offer.
        /// </summary>
        private static Progression BusyFamily()
        {
            var progression = Progression.NewGame(new SeededRandom(11));
            var founder = progression.Bloodline.Current;

            var fall = new RunReport { Outcome = RunOutcome.Fallen, Floor = 5, GoldCarried = 400, KillerName = "Bone Hound" };
            fall.Stats.BossesDefeated.Add(BossId.Galio);
            fall.Stats.EnemiesMet.Add("bone-hound");
            fall.Stats.ElitesMet.Add("gravedigger");
            fall.Stats.PatternsPerfected.Add(PatternId.Twin);
            fall.Stats.MinigamesPerfected.Add(MinigameId.Temper);
            progression.Record(fall);
            progression.OfferChildren(new SeededRandom(3));
            progression.ChooseHeir(0);

            var escape = new RunReport { Outcome = RunOutcome.Escaped, Floor = 12, GoldCarried = 2500 };
            escape.Stats.BossesDefeated.AddRange(new[] { BossId.Hexmother, BossId.ShadeKnight });
            escape.Stats.ShadesLaidToRest.Add(founder.Id);
            progression.Record(escape);
            progression.SetCurse(CurseId.Fog, true);
            progression.SetCurse(CurseId.NoRest, true);
            progression.TryBuild(BuildingId.Forge);
            progression.TryUnlock(HeroClassId.Duelist);
            progression.MarkTaught(PatternId.Sigil);
            progression.TutorialDone = true;
            progression.Muted = true;

            var daily = new RunReport { Mode = GameModeId.DailyDen, Outcome = RunOutcome.Escaped, GoldCarried = 300, DailyDate = 20261208 };
            progression.Record(daily);
            progression.OfferChildren(new SeededRandom(5));
            return progression;
        }

        [Test]
        public void A_family_survives_a_save_and_load_unchanged()
        {
            var saved = BusyFamily().ToSaveData();
            var loaded = new Progression(saved);
            string text = SaveText.Of(saved);
            Assert.That(text, Does.Contain("\"gravedigger\"").And.Contain("\"Fog\"").And.Contain("laidToRestBy:\"" + saved.bloodline.heirs.First(h => h.fate == "Escaped").name));
            Assert.That(SaveText.Of(loaded.ToSaveData()), Is.EqualTo(text));
        }

        [Test]
        public void Haptics_are_on_until_turned_off_and_the_choice_is_saved()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            Assert.That(family.Haptics, Is.True);
            // A save written before the setting existed has no field for it: it reads as on.
            var old = family.ToSaveData();
            old.settings = new SettingsRecord();
            Assert.That(new Progression(old).Haptics, Is.True);

            int changes = 0;
            family.Changed += () => changes++;
            family.Haptics = false;
            family.Haptics = false;
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(new Progression(family.ToSaveData()).Haptics, Is.False);
        }

        [Test]
        public void Visual_sound_cues_are_off_until_turned_on_and_the_choice_is_saved()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            Assert.That(family.VisualCues, Is.False);
            var old = family.ToSaveData();
            old.settings = new SettingsRecord();
            Assert.That(new Progression(old).VisualCues, Is.False, "a save from before the switch reads as off");
            family.VisualCues = true;
            Assert.That(new Progression(family.ToSaveData()).VisualCues, Is.True);
        }

        [Test]
        public void The_graphics_choice_starts_on_auto_and_is_saved()
        {
            var family = Progression.NewGame(new SeededRandom(3));
            Assert.That(family.Graphics, Is.EqualTo(0));
            var old = family.ToSaveData();
            old.settings = new SettingsRecord();
            Assert.That(new Progression(old).Graphics, Is.EqualTo(0), "a save from before the setting reads as Auto");
            old.settings.graphics = 9;
            Assert.That(new Progression(old).Graphics, Is.EqualTo(0), "a number this version does not know reads as Auto");
            int changes = 0;
            family.Changed += () => changes++;
            family.Graphics = 2;
            family.Graphics = 2;
            Assert.That(changes, Is.EqualTo(1));
            family.Graphics = 7;
            Assert.That(family.Graphics, Is.EqualTo(2));
            Assert.That(new Progression(family.ToSaveData()).Graphics, Is.EqualTo(2));
        }

        [Test]
        public void The_reloaded_family_behaves_like_the_original()
        {
            var original = BusyFamily();
            var loaded = new Progression(original.ToSaveData());

            Assert.That(loaded.Wallet, Is.EqualTo(original.Wallet));
            Assert.That(loaded.NeedsHeir, Is.EqualTo(original.NeedsHeir));
            Assert.That(loaded.Bloodline.PendingOffer.Select(h => h.Title), Is.EqualTo(original.Bloodline.PendingOffer.Select(h => h.Title)));
            Assert.That(loaded.Bloodline.Founder.LaidToRestBy, Is.EqualTo(original.Bloodline.Founder.LaidToRestBy).And.Not.Null);
            Assert.That(loaded.Bloodline.Founder.Story(), Is.EqualTo(original.Bloodline.Founder.Story()));
            Assert.That(loaded.Heirlooms.Found.Select(f => f.Heirloom), Is.EqualTo(original.Heirlooms.Found.Select(f => f.Heirloom)));
            Assert.That(loaded.Curses.Active, Is.EqualTo(new[] { CurseId.Fog, CurseId.NoRest }));
            Assert.That(loaded.Feats.Earned, Is.EquivalentTo(original.Feats.Earned));
            Assert.That(loaded.Codex.HasMetElite("gravedigger"), Is.True);
            Assert.That(loaded.Codex.HasFound(HeirloomId.Gatekey), Is.True);
            Assert.That(loaded.IsTaught(PatternId.Sigil), Is.True);
            foreach (var gene in original.Codex.Genes) Assert.That(loaded.Codex.FirstSeenBy(gene), Is.EqualTo(original.Codex.FirstSeenBy(gene)));
            Assert.That(loaded.DailyBest(20261208), Is.EqualTo(300));
            Assert.That(loaded.UnlockedModes, Is.EquivalentTo(original.UnlockedModes));
            Assert.That(loaded.TutorialDone && loaded.Muted && !loaded.ReducedMotion, Is.True);
            Assert.That(loaded.CreditsSeen, Is.False);
            Assert.That(loaded.BuildProfile(loaded.Bloodline.Current, GameModeId.Bloodline).MaxHp,
                Is.EqualTo(original.BuildProfile(original.Bloodline.Current, GameModeId.Bloodline).MaxHp));
        }

        [Test]
        public void The_save_is_plain_enough_for_JsonUtility()
        {
            var problems = new List<string>();
            JsonUtilityRules.Check(typeof(SaveData), problems, new HashSet<Type>());
            Assert.That(problems, Is.Empty);

            // The checker itself catches what JsonUtility would drop.
            var domain = new List<string>();
            JsonUtilityRules.Check(typeof(RunStats), domain, new HashSet<Type>());
            Assert.That(domain.Any(p => p.EndsWith("is a property", StringComparison.Ordinal)), Is.True);
            Assert.That(domain.Any(p => p.EndsWith("is not [Serializable]", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void Another_version_is_refused()
        {
            var save = Progression.NewGame(new SeededRandom(1)).ToSaveData();
            save.version = 3;
            Assert.Throws<ArgumentException>(() => new Progression(save));
            Assert.Throws<ArgumentNullException>(() => new Progression((SaveData)null));
        }

        [Test]
        public void Names_the_game_no_longer_knows_are_skipped()
        {
            var save = Progression.NewGame(new SeededRandom(1)).ToSaveData();
            save.feats.AddRange(new[] { "FirstKill", "ReachFloor20", "BeatGalio", "" });
            save.curses.unlocked = true;
            save.curses.active.AddRange(new[] { "Plague", "Fog" });
            save.unlockedModes.Add("Arena");
            save.codex.genes.Clear(); // the founding household's genes; this test is about unknown names
            save.codex.combos.Clear();
            save.codex.genes.Add(new SightingRecord { id = "Wings", heirId = 1 });
            save.codex.genes.Add(new SightingRecord { id = "Giant", heirId = 1 });
            save.codex.patterns.Add("Uppercut");
            save.heirlooms.Add(new HeirloomRecord { heirloom = "Crown", foundBy = 1 });
            save.stats.bossesBeaten.Add("Dragon");

            var loaded = new Progression(save);
            Assert.That(loaded.Feats.Earned, Is.EqualTo(new[] { FeatId.BeatGalio }));
            Assert.That(loaded.Curses.Active, Is.EqualTo(new[] { CurseId.Fog }));
            Assert.That(loaded.Codex.Genes, Is.EqualTo(new[] { GeneId.Giant }));
            Assert.That(loaded.Codex.FirstSeenBy(GeneId.Giant), Is.EqualTo(1));
            Assert.That(loaded.Heirlooms.Found, Is.Empty);
            Assert.That(loaded.Stats.BossesBeaten, Is.Empty);
        }

        [Test]
        public void An_empty_save_still_founds_a_family()
        {
            var loaded = new Progression(new SaveData());
            Assert.That(loaded.Bloodline.Current.Id, Is.EqualTo(Bloodline.FounderId));
            Assert.That(loaded.Wallet, Is.Zero);
            Assert.That(loaded.IsModeUnlocked(GameModeId.Bloodline), Is.True);
        }

        // The first edition's save

        private static ProgressionSnapshot V1() =>
            new ProgressionSnapshot
            {
                wallet = 640, bestScore = 900, deepestFloor = 8, runs = 12,
                swordLevel = 2, heartLevel = 1, flaskLevel = 3,
                tutorialDone = true, reducedMotion = true,
            };

        [Test]
        public void A_first_edition_save_moves_into_the_manor()
        {
            var progression = new Progression(V1());
            Assert.That(progression.Wallet, Is.EqualTo(640));
            Assert.That(progression.Manor.Level(BuildingId.Forge), Is.EqualTo(2));
            Assert.That(progression.Manor.Level(BuildingId.Infirmary), Is.EqualTo(1));
            Assert.That(progression.Manor.Level(BuildingId.Apothecary), Is.EqualTo(3));
            Assert.That(progression.Stats.Runs, Is.EqualTo(12));
            Assert.That(progression.Stats.BestScore, Is.EqualTo(900));
            Assert.That(progression.Stats.DeepestFloor, Is.EqualTo(8));
            Assert.That(progression.Stats.Escapes, Is.EqualTo(1), "a best score means the family escaped once");
            Assert.That(progression.IsModeUnlocked(GameModeId.DailyDen), Is.True);
            Assert.That(progression.IsModeUnlocked(GameModeId.Gauntlet), Is.True);
            Assert.That(progression.TutorialDone && progression.ReducedMotion && !progression.Muted, Is.True);
        }

        [Test]
        public void That_the_credits_were_shown_survives_a_save_and_an_older_save_reads_false()
        {
            var progression = new Progression();
            Assert.That(progression.CreditsSeen, Is.False);
            int changes = 0;
            progression.Changed += () => changes++;
            progression.CreditsSeen = true;
            progression.CreditsSeen = true;
            Assert.That(changes, Is.EqualTo(1), "setting the same value saves nothing");

            var saved = progression.ToSaveData();
            Assert.That(saved.settings.creditsSeen, Is.True);
            Assert.That(new Progression(saved).CreditsSeen, Is.True);

            saved.settings.creditsSeen = false;
            Assert.That(new Progression(saved).CreditsSeen, Is.False, "a save from before the credits reads as not shown");
            Assert.That(new Progression(V1()).CreditsSeen, Is.False);
        }

        [Test]
        public void The_same_first_edition_save_founds_the_same_family()
        {
            var a = new Progression(V1()).Bloodline.Founder;
            var b = new Progression(V1()).Bloodline.Founder;
            Assert.That(b.Title, Is.EqualTo(a.Title));
            Assert.That(b.Class, Is.EqualTo(a.Class));
            Assert.That(b.Genes, Is.EqualTo(a.Genes));
            Assert.That(SaveText.Of(SaveMigration.FromV1(V1())), Is.EqualTo(SaveText.Of(SaveMigration.FromV1(V1()))));
        }

        [Test]
        public void Only_a_first_edition_save_migrates()
        {
            var v1 = V1();
            v1.version = 2;
            Assert.Throws<ArgumentException>(() => SaveMigration.FromV1(v1));
            Assert.Throws<ArgumentNullException>(() => SaveMigration.FromV1(null));
        }

        [Test]
        public void The_snapshot_shows_the_manor_to_the_old_save_service()
        {
            var snapshot = new Progression(V1()).Snapshot;
            var expected = V1();
            Assert.That(SaveText.Of(snapshot), Is.EqualTo(SaveText.Of(expected)));
        }

        [TestCase(UpgradeType.Sword, BuildingId.Forge)]
        [TestCase(UpgradeType.Heart, BuildingId.Infirmary)]
        [TestCase(UpgradeType.Flask, BuildingId.Apothecary)]
        public void Old_upgrades_are_manor_buildings(UpgradeType upgrade, BuildingId building)
        {
            Assert.That(SaveMigration.BuildingFor(upgrade), Is.EqualTo(building));
            var progression = new Progression(V1());
            Assert.That(progression.Level(upgrade), Is.EqualTo(progression.Manor.Level(building)));
            Assert.That(progression.NextCost(upgrade), Is.EqualTo(progression.Manor.NextCost(building)));
        }

        /// <summary>A canonical text of every public field, so two saves can be compared without a JSON library.</summary>
        internal static class SaveText
        {
            public static string Of(object value)
            {
                var text = new StringBuilder();
                Write(value, text);
                return text.ToString();
            }

            private static void Write(object value, StringBuilder text)
            {
                if (value == null)
                {
                    text.Append("null");
                    return;
                }

                var type = value.GetType();
                if (type.IsPrimitive || value is string || type.IsEnum)
                {
                    text.Append('"').Append(value).Append('"');
                    return;
                }

                if (value is IEnumerable items)
                {
                    text.Append('[');
                    foreach (var item in items)
                    {
                        Write(item, text);
                        text.Append(',');
                    }

                    text.Append(']');
                    return;
                }

                text.Append('{');
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.MetadataToken))
                {
                    text.Append(field.Name).Append(':');
                    Write(field.GetValue(value), text);
                    text.Append(',');
                }

                text.Append('}');
            }
        }

        /// <summary>What UnityEngine.JsonUtility can write: serializable types, public fields, List&lt;T&gt;, no dictionaries or properties.</summary>
        internal static class JsonUtilityRules
        {
            public static void Check(Type type, List<string> problems, HashSet<Type> seen)
            {
                if (!seen.Add(type)) return;
                if (!type.IsDefined(typeof(SerializableAttribute), false)) problems.Add(type.Name + " is not [Serializable]");
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    problems.Add(type.Name + "." + property.Name + " is a property");
                }

                foreach (var field in type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    problems.Add(type.Name + "." + field.Name + " is not public");
                }

                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    CheckField(type.Name + "." + field.Name, field.FieldType, problems, seen);
                }
            }

            private static void CheckField(string name, Type type, List<string> problems, HashSet<Type> seen)
            {
                if (type == typeof(string) || type == typeof(int) || type == typeof(bool)) return;
                if (type.IsEnum)
                {
                    problems.Add(name + " stores an enum by number");
                    return;
                }

                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                {
                    var item = type.GetGenericArguments()[0];
                    if (item.IsGenericType) problems.Add(name + " nests a generic list");
                    else CheckField(name + "[]", item, problems, seen);
                    return;
                }

                if (type.IsArray || type.IsGenericType || type.IsInterface || type.IsPrimitive)
                {
                    problems.Add(name + " is a " + type.Name);
                    return;
                }

                Check(type, problems, seen);
            }
        }
    }
}
