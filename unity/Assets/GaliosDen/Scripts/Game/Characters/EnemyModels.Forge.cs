using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Ossuary Forge's four: soot iron, old bone and embers.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color Iron = Palette.Hex(0x3A3A42);
        private static readonly Color IronDark = Palette.Hex(0x222026);
        private static readonly Color IronEdge = Palette.Hex(0x5C5A62);
        private static readonly Color Ember = Palette.Hex(0xE8530C);
        private static readonly Color EmberHot = Palette.Hex(0xFFB23A);
        private static readonly Color ForgeBone = Palette.Hex(0xE6D8BC);
        private static readonly Color Leather = Palette.Hex(0x5A3A26);
        private static readonly Color LeatherDark = Palette.Hex(0x3A2418);
        private static readonly Color Ash = Palette.Hex(0x8F8C92);

        // ---------- Forge Golem: a walking furnace ----------

        private static Mesh BoilerMesh => ShapeMeshes.Lathe("GD_Boiler", new[]
        {
            new Vector2(0.5f, 0f), new Vector2(0.6f, 0.16f), new Vector2(0.64f, 0.5f), new Vector2(0.6f, 0.86f),
            new Vector2(0.48f, 1.02f), new Vector2(0.26f, 1.1f), new Vector2(0f, 1.12f),
        }, 16, false);

        private CharacterRig ForgeGolem(Transform parent)
        {
            var f = Begin(parent, "ForgeGolem");
            var k = f.Kit;
            var rig = f.Rig;

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.3f * side, 0.5f, 0));
                k.Can(leg, new Vector3(0, -0.24f, 0), new Vector3(0.26f, 0.22f, 0.26f), Iron);
                k.Ring(leg, new Vector3(0, -0.12f, 0), new Vector3(0.36f, 0.4f, 0.36f), IronEdge);
                k.Box(leg, new Vector3(0, -0.44f, -0.06f), new Vector3(0.36f, 0.14f, 0.46f), IronDark);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.46f, 0));
            rig.body = body;
            k.Custom(body, BoilerMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), Iron);
            foreach (float y in new[] { 0.14f, 0.92f })
            {
                k.Can(body, new Vector3(0, y, 0), new Vector3(1.3f, 0.045f, 1.2f), IronEdge);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 2f / 10f;
                    k.Ball(body, new Vector3(Mathf.Sin(a) * 0.64f, y, -Mathf.Cos(a) * 0.59f), Vector3.one * 0.07f, IronDark);
                }
            }

            // The whole golem is built round its furnace mouth: a broad orange aperture behind
            // four thick bars, framed in edged iron, the fire showing through.
            k.Box(body, new Vector3(0, 0.5f, -0.56f), new Vector3(0.7f, 0.6f, 0.08f), IronDark);
            k.Box(body, new Vector3(0, 0.5f, -0.6f), new Vector3(0.54f, 0.44f, 0.02f), Palette.Hex(0xFC923A), emission: 1.9f);
            for (int i = 0; i < 4; i++) k.Box(body, new Vector3(-0.18f + i * 0.12f, 0.5f, -0.625f), new Vector3(0.05f, 0.46f, 0.04f), IronDark);
            k.Box(body, new Vector3(0, 0.8f, -0.625f), new Vector3(0.74f, 0.07f, 0.07f), IronEdge);
            k.Box(body, new Vector3(0, 0.2f, -0.625f), new Vector3(0.74f, 0.07f, 0.07f), IronEdge);
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.34f * s, 0.5f, -0.625f), new Vector3(0.06f, 0.6f, 0.07f), IronEdge);
            Flame(f, body, "Furnace", new Vector3(0, 0.3f, -0.585f), 0.4f, FlameColors.Forge, 1.3f, 0.3f);

            // Chimneys out of the back, coughing embers.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.28f * s, 1.12f, 0.3f), new Vector3(0.15f, 0.26f, 0.15f), IronDark, new Vector3(-10, 0, -8 * s));
                k.Ring(body, new Vector3(0.29f * s, 1.36f, 0.34f), new Vector3(0.24f, 0.5f, 0.24f), IronEdge, new Vector3(-10, 0, -8 * s));
                k.Can(body, new Vector3(0.29f * s, 1.36f, 0.34f), new Vector3(0.11f, 0.02f, 0.11f), Ember, new Vector3(-10, 0, -8 * s), 1.6f);
            }

            var embers = Part(f, body, "Embers", new Vector3(0, 1.45f, 0.34f));
            k.Ball(embers, new Vector3(-0.3f, 0, 0), Vector3.one * 0.06f, EmberHot, emission: 2.5f);
            k.Ball(embers, new Vector3(0.27f, 0.22f, 0.02f), Vector3.one * 0.045f, Ember, emission: 2.5f);
            k.Ball(embers, new Vector3(-0.24f, 0.4f, -0.03f), Vector3.one * 0.035f, EmberHot, emission: 2.5f);
            f.Life.Rise(embers, 0.7f, 0.6f);

            // A pot helmet with a glowing slit and a pair of bone horns.
            var head = Part(f, body, "Head", new Vector3(0, 1.08f, -0.12f));
            rig.head = head;
            k.Custom(head, DomeMesh, new Vector3(0, -0.04f, 0), new Vector3(0.5f, 0.56f, 0.48f), Iron);
            k.Can(head, new Vector3(0, -0.02f, 0), new Vector3(0.5f, 0.07f, 0.48f), IronEdge);
            k.Box(head, new Vector3(0, 0.1f, -0.2f), new Vector3(0.34f, 0.08f, 0.06f), IronDark);
            k.Box(head, new Vector3(0, -0.06f, -0.22f), new Vector3(0.04f, 0.18f, 0.04f), IronEdge);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Cone(head, new Vector3(0.28f * s, 0.12f, 0), new Vector3(0.17f, 0.3f, 0.17f), ForgeBone, new Vector3(0, 0, -72 * s));
                k.Cone(head, new Vector3(0.47f * s, 0.3f, 0), new Vector3(0.12f, 0.28f, 0.12f), ForgeBone, new Vector3(0, 0, -20 * s));
            }

            GlowEyes(f, head, new Vector3(0, 0.1f, -0.235f), 0.08f, new Vector3(0.1f, 0.04f, 0.03f), EmberHot, 2.4f);

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Arm(f, body, side < 0 ? "HammerArm" : "OffArm", new Vector3(0.7f * side, 0.84f, 0), Iron, 0.2f, 0.26f);
                k.Ball(arm, Vector3.zero, new Vector3(0.42f, 0.38f, 0.42f), IronEdge);
                k.Ring(arm, new Vector3(0, -0.3f, 0), new Vector3(0.32f, 0.4f, 0.32f), IronDark);
                if (side < 0)
                {
                    // A hammer for a fist: an iron block banded in brass, hot at the face.
                    k.Box(arm, new Vector3(0, -0.66f, 0), new Vector3(0.38f, 0.32f, 0.38f), IronDark);
                    k.Box(arm, new Vector3(0, -0.66f, 0), new Vector3(0.41f, 0.08f, 0.41f), Palette.Hex(0xB07A2A));
                    k.Box(arm, new Vector3(0, -0.83f, 0), new Vector3(0.3f, 0.04f, 0.3f), Ember, emission: 1.5f);
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, arm, "Tip", new Vector3(0, -0.86f, 0));
                }
                else
                {
                    k.Ball(arm, new Vector3(0, -0.62f, 0), new Vector3(0.3f, 0.28f, 0.3f), IronDark);
                    for (int t = -1; t <= 1; t++) k.Box(arm, new Vector3(0.07f * t, -0.74f, -0.08f), new Vector3(0.06f, 0.1f, 0.06f), IronEdge);
                    rig.offArm = arm;
                }
            }

            rig.castOrigin = Anchor(f, body, "Cast", new Vector3(0, 0.5f, -0.66f));
            rig.ringScale = 1.15f;
            rig.bobSpeed = 1.4f;
            // Taller than the Knight's helmet, as golems should be.
            return Finish(f, 0.75f, new Vector3(0, 1.15f, 0), 1.24f);
        }

        // ---------- Ember Bats: a little swarm ----------

        private CharacterRig EmberBats(Transform parent)
        {
            var f = Begin(parent, "EmberBats");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var fur = Palette.Hex(0x2A2024);
            var membrane = Palette.Hex(0xB8380A);

            var swarm = Part(f, f.Root, "Swarm", new Vector3(0, 1.2f, 0));
            rig.body = swarm;
            var spots = new[] { new Vector3(-0.42f, 0.1f, 0f), new Vector3(0.42f, 0.34f, 0.18f), new Vector3(0.05f, -0.26f, -0.22f) };
            var sizes = new[] { 1f, 0.85f, 0.78f };
            for (int b = 0; b < 3; b++)
            {
                var bat = Part(f, swarm, "Bat" + b, spots[b], new Vector3(0, (b - 1) * 18f, 0));
                float s = sizes[b];
                k.Ball(bat, Vector3.zero, new Vector3(0.3f, 0.28f, 0.28f) * s, fur);
                k.Ball(bat, new Vector3(0, 0.03f, -0.1f) * s, new Vector3(0.2f, 0.18f, 0.1f) * s, Palette.Hex(0x3A2C30));
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Cone(bat, new Vector3(0.08f * e, 0.18f, 0) * s, new Vector3(0.1f, 0.16f, 0.06f) * s, fur, new Vector3(0, 0, -15 * e));
                    k.Cone(bat, new Vector3(0.08f * e, 0.17f, -0.02f) * s, new Vector3(0.05f, 0.1f, 0.03f) * s, membrane, new Vector3(0, 0, -15 * e), 1f);
                    k.Ball(bat, new Vector3(0.06f * e, 0.04f, -0.13f) * s, new Vector3(0.07f, 0.06f, 0.04f) * s, EmberHot, emission: 2.6f);
                    k.Cone(bat, new Vector3(0.03f * e, -0.05f, -0.13f) * s, new Vector3(0.025f, 0.05f, 0.02f) * s, ForgeBone, new Vector3(180, 0, 0));
                }

                k.Box(bat, new Vector3(0, -0.02f, -0.135f) * s, new Vector3(0.1f, 0.012f, 0.01f) * s, Soot);
                k.Cone(bat, new Vector3(0, -0.17f, 0.04f) * s, new Vector3(0.08f, 0.1f, 0.08f) * s, fur, new Vector3(180, 0, 0));
                for (int w = -1; w <= 1; w += 2)
                {
                    var wing = Part(f, bat, "Wing", new Vector3(0.12f * w, 0.04f, 0.02f) * s, new Vector3(0, 0, 10 * w));
                    k.Custom(wing, BatWingMesh, Vector3.zero, new Vector3(0.9f * w, 0.9f, 0.02f) * s, membrane, emission: 0.9f);
                    k.Box(wing, new Vector3(0.22f * w, 0.1f, 0) * s, new Vector3(0.46f, 0.025f, 0.035f) * s, fur, new Vector3(0, 0, 10 * w));
                    f.Life.Swing(wing, new Vector3(0, 0, 42f * w), 5.5f + b * 0.6f, b * 0.31f);
                }

                f.Life.Hover(bat, new Vector3(0.05f * (b - 1), 0.1f, 0.04f), 0.9f + b * 0.23f, b * 0.37f);
            }

            rig.castOrigin = Anchor(f, swarm, "Cast", Vector3.zero);
            rig.weaponTip = Anchor(f, swarm, "Tip", new Vector3(0, 0, -0.3f));
            rig.ringScale = 0.9f;
            rig.bobSpeed = 2.6f;
            rig.bobAmplitude = 0.03f;
            return Finish(f, 0.45f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Chain Jailer: a hooded brute dragging a chain and hook ----------

        private CharacterRig ChainJailer(Transform parent)
        {
            var f = Begin(parent, "ChainJailer");
            var k = f.Kit;
            var rig = f.Rig;
            var chain = Palette.Hex(0x6E6866);

            Legs(f, 0.6f, 0.2f, 0.2f, Palette.Hex(0x2E2626), Palette.Hex(0x1E1816), Palette.Hex(0x120E0C));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.42f, 0), new Vector3(0.98f, 0.9f, 0.72f), Ash);
            k.Ball(body, new Vector3(0, 0.18f, -0.06f), new Vector3(0.86f, 0.55f, 0.66f), Ash);
            k.Ring(body, new Vector3(0, 0.08f, 0), new Vector3(0.88f, 0.4f, 0.7f), LeatherDark);
            k.Box(body, new Vector3(0, 0.08f, -0.34f), new Vector3(0.14f, 0.1f, 0.04f), IronEdge);
            // Leather apron, burnt at the hem, rivets down the straps.
            k.Box(body, new Vector3(0, 0.1f, -0.36f), new Vector3(0.6f, 0.7f, 0.04f), Leather, new Vector3(-4, 0, 0));
            k.Box(body, new Vector3(0, -0.24f, -0.385f), new Vector3(0.58f, 0.05f, 0.03f), Palette.Hex(0x2A1A12));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.2f * s, 0.58f, -0.3f), new Vector3(0.07f, 0.36f, 0.03f), Leather, new Vector3(-20, 0, 12 * s));
                k.Ball(body, new Vector3(0.24f * s, 0.62f, -0.36f), Vector3.one * 0.04f, IronEdge);
                k.Ball(body, new Vector3(0.36f * s, 0.62f, 0), new Vector3(0.38f, 0.32f, 0.38f), Ash);
            }

            // A chain bandolier from shoulder to hip.
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                var at = Vector3.Lerp(new Vector3(0.34f, 0.72f, -0.32f), new Vector3(-0.34f, 0.12f, -0.4f), t);
                at.z -= Mathf.Sin(t * Mathf.PI) * 0.06f;
                k.Ring(body, at, new Vector3(0.09f, 0.11f, 0.13f), chain, new Vector3(90, i % 2 == 0 ? 0 : 90, 48));
            }

            // Leather hood over an iron mask.
            var head = Part(f, body, "Head", new Vector3(0, 0.92f, -0.08f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.06f, 0.02f), new Vector3(0.42f, 0.46f, 0.42f), LeatherDark);
            k.Cone(head, new Vector3(0, 0.26f, 0.14f), new Vector3(0.26f, 0.28f, 0.24f), LeatherDark, new Vector3(-50, 0, 0));
            k.Cone(head, new Vector3(0, -0.1f, 0.06f), new Vector3(0.6f, 0.22f, 0.5f), LeatherDark);
            k.Box(head, new Vector3(0, 0.04f, -0.19f), new Vector3(0.28f, 0.3f, 0.06f), Iron, new Vector3(-4, 0, 0));
            k.Box(head, new Vector3(0, 0.04f, -0.225f), new Vector3(0.04f, 0.3f, 0.02f), IronEdge);
            for (int i = 0; i < 3; i++) k.Box(head, new Vector3(0, -0.04f - i * 0.035f, -0.225f), new Vector3(0.18f, 0.012f, 0.02f), IronDark);
            for (int s = -1; s <= 1; s += 2) k.Ball(head, new Vector3(0.12f * s, 0.16f, -0.22f), Vector3.one * 0.03f, IronEdge);
            GlowEyes(f, head, new Vector3(0, 0.08f, -0.225f), 0.07f, new Vector3(0.08f, 0.035f, 0.03f), EmberHot, 2.4f, new Vector3(0, 0, -10));

            // The weapon hand drags a chain that ends in a meat hook.
            var hookArm = Arm(f, body, "HookArm", new Vector3(-0.5f, 0.6f, 0), Ash, 0.17f, 0.25f);
            k.Ring(hookArm, new Vector3(0, -0.36f, 0), new Vector3(0.26f, 0.5f, 0.26f), Leather);
            k.Ball(hookArm, new Vector3(0, -0.56f, 0), new Vector3(0.2f, 0.2f, 0.2f), Ash);
            rig.weaponArm = hookArm;
            rig.weaponRest = new Vector3(18, 0, -8);
            // The chain is held short, so the hook swings at hand level instead of trailing on the floor.
            var drag = Hang(f, hookArm, "Chain", new Vector3(0, -0.6f, 0), 16f, 1.2f, 0.7f);
            Chain(k, drag, new Vector3(0, -0.06f, 0), new Vector3(0, -0.11f, 0), 3, 0.16f, chain);
            k.Arc(drag, new Vector3(0, -0.52f, 0), new Vector2(0.16f, 0.18f), 180f, 380f, 8, new Vector2(0.06f, 0.055f), Palette.Hex(0x9A949A));
            k.Cone(drag, new Vector3(0.15f, -0.46f, 0), new Vector3(0.075f, 0.14f, 0.055f), Palette.Hex(0x9A949A), new Vector3(0, 0, 20));
            k.Box(drag, new Vector3(0.0f, -0.69f, 0), new Vector3(0.045f, 0.045f, 0.045f), Palette.Hex(0x6A1E12));
            rig.weaponTip = Anchor(f, drag, "Tip", new Vector3(0, -0.7f, 0));

            var coilArm = Arm(f, body, "CoilArm", new Vector3(0.5f, 0.6f, 0), Ash, 0.17f, 0.25f, new Vector3(30, 0, 18));
            k.Ring(coilArm, new Vector3(0, -0.36f, 0), new Vector3(0.26f, 0.5f, 0.26f), Leather);
            k.Ball(coilArm, new Vector3(0, -0.56f, 0), new Vector3(0.2f, 0.2f, 0.2f), Ash);
            for (int i = 0; i < 3; i++) k.Ring(coilArm, new Vector3(0, -0.6f - i * 0.05f, 0), new Vector3(0.34f - i * 0.03f, 0.5f, 0.34f), chain, new Vector3(0, i * 25f, 70));
            rig.offArm = coilArm;

            // Keys and a lock swing at the belt.
            var keys = Hang(f, body, "BeltChain", new Vector3(0.36f, 0.06f, -0.2f), 14f, 1.4f, 0.6f);
            Chain(k, keys, new Vector3(0, -0.04f, 0), new Vector3(0, -0.07f, 0), 3, 0.08f, chain);
            k.Box(keys, new Vector3(0, -0.27f, 0), new Vector3(0.12f, 0.1f, 0.06f), Palette.Hex(0x8A6A2A));
            k.Ring(keys, new Vector3(0, -0.2f, 0), new Vector3(0.09f, 0.3f, 0.09f), Palette.Hex(0x8A6A2A), new Vector3(90, 0, 0));

            rig.hunch = 8f;
            rig.breathRate = 0.28f;
            rig.breathDepth = 0.045f;
            rig.lookAround = 6f;
            rig.ringScale = 1.1f;
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.6f, new Vector3(0, 1.15f, 0), 1.05f);
        }

        // ---------- Slag Slime: a crusted puddle of molten metal ----------

        private CharacterRig SlagSlime(Transform parent)
        {
            var f = Begin(parent, "SlagSlime");
            var k = f.Kit;
            var rig = f.Rig;
            var molten = Palette.Hex(0xD9480F);
            var crust = Palette.Hex(0x1E1716);
            var crustEdge = Palette.Hex(0x4A3A34);

            k.Can(f.Root, new Vector3(0, 0.012f, -0.05f), new Vector3(1.55f, 0.012f, 1.4f), Palette.Hex(0xB8380A), emission: 1.1f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + 0.4f;
                k.Ball(f.Root, new Vector3(Mathf.Cos(a) * 0.75f, 0.02f, Mathf.Sin(a) * 0.65f), new Vector3(0.18f, 0.06f, 0.16f), crust);
            }

            var body = Part(f, f.Root, "Body", Vector3.zero);
            rig.body = body;
            k.Custom(body, DomeMesh, Vector3.zero, new Vector3(1.36f, 1.5f, 1.24f), molten, emission: 0.75f);
            k.Custom(body, DomeMesh, new Vector3(0, 0.02f, 0), new Vector3(1.0f, 1.36f, 0.95f), Palette.Hex(0xFF8A1E), emission: 1.2f);
            // Dark crust islands, each with molten gaps all round it.
            var plates = new[]
            {
                (lat: 58f, lon: -28f, s: 0.24f), (lat: 50f, lon: 38f, s: 0.2f), (lat: 66f, lon: 120f, s: 0.26f), (lat: 56f, lon: 230f, s: 0.24f),
                (lat: 30f, lon: 75f, s: 0.2f), (lat: 22f, lon: 160f, s: 0.24f), (lat: 32f, lon: 300f, s: 0.2f), (lat: 84f, lon: 30f, s: 0.22f),
                (lat: 14f, lon: 215f, s: 0.2f), (lat: 26f, lon: -55f, s: 0.17f), (lat: 12f, lon: 120f, s: 0.18f), (lat: 40f, lon: 180f, s: 0.16f),
            };
            foreach (var p in plates)
            {
                OnSphere(k, body, Plate, new Vector3(0, 0.0f, 0), new Vector3(0.68f, 0.75f, 0.62f), p.lat, p.lon,
                    new Vector3(p.s, 0.07f, p.s * 0.85f), p.lat > 70f ? crustEdge : crust, p.lon, 0f, 0.0f);
            }

            k.Ball(body, new Vector3(0, 0.3f, -0.56f), new Vector3(0.34f, 0.12f, 0.1f), Palette.Hex(0x3A0E04));
            k.Ball(body, new Vector3(0, 0.29f, -0.59f), new Vector3(0.24f, 0.05f, 0.05f), EmberHot, emission: 2.2f);
            GlowEyes(f, body, new Vector3(0, 0.55f, -0.5f), 0.15f, new Vector3(0.13f, 0.16f, 0.08f), Palette.Hex(0xFFE9A8), 2.6f, new Vector3(-20, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.15f * s, 0.67f, -0.5f), new Vector3(0.14f, 0.04f, 0.06f), crust, new Vector3(-20, 0, 18 * s));

            var bubble = Part(f, body, "Bubble", new Vector3(0.2f, 0.72f, 0.1f));
            k.Ball(bubble, Vector3.zero, Vector3.one * 0.18f, Palette.Hex(0xFFA33A), emission: 1.5f);
            f.Life.Pulse(bubble, 0.35f, 0.7f);
            var drop = Part(f, body, "Drip", new Vector3(-0.5f, 0.3f, -0.3f));
            k.Ball(drop, Vector3.zero, new Vector3(0.09f, 0.12f, 0.09f), Palette.Hex(0xFF8A1E), emission: 1.6f);
            f.Life.Drip(drop, 0.28f, 0.55f);

            for (int side = -1; side <= 1; side += 2)
            {
                var pod = Part(f, body, side < 0 ? "RightPod" : "LeftPod", new Vector3(0.58f * side, 0.32f, -0.1f), new Vector3(0, 0, -50 * side));
                k.Pill(pod, new Vector3(0, -0.14f, 0), new Vector3(0.18f, 0.16f, 0.18f), molten, emission: 0.75f);
                k.Ball(pod, new Vector3(0, -0.3f, 0), new Vector3(0.24f, 0.2f, 0.24f), molten, emission: 0.75f);
                OnSphere(k, pod, Plate, new Vector3(0, -0.3f, 0), new Vector3(0.12f, 0.1f, 0.12f), 40f, 20f * side, new Vector3(0.14f, 0.05f, 0.12f), crust);
                if (side < 0)
                {
                    rig.weaponArm = pod;
                    rig.weaponTip = Anchor(f, pod, "Tip", new Vector3(0, -0.38f, 0));
                }
                else
                {
                    rig.offArm = pod;
                }
            }

            rig.weaponRest = new Vector3(0, 0, -50);
            rig.weaponRaised = new Vector3(-80, 0, -20);
            rig.weaponStruck = new Vector3(60, 0, -30);
            rig.castOrigin = Anchor(f, body, "Cast", new Vector3(0, 0.3f, -0.62f));
            Halo(f, f.Root, new Vector3(0, 0.45f, 0.35f), 2.1f, new Color(1f, 0.42f, 0.12f, 0.4f), 0.2f, 0.7f);
            rig.breathRate = 1.1f;
            rig.breathDepth = 0.05f;
            rig.bobAmplitude = 0.015f;
            rig.ringScale = 1.05f;
            return Finish(f, 0.8f, new Vector3(0, 0.6f, 0));
        }
    }
}
