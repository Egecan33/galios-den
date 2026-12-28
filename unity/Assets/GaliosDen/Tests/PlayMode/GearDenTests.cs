using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// Gear in the den and at the end of a run: the drop and the satchel, the
    /// recovery card, the shade that speaks of its body, the summary's lines.
    /// The run is the real one; the kills that would take minutes to bring
    /// about are staged by raising the run's own events.
    /// </summary>
    public sealed class GearDenTests
    {
        private static int _fallenId;

        [TearDown]
        public void TearDown()
        {
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        private static GameDirector Director => GameDirector.Current;

        /// <summary>Raises one of the run's events as the run would, so everything listening to the real run answers.</summary>
        internal static void Raise(Run run, string name, object argument)
        {
            var field = typeof(Run).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Run has no event " + name);
            var handler = (Delegate)field.GetValue(run);
            Assert.That(handler, Is.Not.Null, "nothing listens to the run's " + name);
            handler.DynamicInvoke(argument);
        }

        /// <summary>Loads the game, descends and waits for the first enemy to stand in the corridor.</summary>
        internal static IEnumerator Descend(Action<Progression> prepare)
        {
            yield return UiHarness.Load(prepare);
            yield return UiHarness.Resolution(1080, 1920);
            yield return UiHarness.Wait(0.4f);
            UiHarness.Context.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < until && (Director.Run == null || Director.Presenter.Enemy == null)) yield return null;
            Assert.That(Director.Run, Is.Not.Null, "the run did not start");
            Assert.That(Director.Presenter.Enemy, Is.Not.Null, "no enemy walked in");
            yield return UiHarness.Wait(1.3f);
        }

        internal static IEnumerator Until(Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !done()) yield return null;
        }

        /// <summary>The heir falls on floor 2 carrying gear, so a body lies there holding it; a child takes over.</summary>
        internal static void LeaveBody(Progression family)
        {
            _fallenId = family.Bloodline.Current.Id;
            var fall = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 2, GoldCarried = 120, KillerName = "a Bone Archer" };
            fall.Stats.Kills = 6;
            fall.Stats.GearFound.Add(ArmoryTests.Item("gravemoss-mail", GearRarity.Epic));
            fall.Stats.GearFound.Add(ArmoryTests.Item("bone-handled-axe", GearRarity.Rare));
            fall.Stats.GearFound.Add(ArmoryTests.Item("mud-caked-boots", GearRarity.Common));
            family.Record(fall);
            family.OfferChildren(new SeededRandom(5));
            family.ChooseHeir(0);
            family.TutorialDone = true;
        }

        // ---------- The drop and the satchel ----------

        [UnityTest]
        public IEnumerator A_drops_name_waits_for_the_killing_blows_word()
        {
            yield return Descend(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            var run = Director.Run;
            var hit = typeof(CombatPresenter).GetMethod("OnEnemyHit", BindingFlags.Instance | BindingFlags.NonPublic);
            hit.Invoke(Director.Presenter, new object[] { new DuelEvent(DuelEventKind.EnemyHit, 1, source: BlowSource.Finisher) });
            var mail = ArmoryTests.Item("gravemoss-mail", GearRarity.Epic);
            run.Stats.GearFound.Add(mail);
            Raise(run, nameof(Run.GearDropped), mail);
            yield return null;
            Assert.That(Director.Presenter.Drops.Playing, Is.EqualTo(1), "the item itself does not wait");
            Assert.That(c.Popups.LastFloat ?? string.Empty, Does.Not.Contain(mail.Name), "the item's name comes up under FINISHER");
            yield return UiHarness.Wait(1.1f);
            Assert.That(c.Popups.LastFloat, Does.Contain(mail.Name), "the name comes once the word has gone");
        }

        [UnityTest]
        public IEnumerator A_drop_shows_its_item_and_the_satchel_counts_it()
        {
            yield return Descend(family => family.TutorialDone = true);
            var c = UiHarness.Context;
            var run = Director.Run;
            var presenter = Director.Presenter;
            Assert.That(c.Hud.SatchelShown, Is.False, "the satchel shows with nothing in it");
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(0));

            var mail = ArmoryTests.Item("gravemoss-mail", GearRarity.Epic);
            run.Stats.GearFound.Add(mail);
            Raise(run, nameof(Run.GearDropped), mail);
            yield return null;
            Assert.That(presenter.Drops, Is.Not.Null, "the drop was not shown");
            Assert.That(presenter.Drops.Last, Is.SameAs(mail));
            Assert.That(presenter.Drops.Playing, Is.EqualTo(1));
            Assert.That(c.Popups.LastFloat, Does.Contain(mail.Name), "the drop does not name its item");
            Assert.That(c.Popups.LastFloat, Does.Contain("EPIC"), "the drop does not name its rarity");
            Assert.That(c.Hud.SatchelShown, Is.True, "the satchel is not there for the item to fly to");
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(0), "the satchel counted the item before it arrived");
            yield return UiHarness.Wait(0.75f);
            yield return UiHarness.Capture("den-drop");

            yield return Until(() => presenter.Drops.Playing == 0, 5f);
            Assert.That(presenter.Drops.Playing, Is.EqualTo(0), "the drop never reached the satchel");
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(1));

            var ring = ArmoryTests.Item("signet-of-dust", GearRarity.Legendary);
            run.Stats.GearFound.Add(ring);
            Raise(run, nameof(Run.GearDropped), ring);
            yield return Until(() => presenter.Drops.Playing == 0, 5f);
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(2));
            Assert.That(presenter.Drops.Shown, Is.EqualTo(2));

            // The satchel sits in the top band with the other controls, big enough for a thumb.
            var problems = UiHarness.Problems("HUD", new[] { "Pause", "Floor", "Gold", "Satchel", "Enemy" });
            Assert.That(problems, Is.Empty);
            var size = c.Hud.SatchelTarget.rect.size;
            Assert.That(size.x, Is.GreaterThanOrEqualTo(96f));
            Assert.That(size.y, Is.GreaterThanOrEqualTo(96f));
            yield return UiHarness.Capture("den-satchel-hud");

            // Tapping it lists what is carried, with the fight waiting, and says it is only kept by escaping.
            c.Hud.SatchelTarget.GetComponent<Button>().onClick.Invoke();
            yield return UiHarness.Wait(0.5f);
            var sheet = Director.Satchel;
            Assert.That(sheet, Is.Not.Null, "tapping the satchel opened nothing");
            Assert.That(sheet.Visible, Is.True);
            Assert.That(sheet.Shown, Is.EqualTo(2));
            Assert.That(sheet.Card(0).Item, Is.SameAs(mail));
            Assert.That(sheet.Card(1).Item, Is.SameAs(ring));
            Assert.That(sheet.CountText, Does.Contain("2 ITEMS"));
            Assert.That(SatchelSheet.Reminder, Does.Contain("escapes"));
            Assert.That(UiHarness.Find("Satchel/Card/Reminder").activeInHierarchy, Is.True);
            Assert.That(c.Time.Paused, Is.True, "the fight goes on under the list");
            yield return UiHarness.Capture("den-satchel");

            sheet.CloseButton.Press();
            yield return null;
            Assert.That(sheet.Visible, Is.False);
            Assert.That(c.Time.Paused, Is.False, "the fight did not go on after the list closed");
        }

        [UnityTest]
        public IEnumerator Reduced_motion_shortens_the_drop()
        {
            yield return Descend(family =>
            {
                family.TutorialDone = true;
                family.ReducedMotion = true;
            });
            var c = UiHarness.Context;
            var run = Director.Run;
            var item = ArmoryTests.Item("bone-handled-axe", GearRarity.Rare);
            run.Stats.GearFound.Add(item);
            float started = Time.realtimeSinceStartup;
            Raise(run, nameof(Run.GearDropped), item);
            yield return Until(() => Director.Presenter.Drops.Playing == 0, 5f);
            float took = Time.realtimeSinceStartup - started;
            float full = GearDropFx.PopSeconds + GearDropFx.HoverSeconds + GearDropFx.FlySeconds;
            Assert.That(took, Is.LessThan(full * 0.85f), "Reduced Motion did not shorten the drop");
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(1));
        }

        // ---------- Recovery ----------

        [UnityTest]
        public IEnumerator Laying_a_shade_to_rest_shows_what_its_body_gave_back()
        {
            yield return Descend(LeaveBody);
            var c = UiHarness.Context;
            var family = c.Progression;
            var run = Director.Run;
            var presenter = Director.Presenter;
            Assert.That(family.Bloodline.TryGet(_fallenId, out var fallen), Is.True);
            var body = family.BodyOf(fallen.Id);
            Assert.That(body, Is.Not.Null, "the fall left no body");
            Assert.That(body.Count, Is.GreaterThanOrEqualTo(3));

            var back = new[] { body.Best, body.Items.First(i => !ReferenceEquals(i, body.Best)) };
            var recovery = new GearRecovery(fallen, back, body.Count);
            run.Stats.GearFound.AddRange(back);
            run.Stats.GearRecoveries.Add(recovery);
            Raise(run, nameof(Run.GearRecovered), recovery);
            yield return UiHarness.Wait(CombatPresenter.RecoveryDelay + 0.6f);

            var card = presenter.Recovery;
            Assert.That(card, Is.Not.Null, "no recovery card");
            Assert.That(card.Showing, Is.True);
            Assert.That(card.Last, Is.SameAs(recovery));
            Assert.That(card.TitleText, Does.Contain(fallen.Name.ToUpperInvariant()), "the card does not say whose body it was");
            Assert.That(card.ItemsText, Does.Contain(back[0].Name));
            Assert.That(card.ItemsText, Does.Contain(back[1].Name));
            Assert.That(card.LeftText, Does.Contain((body.Count - 2).ToString()), "the card does not say what was left behind");
            Assert.That(card.LeftText, Does.Contain("lost for good"));
            Assert.That(c.Hud.SatchelCount, Is.EqualTo(2), "the satchel did not count the recovered gear");
            yield return UiHarness.Capture("den-recovery");

            yield return Until(() => !card.Showing, RecoveryCard.Life + 2f);
            Assert.That(card.Showing, Is.False, "the card never left");
        }

        [UnityTest]
        public IEnumerator A_shade_says_its_body_still_holds_gear()
        {
            yield return Descend(LeaveBody);
            var c = UiHarness.Context;
            var family = c.Progression;
            var run = Director.Run;
            Assert.That(family.Bloodline.TryGet(_fallenId, out var fallen), Is.True);
            var body = family.BodyOf(fallen.Id);
            Assert.That(family.BodiesOn(body.Floor).Count, Is.EqualTo(1));

            // An ordinary enemy says its own line.
            Assert.That(Director.Presenter.LastQuote, Is.Not.EqualTo(CombatPresenter.ShadeGearQuote));
            Assert.That(c.Hud.EnemyNote, Does.Not.Contain("Its body still holds"));

            var enemy = new StandardEnemy(EnemyCatalog.FallenKin(fallen), body.Floor, 1, new SeededRandom(3));
            var shade = new Encounter(body.Floor, FourthSlot.Slot, 1, enemy, 5);
            shade.UseShadeMoves(fallen, body.Floor);
            Assert.That(shade.IsFallenKin, Is.True);
            Raise(run, nameof(Run.EncounterStarted), shade);
            yield return UiHarness.Wait(0.6f);

            Assert.That(Director.Presenter.LastQuote, Is.EqualTo(CombatPresenter.ShadeGearQuote), "the shade does not speak of its body");
            Assert.That(c.Hud.EnemyNote, Does.Contain("Its body still holds"));
            Assert.That(c.Hud.EnemyNote, Does.Contain(body.Best.Name), "the note does not name the best item on the body");
            Assert.That(c.Hud.EnemyNote, Does.Contain((body.Count - 1) + " more"));
            yield return UiHarness.Wait(0.5f);
            yield return UiHarness.Capture("den-shade");
        }

        // ---------- The gate and the summary ----------

        [UnityTest]
        public IEnumerator The_gate_counts_the_gear_at_stake()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true);
            yield return UiHarness.Resolution(1080, 1920);
            var gate = UiHarness.Context.Gate;
            gate.Show(2, 340, 80, 120, null, 0, 3);
            yield return UiHarness.Wait(0.5f);
            Assert.That(gate.CarryText, Does.Contain("3 gear"));
            Assert.That(gate.WarningText, Does.Contain("the gear you found"));
            yield return UiHarness.Capture("gate-gear");
            gate.Show(2, 340, 80, 120, null, 0);
            Assert.That(gate.CarryText, Does.Not.Contain("gear"));
        }

        [UnityTest]
        public IEnumerator An_escape_lists_gear_banked_shards_recovered_and_broken()
        {
            RunSummary summary = null;
            Heir heir = null;
            Heir fallen = null;
            GearItem[] back = null;
            yield return UiHarness.Load(family =>
            {
                // The founder falls wearing nothing, so the body holds exactly what was carried; the child is then outfitted.
                LeaveBody(family);
                ArmoryTests.Stock(family, 0);
                family.Bloodline.TryGet(_fallenId, out fallen);
                var body = family.BodyOf(fallen.Id);
                back = new[] { body.Best };

                heir = family.Bloodline.Current;
                var escape = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Escaped, Floor = 7, GoldCarried = 900 };
                escape.Stats.Kills = 4000;
                escape.Stats.HitsTaken = 4000;
                escape.Stats.FloorsCleared = 400;
                escape.Stats.GearFound.Add(ArmoryTests.Item("rusted-barbute", GearRarity.Epic));
                escape.Stats.GearFound.Add(ArmoryTests.Item("gilded-tooth", GearRarity.Uncommon)); // owned already: a copy
                escape.Stats.GearFound.AddRange(back);
                escape.Stats.ShadesLaidToRest.Add(fallen.Id);
                escape.Stats.GearRecoveries.Add(new GearRecovery(fallen, back, body.Count));
                summary = family.Record(escape);
            });
            yield return UiHarness.Resolution(1080, 1920);
            Assert.That(summary.GearBanked.Count, Is.EqualTo(3));
            Assert.That(summary.GearShards, Is.GreaterThan(0), "the copy gave no shards");
            Assert.That(summary.GearBroke.Count, Is.GreaterThan(0), "four thousand fights broke nothing");

            var view = UiHarness.Context.Summary;
            view.Show(new RunEnd { Escaped = true, Floor = 7, GoldCarried = 900, Kills = 40, Mode = GameModeId.Bloodline }, summary, heir);
            yield return UiHarness.Wait(2.6f);

            var lines = view.Lines;
            string banked = lines.FirstOrDefault(l => l.StartsWith("Gear banked"));
            Assert.That(banked, Is.Not.Null, "no line for the gear banked");
            Assert.That(banked, Does.Contain("Rusted Barbute"));
            Assert.That(banked, Does.Not.Contain("Gilded Tooth"), "a copy is listed as banked gear");
            string shards = lines.FirstOrDefault(l => l.Contains("shards"));
            Assert.That(shards, Is.Not.Null, "no line for the shards gained");
            Assert.That(shards, Does.Contain("+" + summary.GearShards));
            string recovered = lines.FirstOrDefault(l => l.StartsWith("From " + fallen.Name + "'s body"));
            Assert.That(recovered, Is.Not.Null, "no line for the gear recovered");
            Assert.That(recovered, Does.Contain(back[0].Name));
            Assert.That(recovered, Does.Contain("left behind"));
            string broke = lines.FirstOrDefault(l => l.StartsWith("Broke"));
            Assert.That(broke, Is.Not.Null, "no line for the gear that broke");
            Assert.That(broke, Does.Contain(summary.GearBroke[0].Name).Or.Contain("more"));
            Assert.That(view.BrokeRow, Is.Not.Null);
            Assert.That(view.BodyRow, Is.Null, "an escape left a body");
            Assert.That(lines.Any(l => l.StartsWith("Gear lost")), Is.False);

            // Every line sits between the numbers and the button.
            var space = UiHarness.Find("RunSummary").GetComponent<RectTransform>();
            var button = UiHarness.LocalRect(space, view.ContinueButton.Rect);
            foreach (var row in UiHarness.Find("RunSummary/Extras").GetComponentsInChildren<CanvasGroup>())
            {
                var rect = UiHarness.LocalRect(space, (RectTransform)row.transform);
                Assert.That(rect.yMin, Is.GreaterThan(button.yMax), row.name + " runs under the button");
            }

            yield return UiHarness.Capture("summary-gear-escape");
        }

        [UnityTest]
        public IEnumerator A_fall_lists_gear_lost_and_what_stayed_on_the_body()
        {
            RunSummary summary = null;
            Heir heir = null;
            yield return UiHarness.Load(family =>
            {
                ArmoryTests.Stock(family, 0);
                heir = family.Bloodline.Current;
                var fall = new RunReport { Mode = GameModeId.Bloodline, Outcome = RunOutcome.Fallen, Floor = 6, GoldCarried = 310, KillerName = "The Hexmother" };
                fall.Stats.Kills = 21;
                fall.Stats.GearFound.Add(ArmoryTests.Item("rusted-barbute", GearRarity.Epic));
                fall.Stats.GearFound.Add(ArmoryTests.Item("mud-caked-boots", GearRarity.Rare));
                summary = family.Record(fall);
            });
            yield return UiHarness.Resolution(1080, 1920);
            Assert.That(summary.GearLost.Count, Is.EqualTo(2));
            Assert.That(summary.GearBody, Is.Not.Null);
            Assert.That(summary.GearBody.Floor, Is.EqualTo(6));

            var view = UiHarness.Context.Summary;
            view.Show(new RunEnd { Escaped = false, Floor = 6, GoldCarried = 310, Kills = 21, Killer = "The Hexmother", Mode = GameModeId.Bloodline }, summary, heir);
            yield return UiHarness.Wait(2.4f);

            var lines = view.Lines;
            string lost = lines.FirstOrDefault(l => l.StartsWith("Gear lost in the den"));
            Assert.That(lost, Is.Not.Null, "no line for the gear lost");
            Assert.That(lost, Does.Contain("Rusted Barbute"));
            string onBody = lines.FirstOrDefault(l => l.Contains("left on " + heir.Name + "'s body on floor 6"));
            Assert.That(onBody, Is.Not.Null, "no line says what stayed on the body, and where: " + string.Join(" | ", lines));
            Assert.That(onBody, Does.Contain(summary.GearBody.Best.Name));
            // Worn gear that left the stash with the heir is named apart from the gear found on the way.
            string worn = lines.FirstOrDefault(l => l.StartsWith("Worn gear that fell too"));
            Assert.That(worn != null, Is.EqualTo(summary.GearLeftEquipped.Count > 0));
            if (worn != null) Assert.That(summary.GearLeftEquipped.Any(i => worn.Contains(i.Name)), Is.True, "the line names none of the worn gear that fell: " + worn);
            Assert.That(view.BodyRow, Is.Not.Null);
            Assert.That(lines.Any(l => l.StartsWith("Gear banked")), Is.False);
            yield return UiHarness.Capture("summary-gear-fall");
        }
    }
}
