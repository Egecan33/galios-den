using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The six weapons. Each is drawn in the class weapon's own frame: the
    /// hand at the origin, the weapon along +Z and its flat across X, which
    /// is the side the fight camera looks at. So every class swings a worn
    /// weapon with the moves it already has.
    /// </summary>
    internal static partial class HeroGearForge
    {
        private static Mesh _blade;
        private static Mesh _leaf;
        private static Mesh _bit;
        private static Mesh _stub;

        /// <summary>A straight blade pointing up +Y: one unit long and wide, a point over its last fifth.</summary>
        private static Mesh BladeMesh => _blade != null ? _blade : _blade = ShapeMeshes.Slab("GD_GearBlade", new[]
        {
            new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.44f, 0.26f), new Vector2(0f, 0.5f), new Vector2(-0.44f, 0.26f),
        });

        /// <summary>A leaf: widest a third of the way up, pointed at both ends.</summary>
        private static Mesh LeafMesh => _leaf != null ? _leaf : _leaf = ShapeMeshes.Slab("GD_GearLeaf", new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.5f, -0.16f), new Vector2(0.3f, 0.2f), new Vector2(0f, 0.5f), new Vector2(-0.3f, 0.2f), new Vector2(-0.5f, -0.16f),
        });

        /// <summary>An axe bit: narrow at the socket below, flaring to a curved edge above.</summary>
        private static Mesh BitMesh => _bit != null ? _bit : _bit = ShapeMeshes.Slab("GD_GearBit", new[]
        {
            new Vector2(-0.17f, -0.5f), new Vector2(0.17f, -0.5f), new Vector2(0.5f, 0.2f), new Vector2(0.4f, 0.38f), new Vector2(0.2f, 0.48f),
            new Vector2(0f, 0.5f), new Vector2(-0.2f, 0.48f), new Vector2(-0.4f, 0.38f), new Vector2(-0.5f, 0.2f),
        });

        /// <summary>What is left of a snapped blade: square below, a blunt break above.</summary>
        private static Mesh StubMesh => _stub != null ? _stub : _stub = ShapeMeshes.Slab("GD_GearStub", new[]
        {
            new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.3f), new Vector2(0f, 0.5f), new Vector2(-0.5f, 0.3f),
        });

        /// <summary>Turns a slab so its outline's +Y runs out along +X and its flat lies across the weapon.</summary>
        private static readonly Vector3 OutX = GearBuild.Face(Vector3.up, Vector3.right);

        private static void Weapon(GearBuild b)
        {
            var fit = b.Fit;
            var p = fit.Weapon;
            if (p == null) return;
            // A worn weapon keeps its own shape; it is only a little longer in a long-armed class's hand.
            float size = Mathf.Clamp(fit.Reach / 1.05f, 0.84f, 1.06f);
            bool dagger = b.Look.Key == "dagger";
            if (fit.Prop)
            {
                b.Mount(Vector3.zero);
            }
            else if (fit.DownGrip)
            {
                // The brute and the alchemist rest the class weapon's end on the floor: a longer one is held further up its haft,
                // and a dagger, too short to show past the leg, is turned out from it.
                b.Mount(V(0, 0, Mathf.Min(0f, fit.Reach - Length(b.Look) * size)), new Vector3(0, dagger ? DaggerTurn : 0f, 0), size);
            }
            else
            {
                // Held forward the fight camera sees a weapon end on, so a worn one is carried point up, at the ready.
                b.Mount(Vector3.zero, new Vector3(-ReadyTilt, dagger ? DaggerTurn : ReadyTurn, 0), size);
            }

            float tip;
            switch (b.Look.Key)
            {
                case "axe": tip = Axe(b, p); break;
                case "spear": tip = Spear(b, p); break;
                case "dagger": tip = Dagger(b, p); break;
                case "hammer": tip = Hammer(b, p); break;
                case "whip": tip = Whip(b, p); break;
                default: tip = Sword(b, p); break;
            }

            if (b.Look.Key != "whip")
            {
                b.Tip = b.P(0, 0, tip);
                b.Spark = b.P(0, 0, tip * 0.55f);
            }

            b.HasWeapon = true;
            b.Middle(p, V(0, 0, tip * 0.5f));
        }

        /// <summary>How far a worn weapon is tipped up from the line the class weapon is held along.</summary>
        private const float ReadyTilt = 28f;

        /// <summary>How far it is turned out from the body, so a heavy head does not sit in front of the face.</summary>
        private const float ReadyTurn = 14f;

        /// <summary>A dagger is short enough to vanish behind the arm that holds it, so it is held well out to the side.</summary>
        private const float DaggerTurn = 52f;

        /// <summary>How far each weapon reaches past the hand, before it is sized to the class.</summary>
        private static float Length(GearLook look)
        {
            switch (look.Key)
            {
                case "axe": return 0.92f;
                case "spear": return look.Broken ? 0.92f : 1.72f;
                case "dagger": return look.Broken ? 0.3f : 0.49f;
                case "hammer": return 1.02f;
                case "whip": return 1.08f;
                default: return look.Broken ? 0.59f : 1.07f;
            }
        }

        private static float TrimGlow(GearBuild b) => b.Glow;

        /// <summary>A grip wound in leather with a rarity-coloured pommel, from behind the fist to in front of it.</summary>
        private static void Grip(GearBuild b, Transform p, int tone, float back, float front, float pommel)
        {
            float mid = (front + back) * 0.5f;
            b.Can(p, V(0, 0, mid), V(0.058f, (front - back) * 0.5f, 0.058f), HideDark[tone], AlongZ);
            b.Ball(p, V(0, 0, back - pommel * 0.3f), V(pommel), b.Trim, default, TrimGlow(b));
        }

        // A broad straight blade, a wide cross guard, a round pommel.
        private static float Sword(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            float length = broken ? 0.46f : 0.94f;
            float tip = 0.13f + length;
            Grip(b, p, t, -0.11f, 0.08f, 0.11f);
            b.Box(p, V(0, 0, 0.1f), V(0.42f, 0.06f, 0.07f), Fitting[t]);
            for (int s = -1; s <= 1; s += 2) b.Ball(p, V(0.21f * s, 0, 0.1f), V(0.085f), Fitting[t]);
            b.Box(p, V(0, 0, 0.1f), V(0.13f, 0.075f, 0.09f), b.Trim, default, TrimGlow(b));

            b.Shape(p, broken ? StubMesh : BladeMesh, V(0, 0, 0.13f + length * 0.5f), V(0.16f, length, 0.04f), Metal[t], AlongZ, 0.18f);
            b.Box(p, V(0, 0, 0.13f + length * 0.4f), V(0.04f, 0.05f, length * 0.74f), MetalDark[t]);
            if (broken) b.Crack(p, V(0, 0.03f, 0.13f + length * 0.5f), 0.2f, AlongZ);
            b.Glint(p, V(0, 0, 0.13f + length * 0.3f), 0.05f);
            b.Glint(p, V(0, 0, 0.13f + length * 0.85f), 0.05f);
            return tip;
        }

        // A short thick haft and one wide bit flaring out to the side, a back spike behind it.
        private static float Axe(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            const float head = 0.74f;
            b.Can(p, V(0, 0, 0.36f), V(0.07f, 0.52f, 0.07f), Wood, AlongZ);
            b.Ball(p, V(0, 0, -0.17f), V(0.1f), b.Trim, default, TrimGlow(b));
            for (int i = 0; i < 2; i++) b.Can(p, V(0, 0, 0.0f + i * 0.09f), V(0.085f, 0.022f, 0.085f), HideDark[t], AlongZ);

            // The socket, then the bit: dark at the cheek, bright along the edge.
            b.Box(p, V(0, 0, head), V(0.13f, 0.11f, 0.24f), MetalDark[t]);
            b.Shape(p, BitMesh, V(0.25f, 0, head), V(0.62f, 0.44f, 0.06f), MetalDark[t], OutX);
            b.Shape(p, BitMesh, V(0.3f, 0, head), V(0.7f, 0.4f, 0.035f), MetalLight[t], OutX, 0.2f);
            b.Cone(p, V(-0.13f, 0, head), V(0.1f, 0.16f, 0.06f), MetalDark[t], new Vector3(0, 0, 90));
            b.Can(p, V(0, 0, head - 0.16f), V(0.095f, 0.025f, 0.095f), b.Trim, AlongZ, TrimGlow(b));
            b.Can(p, V(0, 0, head + 0.15f), V(0.085f, 0.02f, 0.085f), Fitting[t], AlongZ);
            if (broken)
            {
                // A bite out of the edge.
                b.Cone(p, V(0.47f, 0, head + 0.06f), V(0.13f, 0.16f, 0.07f), Palette.Night, new Vector3(0, 0, 90));
                b.Crack(p, V(0.26f, 0.035f, head - 0.03f), 0.22f, AlongZ);
            }

            b.Glint(p, V(0.42f, 0, head), 0.1f);
            b.Glint(p, V(0.1f, 0, head), 0.06f);
            return head + 0.18f;
        }

        // A long shaft and a leaf-shaped head over two lugs; a ribbon in the rarity's colour under it.
        private static float Spear(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            float neck = broken ? 0.82f : 1.22f;
            b.Can(p, V(0, 0, (neck - 0.42f) * 0.5f), V(0.052f, (neck + 0.42f) * 0.5f, 0.052f), Wood, AlongZ);
            b.Cone(p, V(0, 0, -0.47f), V(0.07f, 0.12f, 0.07f), Fitting[t], new Vector3(-90, 0, 0));
            for (int i = 0; i < 2; i++) b.Can(p, V(0, 0, -0.05f + i * 0.1f), V(0.068f, 0.02f, 0.068f), HideDark[t], AlongZ);
            if (broken)
            {
                // The head is gone: a splintered end.
                b.Cone(p, V(0.012f, 0, neck + 0.05f), V(0.05f, 0.12f, 0.04f), WoodDark, AlongZ);
                b.Cone(p, V(-0.014f, 0, neck + 0.03f), V(0.035f, 0.08f, 0.035f), Wood, AlongZ);
                b.Crack(p, V(0, 0.03f, neck - 0.14f), 0.16f, AlongZ);
                return neck + 0.1f;
            }

            b.Can(p, V(0, 0, neck), V(0.08f, 0.05f, 0.08f), Fitting[t], AlongZ);
            b.Box(p, V(0, 0, neck + 0.02f), V(0.3f, 0.045f, 0.05f), Fitting[t]);
            b.Shape(p, LeafMesh, V(0, 0, neck + 0.27f), V(0.24f, 0.46f, 0.05f), Metal[t], AlongZ, 0.2f);
            b.Box(p, V(0, 0, neck + 0.24f), V(0.03f, 0.06f, 0.3f), MetalLight[t]);
            // The ribbon tied under the lugs, hanging to one side.
            b.Can(p, V(0, 0, neck - 0.08f), V(0.075f, 0.025f, 0.075f), b.Trim, AlongZ, TrimGlow(b));
            b.Box(p, V(0.09f, 0, neck - 0.17f), V(0.1f, 0.02f, 0.2f), b.Trim, new Vector3(0, -24, 0), TrimGlow(b));
            b.Box(p, V(0.15f, 0, neck - 0.3f), V(0.075f, 0.02f, 0.12f), b.Trim, new Vector3(0, -32, 0), TrimGlow(b));
            b.Glint(p, V(0, 0, neck + 0.28f), 0.07f);
            b.Glint(p, V(0, 0, neck + 0.45f), 0.03f);
            return neck + 0.5f;
        }

        // Short and wide, with a ring for a pommel: half a sword's reach.
        private static float Dagger(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            float length = broken ? 0.19f : 0.38f;
            b.Can(p, V(0, 0, -0.01f), V(0.055f, 0.075f, 0.055f), HideDark[t], AlongZ);
            b.Ring(p, V(0, 0, -0.145f), V(0.13f, 0.34f, 0.13f), b.Trim, default, TrimGlow(b));
            b.Box(p, V(0, 0, 0.085f), V(0.24f, 0.055f, 0.06f), Fitting[t]);
            for (int s = -1; s <= 1; s += 2) b.Cone(p, V(0.135f * s, 0, 0.11f), V(0.055f, 0.09f, 0.05f), Fitting[t], AlongZ);
            b.Shape(p, broken ? StubMesh : LeafMesh, V(0, 0, 0.11f + length * 0.5f), V(broken ? 0.13f : 0.2f, length, 0.04f), Metal[t], AlongZ, 0.2f);
            b.Box(p, V(0, 0, 0.11f + length * 0.42f), V(0.03f, 0.05f, length * 0.6f), MetalDark[t]);
            if (broken) b.Crack(p, V(0, 0.03f, 0.11f + length * 0.5f), 0.12f, AlongZ);
            b.Glint(p, V(0, 0, 0.11f + length * 0.6f), 0.04f);
            return 0.11f + length;
        }

        // A square block of a head across the haft, banded at both faces.
        private static float Hammer(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            const float head = 0.76f;
            b.Can(p, V(0, 0, 0.33f), V(0.075f, 0.5f, 0.075f), Wood, AlongZ);
            b.Ball(p, V(0, 0, -0.19f), V(0.11f), b.Trim, default, TrimGlow(b));
            for (int i = 0; i < 3; i++) b.Can(p, V(0, 0, -0.04f + i * 0.08f), V(0.09f, 0.02f, 0.09f), HideDark[t], AlongZ);

            b.Box(p, V(0, 0, head), V(0.54f, 0.24f, 0.28f), MetalDark[t]);
            for (int s = -1; s <= 1; s += 2)
            {
                if (broken && s > 0)
                {
                    // One face has broken away.
                    b.Box(p, V(0.25f, 0.03f, head + 0.03f), V(0.1f, 0.16f, 0.2f), Palette.Night, new Vector3(0, 18, 0));
                    continue;
                }

                b.Box(p, V(0.28f * s, 0, head), V(0.1f, 0.3f, 0.34f), Metal[t], default, 0.12f);
                b.Box(p, V(0.335f * s, 0, head), V(0.02f, 0.2f, 0.24f), MetalLight[t], default, 0.2f);
            }

            b.Box(p, V(0, 0, head), V(0.1f, 0.27f, 0.31f), b.Trim, default, TrimGlow(b));
            b.Cone(p, V(0, 0, head + 0.2f), V(0.1f, 0.14f, 0.1f), Fitting[t], AlongZ);
            if (broken) b.Crack(p, V(-0.12f, 0.125f, head), 0.2f, AlongZ);
            b.Glint(p, V(0.28f, 0, head), 0.08f);
            b.Glint(p, V(-0.28f, 0, head), 0.08f);
            return head + 0.26f;
        }

        // A stiff handle and a lash that runs out, bends and curls back on itself, a barb at its end.
        private static float Whip(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            b.Can(p, V(0, 0, 0.0f), V(0.07f, 0.11f, 0.07f), HideDark[t], AlongZ);
            b.Ball(p, V(0, 0, -0.14f), V(0.1f), b.Trim, default, TrimGlow(b));
            b.Can(p, V(0, 0, 0.12f), V(0.09f, 0.025f, 0.09f), b.Trim, AlongZ, TrimGlow(b));

            int count = broken ? 6 : LashPath.Length;
            for (int i = 1; i < count; i++)
            {
                float thick = Mathf.Lerp(0.062f, 0.03f, (i - 1f) / (LashPath.Length - 2f));
                b.Rod(p, LashPath[i - 1], LashPath[i], new Vector2(thick, thick), i % 2 == 0 ? Hide[t] : HideLight[t]);
            }

            var end = LashPath[count - 1];
            if (broken)
            {
                b.Ball(p, end, V(0.05f), HideDark[t]);
            }
            else
            {
                b.Shape(p, ShapeMeshes.Shard, end + V(0.03f, 0, -0.05f), V(0.07f, 0.16f, 0.07f), b.Trim, new Vector3(-120, 30, 0), 0.4f + TrimGlow(b));
                b.Glint(p, end, 0.05f);
                b.Glint(p, LashPath[4], 0.04f);
            }

            b.Tip = b.P(end);
            b.Spark = b.P(LashPath[4]);
            return end.z;
        }

        /// <summary>The lash, as points across the weapon's flat: out, a bend to one side, a curl back at the end.</summary>
        private static readonly Vector3[] LashPath =
        {
            new Vector3(0f, 0, 0.13f), new Vector3(0.06f, 0, 0.3f), new Vector3(0.16f, 0, 0.45f), new Vector3(0.23f, 0, 0.62f),
            new Vector3(0.21f, 0, 0.8f), new Vector3(0.11f, 0, 0.95f), new Vector3(-0.03f, 0, 1.05f), new Vector3(-0.17f, 0, 1.08f),
            new Vector3(-0.28f, 0, 1.01f), new Vector3(-0.31f, 0, 0.89f), new Vector3(-0.24f, 0, 0.8f),
        };
    }
}
