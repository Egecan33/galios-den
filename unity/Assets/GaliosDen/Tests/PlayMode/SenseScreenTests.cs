using System.Collections;
using System.Reflection;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The senses that reach the interface: one pass over the finished
    /// picture (grey, blurred, dark at the edges, upside down), touches that
    /// turn with an upside-down picture, and words that come out as
    /// gibberish. Settings, the pause panel, a lesson card and the Codex put
    /// all of it right while they are open.
    /// <para>
    /// The pass draws at the end of a frame, which a batch-mode editor never
    /// reaches, so these look at what the pass is set to and at pictures run
    /// through it by hand, not at the screen.
    /// </para>
    /// </summary>
    public sealed class SenseScreenTests
    {
        private const ulong FamilySeed = 7;
        private const string Choice = "Trade 30 gold for the old lantern and walk on";
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly GeneId[] Everything =
        {
            GeneId.Colorblind, GeneId.Nearsighted, GeneId.NightBlind, GeneId.TopsyTurvy, GeneId.WordBlind, GeneId.Seasick, GeneId.ToneDeaf,
        };

        private GameObject _camera;
        private bool _reducedBefore;

        [SetUp]
        public void SetUp() => _reducedBefore = GaliosDen.Game.UI.Motion.Reduced;

        [TearDown]
        public void TearDown()
        {
            if (_camera != null) Object.DestroyImmediate(_camera);
            _camera = null;
            GaliosDen.Game.UI.Motion.Reduced = _reducedBefore;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        // ---------- The words, on their own ----------

        [Test]
        public void Gibberish_is_decided_by_the_word_and_keeps_numbers_symbols_and_tags()
        {
            string potion = WordScramble.Garble("Potion", 100, 0);
            Assert.That(potion.Length, Is.EqualTo(6));
            foreach (char letter in potion) Assert.That(WordScramble.Letters.IndexOf(letter), Is.GreaterThanOrEqualTo(0), "not one of the gibberish letters: " + letter);
            Assert.That(char.IsUpper(potion[0]), Is.True, "a capital stays a capital");
            Assert.That(char.IsLower(potion[1]), Is.True);
            Assert.That(WordScramble.Garble("Potion", 100, 0), Is.EqualTo(potion), "the same word is the same gibberish every time");
            Assert.That(WordScramble.Garble("POTION", 100, 0).ToLowerInvariant(), Is.EqualTo(WordScramble.Garble("potion", 100, 0)), "whatever its case");

            const string priced = "Pay 30 gold, +2 HP (x3)!";
            string garbled = WordScramble.Garble(priced, 100, 0);
            Assert.That(garbled.Length, Is.EqualTo(priced.Length));
            for (int i = 0; i < priced.Length; i++)
            {
                if (!char.IsLetter(priced[i])) Assert.That(garbled[i], Is.EqualTo(priced[i]), "numbers and symbols stay");
            }

            Assert.That(garbled, Does.Contain(" 30 "));
            Assert.That(garbled, Does.Contain("+2 HP (x3)!"), "words of one or two letters are left alone");
            Assert.That(WordScramble.HasGibberish(garbled), Is.True);

            string tagged = WordScramble.Garble("<color=#E8C46A>Danger</color> ahead <sprite name=\"coin\">", 100, 0);
            Assert.That(tagged, Does.StartWith("<color=#E8C46A>"));
            Assert.That(tagged, Does.Contain("</color>"));
            Assert.That(tagged, Does.EndWith("<sprite name=\"coin\">"), "rich text tags go through whole");
            Assert.That(tagged, Does.Not.Contain("Danger"));

            Assert.That(WordScramble.Garble(Choice, 0, 3), Is.SameAs(Choice), "nothing to do costs nothing");
            Assert.That(WordScramble.Garble("12 / 40", 100, 3), Is.SameAs("12 / 40"));
            Assert.That(WordScramble.HasGibberish(Choice), Is.False);
        }

        [Test]
        public void Most_words_go_where_the_player_chooses_and_most_stay_elsewhere()
        {
            string[] words =
            {
                "descend", "escape", "gold", "potion", "bargain", "lantern", "trade", "walk", "heir", "family", "manor", "curse",
                "feat", "codex", "floor", "gate", "shade", "knight", "gloom", "sword", "shield", "armor", "heal", "health",
                "damage", "strike", "parry", "dodge", "swipe", "hold", "release", "left", "right", "danger", "reward", "risk",
                "gamble", "offer", "accept", "refuse", "leave", "open", "chest", "altar", "shrine", "blood", "oath", "pact",
                "price", "cost", "free", "take", "give", "keep", "lose", "gain", "double", "half", "every", "next",
            };
            for (int salt = 1; salt <= 4; salt++)
            {
                int chosen = 0;
                int elsewhere = 0;
                foreach (string word in words)
                {
                    bool heavy = !ReferenceEquals(WordScramble.Garble(word, WordScramble.ChoicePercent, salt), word);
                    bool light = !ReferenceEquals(WordScramble.Garble(word, WordScramble.ElsewherePercent, salt), word);
                    if (heavy) chosen++;
                    if (light) elsewhere++;
                    if (light) Assert.That(heavy, Is.True, word + " is gibberish in passing, so it must be where it matters too");
                }

                Assert.That(chosen, Is.GreaterThan(words.Length / 2), "most words should go where the player chooses (heir " + salt + ")");
                Assert.That(chosen, Is.LessThan(words.Length), "but not every one");
                Assert.That(elsewhere, Is.GreaterThan(0));
                Assert.That(elsewhere, Is.LessThan(words.Length / 2), "most words should stay elsewhere (heir " + salt + ")");
            }
        }

        // ---------- The pass, on its own ----------

        [UnityTest]
        public IEnumerator Each_sight_sense_runs_the_screen_pass_and_no_sense_leaves_it_off_holding_nothing()
        {
            var senses = NewSenses();
            var screen = _camera.GetComponent<SenseScreenPass>();
            var fx = _camera.GetComponent<PerceptionImageFx>();
            Assert.That(senses.ScreenPass, Is.SameAs(screen));
            AssertOnePass(screen, fx, false);

            var sight = new[] { GeneId.Colorblind, GeneId.Nearsighted, GeneId.NightBlind, GeneId.TopsyTurvy };
            for (int i = 0; i < sight.Length; i++)
            {
                senses.Set(new[] { sight[i] }, false);
                senses.Snap();
                AssertOnePass(screen, fx, true);
                Assert.That(senses.Grey, Is.EqualTo(i == 0 ? 1f : 0f), sight[i] + ": grey");
                Assert.That(senses.Blur, Is.EqualTo(i == 1 ? 1f : 0f), sight[i] + ": blur");
                Assert.That(senses.Dark, Is.EqualTo(i == 2 ? 1f : 0f), sight[i] + ": dark");
                Assert.That(senses.Turn, Is.EqualTo(i == 3 ? 1f : 0f), sight[i] + ": turn");
                if (screen.Available)
                {
                    Assert.That(screen.Grey, Is.EqualTo(senses.Grey));
                    Assert.That(screen.Blur, Is.EqualTo(senses.Blur));
                    Assert.That(screen.Dark, Is.EqualTo(senses.Dark));
                    Assert.That(screen.Turn, Is.EqualTo(senses.Turn));
                    Assert.That(screen.Upturned, Is.EqualTo(i == 3));
                }

                senses.Clear();
                senses.Snap();
                AssertOnePass(screen, fx, false);
            }

            // Hearing, the sway and the words need no picture of their own.
            foreach (var gene in new[] { GeneId.Seasick, GeneId.ToneDeaf, GeneId.WordBlind })
            {
                senses.Set(new[] { gene }, false);
                senses.Snap();
                Assert.That(senses.Any, Is.True, gene + " is a sense");
                AssertOnePass(screen, fx, false);
            }

            Assert.That(senses.Words, Is.True, "a Word-Blind heir reads gibberish");

            // A legible screen puts sight and words right and leaves the rest alone.
            senses.Set(Everything, false);
            senses.Snap();
            AssertOnePass(screen, fx, true);
            float sway = senses.Sway;
            Assert.That(sway, Is.GreaterThan(0f));
            senses.Suspended = true;
            senses.Snap();
            Assert.That(senses.Grey + senses.Blur + senses.Dark + senses.Turn, Is.EqualTo(0f));
            Assert.That(senses.Words, Is.False);
            Assert.That(senses.Sway, Is.EqualTo(sway));
            Assert.That(senses.Muffle, Is.EqualTo(1f));
            AssertOnePass(screen, fx, false);
            senses.Suspended = false;
            yield return Settle(senses);
            Assert.That(senses.Grey + senses.Blur + senses.Dark + senses.Turn, Is.EqualTo(4f), "and it all comes back");
            Assert.That(senses.Words, Is.True);
            AssertOnePass(screen, fx, true);
        }

        [UnityTest]
        public IEnumerator Reduced_motion_keeps_the_flip_but_not_the_spin_and_less_of_the_sway()
        {
            var senses = NewSenses();
            senses.Set(new[] { GeneId.TopsyTurvy, GeneId.Seasick }, true);
            Assert.That(senses.ReducedMotion, Is.True);
            yield return null;
            yield return null;
            Assert.That(senses.Turn, Is.EqualTo(1f), "the picture is upside down at once, with no spin on the way");
            yield return Settle(senses);
            Assert.That(senses.Turn, Is.EqualTo(1f), "the flip itself stays");
            Assert.That(senses.Sway, Is.EqualTo(HeirSenses.ReducedSway * HeirSenses.StandingSway).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator The_pass_draws_a_picture_grey_dark_at_the_edges_blurred_and_turned()
        {
            yield return null;
            _camera = new GameObject("SensePicture");
            var pass = _camera.AddComponent<SenseScreenPass>();
            if (!pass.Available) Assert.Ignore("No graphics device or no shader here; the pass cannot draw.");
            Assert.That(pass.enabled, Is.False, "added with nothing set, the pass is off");

            // Colorblind: red comes out with no colour left in it.
            var red = Picture(8, 8, (x, y) => Color.red);
            pass.Configure(1f, 0f, 0f, 0f);
            Assert.That(pass.enabled, Is.True);
            var grey = Draw(pass, red, false);
            var pixel = grey[4 * 8 + 4];
            Assert.That(Spread(pixel), Is.LessThan(0.02f), "a Colorblind heir's red is grey");
            Assert.That(pixel.r, Is.InRange(0.15f, 0.75f));

            // Night-Blind: the middle is as it was, the corners are dark.
            var white = Picture(32, 32, (x, y) => Color.white);
            pass.Configure(0f, 0f, 1f, 0f);
            var night = Draw(pass, white, false);
            Assert.That(night[16 * 32 + 16].r, Is.GreaterThan(0.95f), "the middle of the screen stays lit");
            Assert.That(night[0].r, Is.LessThan(0.65f), "the corners go dark");
            Assert.That(night[31 * 32 + 31].r, Is.LessThan(0.65f));

            // Topsy-Turvy: every point of the picture lands on the point opposite, exactly.
            const int w = 8;
            const int h = 16;
            var marked = Picture(w, h, (x, y) => new Color(x / (float)(w - 1), y / (float)(h - 1), 0.5f));
            pass.Configure(0f, 0f, 0f, 0f);
            var plain = Draw(pass, marked, false);
            pass.Configure(0f, 0f, 0f, 1f);
            Assert.That(pass.Upturned, Is.True);
            var turned = Draw(pass, marked, false);
            pass.Configure(0f, 0f, 0f, 0f);
            Assert.That(pass.enabled, Is.False, "with nothing left to show the pass switches itself off");
            var flipped = Draw(pass, marked, true);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    AssertSame(turned[y * w + x], plain[(h - 1 - y) * w + (w - 1 - x)], "turned " + x + "," + y);
                    AssertSame(flipped[y * w + x], plain[(h - 1 - y) * w + x], "a copy stored upside down, put right " + x + "," + y);
                }
            }

            // Nearsighted: a hard edge goes soft both across and down, and the rest is left as it was.
            const int wide = 64;
            const int tall = SenseScreenPass.BlurRows;
            pass.Configure(0f, 1f, 0f, 0f);
            var upright = Picture(wide, tall, (x, y) => x >= wide / 2 ? Color.white : Color.black, FilterMode.Bilinear);
            var across = Draw(pass, upright, false);
            int row = tall / 2 * wide;
            Assert.That(across[row + wide / 2 - 1].r, Is.InRange(0.05f, 0.95f), "the dark side of the edge is lit by the blur");
            Assert.That(across[row + wide / 2].r, Is.InRange(0.05f, 0.95f), "and the light side dimmed");
            Assert.That(across[row + 4].r, Is.LessThan(0.03f), "far from the edge nothing changes");
            Assert.That(across[row + wide - 5].r, Is.GreaterThan(0.97f));

            var level = Picture(wide, tall, (x, y) => y >= tall / 2 ? Color.white : Color.black, FilterMode.Bilinear);
            var down = Draw(pass, level, false);
            Assert.That(down[(tall / 2 - 1) * wide + wide / 2].r, Is.InRange(0.05f, 0.95f), "the blur runs down the screen as well as across");
            Assert.That(down[tall / 2 * wide + wide / 2].r, Is.InRange(0.05f, 0.95f));
            float low = down[20 * wide + wide / 2].r;
            float high = down[(tall - 21) * wide + wide / 2].r;
            Assert.That(Mathf.Min(low, high), Is.LessThan(0.03f));
            Assert.That(Mathf.Max(low, high), Is.GreaterThan(0.97f));

            Object.DestroyImmediate(red);
            Object.DestroyImmediate(white);
            Object.DestroyImmediate(marked);
            Object.DestroyImmediate(upright);
            Object.DestroyImmediate(level);
        }

        // ---------- The game ----------

        [UnityTest]
        public IEnumerator The_pass_covers_the_interface_as_well_as_the_den()
        {
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var screen = senses.ScreenPass;
            var fx = c.Camera.Camera.GetComponent<PerceptionImageFx>();
            yield return Settle(senses);
            Assert.That(screen.enabled, Is.False, "the founder sees clearly");
            Assert.That(screen.HoldsTexture, Is.False);

            senses.Set(new[] { GeneId.Colorblind }, false);
            yield return Settle(senses);
            if (!screen.Available) Assert.Ignore("No graphics device or no shader here; the pass cannot draw.");
            Assert.That(screen.enabled, Is.True);
            Assert.That(SenseScreenPass.Drawing, Is.SameAs(screen));
            Assert.That(fx.enabled, Is.False, "the camera's pass does not run as well");

            // The interface is drawn over every camera, so a camera effect would miss it: the pass has to come after the canvases.
            var canvas = c.Fader.GetComponentInParent<Canvas>().rootCanvas;
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay), "the interface is still an overlay");
            var hook = typeof(SenseScreenPass).GetMethod("OnRenderImage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(hook, Is.Null, "the pass is drawn at the end of the frame, not from inside the camera");

            // The gallery's way of drawing a frame off screen: the den, then the interface, then the heir's eyes over both.
            yield return UiHarness.Resolution(540, 960);
            UiHarness.WorldCamera.Render();
            UiHarness.UiCamera.Render();
            float before = MostColour(Read(UiHarness.Target));
            SenseScreenPass.Stamp(UiHarness.Target);
            float after = MostColour(Read(UiHarness.Target));
            Assert.That(before, Is.GreaterThan(0.15f), "the Hall should have colour in it to begin with");
            Assert.That(after, Is.LessThan(0.03f), "den and interface are both grey for a Colorblind heir");

            // With the senses off the same call leaves a picture alone.
            senses.Clear();
            yield return Settle(senses);
            Assert.That(SenseScreenPass.Drawing, Is.Null);
            Assert.That(screen.HoldsTexture, Is.False);
            UiHarness.WorldCamera.Render();
            UiHarness.UiCamera.Render();
            SenseScreenPass.Stamp(UiHarness.Target);
            Assert.That(MostColour(Read(UiHarness.Target)), Is.GreaterThan(0.15f));
        }

        [UnityTest]
        public IEnumerator A_topsy_turvy_heir_plays_upside_down_and_touches_turn_with_the_picture()
        {
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var screen = senses.ScreenPass;
            var watch = director.GetComponent<SenseWatch>();
            var gestures = director.Challenges.Gestures;
            yield return Settle(senses);

            var middle = new Vector2(Screen.width, Screen.height) * 0.5f;
            var from = middle + new Vector2(-60f, -30f);
            var to = middle + new Vector2(60f, 30f);
            Vector2 upright = gestures.ToStage(to) - gestures.ToStage(from);
            Assert.That(upright.x, Is.GreaterThan(0f));
            Assert.That(upright.y, Is.GreaterThan(0f));
            Assert.That(ScreenTurn.On, Is.False);
            Assert.That(ScreenTurn.Point(from), Is.EqualTo(from), "with the picture the right way up a touch is where it is");

            senses.Set(new[] { GeneId.TopsyTurvy }, false);
            yield return Settle(senses);
            if (!screen.Available) Assert.Ignore("No graphics device or no shader here; the picture cannot be turned.");
            Assert.That(senses.Turn, Is.EqualTo(1f));
            Assert.That(screen.Upturned, Is.True);
            Assert.That(ScreenTurn.On, Is.True);

            // A touch lands on what is shown under the finger.
            Assert.That(ScreenTurn.Point(new Vector2(10f, 20f)), Is.EqualTo(new Vector2(Screen.width - 10f, Screen.height - 20f)));
            Assert.That(ScreenTurn.Point(middle), Is.EqualTo(middle), "the middle of the screen stays put");

            // A swipe keeps its direction on the picture, so it arrives the other way round.
            Vector2 upturned = gestures.ToStage(to) - gestures.ToStage(from);
            Assert.That(upturned.x, Is.EqualTo(-upright.x).Within(0.01f));
            Assert.That(upturned.y, Is.EqualTo(-upright.y).Within(0.01f));

            // Buttons and lists get their pointer through the same turn.
            var module = EventSystem.current.GetComponent<BaseInputModule>();
            Assert.That(module, Is.Not.Null);
            Assert.That(module.inputOverride, Is.InstanceOf<SenseInput>(), "the interface's pointer goes through the senses");
            Vector2 mouse = Input.mousePosition;
            Assert.That(module.input.mousePosition, Is.EqualTo(ScreenTurn.Turned(mouse, Screen.width, Screen.height)));

            // Settings must be usable: the picture and the touches are put right while it is open.
            c.Settings.Show(true, false);
            yield return Settle(senses);
            Assert.That(watch.Plain, Is.True);
            Assert.That(senses.Turn, Is.EqualTo(0f));
            Assert.That(ScreenTurn.On, Is.False);
            Assert.That(screen.enabled, Is.False);
            Assert.That(screen.HoldsTexture, Is.False);
            Assert.That(ScreenTurn.Point(from), Is.EqualTo(from));
            mouse = Input.mousePosition;
            Assert.That(module.input.mousePosition, Is.EqualTo(mouse));
            Vector2 open = gestures.ToStage(to) - gestures.ToStage(from);
            Assert.That(open.x, Is.EqualTo(upright.x).Within(0.01f));

            yield return Shut(c.Settings);
            yield return Settle(senses);
            Assert.That(watch.Plain, Is.False);
            Assert.That(senses.Turn, Is.EqualTo(1f));
            Assert.That(ScreenTurn.On, Is.True, "closing Settings turns the den over again");
            Vector2 again = gestures.ToStage(to) - gestures.ToStage(from);
            Assert.That(again.x, Is.EqualTo(-upright.x).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator A_word_blind_heir_reads_gibberish_where_they_choose_and_the_labels_keep_their_text()
        {
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var watch = director.GetComponent<SenseWatch>();
            yield return Settle(senses);

            // A choice as the Hall would word it, on a label of the Hall's own kind.
            var label = c.Ui.Type.Text(c.Hall.transform, "Probe", Choice, TextStyle.Body, Mid, Vector2.zero, new Vector2(900f, 200f));
            yield return null;
            Assert.That(WordScramble.Shown(label), Is.EqualTo(Choice), "an heir who can read sees the words as written");
            Assert.That(watch.Words.On, Is.False);

            senses.Set(new[] { GeneId.WordBlind }, false);
            yield return Settle(senses);
            Assert.That(senses.Words, Is.True);
            Assert.That(watch.Words.On, Is.True);
            Assert.That(watch.Words.Reading, Is.GreaterThan(1), "the Hall's own labels are read the same way");
            Assert.That(senses.ScreenPass.enabled, Is.False, "words need no pass over the picture");

            string shown = WordScramble.Shown(label);
            Assert.That(label.text, Is.EqualTo(Choice), "what the label holds is untouched");
            Assert.That(shown, Is.Not.EqualTo(Choice), "but it is not what the heir reads");
            Assert.That(WordScramble.HasGibberish(shown), Is.True);
            Assert.That(shown.Length, Is.EqualTo(Choice.Length));
            Assert.That(shown, Does.Contain(" 30 "), "numbers stay true");
            for (int i = 0; i < Choice.Length; i++)
            {
                // Each letter is either left alone or one of ours; anything else is a glyph the fonts could not find.
                bool known = shown[i] == Choice[i] || (char.IsLetter(Choice[i]) && WordScramble.Letters.IndexOf(shown[i]) >= 0);
                Assert.That(known, Is.True, "unexpected character at " + i + " of \"" + shown + "\"");
            }

            // A second look, and a label made after the heir arrived.
            yield return null;
            yield return null;
            Assert.That(WordScramble.Shown(label), Is.EqualTo(shown), "the same gibberish on a second look");
            var later = c.Ui.Type.Text(c.Hall.transform, "Later", Choice, TextStyle.Body, Mid, new Vector2(0f, -220f), new Vector2(900f, 200f));
            yield return null;
            yield return null;
            Assert.That(WordScramble.Shown(later), Is.EqualTo(shown), "a new label is read the same way");
            Assert.That(later.text, Is.EqualTo(Choice));

            // Settings is always plain, and for the whole screen while it is open.
            c.Settings.Show(true, false);
            yield return Settle(senses);
            Assert.That(watch.Plain, Is.True);
            Assert.That(watch.Words.On, Is.False);
            Assert.That(WordScramble.Shown(label), Is.EqualTo(Choice), "plain while Settings is open");
            foreach (var text in c.Settings.GetComponentsInChildren<TMP_Text>(false))
            {
                Assert.That(WordScramble.HasGibberish(WordScramble.Shown(text)), Is.False, "Settings must read plainly: " + text.name);
            }

            yield return Shut(c.Settings);
            yield return Settle(senses);
            Assert.That(WordScramble.Shown(label), Is.EqualTo(shown), "and the same gibberish again once it closes");

            // So is a lesson card, which is how the game explains the gene in the first place.
            var card = LessonCard.Create(c.Ui);
            director.StartCoroutine(card.Show(DenLessons.For(GeneId.WordBlind), null));
            yield return Settle(senses);
            Assert.That(card.Showing, Is.True);
            Assert.That(watch.Plain, Is.True);
            Assert.That(WordScramble.Shown(label), Is.EqualTo(Choice), "plain while a lesson card is open");
            foreach (var text in card.GetComponentsInChildren<TMP_Text>(false))
            {
                // The card's picture shows a word beside its gibberish: that one label is gibberish on purpose.
                if (text.name == "Garbled") continue;
                Assert.That(WordScramble.HasGibberish(WordScramble.Shown(text)), Is.False, "a lesson card must read plainly: " + text.name);
            }

            yield return Dismiss(card);
            yield return Settle(senses);
            Assert.That(watch.Plain, Is.False);
            Assert.That(WordScramble.Shown(label), Is.EqualTo(shown));
            Object.Destroy(card.gameObject);

            // Another heir, another mix; no heir, plain words.
            senses.Clear();
            yield return Settle(senses);
            Assert.That(watch.Words.On, Is.False);
            Assert.That(watch.Words.Reading, Is.EqualTo(0));
            Assert.That(WordScramble.Shown(label), Is.EqualTo(Choice));
            Assert.That((label.textPreprocessor as TextPipe)?.Scramble, Is.Null, "no reader is left on the labels");
        }

        [UnityTest]
        public IEnumerator Settings_the_pause_panel_a_lesson_card_and_the_codex_put_every_sense_right_while_open()
        {
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var watch = director.GetComponent<SenseWatch>();
            yield return Settle(senses);
            var label = c.Ui.Type.Text(c.Hall.transform, "Probe", Choice, TextStyle.Body, Mid, Vector2.zero, new Vector2(900f, 200f));

            senses.Set(Everything, false);
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "to begin with");

            c.Settings.Show(true, false);
            yield return Settle(senses);
            AssertPlain(c, watch, senses, label, "Settings");
            yield return Shut(c.Settings);
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after Settings");

            c.Pause.Show();
            yield return Settle(senses);
            AssertPlain(c, watch, senses, label, "the pause panel");
            c.Pause.Hide();
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after the pause panel");

            c.Hall.Select(HallTab.Codex);
            yield return Settle(senses);
            Assert.That(c.Hall.Tab, Is.EqualTo(HallTab.Codex));
            AssertPlain(c, watch, senses, label, "the Codex");
            c.Hall.Select(HallTab.Descend);
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after the Codex");

            var card = LessonCard.Create(c.Ui);
            director.StartCoroutine(card.Show(DenLessons.For(GeneId.TopsyTurvy), null));
            yield return Settle(senses);
            Assert.That(card.Showing, Is.True);
            AssertPlain(c, watch, senses, label, "a lesson card");
            yield return Dismiss(card);
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after a lesson card");
            Object.Destroy(card.gameObject);

            // A screen of the game's own can ask for the same.
            bool open = true;
            watch.KeepPlainWhile(() => open);
            yield return Settle(senses);
            AssertPlain(c, watch, senses, label, "a screen that asked to be plain");
            open = false;
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after that screen");
        }

        [UnityTest]
        public IEnumerator Every_hall_page_is_sensed_and_the_naming_sheet_the_credits_and_reset_tips_stay_plain()
        {
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var watch = director.GetComponent<SenseWatch>();
            yield return Settle(senses);
            var label = c.Ui.Type.Text(c.Hall.transform, "Probe", Choice, TextStyle.Body, Mid, Vector2.zero, new Vector2(900f, 200f));
            senses.Set(Everything, false);
            yield return Settle(senses);

            // Today, the family tree and chronicle, the Manor, the Feats, the Pact and the Armory are the heir's to see; only the Codex is plain.
            foreach (HallTab tab in System.Enum.GetValues(typeof(HallTab)))
            {
                c.Hall.Select(tab, true); // forced: the seeded family has not unlocked the Curses page
                yield return Settle(senses);
                Assert.That(c.Hall.Tab, Is.EqualTo(tab));
                if (tab == HallTab.Codex) AssertPlain(c, watch, senses, label, "the Codex");
                else AssertSensed(c, watch, senses, label, "the " + tab + " page");
            }

            c.Hall.Select(HallTab.Descend);
            yield return Settle(senses);

            // Settings and the question it asks before resetting the tips.
            c.Settings.Show(true, false);
            c.Settings.AskResetTips();
            yield return Settle(senses);
            Assert.That(c.Settings.ConfirmOpen, Is.True);
            AssertPlain(c, watch, senses, label, "the Reset tips question");
            c.Settings.CancelReset();
            yield return Shut(c.Settings);
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after the Reset tips question");

            // The house naming sheet.
            c.HouseName.Show(c.Progression, new GaliosDen.Core.Randomness.SeededRandom(3), false);
            yield return Settle(senses);
            Assert.That(c.HouseName.Open, Is.True);
            AssertPlain(c, watch, senses, label, "the house naming sheet");
            c.HouseName.Close();
            float until = Time.realtimeSinceStartup + 5f;
            while (c.HouseName.Open && Time.realtimeSinceStartup < until) yield return null;
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after the naming sheet");

            // The credits.
            c.Credits.Show(c.Progression, CreditsKind.Replay);
            yield return Settle(senses);
            Assert.That(c.Credits.Open, Is.True);
            AssertPlain(c, watch, senses, label, "the credits");
            c.Credits.Close();
            until = Time.realtimeSinceStartup + 10f;
            while (c.Credits.Open && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(c.Credits.Open, Is.False, "the credits never closed");
            yield return Settle(senses);
            AssertSensed(c, watch, senses, label, "after the credits");
            senses.Clear();
            yield return Settle(senses);
        }

        [UnityTest]
        public IEnumerator The_new_pictures_show_a_word_beside_its_gibberish_and_a_room_turned_over()
        {
            yield return Boot();
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var ui = c.Ui;
            var senses = director.Challenges.Senses;
            var size = new Vector2(320f, 160f);
            yield return Settle(senses);

            // Word-Blind: the left word is real, the right one is what the heir reads.
            var words = SensePreview.Build(ui, (RectTransform)c.Hall.transform, GeneId.WordBlind, Vector2.zero, size);
            Assert.That(words, Is.Not.Null);
            var plain = Find(words, "Plain").GetComponent<TMP_Text>();
            var garbled = Find(words, "Garbled").GetComponent<TMP_Text>();
            yield return null;
            Assert.That(plain.text.Length, Is.GreaterThan(2));
            Assert.That(WordScramble.HasGibberish(plain.text), Is.False);
            Assert.That(WordScramble.HasGibberish(garbled.text), Is.True);
            Assert.That(garbled.text.Length, Is.EqualTo(plain.text.Length));
            Assert.That(WordScramble.Shown(plain), Is.EqualTo(plain.text));

            // Shown to a Word-Blind heir, the picture still has to explain itself.
            senses.Set(new[] { GeneId.WordBlind }, false);
            yield return Settle(senses);
            Assert.That(WordScramble.Shown(plain), Is.EqualTo(plain.text), "the picture's plain word stays plain");
            senses.Clear();
            yield return Settle(senses);
            Object.Destroy(words.gameObject);

            // Topsy-Turvy: the room turns over; under Reduced Motion it is simply upside down.
            GaliosDen.Game.UI.Motion.Reduced = true;
            var room = SensePreview.Build(ui, (RectTransform)c.Hall.transform, GeneId.TopsyTurvy, Vector2.zero, size);
            Assert.That(room, Is.Not.Null);
            var turned = Find(room, "Room");
            for (int i = 0; i < 4; i++)
            {
                Assert.That(turned.localEulerAngles.z, Is.EqualTo(180f).Within(0.01f), "upside down, and still");
                yield return null;
            }

            Object.Destroy(room.gameObject);

            // Nearsighted: the far mark has a blurred picture of itself to fade into.
            var marks = SensePreview.Build(ui, (RectTransform)c.Hall.transform, GeneId.Nearsighted, Vector2.zero, size);
            var soft = Find(marks, "FarSoft").GetComponent<Image>();
            Assert.That(soft.sprite, Is.Not.Null);
            var texture = soft.sprite.texture;
            Assert.That(texture.width, Is.GreaterThanOrEqualTo(32));
            Assert.That(soft.rectTransform.sizeDelta.x, Is.GreaterThan(Find(marks, "Far").sizeDelta.x), "the blur needs room to spread");
            yield return null;
            Object.Destroy(marks.gameObject);
        }

        // ---------- Helpers ----------

        private HeirSenses NewSenses()
        {
            _camera = new GameObject("SenseCamera");
            var camera = _camera.AddComponent<Camera>();
            camera.enabled = false;
            return HeirSenses.On(camera);
        }

        private static IEnumerator Boot()
        {
            yield return UiHarness.Load(family => family.TutorialDone = true, FamilySeed);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
        }

        /// <summary>
        /// Waits for the watch to notice a change and for the ease that follows.
        /// The watch works in LateUpdate and a test wakes before that, so one
        /// more frame lets the last value reach the labels. Runs on real time:
        /// a lesson card stops the game's clock.
        /// </summary>
        private static IEnumerator Settle(HeirSenses senses)
        {
            yield return null;
            yield return null;
            float until = Time.realtimeSinceStartup + 5f;
            while (!senses.Settled && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(senses.Settled, Is.True, "the senses never finished easing");
            yield return null;
        }

        /// <summary>Settings fades out before it is gone, and the senses come back once it is.</summary>
        private static IEnumerator Shut(SettingsSheet settings)
        {
            settings.Close();
            float until = Time.realtimeSinceStartup + 5f;
            while (settings.Open && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(settings.Open, Is.False, "Settings never closed");
        }

        /// <summary>Taps a lesson card until it has been up long enough to take the tap.</summary>
        private static IEnumerator Dismiss(LessonCard card)
        {
            float until = Time.realtimeSinceStartup + 10f;
            while (card.Showing && Time.realtimeSinceStartup < until)
            {
                foreach (var button in card.GetComponentsInChildren<Button>(true))
                {
                    if (button.name == "Tap") button.onClick.Invoke();
                }

                yield return null;
            }

            Assert.That(card.Showing, Is.False, "the lesson card would not close");
        }

        private static void AssertOnePass(SenseScreenPass screen, PerceptionImageFx fx, bool sight)
        {
            Assert.That(screen.enabled, Is.EqualTo(sight && screen.Available), "the screen pass");
            Assert.That(fx.enabled, Is.EqualTo(sight && !screen.Available && fx.Available), "the camera pass only stands in");
            if (!sight) Assert.That(screen.HoldsTexture, Is.False, "no sense, no texture held");
        }

        private static void AssertSensed(GameContext c, SenseWatch watch, HeirSenses senses, TMP_Text label, string when)
        {
            var screen = senses.ScreenPass;
            Assert.That(watch.Plain, Is.False, when);
            Assert.That(senses.Suspended, Is.False, when);
            Assert.That(senses.Grey, Is.EqualTo(1f), when + ": grey");
            Assert.That(senses.Blur, Is.EqualTo(1f), when + ": blur");
            Assert.That(senses.Dark, Is.EqualTo(1f), when + ": dark");
            Assert.That(senses.Turn, Is.EqualTo(1f), when + ": turn");
            Assert.That(senses.Sway, Is.GreaterThan(0f), when + ": sway");
            Assert.That(c.Sound.Muffle, Is.EqualTo(1f), when + ": hearing");
            Assert.That(screen.enabled, Is.EqualTo(screen.Available), when + ": the pass");
            Assert.That(ScreenTurn.On, Is.EqualTo(screen.Available), when + ": touches turned");
            Assert.That(watch.Words.On, Is.True, when + ": words");
            if (label != null) Assert.That(WordScramble.HasGibberish(WordScramble.Shown(label)), Is.True, when + ": the label");
        }

        private static void AssertPlain(GameContext c, SenseWatch watch, HeirSenses senses, TMP_Text label, string screenName)
        {
            var screen = senses.ScreenPass;
            Assert.That(watch.Plain, Is.True, screenName + " should be legible");
            Assert.That(senses.Suspended, Is.True, screenName);
            Assert.That(senses.Grey + senses.Blur + senses.Dark + senses.Turn, Is.EqualTo(0f), screenName + ": sight is put right");
            Assert.That(screen.enabled, Is.False, screenName + ": no pass");
            Assert.That(screen.HoldsTexture, Is.False, screenName + ": no texture");
            Assert.That(ScreenTurn.On, Is.False, screenName + ": touches are where they are");
            Assert.That(watch.Words.On, Is.False, screenName + ": words are plain");
            Assert.That(watch.Words.Reading, Is.EqualTo(0), screenName);
            if (label != null) Assert.That(WordScramble.Shown(label), Is.EqualTo(label.text), screenName + ": the label");

            // What is not about reading the screen carries on.
            Assert.That(senses.Sway, Is.GreaterThan(0f), screenName + ": the den still sways");
            Assert.That(c.Sound.Muffle, Is.EqualTo(1f), screenName + ": hearing is as it was");
        }

        private static RectTransform Find(RectTransform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<RectTransform>(true))
            {
                if (child.name == name) return child;
            }

            Assert.Fail("nothing called " + name + " under " + root.name);
            return null;
        }

        private static Texture2D Picture(int width, int height, System.Func<int, int, Color> paint, FilterMode filter = FilterMode.Point)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) pixels[y * width + x] = paint(x, y);
            }

            texture.SetPixels(pixels);
            texture.Apply(false);
            return texture;
        }

        /// <summary>The picture after the pass, at its own size.</summary>
        private static Color[] Draw(SenseScreenPass pass, Texture source, bool storedUpsideDown)
        {
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            pass.Render(source, target, storedUpsideDown);
            var pixels = Read(target);
            RenderTexture.ReleaseTemporary(target);
            return pixels;
        }

        private static Color[] Read(RenderTexture picture)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = picture;
            var texture = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
            texture.Apply(false);
            RenderTexture.active = previous;
            var pixels = texture.GetPixels();
            Object.DestroyImmediate(texture);
            return pixels;
        }

        /// <summary>How far a pixel is from grey.</summary>
        private static float Spread(Color pixel) =>
            Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)) - Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));

        /// <summary>The most colourful pixel's distance from grey.</summary>
        private static float MostColour(Color[] pixels)
        {
            float most = 0f;
            for (int i = 0; i < pixels.Length; i++) most = Mathf.Max(most, Spread(pixels[i]));
            return most;
        }

        private static void AssertSame(Color actual, Color expected, string what)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.02f), what);
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.02f), what);
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.02f), what);
        }
    }
}
