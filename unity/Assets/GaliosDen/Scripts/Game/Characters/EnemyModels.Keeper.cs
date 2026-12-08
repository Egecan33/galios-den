using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The First Keeper: the den's oldest guardian. A tall robed statue of
    /// plum-grey stone banded in gold, three great keys on one ring in one
    /// hand and a glowing six-sided lantern in the other, a thick gold halo
    /// standing clear of the crown behind the hood. Built at well over twice a
    /// hero's height, the grandest silhouette in the game.
    /// </summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color Limestone = Palette.Hex(0x8A7889);
        private static readonly Color LimestoneLight = Palette.Hex(0xA493A2);
        private static readonly Color LimestoneDark = Palette.Hex(0x695869);
        private static readonly Color KeeperGold = Palette.Hex(0xE8AA43);
        private static readonly Color LanternGlow = Palette.Hex(0xFFCD6D);
        private static readonly Color KeeperGoldDark = Palette.Hex(0xA87A22);
        private static readonly Color Rune = Palette.Hex(0x2EC8DC);

        private static Mesh KeeperRobeMesh => ShapeMeshes.Lathe("GD_KeeperRobe", new[]
        {
            new Vector2(0.64f, 0f), new Vector2(0.6f, 0.12f), new Vector2(0.5f, 0.5f), new Vector2(0.43f, 0.95f), new Vector2(0.38f, 1.36f),
            new Vector2(0.41f, 1.6f), new Vector2(0.37f, 1.76f), new Vector2(0.22f, 1.85f), new Vector2(0.08f, 1.88f), new Vector2(0f, 1.88f),
        }, 18, false);

        private static Mesh KeeperHoodMesh => ShapeMeshes.Lathe("GD_KeeperHood", new[]
        {
            new Vector2(0.27f, 0f), new Vector2(0.3f, 0.14f), new Vector2(0.28f, 0.3f), new Vector2(0.2f, 0.44f),
            new Vector2(0.08f, 0.52f), new Vector2(0f, 0.54f),
        }, 14, false);

        private static Mesh KeeperLanternMesh => ShapeMeshes.Lathe("GD_KeeperLantern", new[]
        {
            new Vector2(0.13f, 0f), new Vector2(0.15f, 0.15f), new Vector2(0.13f, 0.3f),
        }, 6, true);

        private static Mesh SleeveMesh => ShapeMeshes.Lathe("GD_Sleeve", new[]
        {
            new Vector2(0.2f, -0.62f), new Vector2(0.17f, -0.4f), new Vector2(0.12f, -0.12f), new Vector2(0.1f, 0f), new Vector2(0f, 0.02f),
        }, 12, false);

        private CharacterRig FirstKeeper(Transform parent)
        {
            var f = Begin(parent, "FirstKeeper");
            var k = f.Kit;
            var rig = f.Rig;
            var flameColors = FlameColors.Keeper;

            var body = Part(f, f.Root, "Body", Vector3.zero);
            rig.body = body;
            k.Custom(body, KeeperRobeMesh, Vector3.zero, new Vector3(1f, 1f, 0.86f), Limestone);
            // Gold bands at the hem and the waist, the hem cut in stone pleats.
            k.Can(body, new Vector3(0, 0.07f, 0), new Vector3(1.32f, 0.07f, 1.14f), KeeperGold, emission: 0.2f);
            k.Can(body, new Vector3(0, 0.16f, 0), new Vector3(1.26f, 0.02f, 1.09f), KeeperGoldDark);
            k.Can(body, new Vector3(0, 1.0f, 0), new Vector3(0.9f, 0.06f, 0.78f), KeeperGold, emission: 0.2f);
            k.Can(body, new Vector3(0, 1.0f, 0), new Vector3(0.92f, 0.02f, 0.8f), KeeperGoldDark);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                k.Box(body, new Vector3(Mathf.Sin(a) * 0.53f, 0.52f, -Mathf.Cos(a) * 0.455f), new Vector3(0.05f, 0.74f, 0.05f), LimestoneDark,
                    new Vector3(-Mathf.Cos(a) * 11f, a * Mathf.Rad2Deg, Mathf.Sin(a) * 11f));
            }

            // A column of runes down the front panel and a ring of them round the hem.
            k.Box(body, new Vector3(0, 0.52f, -0.445f), new Vector3(0.22f, 0.88f, 0.03f), LimestoneLight, new Vector3(-10, 0, 0));
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(0, 0.2f + i * 0.16f, -0.51f + i * 0.028f);
                k.Box(body, at, new Vector3(0.07f, 0.07f, 0.01f), Rune, new Vector3(-10, 0, 45), 1.8f);
                k.Box(body, at + new Vector3(0, 0, -0.004f), new Vector3(0.11f, 0.012f, 0.01f), Rune, new Vector3(-10, 0, 0), 1.6f);
            }

            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 10f;
                k.Box(body, new Vector3(Mathf.Sin(a) * 0.6f, 0.24f, -Mathf.Cos(a) * 0.52f), new Vector3(0.06f, 0.06f, 0.01f), Rune,
                    new Vector3(0, a * Mathf.Rad2Deg, 45), 1.8f);
            }

            // Broad stone shoulders with gold trim, and a cowl.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(body, DomeMesh, new Vector3(0.41f * s, 1.66f, 0), new Vector3(0.6f, 0.46f, 0.62f), LimestoneDark, new Vector3(0, 0, -26 * s));
                k.Custom(body, DomeMesh, new Vector3(0.44f * s, 1.61f, 0), new Vector3(0.66f, 0.24f, 0.68f), KeeperGold, new Vector3(0, 0, -30 * s), 0.2f);
                k.Custom(body, DomeMesh, new Vector3(0.45f * s, 1.5f, 0), new Vector3(0.6f, 0.1f, 0.62f), KeeperGoldDark, new Vector3(0, 0, -30 * s));
                k.Custom(body, ShapeMeshes.Gem, new Vector3(0.45f * s, 1.78f, -0.2f), Vector3.one * 0.1f, Rune, new Vector3(-90, 0, 0), 1.8f);
            }

            k.Ring(body, new Vector3(0, 1.8f, 0), new Vector3(0.72f, 0.9f, 0.62f), LimestoneLight);

            // No cape: from behind, the halo and the gold bands carry the shape.
            k.Box(body, new Vector3(0, 1.3f, 0.355f), new Vector3(0.12f, 0.56f, 0.03f), KeeperGold, new Vector3(4, 0, 0), 0.2f);

            // The hood, a carved stone face with a long beard, cyan eyes, a gold crown.
            var head = Part(f, body, "Head", new Vector3(0, 1.96f, -0.04f));
            rig.head = head;
            k.Custom(head, KeeperHoodMesh, new Vector3(0, -0.12f, 0.12f), new Vector3(1f, 1f, 0.9f), Limestone);
            k.Ball(head, new Vector3(0, 0.04f, -0.12f), new Vector3(0.36f, 0.4f, 0.26f), Palette.Hex(0x2A2620));
            k.Ball(head, new Vector3(0, 0.05f, -0.15f), new Vector3(0.28f, 0.34f, 0.2f), LimestoneLight);
            k.Box(head, new Vector3(0, 0.12f, -0.245f), new Vector3(0.22f, 0.04f, 0.04f), Limestone);
            k.Cone(head, new Vector3(0, 0.04f, -0.26f), new Vector3(0.05f, 0.1f, 0.05f), Limestone, new Vector3(-100, 0, 0));
            k.Cone(head, new Vector3(0, -0.18f, -0.2f), new Vector3(0.26f, 0.42f, 0.14f), LimestoneLight, new Vector3(188, 0, 0));
            for (int i = -1; i <= 1; i++) k.Box(head, new Vector3(i * 0.05f, -0.16f, -0.27f), new Vector3(0.012f, 0.22f, 0.012f), LimestoneDark, new Vector3(8, 0, -i * 8));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.065f * s, 0.07f, -0.24f), new Vector3(0.07f, 0.035f, 0.02f), Palette.Hex(0xB8FAFF), emission: 3f);
                k.Box(head, new Vector3(0.09f * s, -0.03f, -0.245f), new Vector3(0.1f, 0.025f, 0.03f), LimestoneLight, new Vector3(0, 0, 18 * s));
            }

            k.Can(head, new Vector3(0, 0.3f, 0.02f), new Vector3(0.44f, 0.04f, 0.42f), KeeperGold, new Vector3(-6, 0, 0), 0.25f);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.42f;
                k.Cone(head, new Vector3(Mathf.Sin(a) * 0.21f, 0.39f, -Mathf.Cos(a) * 0.2f + 0.02f), new Vector3(0.06f, i == 3 ? 0.2f : 0.13f, 0.04f),
                    KeeperGold, new Vector3(-12, a * Mathf.Rad2Deg, 0), 0.25f);
            }

            k.Custom(head, ShapeMeshes.Gem, new Vector3(0, 0.33f, -0.21f), new Vector3(0.08f, 0.1f, 0.08f), Rune, new Vector3(-90, 0, 0), 2f);

            // A thick gold halo behind the head, centred on the crown with clear air all round it.
            var halo = Part(f, head, "HaloRing", new Vector3(0, 0.24f, 0.34f));
            k.Ring(halo, Vector3.zero, new Vector3(1.22f, 0.95f, 1.22f), KeeperGold, new Vector3(90, 0, 0), 0.6f);
            k.Ring(halo, new Vector3(0, 0, 0.03f), new Vector3(0.98f, 0.7f, 0.98f), KeeperGoldDark, new Vector3(90, 0, 0), 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                k.Custom(halo, ShapeMeshes.Gem, new Vector3(Mathf.Cos(a) * 0.61f, Mathf.Sin(a) * 0.61f, -0.09f), Vector3.one * 0.08f, Rune, new Vector3(-90, 0, 0), 2f);
            }

            f.Life.Spin(halo, new Vector3(0, 0, 12f));

            // The weapon hand: three great gold keys of different lengths on one oversized ring.
            var keyArm = Pivot(f, body, "KeyArm", new Vector3(-0.5f, 1.6f, 0));
            f.Groups.Add(keyArm);
            k.Custom(keyArm, SleeveMesh, Vector3.zero, new Vector3(1f, 1f, 1f), Limestone);
            k.Can(keyArm, new Vector3(0, -0.56f, 0), new Vector3(0.4f, 0.04f, 0.4f), KeeperGold, emission: 0.2f);
            k.Ball(keyArm, new Vector3(0, -0.68f, 0), new Vector3(0.17f, 0.17f, 0.17f), LimestoneLight);
            rig.weaponArm = keyArm;
            rig.weaponRest = new Vector3(14, 0, -8);
            rig.weaponRaised = new Vector3(-160, 0, 15);
            rig.weaponStruck = new Vector3(65, 0, 0);
            var keys = Hang(f, keyArm, "Keys", new Vector3(0, -0.74f, 0), 10f, 0.9f, 0.6f);
            // The ring goes round the fist; the longest key splays outward so none reaches the floor.
            k.Ring(keys, new Vector3(0, -0.05f, 0), new Vector3(0.6f, 0.9f, 0.6f), KeeperGold, new Vector3(90, 0, 0), 0.4f);
            for (int i = 0; i < 3; i++)
            {
                float a = (232f + i * 38f) * Mathf.Deg2Rad;
                var on = new Vector3(Mathf.Cos(a) * 0.3f, -0.05f + Mathf.Sin(a) * 0.3f, 0);
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var key = Quaternion.FromToRotation(Vector3.down, dir);
                float len = i == 0 ? 0.48f : i == 1 ? 0.32f : 0.24f;
                k.Ring(keys, on + dir * 0.08f, new Vector3(0.26f, 0.6f, 0.26f), i == 0 ? KeeperGold : KeeperGoldDark, (key * Quaternion.Euler(90, 0, 0)).eulerAngles, 0.35f);
                k.Can(keys, on + dir * (0.15f + len * 0.5f), new Vector3(0.06f, len * 0.5f, 0.06f), KeeperGold, key.eulerAngles, 0.3f);
                var bit = on + dir * (0.15f + len * 0.85f) + key * new Vector3(0.07f, 0, 0);
                k.Box(keys, bit, new Vector3(0.11f, 0.08f, 0.04f), KeeperGold, key.eulerAngles, 0.3f);
                k.Box(keys, bit + key * new Vector3(0.02f, -0.1f, 0), new Vector3(0.07f, 0.05f, 0.04f), KeeperGold, key.eulerAngles, 0.3f);
            }

            rig.weaponTip = Anchor(f, keys, "Tip", new Vector3(-0.12f, -0.56f, 0));

            // The other hand holds out a six-sided lantern glowing warm.
            var lampArm = Pivot(f, body, "LanternArm", new Vector3(0.5f, 1.6f, 0), new Vector3(52, 0, -14));
            f.Groups.Add(lampArm);
            k.Custom(lampArm, SleeveMesh, Vector3.zero, new Vector3(1f, 1f, 1f), Limestone);
            k.Can(lampArm, new Vector3(0, -0.56f, 0), new Vector3(0.4f, 0.04f, 0.4f), KeeperGold, emission: 0.2f);
            k.Ball(lampArm, new Vector3(0, -0.68f, 0), new Vector3(0.17f, 0.17f, 0.17f), LimestoneLight);
            rig.offArm = lampArm;
            var lantern = Hang(f, lampArm, "Lantern", new Vector3(0, -0.74f, 0), 8f, 1f, 0.6f, new Vector3(-52, 0, 14));
            k.Ring(lantern, new Vector3(0, -0.04f, 0), new Vector3(0.14f, 0.4f, 0.14f), KeeperGold, new Vector3(90, 0, 0), 0.3f);
            k.Cone(lantern, new Vector3(0, -0.16f, 0), new Vector3(0.3f, 0.14f, 0.3f), KeeperGold, emission: 0.3f);
            k.Can(lantern, new Vector3(0, -0.25f, 0), new Vector3(0.3f, 0.025f, 0.3f), KeeperGoldDark);
            k.Custom(lantern, KeeperLanternMesh, new Vector3(0, -0.57f, 0), Vector3.one, LanternGlow, emission: 1.6f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                k.Box(lantern, new Vector3(Mathf.Cos(a) * 0.15f, -0.42f, Mathf.Sin(a) * 0.15f), new Vector3(0.03f, 0.32f, 0.03f), KeeperGold,
                    new Vector3(0, -a * Mathf.Rad2Deg, 0), 0.3f);
            }

            k.Can(lantern, new Vector3(0, -0.6f, 0), new Vector3(0.32f, 0.04f, 0.32f), KeeperGold, emission: 0.3f);
            k.Cone(lantern, new Vector3(0, -0.68f, 0), new Vector3(0.12f, 0.1f, 0.12f), KeeperGoldDark, new Vector3(180, 0, 0));
            var flame = Flame(f, lantern, "LanternFlame", new Vector3(0, -0.53f, 0), 0.22f, flameColors, 0.75f, 0.25f);
            rig.castOrigin = flame;

            // Rune stones circling the hem.
            var runes = Part(f, body, "Runes", new Vector3(0, 0.7f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + 0.4f;
                var at = new Vector3(Mathf.Cos(a) * 1.02f, (i % 2) * 0.18f, Mathf.Sin(a) * 0.9f);
                float yaw = -a * Mathf.Rad2Deg + 90f;
                k.Box(runes, at, new Vector3(0.2f, 0.28f, 0.07f), LimestoneDark, new Vector3(0, yaw, 6));
                k.Box(runes, at + Quaternion.Euler(0, yaw, 6) * new Vector3(0, 0, -0.035f), new Vector3(0.06f, 0.1f, 0.01f), Rune, new Vector3(0, yaw, 6), 2f);
                k.Box(runes, at + Quaternion.Euler(0, yaw, 6) * new Vector3(0, 0.04f, 0.035f), new Vector3(0.08f, 0.02f, 0.01f), Rune, new Vector3(0, yaw, 6), 2f);
            }

            f.Life.Spin(runes, new Vector3(0, 18f, 0));
            f.Life.Hover(runes, new Vector3(0, 0.06f, 0), 0.35f);

            rig.ringScale = 1.45f;
            rig.bobSpeed = 0.9f;
            rig.bobAmplitude = 0.02f;
            rig.breathRate = 0.25f;
            rig.breathDepth = 0.01f;
            return Finish(f, 0.8f, new Vector3(0, 1.45f, 0), 2.1f);
        }
    }
}
