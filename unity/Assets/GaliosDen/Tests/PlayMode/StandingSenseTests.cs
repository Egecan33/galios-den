using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// The heir's senses hold for as long as that heir is on screen: in the
    /// Hall, on the walk between fights, after a challenge ends and for the
    /// child highlighted in the picker. An heir with none of them costs no
    /// full-screen pass. Sight is drawn by the screen pass, over the interface
    /// too; the camera's own pass only stands in where that shader is missing,
    /// so the two never run together.
    /// </summary>
    public sealed class StandingSenseTests
    {
        private const ulong FamilySeed = 7;
        private GameObject _camera;

        [TearDown]
        public void TearDown()
        {
            if (_camera != null) Object.Destroy(_camera);
            _camera = null;
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        // ---------- The parts on their own ----------

        [UnityTest]
        public IEnumerator A_challenge_borrows_the_senses_and_gives_them_back_to_the_standing_state()
        {
            _camera = new GameObject("SenseCamera");
            var camera = _camera.AddComponent<Camera>();
            camera.enabled = false;
            var senses = HeirSenses.On(camera);
            var screen = _camera.GetComponent<SenseScreenPass>();
            var fx = _camera.GetComponent<PerceptionImageFx>();
            var sway = _camera.GetComponent<PerceptionSway>();
            Assert.That(screen, Is.Not.Null, "the senses bring the screen pass");
            Assert.That(fx, Is.Not.Null, "the senses bring the camera's stand-in pass");
            Assert.That(sway, Is.Not.Null, "the senses bring the sway");
            Assert.That(screen.enabled || fx.enabled, Is.False, "nothing is set, so there is no pass");

            senses.Set(new[] { GeneId.Colorblind, GeneId.Seasick }, false);
            senses.Snap();
            Assert.That(senses.Any, Is.True);
            Assert.That(senses.Grey, Is.EqualTo(1f), "a Colorblind heir's den is grey outside a challenge");
            AssertOnePass(screen, fx, true);
            Assert.That(sway.Amount, Is.EqualTo(HeirSenses.StandingSway).Within(0.001f), "between challenges the den sways a little less");

            // A challenge with other senses (the lab's heir) takes over at once.
            senses.Hold(new PerceptionState(new[] { GeneId.Nearsighted }, null, false, false));
            Assert.That(senses.InChallenge, Is.True);
            Assert.That(senses.Blur, Is.EqualTo(1f));
            Assert.That(senses.Grey, Is.EqualTo(0f));
            AssertOnePass(screen, fx, true);

            senses.Release();
            Assert.That(senses.InChallenge, Is.False);
            yield return Settle(senses);
            Assert.That(senses.Grey, Is.EqualTo(1f), "after a challenge the standing sense is back, not clear sight");
            Assert.That(senses.Blur, Is.EqualTo(0f));
            Assert.That(sway.Amount, Is.EqualTo(HeirSenses.StandingSway).Within(0.001f));

            // During a challenge the sway is the full one; Reduced Motion keeps about a third of either.
            senses.Hold(senses.Standing);
            senses.Snap();
            Assert.That(sway.Amount, Is.EqualTo(1f).Within(0.001f));
            senses.Release();
            senses.Set(new[] { GeneId.Seasick }, true);
            senses.Snap();
            Assert.That(sway.Amount, Is.EqualTo(HeirSenses.ReducedSway * HeirSenses.StandingSway).Within(0.001f));

            // In a menu a Nearsighted heir's backdrop keeps the whole blur and the interface only a faint share;
            // a fight (or a challenge, even one opened from a menu) keeps it all.
            Assert.That(HeirSenses.MenuBlur, Is.LessThan(0.25f), "the menu blur stays far below a fight's");
            senses.Set(new[] { GeneId.Nearsighted }, false);
            senses.Snap();
            Assert.That(senses.ScreenBlur, Is.EqualTo(1f), "a fight blurs the whole screen");
            Assert.That(senses.WorldBlur, Is.EqualTo(0f));
            senses.InMenu = true;
            Assert.That(senses.MenuSplit, Is.True);
            if (screen.Available)
            {
                Assert.That(senses.ScreenBlur, Is.EqualTo(HeirSenses.MenuBlurShare).Within(0.0001f));
                Assert.That(senses.ScreenBlur, Is.LessThan(senses.Blur), "the menu's type is blurred less than a fight's");
                Assert.That(senses.WorldBlur, Is.EqualTo(1f), "the backdrop keeps the whole blur");
                Assert.That(screen.Blur, Is.EqualTo(senses.ScreenBlur).Within(0.0001f), "the screen pass draws the menu share");
            }

            senses.Hold(senses.Standing);
            senses.Snap();
            Assert.That(senses.MenuSplit, Is.False, "a challenge is a fight wherever it opens");
            Assert.That(senses.ScreenBlur, Is.EqualTo(1f));
            senses.Release();
            senses.InMenu = false;
            senses.Snap();
            Assert.That(senses.ScreenBlur, Is.EqualTo(1f));

            // Hearing costs no pass.
            senses.Set(new[] { GeneId.ToneDeaf }, false);
            senses.Snap();
            Assert.That(senses.Muffle, Is.EqualTo(1f));
            AssertOnePass(screen, fx, false);
            Assert.That(sway.Amount, Is.EqualTo(0f));

            senses.Clear();
            yield return Settle(senses);
            Assert.That(senses.Any, Is.False);
            Assert.That(senses.Muffle, Is.EqualTo(0f));
            AssertOnePass(screen, fx, false);
        }

        [Test]
        public void A_muffled_sound_bank_is_quieter_and_lower()
        {
            float before = AudioListener.volume;
            var go = new GameObject("MuffleBank");
            var bank = go.AddComponent<SoundBank>();
            try
            {
                Assert.That(bank.MuffleVolume, Is.EqualTo(1f));
                Assert.That(bank.MufflePitch, Is.EqualTo(1f));
                bank.Muffle = 1f;
                Assert.That(bank.MuffleVolume, Is.EqualTo(SoundBank.MuffledVolume).Within(0.001f));
                Assert.That(bank.MufflePitch, Is.EqualTo(SoundBank.MuffledPitch).Within(0.001f));
                Assert.That(AudioListener.volume, Is.EqualTo(SoundBank.MuffledVolume).Within(0.001f), "the duck is on the listener, so music gets it too");
                bank.Muffle = 0f;
                Assert.That(AudioListener.volume, Is.EqualTo(1f).Within(0.001f));
            }
            finally
            {
                AudioListener.volume = before;
                Object.DestroyImmediate(go);
            }
        }

        // ---------- The game ----------

        [UnityTest]
        public IEnumerator An_heir_without_sensory_genes_costs_no_pass()
        {
            yield return Boot(family => family.TutorialDone = true);
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var screen = senses.ScreenPass;
            var fx = c.Camera.Camera.GetComponent<PerceptionImageFx>();
            var sway = c.Camera.Camera.GetComponent<PerceptionSway>();
            var watch = director.GetComponent<SenseWatch>();
            Assert.That(watch, Is.Not.Null, "the director keeps a sense watch");
            yield return Settle(senses);

            Assert.That(c.Progression.Bloodline.Current.Genes.Count, Is.EqualTo(0), "the founder has no genes");
            Assert.That(watch.Subject, Is.SameAs(c.Progression.Bloodline.Current), "the Hall is seen through the heir by the fire");
            Assert.That(senses.Any, Is.False);
            AssertOnePass(screen, fx, false);
            Assert.That(sway.Amount, Is.EqualTo(0f));
            Assert.That(c.Sound.Muffle, Is.EqualTo(0f));
            Assert.That(watch.Words.On, Is.False, "nobody reads gibberish");
            Assert.That(ScreenTurn.On, Is.False, "and the picture is the right way up");

            var seen = new Descent();
            yield return Descend(director, watch, seen);
            Assert.That(seen.Ended, Is.True, "the first challenge never ended");
            Assert.That(seen.Walked, Is.GreaterThan(0));
            Assert.That(seen.Fought, Is.GreaterThan(0));
            Assert.That(seen.Passes, Is.EqualTo(0), "no pass on the walk, in the challenge or after it");
        }

        [UnityTest]
        public IEnumerator A_colorblind_or_nearsighted_heir_keeps_that_sight_in_the_hall_on_the_walk_and_after_a_challenge()
        {
            int sighted, plain;
            ulong nursery = FindNursery(false, out sighted, out plain);
            Assert.That(nursery, Is.GreaterThan(0ul), "no nursery seed gives the founder a Colorblind or Nearsighted child");

            yield return Boot(family =>
            {
                family.TutorialDone = true;
                Offer(family, nursery);
                family.ChooseHeir(sighted);
            });
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var heir = c.Progression.Bloodline.Current;
            bool grey = Has(heir, GeneId.Colorblind);
            bool blurred = Has(heir, GeneId.Nearsighted);
            Assert.That(grey || blurred, Is.True, "the seed search and the game disagree about the heir: " + heir.Title);

            var senses = director.Challenges.Senses;
            var screen = senses.ScreenPass;
            var fx = c.Camera.Camera.GetComponent<PerceptionImageFx>();
            var watch = director.GetComponent<SenseWatch>();
            yield return Settle(senses);

            // The Hall, for the heir by the fire.
            Assert.That(watch.Subject, Is.SameAs(heir));
            Assert.That(senses.Standing.Colorblind, Is.EqualTo(grey));
            Assert.That(senses.Standing.Nearsighted, Is.EqualTo(blurred));
            Assert.That(senses.Grey > 0f, Is.EqualTo(grey), "the Hall is grey for a Colorblind heir");
            Assert.That(senses.Blur > 0f, Is.EqualTo(blurred), "the Hall is blurred for a Nearsighted heir");
            AssertOnePass(screen, fx, true);
            Assert.That(senses.InMenu, Is.True, "the Hall is a menu");
            if (blurred && screen.Available)
            {
                Assert.That(senses.ScreenBlur, Is.LessThan(senses.Blur), "the Hall's type is blurred less than a fight's");
                Assert.That(senses.ScreenBlur, Is.LessThanOrEqualTo(HeirSenses.MenuBlurShare + 0.0001f));
                Assert.That(senses.WorldBlur, Is.GreaterThan(0f), "the camp behind the Hall is still blurred");
            }

            Assert.That(c.Sound.Muffle, Is.EqualTo(Has(heir, GeneId.ToneDeaf) ? 1f : 0f));

            // The walk in, the first challenge, and the moment it ends.
            var seen = new Descent();
            yield return Descend(director, watch, seen);
            Assert.That(seen.Ended, Is.True, "the first challenge never ended");
            Assert.That(seen.Walked, Is.GreaterThan(0));
            Assert.That(seen.Fought, Is.GreaterThan(0));
            Assert.That(seen.Lapses, Is.EqualTo(0), "the heir saw clearly for some frames of the run");
            Assert.That(seen.SoftFights, Is.EqualTo(0), "a fight keeps the whole blur, interface included");
            Assert.That(director.RunHeir, Is.SameAs(heir));
            Assert.That(senses.InChallenge, Is.False);
            Assert.That(senses.Grey > 0f, Is.EqualTo(grey), "still grey after the challenge");
            Assert.That(senses.Blur > 0f, Is.EqualTo(blurred), "still blurred after the challenge");
            AssertOnePass(screen, fx, true);
        }

        [UnityTest]
        public IEnumerator The_picker_shows_the_hall_through_the_highlighted_child()
        {
            int sighted, plain;
            ulong nursery = FindNursery(true, out sighted, out plain);
            Assert.That(nursery, Is.GreaterThan(0ul), "no nursery seed gives one child with a sight gene and one without");

            // The founder has fallen and the children wait: nobody stands by the fire.
            yield return Boot(family =>
            {
                family.TutorialDone = true;
                Offer(family, nursery);
            });
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var screen = senses.ScreenPass;
            var fx = c.Camera.Camera.GetComponent<PerceptionImageFx>();
            var watch = director.GetComponent<SenseWatch>();
            yield return Settle(senses);
            Assert.That(c.Progression.NeedsHeir, Is.True);
            Assert.That(watch.Subject, Is.Null, "with no living heir the senses belong to nobody");
            AssertOnePass(screen, fx, false);

            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && !c.Picker.Visible) yield return null;
            Assert.That(c.Picker.Visible, Is.True, "the picker did not open");
            var offer = c.Progression.Bloodline.PendingOffer;
            Assert.That(offer.Count, Is.GreaterThan(Mathf.Max(sighted, plain)));
            var child = offer[sighted];
            bool grey = Has(child, GeneId.Colorblind);
            bool blurred = Has(child, GeneId.Nearsighted);
            Assert.That(grey || blurred, Is.True, "the seed search and the game disagree about the children");
            Assert.That(ClearSighted(offer[plain]), Is.True);

            c.Picker.Select(sighted, false);
            yield return Settle(senses);
            Assert.That(watch.Subject, Is.SameAs(child));
            Assert.That(senses.Grey > 0f, Is.EqualTo(grey));
            Assert.That(senses.Blur > 0f, Is.EqualTo(blurred));
            AssertOnePass(screen, fx, true);

            c.Picker.Select(plain, false);
            yield return Settle(senses);
            Assert.That(watch.Subject, Is.SameAs(offer[plain]));
            Assert.That(senses.Grey + senses.Blur + senses.Dark, Is.EqualTo(0f), "a clear-sighted child shows the Hall as it is");
            Assert.That(screen.Upturned, Is.False);
            AssertOnePass(screen, fx, false);

            // Chosen, the child is the heir by the fire and nothing changes on the way there.
            c.Picker.Select(sighted, false);
            c.Picker.Choose();
            until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && (c.Progression.NeedsHeir || director.ScreenName != "Hall")) yield return null;
            Assert.That(c.Progression.Bloodline.Current, Is.SameAs(child));
            yield return Settle(senses);
            Assert.That(watch.Subject, Is.SameAs(child));
            Assert.That(senses.Grey > 0f, Is.EqualTo(grey));
            Assert.That(senses.Blur > 0f, Is.EqualTo(blurred));
        }

        [UnityTest]
        public IEnumerator The_who_goes_down_picker_shows_the_hall_through_the_highlighted_person()
        {
            int sighted, plain;
            ulong nursery = FindNursery(true, out sighted, out plain);
            Assert.That(nursery, Is.GreaterThan(0ul), "no nursery seed gives one child with a sight gene and one without");
            yield return Boot(family =>
            {
                family.TutorialDone = true;
                Offer(family, nursery);
            });
            var director = GameDirector.Current;
            var c = UiHarness.Context;
            var senses = director.Challenges.Senses;
            var watch = director.GetComponent<SenseWatch>();
            yield return Settle(senses);

            // The living picker lists people in the roster's order, not the order of any offer: read who is highlighted there.
            var people = new List<Heir>(c.Progression.Bloodline.PendingOffer);
            people.Reverse();
            var child = c.Progression.Bloodline.PendingOffer[sighted];
            c.Picker.ShowLiving(c.Progression, people, people[0]);
            c.Picker.Select(people.IndexOf(child), false);
            yield return Settle(senses);
            Assert.That(watch.Subject, Is.SameAs(child), "the senses follow the highlighted face");
            Assert.That(senses.Grey + senses.Blur, Is.GreaterThan(0f));
            Assert.That(senses.InMenu, Is.True, "the picker is a menu");

            c.Picker.Select(people.IndexOf(c.Progression.Bloodline.PendingOffer[plain]), false);
            yield return Settle(senses);
            Assert.That(senses.Grey + senses.Blur + senses.Dark, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator Every_sensory_gene_has_a_picture_and_other_genes_have_none()
        {
            yield return Boot(family => family.TutorialDone = true);
            var ui = UiHarness.Context.Ui;
            var size = new Vector2(320f, 160f);
            Assert.That(SensePreview.Build(ui, ui.Overlay, GeneId.Giant, Vector2.zero, size), Is.Null, "Giant is not a sense");
            Assert.That(SensePreview.Build(ui, ui.Overlay, GeneId.EagleEye, Vector2.zero, size), Is.Null, "Eagle Eye has no picture");

            Assert.That(DenLessons.Senses.Count, Is.EqualTo(7));
            foreach (var gene in DenLessons.Senses)
            {
                Assert.That(HeirSenses.IsSense(gene), Is.True, gene + " should hold for the whole run");
                Assert.That(SensePreview.Shows(gene), Is.True, gene + " should have a picture");
                var picture = SensePreview.Build(ui, ui.Overlay, gene, Vector2.zero, size);
                Assert.That(picture, Is.Not.Null, gene + " has no picture");
                Assert.That(picture.sizeDelta, Is.EqualTo(size));
                Assert.That(picture.GetComponentsInChildren<Image>(true).Length, Is.GreaterThan(3), gene + "'s picture is empty");

                // A couple of frames of its own animation, then away.
                yield return null;
                yield return null;
                Object.Destroy(picture.gameObject);
            }
        }

        // ---------- Helpers ----------

        private sealed class Descent
        {
            /// <summary>Frames of the run before the first challenge: the walk in.</summary>
            public int Walked;

            /// <summary>Frames of the first challenge.</summary>
            public int Fought;

            /// <summary>Frames of the first challenge on which the interface's blur was a menu's share, not a fight's.</summary>
            public int SoftFights;

            /// <summary>Frames of the run on which the heir saw clearly, with no legible screen open to explain it.</summary>
            public int Lapses;

            /// <summary>Frames of the run on which a pass was switched on.</summary>
            public int Passes;

            public bool Ended;
        }

        private static IEnumerator Boot(System.Action<Progression> prepare)
        {
            yield return UiHarness.Load(prepare, FamilySeed);
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && (GameDirector.Current == null || GameDirector.Current.ScreenName != "Hall")) yield return null;
            Assert.That(GameDirector.Current, Is.Not.Null, "the game did not start");
            Assert.That(GameDirector.Current.ScreenName, Is.EqualTo("Hall"));
            UiHarness.Context.Time.BaseScale = 4f;
        }

        /// <summary>
        /// Waits for the watch to notice a change and for the ease that follows.
        /// The watch works in LateUpdate and a test wakes before that, so one
        /// more frame lets the last value reach the sound and the labels.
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

        /// <summary>Presses Descend and watches the run, nobody playing, until its first challenge is over.</summary>
        private static IEnumerator Descend(GameDirector director, SenseWatch watch, Descent seen)
        {
            var senses = director.Challenges.Senses;
            var screen = senses.ScreenPass;
            var fx = UiHarness.Context.Camera.Camera.GetComponent<PerceptionImageFx>();
            UiHarness.Context.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < until && !seen.Ended)
            {
                yield return null;
                DismissLesson(director);
                if (director.Run == null) continue;
                if (director.Challenges.IsPlaying)
                {
                    seen.Fought++;
                    if (senses.Blur > 0f && senses.ScreenBlur < senses.Blur) seen.SoftFights++;
                }
                else if (seen.Fought == 0) seen.Walked++;
                else seen.Ended = true;
                if (!watch.Plain && !senses.Suspended && senses.Grey + senses.Blur + senses.Dark <= 0f) seen.Lapses++;
                if (screen.enabled || fx.enabled) seen.Passes++;
            }
        }

        /// <summary>
        /// Sight is drawn once or not at all: by the screen pass where its
        /// shader is, by the camera's pass where it is not, and by neither
        /// (holding no texture) when the heir has nothing to see differently.
        /// </summary>
        private static void AssertOnePass(SenseScreenPass screen, PerceptionImageFx fx, bool sight)
        {
            Assert.That(screen.enabled, Is.EqualTo(sight && screen.Available), "the screen pass");
            if (screen.Available && fx.enabled && fx.Desaturate == 0f && fx.Vignette == 0f && fx.Blur > 0f)
            {
                // A Nearsighted heir in a menu: the camera's pass blurs the backdrop alone, nothing else.
                var senses = screen.GetComponent<HeirSenses>();
                Assert.That(senses != null && senses.MenuSplit, Is.True, "the camera pass blurs the backdrop only in a menu");
            }
            else Assert.That(fx.enabled, Is.EqualTo(sight && !screen.Available && fx.Available), "the camera pass only stands in");
            if (!sight) Assert.That(screen.HoldsTexture, Is.False, "no sense, no texture held");
        }

        /// <summary>A lesson card stops the game for a tap; give it one, so a card added later cannot stall these tests.</summary>
        private static void DismissLesson(GameDirector director)
        {
            var card = director.Presenter != null ? director.Presenter.LessonCard : null;
            if (card == null || !card.Showing) return;
            foreach (var button in card.GetComponentsInChildren<Button>(true))
            {
                if (button.name == "Tap") button.onClick.Invoke();
            }
        }

        private static bool Has(Heir heir, GeneId gene) => PerceptionState.Has(heir.Genes, gene);

        /// <summary>True for an heir whose picture needs no pass: nothing grey, blurred, dark or upside down.</summary>
        private static bool ClearSighted(Heir heir) =>
            !Has(heir, GeneId.Colorblind) && !Has(heir, GeneId.Nearsighted) && !Has(heir, GeneId.NightBlind) && !Has(heir, GeneId.TopsyTurvy);

        /// <summary>The founder falls and the children come out of nursery seed <paramref name="nursery"/>.</summary>
        private static IReadOnlyList<Heir> Offer(Progression family, ulong nursery)
        {
            var fall = new RunReport
            {
                Mode = GameModeId.Bloodline,
                Outcome = RunOutcome.Fallen,
                Floor = 2,
                GoldCarried = 140,
                KillerName = "a Gloom Bat",
            };
            fall.Stats.Kills = 4;
            family.Record(fall);
            return family.OfferChildren(new SeededRandom(nursery));
        }

        /// <summary>
        /// A nursery seed that gives the family of <see cref="FamilySeed"/> a
        /// Colorblind or Nearsighted child (at <paramref name="sighted"/>) and,
        /// with <paramref name="needPlain"/>, a child with clear sight as well
        /// (at <paramref name="plain"/>). Zero when there is none.
        /// </summary>
        private static ulong FindNursery(bool needPlain, out int sighted, out int plain)
        {
            for (ulong seed = 1; seed < 4000; seed++)
            {
                var trial = Progression.NewGame(new SeededRandom(FamilySeed));
                var offer = Offer(trial, seed);
                sighted = -1;
                plain = -1;
                for (int i = 0; i < offer.Count; i++)
                {
                    bool sees = Has(offer[i], GeneId.Colorblind) || Has(offer[i], GeneId.Nearsighted);
                    if (sees && sighted < 0) sighted = i;
                    else if (!sees && plain < 0 && ClearSighted(offer[i])) plain = i;
                }

                if (sighted >= 0 && (plain >= 0 || !needPlain)) return seed;
            }

            sighted = -1;
            plain = -1;
            return 0;
        }
    }
}
