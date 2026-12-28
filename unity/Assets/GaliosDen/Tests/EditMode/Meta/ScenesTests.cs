using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Meta
{
    /// <summary>The scenes of the story: what they say for a family, when each is due, and that each plays once.</summary>
    public sealed class ScenesTests
    {
        private static Progression NewFamily(ulong seed = 33)
        {
            var family = Progression.NewGame(new SeededRandom(seed));
            family.RenameHouse("Hartwell");
            return family;
        }

        private static void Next(Progression family, int seed)
        {
            if (!family.NeedsHeir) return;
            family.OfferChildren(new SeededRandom((ulong)seed));
            family.ChooseHeir(0);
        }

        private static RunReport Down(RunOutcome outcome, int floor, params BossId[] bosses)
        {
            var report = new RunReport { Outcome = outcome, Floor = floor, KillerName = outcome == RunOutcome.Fallen ? "Bone Hound" : null };
            foreach (var boss in bosses) report.Stats.BossesDefeated.Add(boss);
            return report;
        }

        /// <summary>A family with this many fallen heirs behind it and a living one.</summary>
        private static Progression WithFallen(int count)
        {
            var family = NewFamily();
            for (int i = 0; i < count; i++)
            {
                family.Record(Down(RunOutcome.Fallen, 1 + i % 12));
                Next(family, 100 + i);
            }

            Assert.That(family.Bloodline.All.Count(h => h.Fate == HeirFate.Fell), Is.EqualTo(count));
            return family;
        }

        private static string Words(Progression family, SceneId id, SceneShot shot) => Scenes.Build(family, id).Lines.Single(l => l.Shot == shot).Text;

        // ---------- What they say ----------

        [Test]
        public void The_opening_says_what_the_den_is_and_ends_on_the_title()
        {
            var script = Scenes.Build(NewFamily(), SceneId.Opening);
            Assert.That(script.Lines.Select(l => l.Shot), Is.EqualTo(new[]
            {
                SceneShot.DenAtNight, SceneShot.LanternsCatch, SceneShot.MouthLights, SceneShot.EyesOpen, SceneShot.Title,
            }), "the stone eyes open last, then the title");
            Assert.That(script.Lines[0].Text, Does.Contain("First Keeper").And.Contain("gold"));
            Assert.That(script.Lines[1].Text, Does.Contain("Gabalio"));
            Assert.That(script.Lines[3].Text, Does.Contain("your family"));
            Assert.That(script.Lines[4].Text, Is.EqualTo("Gabalio's Den"));
        }

        [Test]
        public void The_Keepers_scene_says_what_the_den_was_for_and_names_the_heir_the_house_and_what_it_took()
        {
            var family = NewFamily();
            family.Record(Down(RunOutcome.Fallen, 4));
            Next(family, 4);
            family.Record(Down(RunOutcome.Escaped, 6));
            Next(family, 5);
            var hero = family.Bloodline.Current;

            // On the spot, before the run is written down: this descent counts already.
            var there = Scenes.Build(family, SceneId.KeeperFalls, hero);
            string took = there.Lines.Single(l => l.Shot == SceneShot.WayDown).Text;
            Assert.That(took, Does.Contain("House of Hartwell").And.Contain(hero.Generation == 1 ? "1 generation " : hero.Generation + " generations").And.Contain("3 descents"));
            Assert.That(there.Lines.Single(l => l.Shot == SceneShot.HeirRefuses).Text, Does.Contain(hero.Title));
            Assert.That(there.Hero, Is.SameAs(hero));

            family.Record(Down(RunOutcome.Escaped, 15, BossId.FirstKeeper));
            Assert.That(Words(family, SceneId.KeeperFalls, SceneShot.WayDown), Is.EqualTo(took), "told from the save it is the same descent");
            Assert.That(Scenes.Build(family, SceneId.KeeperFalls).Hero, Is.SameAs(hero));

            // He tells of the bait and the two sons before he offers his place.
            string all = string.Join(" ", there.Lines.Select(l => l.Text));
            Assert.That(all.IndexOf("bait", System.StringComparison.Ordinal), Is.GreaterThan(0).And.LessThan(all.IndexOf("two sons", System.StringComparison.Ordinal)));
            Assert.That(all.IndexOf("two sons", System.StringComparison.Ordinal), Is.LessThan(all.IndexOf("Take the lantern", System.StringComparison.Ordinal)));

            // The hint at what waits below never gives his name away.
            foreach (var line in there.Lines) Assert.That(line.Text, Does.Not.Contain("Ultimate").And.Not.Contain("Gabalio").And.Not.Contain("18"));

            // Told again years later, it still tells the same descent.
            Next(family, 6);
            family.Record(Down(RunOutcome.Escaped, 7));
            Next(family, 7);
            Assert.That(Words(family, SceneId.KeeperFalls, SceneShot.WayDown), Is.EqualTo(took));
            Assert.That(Words(new Progression(family.ToSaveData()), SceneId.KeeperFalls, SceneShot.WayDown), Is.EqualTo(took), "and after a reload");
        }

        [Test]
        public void A_founder_who_did_it_on_the_first_descent_reads_in_the_singular()
        {
            var family = NewFamily();
            Assert.That(Scenes.Build(family, SceneId.KeeperFalls, family.Bloodline.Current).Lines.Single(l => l.Shot == SceneShot.WayDown).Text,
                Is.EqualTo("It took the House of Hartwell 1 generation and 1 descent to get here."));
            family.Record(Down(RunOutcome.Escaped, 15, BossId.FirstKeeper));
            Assert.That(Words(family, SceneId.KeeperFalls, SceneShot.WayDown), Is.EqualTo("It took the House of Hartwell 1 generation and 1 descent to get here."));
        }

        [Test]
        public void One_fallen_heir_and_sixty_and_none_each_get_their_own_words()
        {
            var none = NewFamily();
            none.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            var script = Scenes.Build(none, SceneId.UltimateFalls);
            Assert.That(script.Names, Is.Empty);
            Assert.That(script.Unnamed, Is.Zero);
            Assert.That(Words(none, SceneId.UltimateFalls, SceneShot.NamesRise), Is.EqualTo("Nobody of the House of Hartwell was down there. Plenty of others were."));

            var one = WithFallen(1);
            script = Scenes.Build(one, SceneId.UltimateFalls, one.Bloodline.Current);
            Assert.That(script.Names.Select(h => h.Id), Is.EqualTo(new[] { one.Bloodline.Founder.Id }), "on the spot, before the run is written down");
            one.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            script = Scenes.Build(one, SceneId.UltimateFalls);
            Assert.That(script.Names.Select(h => h.Id), Is.EqualTo(new[] { one.Bloodline.Founder.Id }));
            Assert.That(Words(one, SceneId.UltimateFalls, SceneShot.NamesRise), Is.EqualTo("One of the House of Hartwell goes home tonight."));

            var many = WithFallen(60);
            many.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            script = Scenes.Build(many, SceneId.UltimateFalls);
            Assert.That(script.Names.Count, Is.EqualTo(Scenes.MaxNames), "a big house names the first forty, as the credits do");
            Assert.That(script.Unnamed, Is.EqualTo(20), "and counts the rest");
            Assert.That(script.Names.All(h => h.Fate == HeirFate.Fell), Is.True);
            Assert.That(script.Names.Select(h => h.Id), Is.Ordered, "oldest first");
            Assert.That(Words(many, SceneId.UltimateFalls, SceneShot.NamesRise), Is.EqualTo("60 of the House of Hartwell go home tonight."));
        }

        [Test]
        public void Every_spoken_line_has_its_own_id_and_a_length_a_voice_can_keep()
        {
            var used = new HashSet<string>();
            foreach (var id in Scenes.All)
            {
                foreach (var line in Scenes.Build(NewFamily(), id).Lines)
                {
                    if (line.Silent)
                    {
                        Assert.That(line.Seconds, Is.InRange(1.5, 4.0), id + " " + line.Shot + ": a picture without words is short");
                        Assert.That(line.Id, Is.Null);
                        continue;
                    }

                    Assert.That(line.Id, Is.Not.Null.And.Not.Empty);
                    Assert.That(used.Add(line.Id), Is.True, line.Id + " is said twice");
                    if (line.Voiced) Assert.That(SceneLines.Get(line.Id).Text, Is.EqualTo(line.Text));
                }
            }

            foreach (var words in SceneLines.All)
            {
                Assert.That(used, Does.Contain(words.Id), "a line no scene says");
                Assert.That(words.Text, Does.Not.Contain("{").And.Not.Match("[0-9]"), words.Id + " is meant for a voice: no names, no numbers");
                Assert.That(words.Text.Length, Is.LessThanOrEqualTo(88), words.Id + " has to fit two lines on a phone");
                double pace = words.Text.Split(' ').Length / words.Seconds;
                Assert.That(pace, Is.InRange(1.4, 2.9), words.Id + ": words a second");
            }
        }

        [Test]
        public void Only_the_end_says_out_loud_whose_place_it_was()
        {
            // What a player learns, and in which order: nobody but the First Keeper explains the bait, nobody but Gabalio says "cousin".
            foreach (var words in SceneLines.All)
            {
                if (!words.Id.StartsWith("keeper.", System.StringComparison.Ordinal)) Assert.That(words.Text, Does.Not.Contain("bait"), words.Id);
                if (words.Id != "galio.end.3") Assert.That(words.Text, Does.Not.Contain("cousin"), words.Id);
            }
        }

        [Test]
        public void The_heir_who_took_the_key_is_named_even_if_the_same_descent_killed_them()
        {
            var family = NewFamily();
            var hero = family.Bloodline.Current;
            family.Record(Down(RunOutcome.Fallen, 19, BossId.FirstKeeper, BossId.UltimateGalio));
            var script = Scenes.Build(family, SceneId.UltimateFalls);
            Assert.That(script.Hero, Is.SameAs(hero));
            Assert.That(Words(family, SceneId.UltimateFalls, SceneShot.KeyTaken), Does.Contain(hero.Title));
            Assert.That(script.Names.Select(h => h.Id), Is.EqualTo(new[] { hero.Id }), "and is among those who did not come back");
        }

        // ---------- When they play ----------

        [Test]
        public void The_opening_is_due_once_before_the_house_is_named_and_never_later()
        {
            var family = Progression.NewGame(new SeededRandom(5));
            Assert.That(Scenes.OpeningDue(family), Is.True);
            family.MarkSeen(SceneId.Opening);
            Assert.That(Scenes.OpeningDue(family), Is.False);

            var named = NewFamily();
            Assert.That(Scenes.OpeningDue(named), Is.False, "a house with a name is past its beginning");
        }

        [Test]
        public void Each_warden_is_mourned_once_where_he_falls_and_only_on_the_familys_own_descents()
        {
            var family = NewFamily();
            var scenes = new Dictionary<BossId, SceneId>
            {
                [BossId.Galio] = SceneId.GalioFalls,
                [BossId.Hexmother] = SceneId.HexmotherFalls,
                [BossId.Colossus] = SceneId.ColossusFalls,
                [BossId.ShadeKnight] = SceneId.ShadeKnightFalls,
                [BossId.FirstKeeper] = SceneId.KeeperFalls,
                [BossId.UltimateGalio] = SceneId.UltimateFalls,
            };
            foreach (var info in BossCatalog.All)
            {
                Assert.That(Scenes.DueAtFall(family, GameModeId.Bloodline, info.Id), Is.EqualTo(scenes[info.Id]));
                foreach (var mode in new[] { GameModeId.Classic, GameModeId.BossRush, GameModeId.Gauntlet, GameModeId.DailyDen }) Assert.That(Scenes.DueAtFall(family, mode, info.Id), Is.Null, mode + " " + info.Id);
                family.MarkSeen(scenes[info.Id]);
                Assert.That(Scenes.DueAtFall(family, GameModeId.Bloodline, info.Id), Is.Null, "once per family");
                Assert.That(Scenes.DueAtFall(new Progression(family.ToSaveData()), GameModeId.Bloodline, info.Id), Is.Null, "also after a reload");
            }
        }

        [Test]
        public void A_family_that_is_already_far_meets_the_wardens_as_old_acquaintances()
        {
            var family = NewFamily();
            family.Record(Down(RunOutcome.Escaped, 9, BossId.Galio, BossId.Hexmother, BossId.Colossus));
            var old = Old(family.ToSaveData());
            Assert.That(Scenes.DueAtFall(old, GameModeId.Bloodline, BossId.Hexmother), Is.Null);
            Assert.That(Scenes.CanWatch(old, SceneId.HexmotherFalls), Is.True, "her scene is in the Codex");
            Assert.That(Scenes.Build(old, SceneId.HexmotherFalls).Hero, Is.SameAs(old.Bloodline.Founder), "with the heir who beat her first");
            Assert.That(Scenes.CanWatch(old, SceneId.ShadeKnightFalls), Is.False);
            Assert.That(Scenes.DueAtFall(old, GameModeId.Bloodline, BossId.ShadeKnight), Is.EqualTo(SceneId.ShadeKnightFalls), "what is ahead still plays");
        }

        [Test]
        public void A_warden_beaten_out_of_the_scenes_sight_waits_in_the_Codex_and_never_plays_in_the_Hall()
        {
            var family = NewFamily();
            family.Record(Down(RunOutcome.Escaped, 6, BossId.Galio, BossId.Hexmother));
            Assert.That(Scenes.Due(family), Is.Empty);
            Assert.That(Scenes.CanWatch(family, SceneId.GalioFalls), Is.True);
            Assert.That(Scenes.CanWatch(family, SceneId.Opening), Is.True, "the opening will not come by itself any more");
            Assert.That(Scenes.CanWatch(NewFamily(), SceneId.Opening), Is.False, "it is still to come");
        }

        [Test]
        public void Each_boss_scene_is_due_once_when_its_boss_first_falls()
        {
            var family = NewFamily();
            Assert.That(Scenes.Due(family), Is.Empty);
            family.Record(Down(RunOutcome.Escaped, 12, BossId.Galio, BossId.Hexmother));
            Assert.That(Scenes.Due(family), Is.Empty, "the smaller scenes never play in the Hall");
            Next(family, 3);

            family.Record(Down(RunOutcome.Escaped, 15, BossId.FirstKeeper));
            Assert.That(Scenes.Due(family), Is.EqualTo(new[] { SceneId.KeeperFalls }));
            Assert.That(Scenes.Due(new Progression(family.ToSaveData())), Is.EqualTo(new[] { SceneId.KeeperFalls }), "closing the game on the summary does not lose it");
            family.MarkSeen(SceneId.KeeperFalls);
            Next(family, 4);
            family.Record(Down(RunOutcome.Escaped, 15, BossId.FirstKeeper));
            Assert.That(Scenes.Due(family), Is.Empty, "once per family");
            Next(family, 5);

            family.Record(Down(RunOutcome.Fallen, 19, BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(Scenes.Due(family), Is.EqualTo(new[] { SceneId.UltimateFalls }));
            family.MarkSeen(SceneId.UltimateFalls);
            Assert.That(Scenes.Due(family), Is.Empty);
        }

        [Test]
        public void Both_bosses_beaten_in_one_descent_play_in_the_order_they_fell()
        {
            var family = NewFamily();
            var summary = family.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            var due = Scenes.Due(family);
            Assert.That(due, Is.EqualTo(new[] { SceneId.KeeperFalls, SceneId.UltimateFalls }));
            Assert.That(Scenes.CreditsAfter(family, summary, due), Is.EqualTo(CreditsKind.Ending), "one roll of credits, the whole one");
        }

        [Test]
        public void The_secret_bosss_first_fall_brings_the_reprise_and_only_the_first()
        {
            var family = NewFamily();
            family.Record(Down(RunOutcome.Escaped, 15, BossId.FirstKeeper));
            family.CreditsSeen = true;
            family.MarkSeen(SceneId.KeeperFalls);
            Next(family, 4);

            var first = family.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(first.FirstFalls, Is.EqualTo(new[] { BossId.UltimateGalio }));
            Assert.That(Scenes.CreditsAfter(family, first, null), Is.EqualTo(CreditsKind.Reprise));
            Assert.That(Scenes.CreditsAfter(family, null, new[] { SceneId.UltimateFalls }), Is.EqualTo(CreditsKind.Reprise), "also when the scene plays at the next launch");
            Next(family, 5);

            var again = family.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(again.FirstFalls, Is.Empty);
            Assert.That(Scenes.CreditsAfter(family, again, null), Is.Null);
        }

        // ---------- The save ----------

        [Test]
        public void What_was_seen_survives_a_reload_and_a_second_mark_saves_nothing()
        {
            var family = NewFamily();
            int changes = 0;
            family.Changed += () => changes++;
            family.MarkSeen(SceneId.Opening);
            family.MarkSeen(SceneId.Opening);
            Assert.That(changes, Is.EqualTo(1));
            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.HasSeen(SceneId.Opening), Is.True);
            Assert.That(loaded.HasSeen(SceneId.KeeperFalls), Is.False);
        }

        [Test]
        public void An_older_save_is_never_shown_the_opening_and_keeps_what_it_has_done()
        {
            // An old save whose house was never named and that never went down: still not a first launch.
            var idle = Old(Progression.NewGame(new SeededRandom(5)).ToSaveData());
            Assert.That(Scenes.OpeningDue(idle), Is.False);
            Assert.That(Scenes.Due(idle), Is.Empty);
            Assert.That(idle.HoldsTheKey, Is.False);

            // One that beat both bosses in 0.9: nothing plays by itself, both scenes are there to watch, the mark is on.
            var done = NewFamily();
            done.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            var old = Old(done.ToSaveData());
            Assert.That(Scenes.Due(old), Is.Empty);
            Assert.That(old.HasSeen(SceneId.KeeperFalls) && old.HasSeen(SceneId.UltimateFalls), Is.True);
            Assert.That(old.HoldsTheKey, Is.True, "the gold eyes and the key come at once");
            Assert.That(Words(old, SceneId.KeeperFalls, SceneShot.WayDown), Does.Contain("1 descent "), "counted from the tree");

            // One that has only beaten the Keeper still has the secret scene ahead of it.
            var half = NewFamily();
            half.Record(Down(RunOutcome.Escaped, 15, BossId.FirstKeeper));
            var oldHalf = Old(half.ToSaveData());
            Assert.That(oldHalf.HasSeen(SceneId.UltimateFalls), Is.False);
            Next(oldHalf, 8);
            oldHalf.Record(Down(RunOutcome.Escaped, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(Scenes.Due(oldHalf), Is.EqualTo(new[] { SceneId.UltimateFalls }));
        }

        /// <summary>The save as a game before 1.0 wrote it: none of the scene fields.</summary>
        private static Progression Old(SaveData save)
        {
            save.settings.scenesSeen = new List<string>();
            save.settings.scenesKept = false;
            save.bloodline.sagaDescents = 0;
            return new Progression(save);
        }

        [Test]
        public void The_key_is_the_familys_from_the_secret_bosss_fall_until_everything_is_reset()
        {
            var family = NewFamily();
            Assert.That(family.HoldsTheKey, Is.False);
            family.Record(Down(RunOutcome.Fallen, 18, BossId.FirstKeeper, BossId.UltimateGalio));
            Assert.That(family.HoldsTheKey, Is.True);
            Assert.That(new Progression(family.ToSaveData()).HoldsTheKey, Is.True);
            foreach (var scene in Scenes.All) family.MarkSeen(scene);

            family.StartOver(new SeededRandom(9));
            Assert.That(family.HoldsTheKey, Is.False);
            foreach (var scene in Scenes.All) Assert.That(family.HasSeen(scene), Is.False, scene + " belongs to the family that is gone");
            Assert.That(Scenes.OpeningDue(family), Is.True, "a new family begins at the beginning");
            Assert.That(family.SagaDescents, Is.Zero);
        }

        [Test]
        public void The_developer_houses_have_their_scenes_behind_them()
        {
            foreach (var preset in new[] { DevPreset.Maxed, DevPreset.Half })
            {
                var house = DevHouse.Build(5, null, preset);
                Assert.That(Scenes.OpeningDue(house), Is.False, preset.ToString());
                Assert.That(Scenes.Due(house), Is.Empty, preset.ToString());
                Assert.That(house.HasSeen(SceneId.Opening), Is.True, preset.ToString());
            }
        }

        [Test]
        public void Every_scene_has_a_page_title_and_only_the_last_is_secret()
        {
            Assert.That(Scenes.All.Select(Scenes.TitleOf).Distinct().Count(), Is.EqualTo(Scenes.All.Count));
            foreach (var id in Scenes.All) Assert.That(Scenes.AboutOf(id), Is.Not.Empty);
            Assert.That(Scenes.All.Where(Scenes.IsSecret), Is.EqualTo(new[] { SceneId.UltimateFalls }));
        }
    }
}
