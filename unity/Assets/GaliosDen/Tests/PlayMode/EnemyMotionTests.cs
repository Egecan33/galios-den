using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.World;
using GaliosDen.Game.Characters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GaliosDen.Game.Tests
{
    /// <summary>
    /// How every enemy moves: its wind-up, its blow, the hit it takes. With GALIOS_GALLERY set each of them is
    /// photographed as a strip of poses, stepped by hand, so a wind-up can be read frame by frame.
    /// </summary>
    public sealed class EnemyMotionTests
    {
        private const float Step = 1f / 120f;
        private const int Layer = 29;

        /// <summary>One picture of the strip: how far the wind-up went, then seconds after the blow, the hit or the opening.</summary>
        private static readonly (string Name, float WindUp, float Strike, float Hit, float Reel)[] Poses =
        {
            ("rest", 0f, -1f, -1f, -1f),
            ("wind 0.3", 0.3f, -1f, -1f, -1f),
            ("wind 0.6", 0.6f, -1f, -1f, -1f),
            ("wind 1", 1f, -1f, -1f, -1f),
            ("blow 0.03", 1f, 0.03f, -1f, -1f),
            ("blow 0.08", 1f, 0.08f, -1f, -1f),
            ("blow 0.16", 1f, 0.16f, -1f, -1f),
            ("hit 0.06", 0f, -1f, 0.06f, -1f),
            ("reel 0.3", 0f, -1f, -1f, 0.3f),
        };

        [TearDown]
        public void TearDown() => UiHarness.Teardown();

        private static List<Enemy> Everyone() =>
            EnemyCatalog.All().Concat(DenRoster.NewEnemies).Concat(EnemyCatalog.Bosses).Append(EnemyCatalog.FirstKeeper).GroupBy(d => d.Id).Select(g => Make(g.First())).ToList();

        private static Enemy Make(EnemyDefinition d) =>
            d.Kind == EnemyKind.Monk ? new OneHitMonk(1, 0) : d.Kind > EnemyKind.Monk ? (Enemy)new Boss(d, 1, 0, 0) : new StandardEnemy(d, 1, 0, new SeededRandom(1));

        [UnityTest, Timeout(300000)]
        public IEnumerator Nothing_an_enemy_holds_goes_through_the_floor()
        {
            yield return UiHarness.Load(null);
            var root = Stage();
            var problems = new StringBuilder();
            foreach (var enemy in Everyone())
            {
                foreach (bool elite in new[] { false, true })
                {
                    if (elite && enemy.Kind > EnemyKind.Monk) continue;
                    float rest = 0f;
                    foreach (var pose in Poses)
                    {
                        // Galio staggers in clips of his own.
                        if (pose.Reel >= 0f && enemy.Name.Contains("Gabalio") && enemy.IsBoss) continue;
                        var view = Pose(root, enemy, Vector3.zero, pose.WindUp, pose.Strike, pose.Hit, pose.Reel, elite);
                        float low = Lowest(view, out string part);
                        // A slime's foot sits a little in the floor as it stands; no move takes anyone deeper.
                        if (pose.Name == "rest") rest = Mathf.Clamp(low, -0.055f, 0f);
                        if (low < rest - 0.035f) problems.AppendLine($"{enemy.Name}{(elite ? " (elite)" : "")}, {pose.Name}: {part} is {-low * 100f:0} cm under the floor");
                        Object.DestroyImmediate(view.Mover.gameObject);
                    }
                }

                yield return null;
            }

            Object.Destroy(root.gameObject);
            Debug.Log("Under the floor:\n" + problems);
            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString());
        }

        /// <summary>A blow starts at the hips: the body is further into its wind-up than the arm, and nothing jumps when the blow is let go.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator The_hips_lead_and_the_arm_follows()
        {
            yield return UiHarness.Load(null);
            var root = Stage();
            var problems = new StringBuilder();
            int measured = 0;
            foreach (var enemy in Everyone())
            {
                var view = Pose(root, enemy, Vector3.zero, 0f, -1f, -1f, -1f, false);
                var rig = view.Rig;
                if (rig.actions != null || rig.weaponArm == null || rig.body == null || Mathf.Abs(rig.weaponArm.localPosition.x) <= 0.12f)
                {
                    Object.DestroyImmediate(view.Mover.gameObject);
                    continue;
                }

                measured++;
                var bodyRest = rig.body.localRotation;
                var armRest = rig.weaponArm.localRotation;
                rig.windup = 0.25f;
                rig.Tick(Step);
                float bodyEarly = Quaternion.Angle(bodyRest, rig.body.localRotation);
                float armEarly = Quaternion.Angle(armRest, rig.weaponArm.localRotation);
                rig.windup = 1f;
                rig.Tick(Step);
                float body = bodyEarly / Mathf.Max(1f, Quaternion.Angle(bodyRest, rig.body.localRotation));
                float arm = armEarly / Mathf.Max(1f, Quaternion.Angle(armRest, rig.weaponArm.localRotation));
                if (arm > body + 0.03f) problems.AppendLine($"{enemy.Name}: a quarter into the wind-up the arm has done {arm:P0} of its way and the body {body:P0}");

                view.Strike();
                var last = rig.weaponArm.localRotation;
                float jump = 0f;
                for (float t = 0; t < 0.3f; t += Step)
                {
                    rig.Tick(Step);
                    jump = Mathf.Max(jump, Quaternion.Angle(last, rig.weaponArm.localRotation));
                    last = rig.weaponArm.localRotation;
                }

                if (jump > 55f) problems.AppendLine($"{enemy.Name}: the arm jumps {jump:0} degrees in one frame of the blow");
                Object.DestroyImmediate(view.Mover.gameObject);
            }

            Object.Destroy(root.gameObject);
            Assert.That(measured, Is.GreaterThan(15), "the enemies with an arm at their side");
            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString());
        }

        /// <summary>A staggered enemy stays on its heels through the opening, and a new wind-up ends it.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator A_staggered_enemy_reels_until_the_opening_is_over()
        {
            yield return UiHarness.Load(null);
            var root = Stage();
            var enemy = Everyone().First(e => e.Name == "Skeletons");
            var view = Pose(root, enemy, Vector3.zero, 0f, -1f, -1f, 1.2f, false);
            Assert.That(view.Rig.Reeling, Is.EqualTo(1f), "Half way through the opening it should still reel.");
            float lean = Mathf.Abs(Mathf.DeltaAngle(0f, view.Rig.body.localEulerAngles.x));
            Assert.That(lean, Is.GreaterThan(5f), "Reeling should show on the body.");
            for (float t = 0; t < 1.6f; t += Step) view.Rig.Tick(Step);
            Assert.That(view.Rig.Reeling, Is.EqualTo(0f), "It stands again when the opening is over.");
            view.Clips.Stagger();
            for (float t = 0; t < 0.4f; t += Step) view.Rig.Tick(Step);
            view.WindUp(0.5f);
            for (float t = 0; t < 0.4f; t += Step) view.Rig.Tick(Step);
            Assert.That(view.Rig.Reeling, Is.EqualTo(0f), "Nobody winds up while reeling.");

            // A roar rears it up, and it comes down again by itself.
            view.WindUp(0f);
            for (float t = 0; t < 1f; t += Step) view.Rig.Tick(Step);
            var still = view.Rig.body.localRotation;
            view.Clips.Roar();
            for (float t = 0; t < 0.45f; t += Step) view.Rig.Tick(Step);
            Assert.That(Quaternion.Angle(still, view.Rig.body.localRotation), Is.GreaterThan(7f), "A roar should show on the body.");
            for (float t = 0; t < 1.5f; t += Step) view.Rig.Tick(Step);
            Assert.That(Quaternion.Angle(still, view.Rig.body.localRotation), Is.LessThan(3f), "And it stands again.");
            Object.Destroy(root.gameObject);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Strips()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GALIOS_GALLERY"))) Assert.Ignore("Set GALIOS_GALLERY=1 to photograph the enemies' moves.");
            yield return UiHarness.Load(null);
            var everyone = Everyone();
            const int rows = 6;
            const float wide = 2.7f;
            const float high = 2.9f;
            for (int page = 0; page * rows < everyone.Count; page++)
            {
                var root = Stage();
                for (int row = 0; row < rows && page * rows + row < everyone.Count; row++)
                {
                    var enemy = everyone[page * rows + row];
                    for (int column = 0; column < Poses.Length; column++)
                    {
                        var pose = Poses[column];
                        var cell = new GameObject("Cell").transform;
                        cell.SetParent(root, false);
                        cell.localPosition = new Vector3(column * wide, -row * high, 0);
                        var view = Pose(cell, enemy, Vector3.zero, pose.WindUp, pose.Strike, pose.Hit, pose.Reel, false);
                        float scale = Mathf.Min(1f, 2.1f / Mathf.Max(1f, Height(view)));
                        view.Mover.localScale = Vector3.one * scale;
                        // Seen from where the hero stands: a little from the left and from above.
                        view.Mover.localRotation = Quaternion.Euler(0f, -24f, 0f);
                    }
                }

                foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
                Photograph(root, new Vector3((Poses.Length - 1) * wide * 0.5f, -(rows - 1) * high * 0.5f + 0.95f, -30f), rows * high * 0.5f, 1800, Mathf.RoundToInt(1800f * rows * high / (Poses.Length * wide)), "feel-moves-" + page);
                Object.DestroyImmediate(root.gameObject);
                yield return null;
            }
        }

        private static Transform Stage()
        {
            var root = new GameObject("Moves").transform;
            root.position = new Vector3(0, 0, 900);
            return root;
        }

        /// <summary>Builds the enemy and steps it by hand to the pose.</summary>
        private static EnemyView Pose(Transform parent, Enemy enemy, Vector3 at, float windUp, float strike, float hit, float reel, bool elite)
        {
            UnityEngine.Random.InitState(7);
            var c = UiHarness.Context;
            var view = new EnemyView(c.Cast, c.Fx, enemy);
            view.Mover.SetParent(parent, false);
            view.Mover.localPosition = at;
            if (elite) view.MakeElite();
            var rig = view.Rig;
            var life = rig.GetComponent<EnemyLife>();
            rig.enabled = false;
            if (life != null) life.enabled = false;

            void Run(float seconds, Action<float> each = null)
            {
                for (float t = 0; t < seconds; t += Step)
                {
                    each?.Invoke(Mathf.Clamp01(t / seconds));
                    rig.Tick(Step);
                    if (life != null) life.Tick(Step);
                }
            }

            Run(0.5f);
            // A wind-up of 0.8 s, stopped where the picture is taken.
            if (windUp > 0f) Run(0.8f * windUp, k => view.WindUp(k * windUp));
            if (strike >= 0f)
            {
                view.Strike();
                Run(strike);
            }

            if (hit >= 0f)
            {
                view.TakeHit(true, Color.white);
                Run(hit);
            }

            if (reel >= 0f)
            {
                view.Clips.Stagger();
                Run(reel);
            }

            return view;
        }

        private static float Height(EnemyView view)
        {
            float top = 0f;
            foreach (var r in view.Rig.GetComponentsInChildren<Renderer>())
            {
                if (r is MeshRenderer && r.name != "Halo") top = Mathf.Max(top, r.bounds.max.y - view.Mover.position.y);
            }

            return top;
        }

        private static float Lowest(EnemyView view, out string part)
        {
            float low = 9f;
            part = "nothing";
            var some = new List<Vector3>();
            foreach (var filter in view.Rig.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled || filter.name == "BlobShadow" || filter.name.Contains("Halo") || filter.name == EliteOutline.AuraName) continue;
                if (renderer.bounds.min.y - view.Mover.position.y > low) continue;
                if (!filter.sharedMesh.isReadable) continue;
                filter.sharedMesh.GetVertices(some);
                var place = filter.transform.localToWorldMatrix;
                foreach (var v in some)
                {
                    float y = place.MultiplyPoint3x4(v).y - view.Mover.position.y;
                    if (y >= low) continue;
                    low = y;
                    part = (filter.transform.parent != null ? filter.transform.parent.name + "/" : "") + filter.name + " at " + v.ToString("0.00");
                }
            }

            return low;
        }

        private static void Photograph(Transform root, Vector3 from, float half, int width, int height, string name)
        {
            var camera = new GameObject("Eye").AddComponent<Camera>();
            camera.transform.SetParent(root, false);
            camera.transform.localPosition = from;
            camera.orthographic = true;
            camera.orthographicSize = half;
            camera.cullingMask = 1 << Layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.3f, 0.25f, 0.42f);
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.SetParent(root, false);
            key.transform.rotation = Quaternion.Euler(35, 25, 0);
            key.cullingMask = 1 << Layer;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            camera.Render();
            RenderSettings.fog = fog;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Gallery"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            camera.targetTexture = null;
            Object.Destroy(texture);
            target.Release();
        }
    }
}
