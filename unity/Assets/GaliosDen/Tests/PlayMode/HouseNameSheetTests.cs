using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The player names the house: a new family meets the sheet first, the
    /// Hall's house line opens it again, and the game's language decides the
    /// names. Saves go to a slot of their own, never the player's.
    /// </summary>
    public sealed class HouseNameSheetTests
    {
        private const string Slot = "test-house-name";

        [SetUp]
        public void SetUp() => new SaveService(Slot).Clear();

        [TearDown]
        public void TearDown()
        {
            WebBridge.PromptOverride = null;
            new SaveService(Slot).Clear();
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        /// <summary>Loads the game with these launch options and waits for the Hall.</summary>
        private static IEnumerator Boot(LaunchOptions options, System.Action<Progression> prepare = null)
        {
            LaunchOptions.Override = options;
            GameBootstrap.PrepareFamily = family =>
            {
                foreach (var lesson in LessonCatalog.All) family.MarkLearned(lesson);
                prepare?.Invoke(family);
            };
            yield return SceneManager.LoadSceneAsync("Main");
            GameBootstrap.PrepareFamily = null;
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
            yield return null;
        }

        private static LaunchOptions Naming(string language = null, string autopilot = null) =>
            LaunchOptions.Create(autopilot, speed: 1f, seed: 7, fresh: true, nameHouse: true, language: language);

        private static LaunchOptions Saved(string language = null) =>
            LaunchOptions.Create(null, speed: 1f, seed: 7, fresh: false, nameHouse: true, language: language, saveSlot: Slot);

        /// <summary>The object a tap at the centre of <paramref name="target"/> would land on.</summary>
        private static GameObject TopHitAt(RectTransform target)
        {
            var canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, (corners[0] + corners[2]) * 0.5f);
            var pointer = new PointerEventData(EventSystem.current) { position = screen };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        [UnityTest]
        public IEnumerator A_new_family_is_asked_to_name_its_house_before_anything_else()
        {
            yield return Boot(Naming());
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            Assert.That(sheet.Open, Is.True, "a fresh save did not open the sheet");
            Assert.That(sheet.Founding, Is.True);
            Assert.That(sheet.Heading, Is.EqualTo("NAME YOUR HOUSE"));
            Assert.That(sheet.ConfirmWords, Is.EqualTo("FOUND THE HOUSE"));
            Assert.That(sheet.Message, Is.Empty);
            Assert.That(c.Progression.AwaitsHouseName, Is.True);
            Assert.That(sheet.Suggestion, Is.EqualTo(c.Progression.Bloodline.FamilyName), "the suggestion is the name rolled with the family");
            Assert.That(HouseName.IsValid(sheet.Suggestion), Is.True);
            Assert.That(c.Hall.Foundings, Is.EqualTo(0), "the founding banner waits for the name");

            // The sheet lies over the Hall and takes the taps meant for it.
            yield return new WaitForSecondsRealtime(0.5f);
            var descend = c.Hall.DescendPage.DescendButton.Rect;
            var hit = TopHitAt(descend);
            Assert.That(hit, Is.Not.Null, "nothing under the pointer");
            Assert.That(hit.transform.IsChildOf(sheet.transform), Is.True, hit.name + " takes a tap meant for the sheet");

            // The first naming cannot be closed without a name.
            sheet.Close();
            UiHarness.Find("HouseName/Scrim").GetComponent<Button>().onClick.Invoke();
            Assert.That(sheet.Open, Is.True);
            Assert.That(UiHarness.Find("HouseName/Card/Close").activeSelf, Is.False, "a founding shows no way out but a name");
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));

            sheet.ConfirmButton.Press();
            Assert.That(sheet.Open, Is.False);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(sheet.gameObject.activeSelf, Is.False, "the sheet stayed over the Hall");
            hit = TopHitAt(descend);
            Assert.That(hit != null && hit.transform.IsChildOf(descend), Is.True, "the Hall is not reachable after naming");
        }

        [UnityTest]
        public IEnumerator The_layer_of_sheets_still_draws_when_the_founding_banner_has_gone()
        {
            yield return Boot(Naming());
            var c = UiHarness.Context;
            c.HouseName.ConfirmButton.Press();
            var overlay = c.Ui.Overlay;
            var banner = overlay.Find("Founding");
            Assert.That(banner, Is.Not.Null);
            float until = Time.realtimeSinceStartup + 15f;
            while (banner != null && banner.gameObject.activeSelf && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(banner == null || !banner.gameObject.activeSelf, Is.True, "the banner stayed");

            // Left empty, the canvas would not draw the next sheet: open, taking every tap, and not to be seen.
            var own = overlay.GetComponentsInChildren<Graphic>().Where(g => g.canvas == overlay.GetComponent<Canvas>()).ToList();
            Assert.That(own, Is.Not.Empty, "nothing left in the canvas the sheets open in");
            Assert.That(own.All(g => !g.raycastTarget || g.color.a > 0f), Is.True, "something unseen takes the taps");
        }

        [UnityTest]
        public IEnumerator Another_always_shows_a_different_name()
        {
            yield return Boot(Naming());
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            string rolled = c.Progression.Bloodline.FamilyName;
            string shown = sheet.Suggestion;
            var seen = new HashSet<string> { shown };
            for (int i = 0; i < 24; i++)
            {
                sheet.AnotherButton.Press();
                Assert.That(sheet.Suggestion, Is.Not.EqualTo(shown), "the same name twice in a row");
                shown = sheet.Suggestion;
                seen.Add(shown);
                Assert.That(Names.Classic.Families.Contains(shown), Is.True, shown + " is not a house name of the pack");
            }

            Assert.That(seen.Count, Is.GreaterThan(4), "Another keeps showing the same few names");
            Assert.That(c.Progression.Bloodline.FamilyName, Is.EqualTo(rolled), "a suggestion renamed the house before it was confirmed");
            Assert.That(sheet.Open, Is.True);
        }

        [UnityTest]
        public IEnumerator Founding_the_house_renames_it_saves_it_and_plays_the_banner()
        {
            yield return Boot(Saved());
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            Assert.That(sheet.Open && sheet.Founding, Is.True);
            var waiting = new SaveService(Slot).Load();
            Assert.That(waiting, Is.Not.Null, "the new family was not saved");
            Assert.That(waiting.AwaitsHouseName, Is.True, "quitting now must bring the sheet back");

            Assert.That(sheet.Type("  kestrel   hold "), Is.True);
            Assert.That(sheet.Suggestion, Is.EqualTo("Kestrel hold"));
            sheet.ConfirmButton.Press();

            Assert.That(sheet.Open, Is.False);
            Assert.That(c.Progression.Bloodline.FamilyName, Is.EqualTo("Kestrel hold"));
            Assert.That(c.Progression.AwaitsHouseName, Is.False);
            Assert.That(c.Hall.Foundings, Is.EqualTo(1), "no founding banner");
            Assert.That(c.Hall.LastFounding, Is.EqualTo("Kestrel hold"));
            Assert.That(c.Hall.HouseLine, Is.EqualTo("The House of Kestrel hold"));
            Assert.That(c.Hall.DescendPage.KickerLine, Does.Contain("KESTREL HOLD"));
            Assert.That(UiHarness.Find("Overlay/Founding/Title"), Is.Not.Null);

            var saved = new SaveService(Slot).Load();
            Assert.That(saved.Bloodline.FamilyName, Is.EqualTo("Kestrel hold"), "the name was not saved");
            Assert.That(saved.AwaitsHouseName, Is.False);

            // The next visit is an existing save: no sheet, no banner, the chosen name everywhere.
            yield return Boot(Saved());
            c = UiHarness.Context;
            Assert.That(c.HouseName.Open, Is.False, "an existing save was asked again");
            Assert.That(c.Hall.Foundings, Is.EqualTo(0));
            Assert.That(c.Hall.HouseLine, Is.EqualTo("The House of Kestrel hold"));
            Assert.That(c.Hall.DescendPage.KickerLine, Does.Contain("KESTREL HOLD"));
        }

        [UnityTest]
        public IEnumerator The_autopilot_and_the_switch_skip_the_sheet()
        {
            yield return Boot(Naming(autopilot: "perfect"));
            var c = UiHarness.Context;
            Assert.That(c.HouseName.Open, Is.False, "the autopilot was asked to name the house");
            Assert.That(c.Progression.AwaitsHouseName, Is.True, "the rolled name stays a suggestion");
            Assert.That(Names.Classic.Families.Contains(c.Progression.Bloodline.FamilyName), Is.True);

            yield return Boot(LaunchOptions.Create(null, speed: 1f, seed: 7));
            c = UiHarness.Context;
            Assert.That(c.HouseName.Open, Is.False, "the sheet opened with its switch off");
            Assert.That(c.Hall.HouseLine, Is.EqualTo("The House of " + c.Progression.Bloodline.FamilyName));
        }

        [UnityTest]
        public IEnumerator The_house_line_in_the_header_renames_an_existing_house()
        {
            yield return Boot(Naming(), family => family.RenameHouse("Bayrak"));
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            Assert.That(sheet.Open, Is.False, "a named house was asked again");
            Assert.That(UiHarness.Find("Header/Quill").activeInHierarchy, Is.True, "nothing marks the house line as editable");
            Assert.That(UiHarness.Find("Header/RenameHouse").GetComponent<RectTransform>().rect.height, Is.GreaterThanOrEqualTo(96f));

            c.Hall.PressRenameHouse();
            Assert.That(sheet.Open, Is.True);
            Assert.That(sheet.Founding, Is.False);
            Assert.That(sheet.Heading, Is.EqualTo("RENAME YOUR HOUSE"));
            Assert.That(sheet.ConfirmWords, Is.EqualTo("KEEP THIS NAME"));
            Assert.That(sheet.Suggestion, Is.EqualTo("Bayrak"));
            Assert.That(UiHarness.Find("HouseName/Card/Close").activeSelf, Is.True);

            // Closing changes nothing.
            sheet.AnotherButton.Press();
            Assert.That(sheet.Suggestion, Is.Not.EqualTo("Bayrak"));
            sheet.Close();
            Assert.That(sheet.Open, Is.False);
            Assert.That(c.Progression.Bloodline.FamilyName, Is.EqualTo("Bayrak"));

            // A tap outside closes it too.
            c.Hall.PressRenameHouse();
            UiHarness.Find("HouseName/Scrim").GetComponent<Button>().onClick.Invoke();
            Assert.That(sheet.Open, Is.False);

            // Renaming is free and can be done again and again.
            foreach (var name in new[] { "Marchmont", "Corte-Real", "O'Dell" })
            {
                c.Hall.PressRenameHouse();
                Assert.That(sheet.Open, Is.True);
                Assert.That(sheet.Type(name), Is.True);
                sheet.ConfirmButton.Press();
                Assert.That(sheet.Open, Is.False);
                Assert.That(c.Progression.Bloodline.FamilyName, Is.EqualTo(name));
                Assert.That(c.Hall.HouseLine, Is.EqualTo("The House of " + name));
            }

            Assert.That(c.Hall.Foundings, Is.EqualTo(0), "a renaming is not a founding");
            c.Hall.PressRenameHouse();
            sheet.ConfirmButton.Press();
            Assert.That(sheet.Open, Is.False, "keeping the same name did not close the sheet");
            Assert.That(c.Progression.Bloodline.FamilyName, Is.EqualTo("O'Dell"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator A_typed_name_that_breaks_the_rules_is_refused_and_the_old_one_stays()
        {
            yield return Boot(Naming());
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            string before = sheet.Suggestion;

            foreach (var bad in new[] { "<b>Bold</b>", "A", "House7", "The Extremely Long House", "-Kaya", "   ", "Иванов" })
            {
                Assert.That(sheet.Type(bad), Is.False, bad);
                Assert.That(sheet.Message, Is.Not.Empty, "nothing says why '" + bad + "' was refused");
                Assert.That(sheet.Suggestion, Is.EqualTo(before), "'" + bad + "' replaced the name");
            }

            // The tap that refused a name is not taken as "found the house with the old one".
            sheet.ConfirmButton.Press();
            Assert.That(sheet.Open, Is.True, "a refused name was followed by founding the house on the old one");
            Assert.That(c.Progression.AwaitsHouseName, Is.True);

            // A letter the fonts cannot draw is written plain; the message goes away.
            Assert.That(sheet.Type("Ĉapelo"), Is.True);
            Assert.That(sheet.Suggestion, Is.EqualTo("Capelo"));
            Assert.That(sheet.Message, Is.Empty);

            // Where the page's prompt does the typing, its answer goes through the same rules.
            string answer = "no1";
            WebBridge.PromptOverride = (title, current) => answer;
            sheet.TapName();
            Assert.That(sheet.Suggestion, Is.EqualTo("Capelo"));
            Assert.That(sheet.Message, Is.Not.Empty);
            answer = null; // cancelled
            sheet.TapName();
            Assert.That(sheet.Suggestion, Is.EqualTo("Capelo"));
            answer = "  marchmont ";
            sheet.TapName();
            Assert.That(sheet.Suggestion, Is.EqualTo("Marchmont"));
            Assert.That(sheet.Message, Is.Empty);

            sheet.Confirm();
            Assert.That(sheet.Open, Is.False);
            Assert.That(c.Progression.Bloodline.FamilyName, Is.EqualTo("Marchmont"));
            Assert.That(c.Hall.LastFounding, Is.EqualTo("Marchmont"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator The_name_field_takes_the_caret_and_Return_never_founds_the_house_by_accident()
        {
            yield return Boot(Naming());
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            var field = UiHarness.Find("HouseName/Card/Plate/Field");
            Assert.That(sheet.Typing, Is.False);

            EventSystem.current.SetSelectedGameObject(field);
            float until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until && !sheet.Typing) yield return null;
            Assert.That(sheet.Typing, Is.True, "the name field did not take the caret");
            sheet.KeyConfirm();
            Assert.That(sheet.Open, Is.True, "Return while writing founded the house");

            EventSystem.current.SetSelectedGameObject(null);
            yield return null;
            Assert.That(sheet.Typing, Is.False, "the field kept the caret");
            sheet.KeyConfirm();
            Assert.That(sheet.Open, Is.True, "the Return that ended the edit also founded the house");
            Assert.That(sheet.Suggestion, Is.EqualTo(c.Progression.Bloodline.FamilyName), "leaving the field changed the name");
            Assert.That(sheet.Message, Is.Empty);

            yield return new WaitForSecondsRealtime(0.4f);
            sheet.KeyConfirm();
            Assert.That(sheet.Open, Is.False);
            Assert.That(c.Hall.Foundings, Is.EqualTo(1));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"), "naming the house started a run");
        }

        [UnityTest]
        public IEnumerator Choosing_a_language_changes_the_suggestion_and_the_founder_at_once()
        {
            yield return Boot(Naming("en"));
            var c = UiHarness.Context;
            var sheet = c.HouseName;
            var family = c.Progression;
            var english = Names.For("en");
            var turkish = Names.For("tr");
            Assert.That(family.Language, Is.EqualTo("en"));
            Assert.That(sheet.LanguageChips, Is.EqualTo(Languages.All.Count));
            int house = english.Families.ToList().IndexOf(sheet.Suggestion);
            int founder = english.IndexOfGiven(family.Bloodline.Founder.Name);
            Assert.That(house, Is.GreaterThanOrEqualTo(0), sheet.Suggestion + " is not an English house name");
            Assert.That(founder, Is.GreaterThanOrEqualTo(0), family.Bloodline.Founder.Name + " is not an English name");

            UiHarness.Find("HouseName/Card/Language tr").GetComponent<CarvedButton>().Press();
            Assert.That(family.Language, Is.EqualTo("tr"));
            Assert.That(sheet.Suggestion, Is.EqualTo(turkish.Families[house]), "the suggestion did not follow the language");
            Assert.That(family.Bloodline.Founder.Name, Is.EqualTo(turkish.Given[founder]), "the founder did not follow the language");
            Assert.That(c.Hall.DescendPage.HeirLine, Does.Contain(turkish.Given[founder]), "the Hall still shows the old founder");

            sheet.AnotherButton.Press();
            Assert.That(turkish.Families.Contains(sheet.Suggestion), Is.True, "Another left the language's pack");

            // A name the player wrote is theirs: the language leaves it alone.
            Assert.That(sheet.Type("Yıldız Hanı"), Is.True);
            sheet.PickLanguage("de");
            Assert.That(family.Language, Is.EqualTo("de"));
            Assert.That(sheet.Suggestion, Is.EqualTo("Yıldız Hanı"));

            sheet.ConfirmButton.Press();
            Assert.That(family.Bloodline.FamilyName, Is.EqualTo("Yıldız Hanı"));
            Assert.That(c.Hall.DescendPage.KickerLine, Does.Contain("YILDIZ HANI"), "the capitals are not the Turkish ones");
            Assert.That(Names.For("de").Given.Contains(family.Bloodline.Founder.Name), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator The_lang_option_plays_a_session_in_that_language_without_saving_it()
        {
            Assert.That(LaunchOptions.Create(null, language: "TR").Language, Is.EqualTo("tr"));
            Assert.That(LaunchOptions.Create(null, language: "pt-BR").Language, Is.EqualTo("pt"));
            Assert.That(LaunchOptions.Create(null, language: "xx").Language, Is.Null);
            Assert.That(LaunchOptions.Create(null).Language, Is.Null);

            // A family founded with no language (as every test family is) keeps the classic names.
            yield return Boot(Saved());
            var c = UiHarness.Context;
            Assert.That(c.Progression.Language, Is.Empty);
            Assert.That(Names.Classic.Given.Contains(c.Progression.Bloodline.Founder.Name), Is.True);
            c.HouseName.Confirm();
            string founder = c.Progression.Bloodline.Founder.Name;

            yield return Boot(Saved("fr"));
            c = UiHarness.Context;
            Assert.That(c.Progression.Language, Is.EqualTo("fr"));
            Assert.That(c.Progression.SavedLanguage, Is.Empty, "the launch option was stored as the player's choice");
            Assert.That(c.Progression.Bloodline.Founder.Name, Is.EqualTo(founder), "heirs who already live keep their names");
            c.Hall.PressRenameHouse();
            c.HouseName.AnotherButton.Press();
            Assert.That(Names.For("fr").Families.Contains(c.HouseName.Suggestion), Is.True, "suggestions do not follow the session's language");
            c.HouseName.Confirm();
            Assert.That(new SaveService(Slot).Load().SavedLanguage, Is.Empty);
        }

        /// <summary>A new player meets the game in English, whatever the phone or browser speaks; the naming sheet offers the other languages.</summary>
        [Test]
        public void A_new_family_starts_in_English_on_every_device()
        {
            Assert.That(LaunchOptions.Read().FirstLanguage, Is.EqualTo("en"));
            string page = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "WebGLTemplates/GaliosDen/index.html"));
            Assert.That(page, Does.Not.Contain("navigator.language"), "the loading screen starts in English too");
        }

        [Test]
        public void The_device_language_becomes_one_of_the_seven()
        {
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.English), Is.EqualTo("en"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.Turkish), Is.EqualTo("tr"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.German), Is.EqualTo("de"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.French), Is.EqualTo("fr"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.Spanish), Is.EqualTo("es"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.Italian), Is.EqualTo("it"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.Portuguese), Is.EqualTo("pt"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.Japanese), Is.EqualTo("en"));
            Assert.That(DeviceLanguage.CodeFor(SystemLanguage.Unknown), Is.EqualTo("en"));
            Assert.That(Languages.IsSupported(DeviceLanguage.Code), Is.True);
        }

        [UnityTest]
        public IEnumerator The_game_fonts_draw_every_name_letter_themselves()
        {
            yield return Boot(Naming("tr"));
            var type = UiHarness.Context.Ui.Type;
            Assert.That(type.HasFamilies, Is.True, "the type families did not load");
            Assert.That(type.Missing("ABCXYZ abcxyz '-"), Is.Null);
            Assert.That(type.Missing(NameLetters.Drawn), Is.Null);
            foreach (var language in Languages.All) Assert.That(type.Missing(language.Letters + language.NativeName), Is.Null, language.Code);
            foreach (var pack in Names.Packs)
            {
                foreach (var name in pack.Given.Concat(pack.Families))
                {
                    Assert.That(type.Missing(name + Names.Upper(name, pack.Language)), Is.Null, name);
                }
            }

            // And the check can say no: the display and lore faces have no Cyrillic.
            Assert.That(type.Missing("Ж"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator The_sheet_fits_a_tall_phone_and_every_target_is_thumb_sized()
        {
            yield return Boot(Naming("tr"));
            var sheet = UiHarness.Context.HouseName;
            Assert.That(sheet.Open, Is.True);
            var parts = new List<string> { "Card/Title", "Card/Lead", "Card/Plate", "Card/Hint", "Card/Another", "Card/NamesIn", "Card/Confirm" };
            var targets = new List<string> { "Card/Plate", "Card/Another", "Card/Confirm" };
            foreach (var language in Languages.All)
            {
                parts.Add("Card/Language " + language.Code);
                targets.Add("Card/Language " + language.Code);
            }

            foreach (var size in new[] { new Vector2Int(390, 844), new Vector2Int(1080, 1920), new Vector2Int(1280, 720) })
            {
                yield return UiHarness.Resolution(size.x, size.y);
                yield return new WaitForSecondsRealtime(0.4f);
                var problems = UiHarness.Problems("HouseName", parts);
                Assert.That(problems, Is.Empty, size + ": " + string.Join("; ", problems));
                var screen = UiHarness.Find("HouseName").GetComponent<RectTransform>();
                var card = UiHarness.LocalRect(screen, UiHarness.Find("HouseName/Card").GetComponent<RectTransform>());
                Assert.That(card.yMin >= screen.rect.yMin && card.yMax <= screen.rect.yMax, Is.True, size + ": the card leaves the screen");
                foreach (var target in targets)
                {
                    var rect = UiHarness.Find("HouseName/" + target).GetComponent<RectTransform>().rect;
                    Assert.That(rect.height, Is.GreaterThanOrEqualTo(96f), size + ": " + target + " is too small for a thumb");
                    Assert.That(rect.width, Is.GreaterThanOrEqualTo(96f), size + ": " + target);
                }

                yield return UiHarness.Capture("house-name-" + size.x + "x" + size.y);
            }

            // The rename wording, for the gallery.
            sheet.Confirm();
            yield return new WaitForSecondsRealtime(5.2f);
            yield return UiHarness.Resolution(390, 844);
            yield return UiHarness.Capture("house-header-390x844");
            UiHarness.Context.Hall.PressRenameHouse();
            Assert.That(sheet.Type("x"), Is.False);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return UiHarness.Capture("house-rename-390x844");
        }
    }
}
