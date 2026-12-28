using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The den's animals: three rats, a spider in eight boots, a flamingo who took up the sword and a penguin dressed for the weather.</summary>
    public sealed partial class CastBuilder
    {
        // ---------- Rats: up on their haunches, teeth first ----------

        private CharacterRig Rat(Transform parent, string variant)
        {
            Color fur;
            Color furDark;
            Color belly;
            Color iris;
            switch (variant)
            {
                case "gold":
                    fur = Palette.Hex(0xFFC93A);
                    furDark = Palette.Hex(0xC98A1E);
                    belly = Palette.Hex(0xFFE9A6);
                    iris = Palette.Hex(0x2E9E6B);
                    break;
                case "silver":
                    fur = Palette.Hex(0xC3CBD8);
                    furDark = Palette.Hex(0x7F8AA0);
                    belly = Palette.Hex(0xEFF3F8);
                    iris = Palette.Hex(0x4AA3E0);
                    break;
                default:
                    fur = Palette.Hex(0x9A7360);
                    furDark = Palette.Hex(0x654638);
                    belly = Palette.Hex(0xEAD5BC);
                    iris = Palette.Hex(0xE8A321);
                    break;
            }

            var pink = Palette.Hex(0xF29AAE);
            var pinkDark = Palette.Hex(0xC76A84);
            var nail = Palette.Hex(0xF1E9D2);
            var f = Begin(parent, "Rat");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.42f, 0.05f));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.1f, 0.16f), new Vector3(0.86f, 0.74f, 0.88f), fur);
            k.Ball(body, new Vector3(0, 0.4f, -0.02f), new Vector3(0.66f, 0.68f, 0.62f), fur);
            k.Ball(body, new Vector3(0, 0.2f, -0.14f), new Vector3(0.58f, 0.74f, 0.46f), belly);
            // Tufts: a ruff on the chest, a ridge down the back, elbows of fur at the hips.
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 26f;
                Between(k, body, LockMesh, Around(a, 0.24f, 0.26f, 0.6f), Around(a * 0.9f, 0.26f, 0.36f, 0.42f - 0.03f * (i % 2)), 0.15f, i % 2 == 0 ? belly : fur);
            }

            for (int i = 0; i < 4; i++) Between(k, body, LockMesh, new Vector3(0, 0.62f - i * 0.13f, 0.2f + i * 0.13f), new Vector3(0, 0.56f - i * 0.16f, 0.42f + i * 0.12f), 0.14f, furDark);
            for (int s = -1; s <= 1; s += 2)
            {
                Between(k, body, LockMesh, new Vector3(0.36f * s, 0.24f, 0.05f), new Vector3(0.5f * s, 0.14f, 0.12f), 0.13f, furDark);
                Between(k, body, LockMesh, new Vector3(0.38f * s, 0.12f, 0.12f), new Vector3(0.52f * s, 0f, 0.2f), 0.13f, fur);
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.78f, -0.14f), new Vector3(4, 0, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.02f, 0), new Vector3(0.6f, 0.5f, 0.54f), fur);
            k.Ball(head, new Vector3(0, -0.05f, -0.25f), new Vector3(0.34f, 0.27f, 0.44f), fur);
            Lump(k, head, new Vector3(0, 0.0f, -0.475f), new Vector3(0.13f, 0.1f, 0.1f), pink);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, head, new Vector3(0.1f * s, -0.1f, -0.33f), new Vector3(0.21f, 0.17f, 0.24f), belly);
                Between(k, head, LockMesh, new Vector3(0.24f * s, -0.07f, -0.06f), new Vector3(0.41f * s, -0.17f, 0.02f), 0.16f, fur);
                // Ears like dishes, pink towards the player.
                Lump(k, head, new Vector3(0.29f * s, 0.27f, 0.06f), new Vector3(0.38f, 0.4f, 0.08f), furDark, new Vector3(0, -14f * s, -16f * s));
                Lump(k, head, new Vector3(0.29f * s, 0.265f, 0.03f), new Vector3(0.28f, 0.3f, 0.06f), pink, new Vector3(0, -14f * s, -16f * s));
                k.Block(head, new Vector3(0.036f * s, -0.215f, -0.4f), new Vector3(0.068f, 0.15f, 0.036f), Tooth, new Vector3(-6, 0, 2f * s));
                for (int i = 0; i < 3; i++) k.Box(head, new Vector3(0.27f * s, -0.075f + i * 0.045f, -0.36f), new Vector3(0.3f, 0.012f, 0.012f), i == 1 ? nail : furDark, new Vector3(0, 16f * s, (i - 1) * 13f * s));
            }

            Lump(k, head, new Vector3(0, -0.165f, -0.32f), new Vector3(0.17f, 0.12f, 0.17f), Gum);
            Eyes(f, head, new Vector3(0, 0.1f, -0.21f), 0.135f, 0.18f, 0.18f, iris, new Vector2(0, -0.06f));

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.27f * side, 0.48f, -0.12f), side > 0 ? new Vector3(66, 0, 10) : Vector3.zero);
                Lump(k, arm, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), fur);
                Between(k, arm, LimbMesh, Vector3.zero, new Vector3(0, -0.29f, 0), 0.18f, fur);
                Between(k, arm, LockMesh, new Vector3(0, -0.18f, 0.04f), new Vector3(0, -0.3f, 0.12f), 0.12f, furDark);
                Hand(k, k.Pivot(arm, "Hand", new Vector3(0, -0.28f, 0), side > 0 ? new Vector3(-20, 0, 0) : Vector3.zero), side, 0.15f, pink, nail, 0.06f, 30f);
                if (side < 0) rig.weaponArm = arm;
                else rig.offArm = arm;

                var leg = f.Part(f.Root, "Leg", new Vector3(0.3f * side, 0.3f, 0.06f));
                k.Ball(leg, new Vector3(0.02f * side, 0.02f, 0.04f), new Vector3(0.32f, 0.44f, 0.48f), fur);
                BareFoot(k, leg, -0.3f, side, 0.2f, 0.46f, pink, nail, 3, 0.06f);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.weaponRest = new Vector3(58, 0, -12);
            rig.weaponRaised = new Vector3(172, 0, -34);
            rig.weaponStruck = new Vector3(28, 0, 6);
            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.5f, -0.08f));

            // The tail comes round and up at the side, where the player can see what is on the end of it.
            var tail = f.Hang(body, "Tail", new Vector3(0.05f, -0.08f, 0.5f), 7f, 0.8f, 0.25f);
            var end = variant == "silver" ? new Vector3(0.62f, 0.3f, 0.02f) : new Vector3(0.68f, 0.62f, 0.06f);
            k.Custom(tail, Sweep(variant == "silver" ? "GD_RatTailShort" : "GD_RatTail", variant == "silver"
                ? new[] { Vector3.zero, new Vector3(0.18f, -0.14f, 0.2f), new Vector3(0.42f, -0.12f, 0.24f), new Vector3(0.58f, 0.06f, 0.13f), end }
                : new[] { Vector3.zero, new Vector3(0.16f, -0.14f, 0.22f), new Vector3(0.42f, -0.13f, 0.28f), new Vector3(0.62f, 0.02f, 0.2f), new Vector3(0.7f, 0.24f, 0.11f), new Vector3(0.66f, 0.44f, 0.07f), end },
                0.13f, 0.05f, 8), Vector3.zero, Vector3.one, pinkDark);

            switch (variant)
            {
                case "gold": RatKing(f, body, head, rig.offArm); break;
                case "silver": RatThief(f, head, rig.offArm, tail, end); break;
                default: MouseTrap(k, k.Pivot(tail, "Trap", end, new Vector3(-62, 18, -14))); break;
            }

            if (variant == "gold") Halo(f, body, new Vector3(0, 0.35f, 0.5f), 2.1f, new Color(1f, 0.76f, 0.2f, 0.34f));
            rig.bobSpeed = variant == "giant" ? 2f : 3f;
            rig.lookAround = 9f;
            rig.ringScale = 0.9f;
            return Finish(f, 0.62f, new Vector3(0, 0.85f, -0.2f), variant == "giant" ? 1.3f : 1.08f);
        }

        /// <summary>He went for the cheese. The cheese is still there, and so is the trap.</summary>
        private static void MouseTrap(EnemyKit k, Transform trap)
        {
            var wood = Palette.Hex(0xD9A566);
            var steel = Palette.Hex(0xB9C2D2);
            k.Block(trap, new Vector3(0, 0, 0), new Vector3(0.24f, 0.04f, 0.36f), wood);
            k.Box(trap, new Vector3(0, 0.03f, -0.01f), new Vector3(0.22f, 0.036f, 0.04f), Palette.Hex(0xC8435A));
            k.Can(trap, new Vector3(0, 0.045f, 0.02f), new Vector3(0.05f, 0.1f, 0.05f), steel, new Vector3(0, 0, 90));
            for (int s = -1; s <= 1; s += 2) Strip(k, trap, new Vector3(0.095f * s, 0.05f, 0.02f), new Vector3(0.095f * s, 0.05f, -0.16f), Vector3.up, 0.022f, 0.022f, steel);
            k.Box(trap, new Vector3(0, 0.05f, -0.16f), new Vector3(0.21f, 0.022f, 0.022f), steel);
            k.Custom(trap, ShapeMeshes.Wedge, new Vector3(0, 0.085f, 0.115f), new Vector3(0.15f, 0.12f, 0.1f), Palette.Hex(0xFFD23F), default, 0.05f);
            k.Custom(trap, DotMesh, new Vector3(0.015f, 0.075f, 0.065f), Vector3.one * 0.035f, Palette.Hex(0xC9941A));
        }

        /// <summary>A mask, a stolen spoon and a tail that somebody nearly caught.</summary>
        private static void RatThief(Figure f, Transform head, Transform off, Transform tail, Vector3 end)
        {
            var k = f.Kit;
            var mask = Palette.Hex(0x2B2440);
            k.Custom(head, BandMesh, new Vector3(0, 0.1f, 0.005f), new Vector3(0.61f, 0.17f, 0.555f), mask, new Vector3(3, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.05f + 0.035f * s, 0.06f, 0.33f), new Vector3(0.07f, 0.2f, 0.022f), mask, new Vector3(28, 0, 16f * s));
            Lump(k, head, new Vector3(0.05f, 0.12f, 0.29f), new Vector3(0.1f, 0.08f, 0.08f), mask);

            var spoon = k.Pivot(off, "Spoon", new Vector3(0.0f, -0.4f, -0.02f), new Vector3(-82, 0, -14));
            var silver = Palette.Hex(0xF2F6FF);
            Between(k, spoon, DigitMesh, new Vector3(0, 0.26f, 0), new Vector3(0, -0.12f, 0), 0.045f, silver, 0.12f);
            Lump(k, spoon, new Vector3(0, 0.36f, 0), new Vector3(0.17f, 0.23f, 0.05f), silver, default, 0.12f);
            Lump(k, spoon, new Vector3(0, 0.365f, -0.018f), new Vector3(0.12f, 0.17f, 0.04f), Palette.Hex(0x9FAABE));

            var turn = k.Pivot(tail, "Wrap", end, new Vector3(10, 0, 12));
            for (int i = 0; i < 3; i++) k.Custom(turn, BandMesh, new Vector3(0, -0.045f * i + 0.02f, 0), new Vector3(0.12f, 0.06f, 0.12f), i % 2 == 0 ? Linen : LinenShade, new Vector3(i * 7 - 7, 0, 10 - i * 9));
            Lump(k, turn, new Vector3(0, 0.05f, 0), new Vector3(0.115f, 0.09f, 0.115f), Linen);
        }

        /// <summary>A crown too small for him, a chain of coins, and one more coin to bite.</summary>
        private static void RatKing(Figure f, Transform body, Transform head, Transform off)
        {
            var k = f.Kit;
            var gold = Palette.Hex(0xFFE27A);
            var goldDark = Palette.Hex(0xB9781A);
            var ruby = Palette.Hex(0xE0305A);
            var crown = k.Pivot(head, "Crown", new Vector3(0.04f, 0.27f, -0.02f), new Vector3(-4, 0, -9));
            k.Custom(crown, BandMesh, Vector3.zero, new Vector3(0.32f, 0.1f, 0.32f), gold, default, 0.15f);
            for (int i = 0; i < 6; i++)
            {
                var at = Around(i * 60f, 0.15f, 0.15f, 0.1f);
                k.Cone(crown, at, new Vector3(0.09f, 0.14f, 0.05f), gold, new Vector3(0, -i * 60f, 0), 0.15f);
                k.Custom(crown, DotMesh, at + new Vector3(0, 0.08f, 0), Vector3.one * 0.045f, ruby, default, 0.3f);
            }

            for (int i = -3; i <= 3; i++)
            {
                float a = i * 19f;
                var at = Around(a, 0.31f, 0.4f, 0.52f - 0.13f * Mathf.Cos(a * 1.4f * Mathf.Deg2Rad));
                bool big = i == 0;
                k.Can(body, at, new Vector3(big ? 0.17f : 0.1f, 0.014f, big ? 0.17f : 0.1f), gold, new Vector3(90, -a, 0), 0.12f);
                if (big) k.Box(body, at + new Vector3(0, 0, -0.018f), new Vector3(0.034f, 0.09f, 0.014f), goldDark);
            }

            var coin = k.Pivot(off, "Coin", new Vector3(-0.02f, -0.42f, -0.02f), new Vector3(-66, 0, 0));
            k.Can(coin, new Vector3(0, 0.08f, 0), new Vector3(0.24f, 0.02f, 0.24f), gold, new Vector3(90, 0, 0), 0.15f);
            k.Can(coin, new Vector3(0, 0.08f, -0.005f), new Vector3(0.18f, 0.02f, 0.18f), Palette.Hex(0xF0B93A), new Vector3(90, 0, 0), 0.1f);
            k.Box(coin, new Vector3(0, 0.08f, -0.03f), new Vector3(0.036f, 0.11f, 0.014f), goldDark);
        }

        // ---------- Oversized spider: eight eyes, and a boot for every foot ----------

        /// <summary>How far each leg is turned from straight out, front pair first: wide enough apart that all eight show from the front.</summary>
        private static readonly float[] SpiderStance = { 58f, 14f, -20f, -52f };

        private CharacterRig Spider(Transform parent)
        {
            var shell = Palette.Hex(0x4A3568);
            var shellDark = Palette.Hex(0x2C1D42);
            var pale = Palette.Hex(0xD9C6F2);
            var boot = Palette.Hex(0xD13B55);
            var f = Begin(parent, "Spider");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.75f, 0));
            rig.body = body;
            rig.head = body;
            // The abdomen is carried high behind, so its mark shows over the head.
            var heart = new Vector3(0, 0.3f, 0.56f);
            k.Ball(body, heart, new Vector3(1.12f, 1.0f, 1.08f), shell);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.08f + i * 0.17f;
                float r = Mathf.Sqrt(1f - y * y * 4f) * 0.5f;
                k.Custom(body, BandMesh, heart + new Vector3(0, y, 0), new Vector3(r * 2.27f, 0.055f, r * 2.19f), i == 1 ? pale : Palette.Hex(0x8A6CB4), new Vector3(-9, 0, 0));
            }

            // The red hourglass is the Weak Spot; it lies on the slope that faces the hero.
            var mark = k.Pivot(body, "Mark", heart + new Vector3(0, 0.27f, -0.455f), new Vector3(32, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(mark, ShapeMeshes.Wedge, new Vector3(0, 0.075f * s, 0), new Vector3(0.24f, 0.17f, 0.05f), Palette.Heavy, new Vector3(0, 0, s > 0 ? 180 : 0), 0.35f);
                k.Custom(mark, ShapeMeshes.Wedge, new Vector3(0, 0.08f * s, 0.012f), new Vector3(0.33f, 0.225f, 0.05f), shellDark, new Vector3(0, 0, s > 0 ? 180 : 0));
            }

            rig.weakSpot = k.Pivot(body, "WeakSpot", heart + new Vector3(0, 0.28f, -0.5f));
            for (int i = 0; i < 9; i++)
            {
                float a = 100f + i * 20f;
                var at = Around(a, 0.52f, 0.5f, 0.12f * (i % 3)) + heart;
                Between(k, body, LockMesh, at, at + Around(a, 0.17f, 0.17f, 0.09f), 0.13f, i % 2 == 0 ? shellDark : shell);
            }

            k.Ball(body, new Vector3(0, 0.02f, -0.12f), new Vector3(0.78f, 0.62f, 0.72f), Palette.Hex(0x5B447D));
            for (int i = 0; i < 5; i++)
            {
                var at = Around((i - 2) * 30f, 0.24f, 0.22f, 0.27f) + new Vector3(0, 0, -0.1f);
                Between(k, body, LockMesh, at, at + new Vector3((i - 2) * 0.05f, 0.17f - Mathf.Abs(i - 2) * 0.03f, 0.05f), 0.12f, i % 2 == 0 ? pale : shell);
            }

            // Two round eyes that do the staring and six little lamps that never sleep.
            var eyes = f.Part(body, "Eyes", new Vector3(0, 0.09f, -0.42f));
            rig.eyes.Add(eyes);
            for (int s = -1; s <= 1; s += 2)
            {
                EyeBall(k, eyes, new Vector3(0.115f * s, 0, -0.01f), 0.21f, Palette.Hex(0xE03A4C), new Vector2(-0.05f * s, -0.04f));
                k.Custom(eyes, DotMesh, new Vector3(0.265f * s, 0.045f, 0.075f), Vector3.one * 0.1f, Palette.Heavy, default, 0.7f);
                k.Custom(eyes, DotMesh, new Vector3(0.2f * s, 0.15f, 0.085f), Vector3.one * 0.08f, Palette.Heavy, default, 0.7f);
                k.Custom(eyes, DotMesh, new Vector3(0.075f * s, 0.175f, 0.075f), Vector3.one * 0.07f, Palette.Heavy, default, 0.7f);
                Lid(k, body, new Vector3(0.115f * s, 0.09f, -0.425f), 0.21f, shell, 24f, 22f);
            }

            // The fangs open on the wind-up and snap shut on the strike.
            var fangs = f.Part(body, "Fangs", new Vector3(0, -0.12f, -0.36f));
            rig.weaponArm = fangs;
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, fangs, new Vector3(0.095f * s, -0.02f, -0.06f), new Vector3(0.18f, 0.2f, 0.18f), shell);
                k.Custom(fangs, Sweep(s < 0 ? "GD_SpiderFangL" : "GD_SpiderFangR", Bow(Vector3.zero, new Vector3(0.05f * s, -0.12f, -0.09f), new Vector3(-0.05f * s, -0.23f, -0.03f), 5), 0.1f, 0f, 7),
                    new Vector3(0.1f * s, -0.07f, -0.1f), Vector3.one, Tooth);
                Between(k, fangs, LimbMesh, new Vector3(0.2f * s, 0.02f, 0.02f), new Vector3(0.27f * s, -0.14f, -0.2f), 0.09f, pale);
            }

            rig.weaponRest = Vector3.zero;
            rig.weaponRaised = new Vector3(48, 0, 0);
            rig.weaponStruck = new Vector3(-22, 0, 0);
            rig.weaponTip = k.Pivot(fangs, "Tip", new Vector3(0, -0.28f, -0.12f));

            // Legs step in two sets of four, as a spider's do: each set on one side is one moving part.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int set = 0; set < 2; set++)
                {
                    var legs = f.Part(body, "Leg", new Vector3(0.24f * side, 0, 0.02f));
                    for (int i = set; i < 4; i += 2)
                    {
                        float reach = i == 0 || i == 3 ? 0.88f : 0.96f;
                        var leg = k.Pivot(legs, "Hip", new Vector3(0, 0, -0.17f + i * 0.14f), new Vector3(0, SpiderStance[i] * side, 0));
                        var knee = new Vector3(reach * 0.52f * side, 0.36f, 0);
                        var foot = new Vector3(reach * side, -0.6f, 0);
                        // A thigh with some meat on it, a pale knee, a shin that bows out and thins towards the boot, bristles on both.
                        var thigh = Vector3.Lerp(Vector3.zero, knee, 0.45f) + new Vector3(0, 0.045f, 0);
                        var shin = Vector3.Lerp(knee, foot, 0.35f) + new Vector3(0.05f * side, 0.02f, 0);
                        k.Stroke(leg, new[] { new Vector4(0, 0, 0, 0.12f), new Vector4(thigh.x, thigh.y, 0, 0.185f), new Vector4(knee.x, knee.y, 0, 0.115f) }, 1f, Vector3.forward, shell, Palette.Hex(0x7A5CA4), steps: 3, sides: 8);
                        k.Stroke(leg, new[] { new Vector4(knee.x, knee.y, 0, 0.12f), new Vector4(shin.x, shin.y, 0, 0.13f), new Vector4(foot.x, foot.y, 0, 0.07f) }, 1f, Vector3.forward, shell, shellDark, steps: 3, sides: 8);
                        Lump(k, leg, knee + new Vector3(0, 0.01f, 0), new Vector3(0.145f, 0.135f, 0.15f), pale);
                        for (int hair = 0; hair < 2; hair++)
                        {
                            var root = Vector3.Lerp(thigh, knee, 0.1f + hair * 0.5f) + new Vector3(0, 0.06f, 0);
                            Between(k, leg, LockMesh, root, root + new Vector3(0.03f * side, 0.12f, 0), 0.05f, shellDark);
                            root = Vector3.Lerp(shin, foot, hair * 0.4f) + new Vector3(0.045f * side, 0, 0);
                            Between(k, leg, LockMesh, root, root + new Vector3(0.1f * side, 0.05f, 0), 0.045f, shellDark);
                        }

                        var shoe = k.Pivot(leg, "Boot", new Vector3(reach * side, 0, 0), new Vector3(0, -90f * side, 0));
                        k.Custom(shoe, BandMesh, new Vector3(0, -0.545f, 0), new Vector3(0.175f, 0.07f, 0.175f), Linen);
                        k.Custom(shoe, CuffMesh, new Vector3(0, -0.63f, 0), new Vector3(0.155f, 0.15f, 0.155f), boot);
                        k.Custom(shoe, DomeMesh, new Vector3(0, -0.725f, -0.05f), new Vector3(0.17f, 0.21f, 0.27f), boot);
                        k.Box(shoe, new Vector3(0, -0.735f, -0.05f), new Vector3(0.175f, 0.03f, 0.275f), Palette.Hex(0x3A1424));
                    }

                    f.Life.Swing(legs, new Vector3(0, 3.5f, 2.2f), 0.75f, (set == 0 ? 0f : 0.5f) + (side < 0 ? 0f : 0.5f));
                }
            }

            rig.ringScale = 1.15f;
            rig.bobSpeed = 2f;
            return Finish(f, 1.0f, new Vector3(0, 0.95f, 0));
        }

        // ---------- Ninja flamingo: the crane stance comes naturally ----------

        private CharacterRig Flamingo(Transform parent)
        {
            var pink = Palette.Hex(0xFF8FBF);
            var pinkLight = Palette.Hex(0xFFC2DB);
            var pinkDark = Palette.Hex(0xE0508F);
            var cloth = Palette.Hex(0x2A2238);
            var clothLight = Palette.Hex(0x4A3E63);
            var f = Begin(parent, "Flamingo");
            var k = f.Kit;
            var rig = f.Rig;

            // One leg on the floor, the other drawn up: the crane stance.
            var stand = f.Part(f.Root, "Leg", new Vector3(-0.05f, 0.95f, 0));
            rig.leftLeg = stand;
            Between(k, stand, LimbMesh, Vector3.zero, new Vector3(0, -0.22f, 0), 0.17f, pinkLight);
            Between(k, stand, LimbMesh, new Vector3(0, -0.14f, 0), new Vector3(0, -0.88f, 0), 0.075f, pinkDark);
            Lump(k, stand, new Vector3(0, -0.5f, 0), new Vector3(0.12f, 0.12f, 0.12f), pinkDark);
            var tuck = f.Part(f.Root, "Leg", new Vector3(0.12f, 0.95f, 0));
            rig.rightLeg = tuck;
            var knee = new Vector3(0.13f, -0.1f, -0.36f);
            Between(k, tuck, LimbMesh, Vector3.zero, knee * 0.6f, 0.17f, pinkLight);
            Between(k, tuck, LimbMesh, knee * 0.35f, knee, 0.08f, pinkDark);
            Lump(k, tuck, knee, new Vector3(0.12f, 0.12f, 0.12f), pinkDark);
            Between(k, tuck, LimbMesh, knee, knee + new Vector3(0.02f, -0.36f, 0.06f), 0.075f, pinkDark);
            for (int foot = 0; foot < 2; foot++)
            {
                // Split-toed socks, tied at the ankle.
                var sock = foot == 0 ? k.Pivot(stand, "Sock", new Vector3(0, -0.95f, 0)) : k.Pivot(tuck, "Sock", new Vector3(0.155f, -0.55f, -0.31f), new Vector3(-34, -8, 0));
                k.Custom(sock, CuffMesh, new Vector3(0, 0.12f, 0), new Vector3(0.13f, 0.16f, 0.13f), cloth);
                k.Custom(sock, BandMesh, new Vector3(0, 0.19f, 0), new Vector3(0.145f, 0.05f, 0.145f), Palette.Hex(0xD13B55));
                for (int s = -1; s <= 1; s += 2) k.Custom(sock, DomeMesh, new Vector3(0.055f * s, 0.005f, -0.09f), new Vector3(0.115f, 0.17f, 0.32f), cloth, new Vector3(0, -12f * s, 0));
            }

            var body = f.Part(f.Root, "Body", new Vector3(0, 1.0f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.15f, 0.05f), new Vector3(0.7f, 0.58f, 0.86f), pink);
            Lump(k, body, new Vector3(0, 0.13f, -0.24f), new Vector3(0.46f, 0.42f, 0.34f), pinkLight);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 17f;
                var root = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.2f, 0.26f, 0.38f);
                Between(k, body, LockMesh, root, root + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.34f, 0.3f - Mathf.Abs(i - 3) * 0.05f, 0.22f), 0.17f, i % 2 == 0 ? pinkDark : pink);
            }

            // A sash with the ends hanging and a throwing star tucked in it.
            k.Custom(body, BandMesh, new Vector3(0, 0.12f, 0.03f), new Vector3(0.73f, 0.13f, 0.9f), cloth, new Vector3(-6, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.15f + 0.05f * s, -0.07f, -0.36f), new Vector3(0.09f, 0.28f, 0.024f), s < 0 ? cloth : clothLight, new Vector3(6, -14, 9f * s));
            for (int i = 0; i < 2; i++) k.Custom(body, ShapeMeshes.Gem, new Vector3(-0.17f, 0.125f, -0.41f), new Vector3(0.17f, 0.17f, 0.05f), Palette.Steel, new Vector3(0, 22, i * 45f), 0.1f);

            k.Custom(body, Sweep("GD_FlamingoNeck", new[]
            {
                new Vector3(0, 0.22f, -0.22f), new Vector3(0, 0.34f, -0.4f), new Vector3(0, 0.5f, -0.45f), new Vector3(0, 0.65f, -0.35f),
                new Vector3(0, 0.79f, -0.22f), new Vector3(0, 0.95f, -0.2f), new Vector3(0, 1.06f, -0.26f),
            }, 0.25f, 0.15f, 12), Vector3.zero, Vector3.one, pink);
            k.Custom(body, BandMesh, new Vector3(0, 0.44f, -0.435f), new Vector3(0.27f, 0.1f, 0.25f), cloth, new Vector3(14, 0, 0));
            k.Custom(body, ShapeMeshes.Wedge, new Vector3(0, 0.33f, -0.545f), new Vector3(0.25f, 0.2f, 0.03f), cloth, new Vector3(-12, 0, 180));

            var head = f.Part(body, "Head", new Vector3(0, 1.05f, -0.3f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.03f, 0), new Vector3(0.42f, 0.39f, 0.44f), pink);
            for (int i = -1; i <= 1; i++) Between(k, head, LockMesh, new Vector3(0.05f * i, 0.2f, 0.03f), new Vector3(0.11f * i, 0.36f - 0.04f * Mathf.Abs(i), 0.12f), 0.1f, pinkDark);
            // The bill: pale at the root, bent down, dipped in ink.
            k.Custom(head, Sweep("GD_FlamingoBill", new[] { Vector3.zero, new Vector3(0, 0.005f, -0.1f), new Vector3(0, -0.03f, -0.19f) }, 0.19f, 0.155f, 9), new Vector3(0, -0.02f, -0.18f), Vector3.one, Palette.Hex(0xFFE3C2));
            k.Custom(head, Sweep("GD_FlamingoBillTip", new[] { Vector3.zero, new Vector3(0, -0.07f, -0.07f), new Vector3(0, -0.17f, -0.08f) }, 0.158f, 0.03f, 9), new Vector3(0, -0.05f, -0.36f), Vector3.one, Ink);
            k.Custom(head, BandMesh, new Vector3(0, 0.125f, 0), new Vector3(0.44f, 0.095f, 0.45f), cloth, new Vector3(5, 0, 0));
            k.Block(head, new Vector3(0, 0.14f, -0.222f), new Vector3(0.17f, 0.075f, 0.036f), Palette.Steel, new Vector3(6, 0, 0));
            Eyes(f, head, new Vector3(0, 0.03f, -0.165f), 0.115f, 0.13f, 0.13f, Palette.Hex(0x5A2A4A), new Vector2(0, -0.04f));
            for (int s = -1; s <= 1; s += 2) Lid(k, head, new Vector3(0.115f * s, 0.03f, -0.165f), 0.13f, pinkDark, 14f, 18f);
            Lump(k, head, new Vector3(0, 0.12f, 0.23f), new Vector3(0.12f, 0.1f, 0.08f), clothLight);
            var band = f.Hang(head, "Band", new Vector3(0, 0.12f, 0.24f), 10f, 1.1f, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(band, new Vector3(0.11f * s, -0.02f, 0.15f), new Vector3(0.08f, 0.022f, 0.34f), cloth, new Vector3(-8f + 12f * s, 34f * s, 10));
            }

            // Wings: long feathers over short ones. One holds the sword, the other keeps the balance.
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = f.Part(body, "Wing", new Vector3(0.31f * side, 0.27f, -0.02f), side > 0 ? new Vector3(-10, 0, 116) : Vector3.zero);
                Lump(k, wing, new Vector3(0, -0.04f, 0), new Vector3(0.18f, 0.24f, 0.32f), pinkDark);
                for (int i = 0; i < 4; i++)
                {
                    k.Custom(wing, LockMesh, new Vector3(0, -0.02f, -0.1f + i * 0.075f), new Vector3(0.09f, 0.44f - i * 0.045f, 0.16f), i % 2 == 0 ? pinkDark : pink, new Vector3(-6f - i * 7f, 0, 0));
                }

                if (side > 0)
                {
                    rig.offArm = wing;
                    continue;
                }

                rig.weaponArm = wing;
                var katana = k.Pivot(wing, "Katana", new Vector3(0, -0.42f, -0.07f), new Vector3(24, 0, -12));
                Between(k, katana, LimbMesh, new Vector3(0, 0, 0.12f), new Vector3(0, 0, -0.1f), 0.065f, cloth);
                for (int i = 0; i < 3; i++) k.Custom(katana, DotMesh, new Vector3(0, 0.02f, 0.08f - i * 0.06f), new Vector3(0.05f, 0.04f, 0.03f), Palette.Hex(0xD13B55));
                k.Can(katana, new Vector3(0, 0, -0.12f), new Vector3(0.15f, 0.013f, 0.15f), Palette.Gold, new Vector3(90, 0, 0));
                k.Custom(katana, HeroShapes.Plate("GD_CastKatana", new[]
                {
                    new Vector2(-0.12f, -0.03f), new Vector2(-0.42f, -0.024f), new Vector2(-0.72f, 0.004f), new Vector2(-0.98f, 0.055f),
                    new Vector2(-0.9f, 0.07f), new Vector2(-0.7f, 0.05f), new Vector2(-0.42f, 0.03f), new Vector2(-0.12f, 0.03f),
                }), Vector3.zero, new Vector3(0.03f, 1f, 1f), Palette.Steel, default, 0.12f);
                rig.weaponTip = k.Pivot(katana, "Tip", new Vector3(0, 0.05f, -0.98f));
            }

            rig.weaponRest = new Vector3(28, 0, -40);
            rig.weaponRaised = new Vector3(128, 0, -34);
            rig.weaponStruck = new Vector3(12, 0, 14);
            rig.bobSpeed = 2.4f;
            return Finish(f, 0.45f, new Vector3(0, 1.4f, 0));
        }

        // ---------- Giant penguin: hat, scarf, and a fish as cold as he is ----------

        private CharacterRig Penguin(Transform parent)
        {
            var coat = Palette.Hex(0x2A3247);
            var coatLight = Palette.Hex(0x465473);
            var white = Palette.Hex(0xF6F3EC);
            var orange = Palette.Hex(0xFF9F1C);
            var orangeDark = Palette.Hex(0xD9720C);
            var wool = Palette.Hex(0xD13B55);
            var ice = Palette.Hex(0xBFEFFF);
            var f = Begin(parent, "Penguin");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.1f, 0));
            rig.body = body;
            k.Custom(body, ShapeMeshes.Lathe("GD_PenguinBody", new[]
            {
                new Vector2(0f, 0.04f), new Vector2(0.3f, 0.06f), new Vector2(0.5f, 0.18f), new Vector2(0.59f, 0.42f), new Vector2(0.58f, 0.7f),
                new Vector2(0.5f, 0.98f), new Vector2(0.41f, 1.2f), new Vector2(0.3f, 1.36f), new Vector2(0f, 1.44f),
            }, 20, false), Vector3.zero, new Vector3(1f, 1f, 0.9f), coat);
            k.Ball(body, new Vector3(0, 0.62f, -0.17f), new Vector3(0.98f, 1.2f, 0.87f), white);
            for (int i = -1; i <= 1; i++) Between(k, body, LockMesh, new Vector3(0.1f * i, 0.3f, 0.46f), new Vector3(0.17f * i, 0.06f, 0.72f), 0.2f, i == 0 ? coat : coatLight);

            var head = f.Part(body, "Head", new Vector3(0, 1.42f, -0.06f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.02f, 0), new Vector3(0.76f, 0.64f, 0.7f), coat);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.155f * s, -0.01f, -0.17f), new Vector3(0.36f, 0.42f, 0.38f), white, new Vector3(0, 0, 10f * s));
                Lump(k, head, new Vector3(0.24f * s, -0.12f, -0.29f), new Vector3(0.12f, 0.08f, 0.07f), Palette.Hex(0xF6A6B4));
                k.Block(head, new Vector3(0.155f * s, 0.155f, -0.33f), new Vector3(0.2f, 0.05f, 0.06f), Ink, new Vector3(0, 0, 20f * s), 0, 0.016f);
            }

            Eyes(f, head, new Vector3(0, 0.06f, -0.325f), 0.145f, 0.16f, 0.16f, Palette.Hex(0x3A5BD9), new Vector2(0, -0.05f));
            // A beak that opens a crack, with an icicle on it.
            k.Custom(head, LockMesh, new Vector3(0, -0.055f, -0.32f), new Vector3(0.23f, 0.3f, 0.13f), orange, new Vector3(82, 0, 0));
            k.Custom(head, LockMesh, new Vector3(0, -0.12f, -0.31f), new Vector3(0.18f, 0.2f, 0.09f), orangeDark, new Vector3(70, 0, 0));
            Between(k, head, ClawMesh, new Vector3(0.05f, -0.07f, -0.5f), new Vector3(0.05f, -0.2f, -0.5f), 0.045f, ice, 0.2f);

            // A knitted hat with a bobble, pulled down hard.
            k.Custom(head, DomeMesh, new Vector3(0, 0.17f, 0.03f), new Vector3(0.74f, 0.62f, 0.72f), wool, new Vector3(-7, 0, 5));
            k.Custom(head, BandMesh, new Vector3(0, 0.195f, 0.025f), new Vector3(0.79f, 0.13f, 0.765f), white, new Vector3(-7, 0, 5));
            k.Custom(head, BandMesh, new Vector3(-0.01f, 0.33f, 0.012f), new Vector3(0.665f, 0.06f, 0.645f), white, new Vector3(-7, 0, 5));
            Lump(k, head, new Vector3(-0.04f, 0.5f, 0.0f), new Vector3(0.23f, 0.21f, 0.23f), white);
            for (int i = 0; i < 5; i++) Lump(k, head, new Vector3(-0.04f, 0.5f, 0) + Around(i * 72f, 0.085f, 0.085f, 0.03f), Vector3.one * 0.13f, i % 2 == 0 ? white : Palette.Hex(0xE3DDE6));

            // The scarf: two turns and an end that swings.
            k.Ring(body, new Vector3(0, 1.17f, -0.03f), new Vector3(0.86f, 0.75f, 0.78f), wool, new Vector3(4, 0, 0));
            k.Custom(body, BandMesh, new Vector3(0, 1.12f, -0.03f), new Vector3(1.04f, 0.06f, 0.95f), white, new Vector3(5, 0, -3));
            var scarf = f.Hang(body, "Scarf", new Vector3(0.2f, 1.13f, -0.47f), 5f, 0.8f, 0.5f, new Vector3(21, 0, 7));
            for (int i = 0; i < 4; i++) k.Box(scarf, new Vector3(0, -0.08f - i * 0.11f, 0), new Vector3(0.19f, 0.112f, 0.05f), i % 2 == 0 ? wool : white);
            for (int i = -1; i <= 1; i++) k.Box(scarf, new Vector3(0.06f * i, -0.5f, 0), new Vector3(0.036f, 0.09f, 0.03f), wool);

            for (int side = -1; side <= 1; side += 2)
            {
                var flipper = f.Part(body, "Flipper", new Vector3(0.52f * side, 1.0f, 0), new Vector3(0, 0, 15f * -side));
                k.Custom(flipper, LimbMesh, new Vector3(0, 0.03f, 0), new Vector3(0.17f, 0.66f, 0.4f), coat);
                k.Custom(flipper, LimbMesh, new Vector3(-0.025f * side, 0, -0.02f), new Vector3(0.14f, 0.6f, 0.34f), coatLight);
                if (side < 0)
                {
                    rig.weaponArm = flipper;
                    continue;
                }

                rig.offArm = flipper;
                flipper.localEulerAngles = new Vector3(0, 0, 26);
                Mackerel(k, k.Pivot(flipper, "Fish", new Vector3(-0.1f, -0.5f, -0.2f), new Vector3(0, 0, -26)), ice);
            }

            rig.weaponRest = new Vector3(0, 0, -24);
            rig.weaponRaised = new Vector3(0, 0, -128);
            rig.weaponStruck = new Vector3(0, 0, 40);
            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.64f, 0));

            // Webbed feet that slap: three toes joined by a skin.
            for (int s = -1; s <= 1; s += 2)
            {
                var foot = k.Pivot(f.Root, "Foot", new Vector3(0.24f * s, 0, -0.26f), new Vector3(0, -12f * s, 0));
                k.Custom(foot, DomeMesh, new Vector3(0, 0, 0.02f), new Vector3(0.32f, 0.17f, 0.42f), orange);
                for (int t = -1; t <= 1; t++) k.Custom(foot, DomeMesh, new Vector3(0.105f * t, 0, -0.19f + 0.03f * Mathf.Abs(t)), new Vector3(0.12f, 0.15f, 0.22f), t == 0 ? orange : orangeDark, new Vector3(0, -14f * t, 0));
            }

            rig.ringScale = 1.15f;
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.7f, new Vector3(0, 1.1f, 0), 1.2f);
        }

        /// <summary>A mackerel frozen stiff, held by the tail.</summary>
        private static void Mackerel(EnemyKit k, Transform at, Color ice)
        {
            var back = Palette.Hex(0x4E8FC2);
            Lump(k, at, new Vector3(0, -0.14f, 0), new Vector3(0.19f, 0.46f, 0.13f), back);
            Lump(k, at, new Vector3(0.025f, -0.15f, -0.018f), new Vector3(0.14f, 0.4f, 0.12f), ice);
            for (int s = -1; s <= 1; s += 2) k.Custom(at, LockMesh, new Vector3(0, 0.05f, 0), new Vector3(0.11f, 0.2f, 0.05f), back, new Vector3(0, 0, 180f + 32f * s));
            Lump(k, at, new Vector3(0.0f, -0.28f, -0.062f), new Vector3(0.062f, 0.062f, 0.03f), Color.white);
            k.Custom(at, DotMesh, new Vector3(0.0f, -0.28f, -0.08f), Vector3.one * 0.03f, Ink);
            for (int i = 0; i < 3; i++) k.Box(at, new Vector3(-0.06f, -0.06f - i * 0.07f, -0.058f), new Vector3(0.07f, 0.02f, 0.02f), Palette.Hex(0x2B5F94), new Vector3(0, 0, 24));
        }
    }
}
