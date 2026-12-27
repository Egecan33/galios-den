using System;
using System.Collections;
using System.IO;
using System.Linq;
using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>The fight's effects: they are pooled, they end, and Reduced Motion holds back the big ones.</summary>
    public sealed class FxTests
    {
        private GameArt _art;
        private Transform _root;
        private FxFactory _fx;

        [SetUp]
        public void SetUp()
        {
            _art = Resources.Load<GameArt>("GameArt");
            Assert.That(_art, Is.Not.Null, "GameArt should load from Resources.");
            _root = new GameObject("FxTests").transform;
            _fx = new FxFactory(_art, _root);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root.gameObject);
        }

        private void Everything(Vector3 at)
        {
            _fx.Blow(at, Palette.Perfect, true);
            _fx.Parry(at, Palette.Gold, true);
            _fx.Wound(at, Palette.Miss, true);
            _fx.Shockwave(new Vector3(at.x, 0.05f, at.z), Palette.Heavy, 3f);
            _fx.Coins(at, 12);
            _fx.Poof(at, Palette.InkSoft, 1.2f);
            _fx.Sparkle(at, Palette.Perfect);
        }

        private int Alive()
        {
            int alive = 0;
            foreach (var ps in _root.GetComponentsInChildren<ParticleSystem>(false))
                if (ps.IsAlive(true)) alive++;
            return alive;
        }

        [UnityTest]
        public IEnumerator Effects_end_and_their_systems_are_used_again()
        {
            var at = new Vector3(0, 1, 0);
            Everything(at);
            Assert.That(Alive(), Is.GreaterThan(6), "Every effect shows something.");
            int built = _root.childCount;

            float end = Time.time + 1.6f;
            while (Time.time < end)
            {
                _fx.Tick();
                yield return null;
            }

            _fx.Tick();
            Assert.That(Alive(), Is.Zero, "Nothing hangs in the air after a second and a half.");
            Everything(at);
            Assert.That(_root.childCount, Is.EqualTo(built), "The second round uses the first round's systems.");
        }

        [Test]
        public void Every_effect_has_a_mesh_or_is_a_plain_billboard()
        {
            Everything(new Vector3(0, 1, 0));
            foreach (var renderer in _root.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                Assert.That(renderer.sharedMaterial, Is.Not.Null, renderer.name + " has a material.");
                if (renderer.renderMode == ParticleSystemRenderMode.Mesh) Assert.That(renderer.mesh, Is.Not.Null, renderer.name + " has its mesh.");
            }
        }

        [Test]
        public void Coins_bounce_on_the_floor_and_not_in_the_air()
        {
            // Twice, from two places: the plane hangs from a pooled emitter that has been elsewhere before.
            foreach (var at in new[] { new Vector3(0.4f, 1.2f, 3f), new Vector3(-0.5f, 0.8f, 5f) })
            {
                _fx.Coins(at, 12);
                bool found = false;
                foreach (var ps in _root.GetComponentsInChildren<ParticleSystem>())
                {
                    var floor = ps.transform.Find("CoinFloor");
                    if (floor == null || Vector3.Distance(ps.transform.position, at) > 0.01f) continue;
                    Assert.That(floor.position.y, Is.EqualTo(0.05f).Within(0.001f), "The bounce plane lies on the floor.");
                    Assert.That(floor.position.z, Is.EqualTo(at.z).Within(0.001f), "The bounce plane is under the burst.");
                    found = true;
                }

                Assert.That(found, Is.True, "The coins have a floor.");
            }
        }

        [Test]
        public void Reduced_motion_draws_no_rings()
        {
            _fx.ReducedMotion = true;
            Everything(new Vector3(0, 1, 0));
            foreach (var ps in _root.GetComponentsInChildren<ParticleSystem>())
                Assert.That(ps.name, Does.Not.Contain("Ring"), "A shockwave is a big flash; Reduced Motion leaves it out.");
        }

        private static Material Tinted(Material source, Color color)
        {
            var material = new Material(source);
            material.SetColor("_Color", color);
            return material;
        }

        /// <summary>A contact sheet: each effect in front of an enemy, at four moments of its life.</summary>
        [Test]
        public void Render_fx_gallery()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to render the gallery.");

            const int width = 300, height = 340;
            var moments = new[] { 0.03f, 0.09f, 0.17f, 0.34f };
            var names = new[] { "blow", "crit", "parry", "wound", "kill", "coins", "floor", "sparkle" };
            var stage = new GameObject("Stage").transform;
            stage.SetParent(_root, false);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.transform.SetParent(stage, false);
            floor.transform.rotation = Quaternion.Euler(90, 0, 0);
            floor.transform.localScale = Vector3.one * 24f;
            floor.GetComponent<Renderer>().sharedMaterial = Tinted(_art.toon, Palette.Hex(0x3A3054));
            var enemy = new CastBuilder(new ModelKit(_art)).Enemy(stage, EnemyCatalog.All().First());
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(stage, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48, -32, 0);
            var camera = new GameObject("Eye").AddComponent<Camera>();
            camera.transform.SetParent(stage, false);
            camera.transform.position = new Vector3(0.5f, 2.3f, -4.6f);
            camera.transform.LookAt(new Vector3(0, 0.95f, 0));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Fog;
            camera.fieldOfView = 40f;
            camera.enabled = false;

            var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            var sheet = new Texture2D(width * names.Length, height * moments.Length, TextureFormat.RGB24, false);
            var at = new Vector3(0, 1.05f, 0);
            for (int e = 0; e < names.Length; e++)
            {
                var holder = new GameObject(names[e]).transform;
                holder.SetParent(_root, false);
                var fx = new FxFactory(_art, holder);
                enemy.gameObject.SetActive(names[e] != "kill" && names[e] != "coins");
                switch (names[e])
                {
                    case "blow": fx.Blow(at, Palette.Hex(0xFFF1D6), false); break;
                    case "crit": fx.Blow(at, Palette.Perfect, true); break;
                    case "parry": fx.Parry(at + Vector3.back * 0.4f, Palette.Gold, true); break;
                    case "wound": fx.Wound(at + Vector3.back * 0.5f, Palette.Miss, true); break;
                    case "kill": fx.Poof(at, Palette.InkSoft, 1.2f); break;
                    case "coins": fx.Coins(at, 14); break;
                    case "floor": fx.Shockwave(new Vector3(0, 0.05f, 0), Palette.Heavy, 3.2f); break;
                    default: fx.Sparkle(at, Palette.Perfect); break;
                }

                float now = 0f;
                for (int m = 0; m < moments.Length; m++)
                {
                    foreach (var ps in holder.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(moments[m] - now, true, false);
                    now = moments[m];
                    camera.Render();
                    var before = RenderTexture.active;
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, width, height), e * width, (moments.Length - 1 - m) * height);
                    RenderTexture.active = before;
                }

                Object.DestroyImmediate(holder.gameObject);
            }

            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "fx-sheet.png"), sheet.EncodeToPNG());
            camera.targetTexture = null;
            Object.DestroyImmediate(sheet);
            target.Release();
        }
    }
}
