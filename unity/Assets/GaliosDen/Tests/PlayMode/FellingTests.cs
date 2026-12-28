using System;
using System.Collections;
using System.Reflection;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Fx;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// How things fall and how blows look: a felled figure's pieces fall, bounce, lie down and go, a blow's layers
    /// each keep their own time, and a boss's spoils reach the heir. The stills (feel-fall-*, feel-blow-*) are only
    /// taken when GALIOS_GALLERY is set.
    /// </summary>
    public sealed class FellingTests
    {
        private const float Step = 1f / 60f;

        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            UiHarness.Teardown();
            Time.timeScale = 1f;
        }

        // ---------- The pieces ----------

        private Remains Pieces()
        {
            _root = new GameObject("Felling");
            var remains = _root.AddComponent<Remains>();
            remains.enabled = false;
            return remains;
        }

        private static MeshRenderer Part(Vector3 at, Vector3 size, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(euler));
            go.transform.localScale = size;
            return go.GetComponent<MeshRenderer>();
        }

        [Test]
        public void Pieces_fall_bounce_lie_down_and_go()
        {
            var remains = Pieces();
            int landings = 0;
            float hardest = 0f, softest = 99f;
            remains.Landed += (at, speed) =>
            {
                landings++;
                hardest = Mathf.Max(hardest, speed);
                softest = Mathf.Min(softest, speed);
            };
            var parts = new Transform[12];
            for (int i = 0; i < parts.Length; i++)
            {
                var part = Part(new Vector3(0, 0.5f + 0.15f * i, 0), new Vector3(0.1f + 0.03f * i, 0.4f, 0.12f), new Vector3(20f * i, 35f * i, 0));
                parts[i] = part.transform;
                remains.Throw(part, new Vector3(Mathf.Cos(i) * 3f, 3f, Mathf.Sin(i) * 3f), new Vector3(300f, 100f * i, -200f), 2.5f);
            }

            Assert.That(remains.Count, Is.EqualTo(parts.Length));
            for (float t = 0; t < 2.2f; t += Step) remains.Tick(Step);
            Assert.That(landings, Is.GreaterThan(parts.Length), "Most pieces should bounce at least once before they lie still.");
            Assert.That(softest, Is.LessThan(hardest * 0.7f), "A bounce takes speed away.");
            Assert.That(remains.Resting, Is.EqualTo(parts.Length), "Everything lies still after two seconds.");
            foreach (var part in parts)
            {
                float low = part.GetComponent<MeshRenderer>().bounds.min.y;
                Assert.That(low, Is.InRange(-0.06f, 0.06f), "A piece at rest lies on the floor, not in it or over it.");
                float flat = Mathf.Max(Mathf.Abs(part.up.y), Mathf.Max(Mathf.Abs(part.right.y), Mathf.Abs(part.forward.y)));
                Assert.That(flat, Is.GreaterThan(0.999f), "A piece at rest lies on one of its sides.");
                Assert.That(Mathf.Abs(part.position.x), Is.LessThan(2.4f), "The corridor's walls hold the pieces.");
            }

            for (float t = 0; t < 1f; t += Step) remains.Tick(Step);
            Assert.That(remains.Count, Is.EqualTo(0), "Nothing is left lying about.");
        }

        [Test]
        public void A_long_frame_does_not_drop_a_piece_through_the_floor()
        {
            var remains = Pieces();
            var part = Part(new Vector3(0, 1f, 0), Vector3.one * 0.3f, Vector3.zero);
            remains.Throw(part, new Vector3(0, -6f, 0), Vector3.zero, 9f);
            for (int i = 0; i < 12; i++)
            {
                remains.Tick(0.3f);
                Assert.That(part.bounds.min.y, Is.GreaterThan(-0.08f), "after long frame " + i);
            }
        }

        [Test]
        public void Moving_pieces_make_no_garbage()
        {
            var remains = Pieces();
            for (int i = 0; i < 20; i++) remains.Throw(Part(new Vector3(0, 1f + 0.1f * i, 0), Vector3.one * 0.2f, Vector3.zero), new Vector3(1f, 3f, i % 3), Vector3.one * 200f, 9f);
            remains.Tick(Step);
            var recorder = Recorder.Get("GC.Alloc");
            recorder.FilterToCurrentThread();
            recorder.enabled = false;
            recorder.enabled = true;
            for (int i = 0; i < 90; i++) remains.Tick(Step);
            recorder.enabled = false;
            Assert.That(recorder.sampleBlockCount, Is.EqualTo(0), "Pieces are moved in place.");
        }

        // ---------- The blow ----------

        [UnityTest, Timeout(60000)]
        public IEnumerator A_blow_is_built_in_layers_that_end_one_after_another()
        {
            _root = new GameObject("Blow");
            var fx = new FxFactory(Resources.Load<GameArt>("GameArt"), _root.transform);
            float heavyAt = fx.HeavyBlowAt;
            float power = 0f;
            fx.HeavyBlow += (at, p) => power = p;
            fx.Blow(new Vector3(0, 1f, 0), Palette.Perfect, false);
            Assert.That(fx.HeavyBlowAt, Is.EqualTo(heavyAt), "An ordinary blow is not a heavy one.");
            fx.Blow(new Vector3(0, 1f, 0), Palette.Perfect, true);
            Assert.That(fx.HeavyBlowAt, Is.EqualTo(Time.unscaledTime));
            Assert.That(power, Is.InRange(0.5f, 1f));
            yield return null;

            int Living(string kind)
            {
                int living = 0;
                foreach (var ps in _root.GetComponentsInChildren<ParticleSystem>())
                    if (ps.name.StartsWith("FX_" + kind)) living += ps.particleCount;
                return living;
            }

            int early = Living("Flash");
            Assert.That(early, Is.GreaterThan(6), "The core, the light and the embers are there at once.");
            yield return new WaitForSeconds(0.62f);
            Assert.That(Living("Slash"), Is.EqualTo(0), "The stroke is over by now.");
            Assert.That(Living("Sparks"), Is.EqualTo(0), "The sparks are over by now.");
            Assert.That(Living("Flash"), Is.InRange(1, early - 3), "The embers drift on after everything else.");
            yield return new WaitForSeconds(0.6f);
            Assert.That(Living("Flash"), Is.EqualTo(0), "Nothing hangs in the air for good.");
        }

        // ---------- In the corridor ----------

        private static IEnumerator Yard(int width, int height, bool still = false)
        {
            yield return UiHarness.Load(family =>
            {
                family.TutorialDone = true;
                family.ReducedMotion = still;
            });
            yield return UiHarness.Resolution(width, height);
            var c = UiHarness.Context;
            c.Hall.DescendPage.Choose(GameModeId.TrainingYard);
            c.Hall.PressDescend();
            float until = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < until && GameDirector.Current.Presenter.Enemy == null) yield return null;
            GameDirector.Current.Challenges.Paused = true;
        }

        /// <summary>Stands <paramref name="enemy"/> in front of the hero.</summary>
        private static IEnumerator Meet(Enemy enemy)
        {
            var family = UiHarness.Context.Progression;
            var heir = family.Bloodline.Current;
            GameDirector.Current.Presenter.Spar(enemy, heir, family.BuildProfile(heir, GameModeId.TrainingYard));
            yield return UiHarness.Wait(2.6f);
        }

        private static void Tell(string method, params object[] with)
        {
            var found = typeof(CombatPresenter).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(found, Is.Not.Null, "the presenter has no " + method);
            found.Invoke(GameDirector.Current.Presenter, with);
        }

        private static Enemy Foe(EnemyDefinition d) => d.Kind > EnemyKind.Monk ? (Enemy)new Boss(d, 1, 0, 0) : new StandardEnemy(d, 1, 0, new GaliosDen.Core.Randomness.SeededRandom(1));

        [UnityTest, Timeout(120000)]
        public IEnumerator A_boss_bursts_and_its_spoils_fly_to_the_heir()
        {
            yield return Yard(780, 1688);
            var c = UiHarness.Context;
            yield return Meet(Foe(EnemyCatalog.Hexmother));
            var view = GameDirector.Current.Presenter.Enemy;
            Tell("OnSpoils", new BossSpoils(BossId.Hexmother, 8, 0));
            float heavyBefore = c.Fx.HeavyBlowAt;
            Tell("Defeat");
            Assert.That(view.Alive, Is.True, "A boss reels before it bursts.");
            float until = Time.realtimeSinceStartup + 6f;
            while (view.Alive && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(view.Alive, Is.False, "The boss came apart.");
            Assert.That(c.Fx.Remains.Count, Is.GreaterThan(4), "It came apart in its own pieces.");
            Assert.That(c.Fx.HeavyBlowPower, Is.EqualTo(1f));
            Assert.That(c.Fx.HeavyBlowAt, Is.GreaterThan(heavyBefore));
            Assert.That(GameDirector.Current.Presenter.Holding, Is.True, "The descent waits for it.");
            bool flew = false;
            while (GameDirector.Current.Presenter.Holding && Time.realtimeSinceStartup < until + 6f)
            {
                if (c.Fx.Spoils.Flying > 0) flew = true;
                yield return null;
            }

            Assert.That(flew, Is.True, "The spoils set off.");
            Assert.That(c.Fx.Spoils.Flying, Is.EqualTo(0), "They arrive before the descent goes on.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Reduced_motion_leaves_no_pieces_and_no_flight()
        {
            yield return Yard(780, 1688, still: true);
            var c = UiHarness.Context;
            yield return Meet(Foe(EnemyCatalog.Hexmother));
            var view = GameDirector.Current.Presenter.Enemy;
            Tell("OnSpoils", new BossSpoils(BossId.Hexmother, 8, 0));
            Tell("Defeat");
            float until = Time.realtimeSinceStartup + 4f;
            int most = 0;
            while (Time.realtimeSinceStartup < until)
            {
                most = Mathf.Max(most, c.Fx.Remains.Count + c.Fx.Spoils.Flying);
                yield return null;
            }

            Assert.That(view.Alive, Is.False, "The boss still falls.");
            Assert.That(most, Is.EqualTo(0), "Nothing tumbles and nothing flies.");
        }

        // ---------- Stills ----------

        [UnityTest, Timeout(300000)]
        public IEnumerator Stills_at_390x844() => Stills(780, 1688);

        [UnityTest, Timeout(300000)]
        public IEnumerator Stills_at_1080x1920() => Stills(1080, 1920);

        private static IEnumerator Stills(int width, int height)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to photograph the falls.");
            string size = "-" + width + "x" + height;
            yield return Yard(width, height);
            var c = UiHarness.Context;

            yield return Meet(Foe(DenRoster.Find("skeletons") ?? EnemyCatalog.Hexmother));
            foreach (bool heavy in new[] { false, true })
            {
                c.Fx.Blow(GameDirector.Current.Presenter.Enemy.Focus, heavy ? Palette.Gold : Palette.Perfect, heavy);
                GameDirector.Current.Presenter.Enemy.TakeHit(heavy, Color.white);
                yield return Film("feel-blow-" + (heavy ? "heavy" : "light") + size, 0.03f, 0.1f, 0.2f, 0.4f, 0.7f);
                yield return UiHarness.Wait(0.6f);
            }

            foreach (bool perfect in new[] { false, true })
            {
                c.Hero.Parry(perfect);
                yield return Film("feel-parry-" + (perfect ? "perfect" : "plain") + size, 0.05f, 0.12f, 0.2f);
                yield return UiHarness.Wait(0.6f);
            }

            Tell("Defeat");
            yield return Film("feel-fall-skeleton" + size, 0.1f, 0.25f, 0.45f, 0.8f, 1.3f);

            yield return Meet(Foe(EnemyCatalog.Hexmother));
            Tell("OnSpoils", new BossSpoils(BossId.Hexmother, 8, 0));
            Tell("Defeat");
            yield return Film("feel-fall-hexmother" + size, 0.1f, 0.4f, 0.56f, 0.66f, 0.9f, 1.3f, 1.6f, 2f);

            yield return Meet(Foe(EnemyCatalog.Galio));
            Tell("OnSpoils", new BossSpoils(BossId.Galio, 8, 0));
            Tell("Defeat");
            yield return Film("feel-fall-galio" + size, 0.3f, 1f, 1.6f, 1.75f, 2.2f, 3f, 3.6f, 4f);
        }

        /// <summary>Pictures at these moments of game time from now; the game stands still while one is taken.</summary>
        private static IEnumerator Film(string name, params float[] at)
        {
            var time = UiHarness.Context.Time;
            float clock = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                while (clock < at[i])
                {
                    yield return null;
                    clock += Time.deltaTime;
                }

                float scale = time.BaseScale;
                time.BaseScale = 0f;
                yield return UiHarness.Capture(name + "-" + i);
                time.BaseScale = scale;
            }
        }
    }
}
