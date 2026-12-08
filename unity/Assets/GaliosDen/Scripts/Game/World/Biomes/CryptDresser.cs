using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 1-3, after the concept view. A tall barrel vault of violet stone
    /// with a heavy rib over every square pier; six-sided amber lanterns on
    /// iron brackets light each pier; stone coffins with a cross in relief,
    /// candles on blocks and small skulls line the walls; big slabs pave the
    /// floor; iron chandeliers hang high on the axis; and far ahead a carved
    /// gate with teal eyes closes the view. Burial niches, old wooden coffins
    /// and urns from the first crypt still turn up between them.
    /// </summary>
    internal sealed class CryptDresser : BiomeDresser
    {
        private const float PillarX = 2.6f;
        private const float PierWidth = 0.84f;
        private const float Spring = 4.4f;
        private const float Apex = 6.9f;
        private const float LanternY = 3.15f;
        private const float NicheStart = 1.3f;
        private const float NicheEnd = 2.7f;
        private const float RowHeight = 0.85f;

        private static readonly Color CoffinWood = Palette.Hex(0x4A3430);
        private static readonly Color CoffinLid = Palette.Hex(0x5C423A);
        private static readonly Color Silver = Palette.Hex(0xB8B4C8);
        private static readonly Color LanternGlass = Palette.Hex(0xA8581A);
        private static readonly Color GateEyes = Palette.Hex(0x2A9A9A);
        private static readonly Color GateDoor = Palette.Hex(0xA8601E);

        private Mesh _chandelier;

        public CryptDresser(WorldKit kit) : base(kit)
        {
        }

        public override BiomeId Biome => BiomeId.Crypt;

        public override void Release()
        {
            WorldKit.Discard(_chandelier);
            _chandelier = null;
        }

        protected override void BuildModels(BiomeTheme theme)
        {
            _chandelier = Kit.Model("Crypt Chandelier", root =>
            {
                Kit.Ring(root, Vector3.zero, new Vector3(1.3f, 0.5f, 1.3f), Iron);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.65f;
                    Kit.Can(root, p + Vector3.up * 0.06f, new Vector3(0.14f, 0.05f, 0.14f), Iron);
                    Kit.Can(root, p + Vector3.up * 0.2f, new Vector3(0.09f, 0.12f, 0.09f), Wax);
                }

                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    var foot = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.62f;
                    var top = new Vector3(0, 1.1f, 0);
                    var mid = (foot + top) * 0.5f;
                    var dir = top - foot;
                    Kit.Box(root, mid, new Vector3(0.025f, dir.magnitude, 0.025f), Iron, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                }

                Kit.Box(root, new Vector3(0, 2.2f, 0), new Vector3(0.04f, 2.2f, 0.04f), Iron);
                Kit.Ball(root, new Vector3(0, -0.12f, 0), new Vector3(0.18f, 0.26f, 0.18f), Iron);
            });
        }

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.Mote.WithAlpha(0.4f);
            rate = 9f;
            size = 0.055f;
        }

        public override void Vista(Transform still, Transform live, WorldMotion motion, BiomeTheme theme)
        {
            CarvedGate(still, theme, Color.Lerp(theme.Stone, theme.StoneLight, 0.4f), theme.StoneLight, theme.StoneDark, GateEyes, GateDoor, GateEyes);
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: big slabs in a grout bed, sometimes a grave slab in the middle.
            Bed(s, t.Grout);
            Slabs(s, 2, 2f, t.Ground, t.GroundLight, 0.09f, 0.5f);
            if (s.Variant % 3 == 1) GraveSlab(s);
            WallShadows(s, 0.35f, 1.3f);

            // Walls: ashlar with burial niches, square piers, a cornice and a ribbed vault.
            bool niche = s.Variant % 2 == 0;
            WallMass(s, Apex + 1f, t.StoneDark);
            Bricks(s, 6, RowHeight, t.StoneDark, t.Stone, niche ? 1 << 2 : 0, NicheStart, NicheEnd);
            for (int side = -1; side <= 1; side += 2)
            {
                SquarePillar(s, side * PillarX, 0f, PierWidth, Spring, t.Stone, t.StoneLight);
                k.Box(s.Static, new Vector3(side * (PillarX - PierWidth * 0.5f - 0.02f), Spring * 0.5f, 0f), new Vector3(0.05f, Spring - 0.8f, PierWidth * 0.55f),
                    Color.Lerp(t.Stone, t.StoneDark, 0.35f));
                k.Box(s.Static, new Vector3(side * (WallFace - 0.1f), Spring - 0.12f, Length * 0.5f), new Vector3(0.4f, 0.24f, Length + 0.02f), t.StoneLight);
                if (niche) Niche(s, side);
            }

            Arch(s, 0f, PillarX, Spring, Apex, 0.62f, 1.0f, 9, t.StoneLight, Color.Lerp(t.StoneLight, Color.white, 0.12f));
            Vault(s, PillarX, Spring, Apex, 0.4f, 11, t.StoneDark);

            // A lantern on a bracket on each pier; every other segment one of them casts real light.
            for (int side = -1; side <= 1; side += 2)
            {
                var face = new Vector3(side * (PillarX - PierWidth * 0.5f), LanternY, 0f);
                var glass = WallLantern(s, face, side, Iron, LanternGlass, t.Fire, 0.46f);
                int lit = ((s.Index >> 1) & 1) == 0 ? -1 : 1;
                if ((s.Index & 1) == 0 && side == lit)
                {
                    var lamp = k.Lamp(s.Live, glass + new Vector3(-side * 0.5f, -0.3f, -0.4f), t.Fire, 7.5f, 1.2f);
                    s.Motion.Flicker(lamp, 0.16f, s.Phase());
                }
            }

            // Ground mist.
            for (int i = 0; i < 2; i++)
            {
                k.Haze(s.Static, MeshFactory.Quad, new Vector3(s.Range(-2f, 2f), 0.12f, s.Range(0.5f, 3.5f)), new Vector3(s.Range(2.5f, 3.5f), s.Range(1.6f, 2.4f), 1),
                    t.AccentAlt.WithAlpha(0.07f), new Vector3(90, s.Range(0f, 180f), 0));
            }

            // Along the walls: a stone coffin on one side, and on the other candles, skulls or the old crypt's things.
            int coffin = (s.Index & 1) == 0 ? -1 : 1;
            int other = -coffin;
            var lid = Color.Lerp(t.StoneLight, t.Trim, 0.15f);
            StoneCoffin(s, coffin, 2f, t.Stone, lid, Color.Lerp(lid, Color.white, 0.18f), t.StoneDark);
            switch (s.Variant % 4)
            {
                case 0:
                    CandleBlock(s, new Vector3(other * 1.85f, 0, s.Range(0.9f, 1.3f)), t.Stone, t.StoneLight, 2 + s.Pick(2));
                    SkullAndBones(s, new Vector3(other * 1.75f, 0, s.Range(2.4f, 2.9f)), 1f, other * 25f);
                    break;
                case 1:
                    StoneCoffin(s, other, 2f, t.Stone, lid, Color.Lerp(lid, Color.white, 0.18f), t.StoneDark);
                    CandleBlock(s, new Vector3(coffin * 1.7f, 0, 3.45f), t.Stone, t.StoneLight, 2);
                    break;
                case 2:
                    Sarcophagus(s, other);
                    break;
                default:
                    if (s.Chance(0.5f)) Coffin(s, other, s.Range(1.5f, 2.5f), lying: false);
                    else Urns(s, new Vector3(other * 2.3f, 0, s.Range(1.2f, 2.2f)));
                    BonePile(s, new Vector3(other * 1.85f, 0, s.Range(2.9f, 3.2f)), 0.9f);
                    break;
            }

            if (s.Chance(0.45f)) SkullAndBones(s, new Vector3(coffin * s.Range(1.4f, 1.55f), 0, s.Range(0.6f, 0.8f)), 0.85f, s.Range(-30f, 30f));
            if (s.Variant % 3 == 2) Candles(s, new Vector3(coffin * 2.25f, 0.94f, 2.8f), 2, 0.1f, pool: false, scale: 0.75f);

            // A faint cobweb tucked into a pier corner now and then, well below the vault.
            if (s.Variant % 4 == 3)
            {
                int side = s.Side();
                var web = k.Pivot(s.Live, "Cobweb", new Vector3(side * (WallFace - 0.05f), 3.3f, PierWidth * 0.5f + 0.02f), new Vector3(0, side < 0 ? 0f : 180f, 0));
                k.LiveHaze(web, WorldMeshes.Web, Vector3.zero, new Vector3(0.8f, 0.8f, 1f), Color.white.WithAlpha(0.18f));
                s.Motion.Sway(web, Vector3.right, 4f, 0.9f, s.Phase());
            }

            // An iron chandelier on the axis every third segment, hung clear of the tallest boss's head.
            if (s.Variant % 3 == 0 && _chandelier != null)
            {
                var hang = k.Pivot(s.Live, "Chandelier", new Vector3(0, Apex + 0.25f, 2f));
                float ringY = HeadRoom + 0.32f - (Apex + 0.25f);
                var ring = k.Instance(hang, _chandelier, new Vector3(0, ringY, 0), Vector3.zero, Vector3.one);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    var p = ring.localPosition + new Vector3(Mathf.Cos(a) * 0.65f, 0.33f, Mathf.Sin(a) * 0.65f);
                    Flame(s, hang, p, 0.15f, t.Fire, t.FireCore);
                }

                s.Motion.Sway(hang, Vector3.forward, 1.6f, 0.6f, s.Phase());
            }
        }

        /// <summary>A pale engraved slab let into the floor: somebody is under the fight lane.</summary>
        private void GraveSlab(Segment s)
        {
            var t = s.Theme;
            var k = Kit;
            float z = s.Range(1.6f, 2.4f);
            var slab = Color.Lerp(t.GroundLight, t.Trim, 0.35f);
            k.Box(s.Static, new Vector3(0, 0.01f, z), new Vector3(1.25f, 0.2f, 2.2f), slab);
            k.Box(s.Static, new Vector3(0, 0.09f, z), new Vector3(1.05f, 0.06f, 2.0f), Color.Lerp(slab, Color.white, 0.08f));
            var groove = Color.Lerp(t.Grout, slab, 0.25f);
            k.Box(s.Static, new Vector3(0, 0.115f, z + 0.15f), new Vector3(0.09f, 0.02f, 1.1f), groove);
            k.Box(s.Static, new Vector3(0, 0.115f, z + 0.38f), new Vector3(0.56f, 0.02f, 0.09f), groove);
            for (int i = 0; i < 3; i++)
            {
                k.Box(s.Static, new Vector3(0, 0.115f, z - 0.55f - i * 0.14f), new Vector3(0.5f - i * 0.08f, 0.02f, 0.04f), groove);
            }
        }

        /// <summary>A loculus: a dark recess in the wall with a skull and a stub of candle.</summary>
        private void Niche(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            float y0 = RowHeight * 2f;
            float y1 = RowHeight * 3f;
            float zc = (NicheStart + NicheEnd) * 0.5f;
            float length = NicheEnd - NicheStart;
            k.Box(s.Static, new Vector3(side * (WallFace + 0.45f), (y0 + y1) * 0.5f, zc), new Vector3(0.1f, y1 - y0, length), t.Grout);
            k.Box(s.Static, new Vector3(side * (WallFace + 0.2f), y0 - 0.06f, zc), new Vector3(0.62f, 0.14f, length + 0.25f), t.StoneLight);
            k.Box(s.Static, new Vector3(side * (WallFace + 0.2f), y1 + 0.05f, zc), new Vector3(0.62f, 0.16f, length + 0.3f), t.StoneLight);
            if (s.Chance(0.7f))
            {
                Skull(s.Static, new Vector3(side * (WallFace + 0.25f), y0 + 0.01f, zc + s.Range(-0.3f, 0.3f)), 0.32f, side * -90f + s.Range(-20f, 20f), Bone, Palette.Night);
            }

            if (s.Chance(0.6f))
            {
                var at = new Vector3(side * (WallFace + 0.15f), y0, zc + (s.Chance(0.5f) ? -0.45f : 0.45f));
                float h = s.Range(0.1f, 0.2f);
                k.Can(s.Static, at + Vector3.up * (h * 0.5f), new Vector3(0.1f, h * 0.5f, 0.1f), Wax);
                Flame(s, s.Live, at + Vector3.up * (h + 0.01f), 0.16f, t.Fire, t.FireCore);
                k.Halo(s.Static, at + new Vector3(-side * 0.1f, h + 0.08f, 0), 0.7f, t.Fire.WithAlpha(0.3f));
            }
        }

        /// <summary>A wooden coffin with a silver cross: lying along the wall, or stood up and leaning against it.</summary>
        private void Coffin(Segment s, int side, float z, bool lying)
        {
            var k = Kit;
            if (lying)
            {
                var p = k.Pivot(s.Static, "Coffin", new Vector3(side * 2.15f, 0, z + 0.9f), new Vector3(0, s.Range(-8f, 8f), 0));
                k.Solid(p, WorldMeshes.Coffin, new Vector3(0, 0.2f, 0), new Vector3(0.82f, 0.4f, 1.9f), CoffinWood);
                bool ajar = s.Chance(0.5f);
                var lid = ajar ? new Vector3(-side * 0.12f, 0.44f, -0.08f) : new Vector3(0, 0.43f, 0);
                var lidEuler = ajar ? new Vector3(0, side * 9f, side * 4f) : Vector3.zero;
                var lidPivot = k.Pivot(p, "Lid", lid, lidEuler);
                k.Solid(lidPivot, WorldMeshes.Coffin, Vector3.zero, new Vector3(0.88f, 0.07f, 1.96f), CoffinLid);
                k.Box(lidPivot, new Vector3(0, 0.045f, 0.25f), new Vector3(0.07f, 0.02f, 0.9f), Silver);
                k.Box(lidPivot, new Vector3(0, 0.045f, 0.45f), new Vector3(0.42f, 0.02f, 0.07f), Silver);
                k.Shadow(p, Vector3.zero, 2.4f, 0.45f);
            }
            else
            {
                // Long axis up, lid facing the corridor, leaning back against the wall.
                var p = k.Pivot(s.Static, "Coffin", new Vector3(side * 2.62f, 0.95f, z), new Vector3(-80f, side * 90f, 0));
                k.Solid(p, WorldMeshes.Coffin, Vector3.zero, new Vector3(0.8f, 0.38f, 1.9f), CoffinWood);
                k.Solid(p, WorldMeshes.Coffin, new Vector3(0, 0.22f, 0), new Vector3(0.86f, 0.07f, 1.95f), CoffinLid);
                k.Box(p, new Vector3(0, 0.27f, 0.25f), new Vector3(0.07f, 0.02f, 0.9f), Silver);
                k.Box(p, new Vector3(0, 0.27f, 0.45f), new Vector3(0.42f, 0.02f, 0.07f), Silver);
            }
        }

        /// <summary>A stone sarcophagus with a carved lid and candles burning on it.</summary>
        private void Sarcophagus(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            float z = s.Range(1.4f, 2.6f);
            var stone = Color.Lerp(t.StoneLight, t.Trim, 0.25f);
            k.Box(s.Static, new Vector3(side * 2.2f, 0.4f, z), new Vector3(1.05f, 0.8f, 2.1f), stone);
            k.Box(s.Static, new Vector3(side * 2.2f, 0.06f, z), new Vector3(1.2f, 0.12f, 2.25f), t.StoneDark);
            k.Box(s.Static, new Vector3(side * 2.2f, 0.86f, z), new Vector3(1.18f, 0.14f, 2.22f), Color.Lerp(stone, Color.white, 0.1f));
            for (int i = 0; i < 3; i++)
            {
                k.Box(s.Static, new Vector3(side * 1.66f, 0.42f, z - 0.6f + i * 0.6f), new Vector3(0.04f, 0.5f, 0.36f), t.StoneDark);
            }

            Candles(s, new Vector3(side * 2.25f, 0.93f, z - 0.6f), 3, 0.2f, pool: false, scale: 0.8f);
            k.Shadow(s.Static, new Vector3(side * 2.2f, 0, z), 2.8f, 0.4f);
        }

        /// <summary>Two clay urns, one cracked.</summary>
        private void Urns(Segment s, Vector3 at)
        {
            var k = Kit;
            var clay = Palette.Hex(0x7A5A6A);
            for (int i = 0; i < 2; i++)
            {
                var p = at + new Vector3(s.Range(-0.15f, 0.15f), 0, i * 0.6f);
                float size = s.Range(0.4f, 0.55f);
                k.Ball(s.Static, p + Vector3.up * size * 0.55f, new Vector3(size, size * 1.15f, size), Color.Lerp(clay, Color.black, s.Range(0f, 0.25f)));
                k.Can(s.Static, p + Vector3.up * size * 1.15f, new Vector3(size * 0.45f, size * 0.12f, size * 0.45f), clay);
            }
        }
    }
}
