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
        private const float NicheStart = 1.25f;
        private const float NicheEnd = 2.75f;
        private const float RowHeight = 1.06f;
        private const int Rows = 4;

        /// <summary>The plane behind the wall stones: what shows in their joints.</summary>
        private const float JointFace = WallFace + 0.1f;
        private const float NicheBack = WallFace + 0.62f;

        private static readonly Color CoffinWood = Palette.Hex(0x3E2A2C);
        private static readonly Color CoffinLid = Palette.Hex(0x4E3634);
        private static readonly Color Silver = Palette.Hex(0x9A94AE);
        private static readonly Color DustyBone = Palette.Hex(0xA89AA4);
        private static readonly Color ChandelierIron = Palette.Hex(0x3A2C3A);
        private static readonly Color LanternGlass = Palette.Hex(0xA8581A);
        private static readonly Color GateEyes = Palette.Hex(0x2A9A9A);
        private static readonly Color GateDoor = Palette.Hex(0xA8601E);

        private Mesh _chandelier;

        public CryptDresser(WorldKit kit) : base(kit)
        {
        }

        public override void Paints(BiomeTheme theme)
        {
            base.Paints(theme);
            WorldSurface.DeclareMix(SurfaceKind.Wood, CoffinWood, CoffinLid);
            WorldSurface.Declare(SurfaceKind.Metal, Silver, ChandelierIron);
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
                // A flat iron hoop with a dish under every candle, on three thin chains from one ring.
                Kit.Ring(root, Vector3.zero, new Vector3(1.34f, 0.5f, 1.34f), ChandelierIron);
                Kit.Can(root, new Vector3(0, -0.02f, 0), new Vector3(0.2f, 0.05f, 0.2f), ChandelierIron);
                Kit.Ball(root, new Vector3(0, -0.12f, 0), new Vector3(0.16f, 0.22f, 0.16f), ChandelierIron);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 60f + 30f;
                    Kit.Box(root, new Vector3(0, -0.01f, 0), new Vector3(1.24f, 0.035f, 0.045f), ChandelierIron, new Vector3(0, a, 0));
                }

                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.65f;
                    Kit.Can(root, p + Vector3.up * 0.07f, new Vector3(0.2f, 0.025f, 0.2f), ChandelierIron);
                    Kit.Can(root, p + Vector3.up * 0.2f, new Vector3(0.11f, 0.13f, 0.11f), Wax);
                }

                var top = new Vector3(0, 1.15f, 0);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    var foot = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.64f;
                    var dir = top - foot;
                    Kit.Box(root, (foot + top) * 0.5f, new Vector3(0.022f, dir.magnitude, 0.022f), ChandelierIron, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                }

                Kit.Ball(root, top, Vector3.one * 0.09f, ChandelierIron);
                Kit.Box(root, new Vector3(0, 2.2f, 0), new Vector3(0.026f, 2.1f, 0.026f), ChandelierIron);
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

            // Floor: big slabs in a grout bed, once in a while a grave slab in the middle.
            Bed(s, t.Grout);
            Slabs(s, 2, 2f, t.Ground, t.GroundLight, 0.09f, 0.5f);
            if (s.Variant == 7) GraveSlab(s);
            WallShadows(s, 0.35f, 1.3f);

            // Walls: a few big blocks per bay with deep joints, darker than the floor; burial niches every other bay.
            bool niche = s.Variant % 2 == 0;
            Walls(s, niche);
            for (int side = -1; side <= 1; side += 2)
            {
                Pier(s, side);
                if (niche) Niche(s, side);
            }

            // The vault: heavy ribs of cut stones over the piers, plain dark slabs between them.
            Rib(s);
            Vault(s, PillarX, Spring, Apex, 0.4f, 9, Color.Lerp(t.StoneDark, t.Stone, 0.85f));

            // Lanterns on every second pair of piers, so the lane runs from one pool of light to the
            // next; one of each pair casts real light, left and right in turn.
            if ((s.Index & 1) == 0)
            {
                int lit = ((s.Index >> 1) & 1) == 0 ? -1 : 1;
                for (int side = -1; side <= 1; side += 2)
                {
                    var face = new Vector3(side * (PillarX - PierWidth * 0.5f), LanternY, 0f);
                    var glass = WallLantern(s, face, side, Iron, LanternGlass, t.Fire, 0.46f, pier: PierWidth);
                    if (side != lit) continue;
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

            // Along the walls, one clear thing per side: a stone coffin, and across from it candles on a
            // plinth, a second coffin with candles on its lid, or what is left of the first crypt.
            int coffin = (s.Index & 1) == 0 ? -1 : 1;
            int other = -coffin;
            StoneCoffin(s, coffin, 2.05f);
            switch (s.Variant % 4)
            {
                case 0:
                    CandlePlinth(s, new Vector3(other * 1.95f, 0, 0.98f), 0.46f, 2);
                    SmallSkull(s, new Vector3(other * 2.05f, 0, s.Range(2.5f, 2.9f)), other * 25f);
                    break;
                case 1:
                    StoneCoffin(s, other, 2.05f);
                    Candles(s, new Vector3(other * 2.1f, 0.96f, 2.62f), 3, 0.15f, pool: false, scale: 0.95f);
                    break;
                case 2:
                    CandlePlinth(s, new Vector3(other * 1.95f, 0, 1.02f), 0.62f, 3);
                    if (s.Chance(0.5f)) Urns(s, new Vector3(other * 2.35f, 0, s.Range(2.1f, 2.5f)));
                    else SmallSkull(s, new Vector3(other * 1.95f, 0, s.Range(2.3f, 2.7f)), other * -20f);
                    break;
                default:
                    if (s.Chance(0.5f)) Coffin(s, other, s.Range(1.6f, 2.4f), lying: false);
                    else Coffin(s, other, 0.95f, lying: true);
                    CandlePlinth(s, new Vector3(other * 1.95f, 0, 3.15f), 0.34f, 2);
                    break;
            }

            if (s.Variant % 3 == 1) SmallSkull(s, new Vector3(coffin * 1.72f, 0, 0.78f), coffin * 30f);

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

                k.Halo(s.Static, new Vector3(0, Apex + 0.25f + ringY + 0.4f, 1.6f), 2.6f, t.Fire.WithAlpha(0.13f));
                s.Motion.Sway(hang, Vector3.forward, 1.6f, 0.6f, s.Phase());
            }

            // Water has come through the vault and stands in the hollow of a slab, where the lanterns find it.
            if (s.Variant % 4 == 1) Puddle(s, new Vector3(coffin * -0.95f, PuddleY, 1.55f), 0.72f);
            else if (s.Variant % 4 == 2) Puddle(s, new Vector3(coffin * 0.85f, PuddleY, 2.6f), 0.6f);
        }

        /// <summary>Just over the highest slab.</summary>
        private const float PuddleY = 0.009f;

        private static readonly Color PuddleWater = Palette.Hex(0x2A2448);

        /// <summary>A shallow puddle: an uneven round whose rim runs out to nothing.</summary>
        private void Puddle(Segment s, Vector3 at, float radius)
        {
            const int Spokes = 18;
            var phase = new Vector2(s.Phase(), s.Phase());
            if (Kit.Muted) return;
            var sheet = new WorldMeshBuilder();
            Vector3 Rim(int i, float share)
            {
                float a = i * Mathf.PI * 2f / Spokes;
                float r = radius * share * (1f + 0.2f * Mathf.Sin(a * 2f + phase.x) + 0.12f * Mathf.Sin(a * 3f + phase.y));
                return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 1.35f);
            }

            Color deep = Color.white, shore = Color.white.WithAlpha(0f);
            for (int i = 0; i < Spokes; i++)
            {
                sheet.Triangle(Vector3.zero, Rim(i + 1, 0.82f), Rim(i, 0.82f), deep);
                sheet.Quad(Rim(i, 0.82f), Rim(i + 1, 0.82f), Rim(i + 1, 1f), Rim(i, 1f), deep, deep, shore, shore);
            }

            Kit.Water(s.Static, s.Temporary(sheet.ToMesh("Puddle")), at, Vector3.one, PuddleWater.WithAlpha(0.7f));
        }

        /// <summary>
        /// Both side walls: four courses of big blocks in running bond, each with
        /// a cut edge, standing proud of a dark plane that shows in the joints.
        /// The plane is left open where a burial niche goes in.
        /// </summary>
        private void Walls(Segment s, bool niche)
        {
            var t = s.Theme;
            var k = Kit;
            var joint = Color.Lerp(t.StoneDark, t.Grout, 0.65f);
            float top = Spring + 0.3f;
            // The mass ends a hair short of the string course and the vault that meet it, so their ends share no plane.
            const float Mass = Length + 0.012f;
            for (int side = -1; side <= 1; side += 2)
            {
                float mass = side * (JointFace + 0.3f);
                if (niche)
                {
                    float y0 = RowHeight, y1 = RowHeight * 2f;
                    k.Box(s.Static, new Vector3(mass, y0 * 0.5f, Length * 0.5f), new Vector3(0.6f, y0, Mass), joint);
                    k.Box(s.Static, new Vector3(mass, (y1 + top) * 0.5f, Length * 0.5f), new Vector3(0.6f, top - y1, Mass), joint);
                    k.Box(s.Static, new Vector3(mass, (y0 + y1) * 0.5f, NicheStart * 0.5f - 0.01f), new Vector3(0.6f, y1 - y0, NicheStart + 0.02f), joint);
                    k.Box(s.Static, new Vector3(mass, (y0 + y1) * 0.5f, (Length + NicheEnd) * 0.5f + 0.01f), new Vector3(0.6f, y1 - y0, Length - NicheEnd + 0.02f), joint);
                    k.Box(s.Static, new Vector3(side * (NicheBack + 0.1f), (y0 + y1) * 0.5f, (NicheStart + NicheEnd) * 0.5f),
                        new Vector3(0.2f, y1 - y0 + 0.1f, NicheEnd - NicheStart + 0.1f), t.StoneDark);
                }
                else
                {
                    k.Box(s.Static, new Vector3(mass, top * 0.5f, Length * 0.5f), new Vector3(0.6f, top, Mass), joint);
                }

                for (int row = 0; row < Rows; row++)
                {
                    float z = (row & 1) == 0 ? 0f : -0.95f;
                    while (z < Length)
                    {
                        float length = s.Range(1.55f, 2.1f);
                        float z0 = Mathf.Max(0f, z);
                        float z1 = Mathf.Min(Length, z + length);
                        z += length;
                        float proud = s.Range(0f, 0.07f);
                        var tone = Color.Lerp(t.StoneDark, t.Stone, s.Range(0.4f, 1f));
                        if (niche && row == 1 && z1 > NicheStart && z0 < NicheEnd)
                        {
                            // Trim the block to stop at the hole.
                            if (z0 < NicheStart) z1 = NicheStart;
                            else if (z1 > NicheEnd) z0 = NicheEnd;
                            else continue;
                        }

                        if (z1 - z0 < 0.25f) continue;
                        Masonry.Block(k, s, s.Static, new Vector3(side * (WallFace - proud + 0.15f), RowHeight * (row + 0.5f), (z0 + z1) * 0.5f),
                            new Vector3(0.3f, RowHeight - 0.05f, z1 - z0 - 0.05f), 0.05f, Color.Lerp(tone, t.StoneLight, 0.3f), 0.8f);
                    }
                }

                // The string course the vault springs from.
                Masonry.Block(k, s, s.Static, new Vector3(side * (WallFace - 0.04f), Spring - 0.06f, Length * 0.5f), new Vector3(0.44f, 0.26f, Length + 0.03f), 0.04f,
                    t.Stone, 0.86f, underside: true);
            }
        }

        /// <summary>A square pier with cut corners, a stepped foot, a neck band and one heavy cap block.</summary>
        private void Pier(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            float x = side * PillarX;
            var shaft = Color.Lerp(t.Stone, t.StoneDark, 0.12f);
            var trim = Color.Lerp(t.Stone, t.StoneLight, 0.7f);
            Masonry.Block(k, s, s.Static, new Vector3(x, 2.2f, 0f), new Vector3(PierWidth, 3.7f, PierWidth), 0.07f, Color.Lerp(shaft, t.StoneLight, 0.3f), 0.84f);
            Masonry.Block(k, s, s.Static, new Vector3(x, 0.19f, 0f), new Vector3(PierWidth + 0.3f, 0.38f, PierWidth + 0.3f), 0.06f, trim, 0.8f);
            Masonry.Block(k, s, s.Static, new Vector3(x, 0.45f, 0f), new Vector3(PierWidth + 0.12f, 0.16f, PierWidth + 0.12f), 0.05f, trim, 0.8f);
            Masonry.Block(k, s, s.Static, new Vector3(x, Spring - 0.58f, 0f), new Vector3(PierWidth + 0.1f, 0.12f, PierWidth + 0.1f), 0.03f, trim, 0.8f, underside: true);
            Masonry.Block(k, s, s.Static, new Vector3(x, Spring - 0.26f, 0f), new Vector3(PierWidth + 0.32f, 0.52f, PierWidth + 0.32f), 0.06f, trim, 0.86f, underside: true);
        }

        /// <summary>One rib of the vault: nine cut stones with dark joints and a keystone that hangs lower than the rest.</summary>
        private void Rib(Segment s)
        {
            var t = s.Theme;
            var k = Kit;
            const int stones = 9;
            const float thickness = 0.66f;
            const float depth = 1.0f;
            const float joint = 0.006f;
            Vector3 On(float a, float lift) => new Vector3(-Mathf.Cos(a) * (PillarX + lift), Spring + Mathf.Sin(a) * (Apex - Spring + lift), 0f);
            for (int i = 0; i < stones; i++)
            {
                float a0 = Mathf.PI * i / stones;
                float a1 = Mathf.PI * (i + 1) / stones;
                bool key = i == stones / 2;
                float drop = key ? -0.12f : 0f;
                float deep = key ? depth * 1.16f : depth;
                float gap = key ? -joint : joint;

                // Lower stones catch the lanterns; the crown sinks into the dark.
                float height = Mathf.Sin((a0 + a1) * 0.5f);
                var tone = Color.Lerp(t.StoneLight, t.Stone, Mathf.Lerp(0f, 0.45f, height) + s.Range(-0.1f, 0.14f));
                if (key) tone = Color.Lerp(t.StoneLight, Color.white, 0.06f);
                Masonry.Voussoir(k, s, s.Static, On(a0 + gap, drop), On(a1 - gap, drop), On(a1 - gap, thickness), On(a0 + gap, thickness), deep, 0.05f, tone, 0.86f);

                // A dark band just behind the faces closes the joints.
                var dark = Color.Lerp(t.StoneDark, t.Grout, 0.5f);
                Masonry.Voussoir(k, s, s.Static, On(a0, 0.05f), On(a1, 0.05f), On(a1, thickness - 0.05f), On(a0, thickness - 0.05f), depth - 0.14f, 0.01f, dark, 1f);
            }
        }

        /// <summary>An engraved slab let into the floor, level with it: somebody is under the fight lane.</summary>
        private void GraveSlab(Segment s)
        {
            var t = s.Theme;
            var k = Kit;
            const float z = 2f;
            var slab = Color.Lerp(t.Ground, t.GroundLight, 0.6f);
            k.Box(s.Static, new Vector3(0, -0.06f, z), new Vector3(1.4f, 0.2f, 2.3f), t.Grout);
            Masonry.Block(k, s, s.Static, new Vector3(0, -0.04f, z), new Vector3(1.26f, 0.2f, 2.16f), 0.03f, Color.Lerp(slab, t.StoneLight, 0.4f), 0.88f);
            var groove = Color.Lerp(t.Grout, slab, 0.3f);
            k.Box(s.Static, new Vector3(0, 0.058f, z + 0.15f), new Vector3(0.09f, 0.02f, 1.1f), groove);
            k.Box(s.Static, new Vector3(0, 0.058f, z + 0.38f), new Vector3(0.56f, 0.02f, 0.09f), groove);
        }

        /// <summary>A loculus: a deep recess in the wall with a skull and a stub of candle that lights its back.</summary>
        private void Niche(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            float y0 = RowHeight;
            float y1 = RowHeight * 2f;
            float zc = (NicheStart + NicheEnd) * 0.5f;
            float length = NicheEnd - NicheStart;
            var trim = Color.Lerp(t.Stone, t.StoneLight, 0.55f);
            Masonry.Block(k, s, s.Static, new Vector3(side * (WallFace + 0.12f), y0 - 0.03f, zc), new Vector3(0.5f, 0.13f, length + 0.2f), 0.03f, trim);
            Masonry.Block(k, s, s.Static, new Vector3(side * (WallFace + 0.12f), y1 + 0.02f, zc), new Vector3(0.46f, 0.18f, length + 0.26f), 0.03f, trim, underside: true);
            float skullZ = zc + s.Range(-0.35f, -0.15f);
            Skull(s.Static, new Vector3(side * (WallFace + 0.2f), y0 + 0.03f, skullZ), 0.32f, side * -90f + s.Range(-20f, 20f), DustyBone, Palette.Night);
            var at = new Vector3(side * (WallFace + 0.2f), y0 + 0.03f, zc + 0.35f);
            float h = s.Range(0.16f, 0.26f);
            k.Can(s.Static, at + Vector3.up * (h * 0.5f), new Vector3(0.12f, h * 0.5f, 0.12f), Wax);
            Flame(s, s.Live, at + Vector3.up * (h + 0.01f), 0.17f, t.Fire, t.FireCore);
            k.Halo(s.Static, at + new Vector3(-side * 0.1f, h + 0.1f, 0), 0.9f, t.Fire.WithAlpha(0.3f));
        }

        /// <summary>
        /// A stone coffin along the wall: a dark plinth, a chest divided by raised
        /// posts, a hipped lid and a pale cross. Darker than the lane, so it
        /// frames the fight instead of joining it.
        /// </summary>
        private void StoneCoffin(Segment s, int side, float z)
        {
            var t = s.Theme;
            var k = Kit;
            var p = k.Pivot(s.Static, "StoneCoffin", new Vector3(side * 2.1f, 0, z), new Vector3(0, s.Range(-2.5f, 2.5f), 0));
            var chest = Color.Lerp(t.Stone, t.StoneDark, 0.45f);
            var post = Color.Lerp(t.Stone, t.StoneLight, 0.12f);
            var lid = Color.Lerp(t.Stone, t.StoneLight, 0.45f);
            Masonry.Block(k, s, p, new Vector3(0, 0.07f, 0), new Vector3(1.02f, 0.14f, 2.0f), 0.03f, post, 0.8f);
            k.Box(p, new Vector3(0, 0.42f, 0), new Vector3(0.8f, 0.6f, 1.78f), chest);
            for (int i = 0; i < 5; i++)
            {
                k.Box(p, new Vector3(-side * 0.42f, 0.42f, -0.83f + i * 0.415f), new Vector3(0.07f, 0.58f, 0.12f), post);
            }

            for (int i = 0; i < 3; i++)
            {
                k.Box(p, new Vector3(-0.36f + i * 0.36f, 0.42f, -0.9f), new Vector3(0.12f, 0.58f, 0.07f), post);
            }

            Masonry.Block(k, s, p, new Vector3(0, 0.77f, 0), new Vector3(1.0f, 0.13f, 1.98f), 0.03f, lid, 0.86f, underside: true);
            Masonry.Lid(k, s, p, new Vector3(0, 0.83f, 0), new Vector2(0.93f, 1.91f), new Vector2(0.56f, 1.54f), 0.14f, lid, 0.86f);
            var relief = Color.Lerp(lid, t.Trim, 0.75f);
            k.Box(p, new Vector3(0, 0.98f, 0.02f), new Vector3(0.09f, 0.035f, 1.1f), relief);
            k.Box(p, new Vector3(0, 0.98f, 0.27f), new Vector3(0.42f, 0.035f, 0.09f), relief);
            k.Shadow(s.Static, new Vector3(side * 2.0f, 0, z), 2.7f, 0.4f);
        }

        /// <summary>A squat cut block at a pier's foot with a few thick candles.</summary>
        private void CandlePlinth(Segment s, Vector3 at, float height, int candles)
        {
            var t = s.Theme;
            var stone = Color.Lerp(t.Stone, t.StoneLight, 0.3f);
            Masonry.Block(Kit, s, s.Static, at + Vector3.up * (height * 0.5f), new Vector3(0.66f, height, 0.66f), 0.045f, stone, 0.82f);
            Kit.Shadow(s.Static, at, 1.3f, 0.4f);
            Candles(s, at + Vector3.up * height, candles, 0.19f, pool: false, scale: 1.3f);
            Kit.Pool(s.Static, at + new Vector3(-Mathf.Sign(at.x) * 0.25f, 0, -0.2f), 2.8f, t.Fire.WithAlpha(0.2f));
        }

        /// <summary>A skull on two crossed bones, small and grey with dust: set dressing, not a target.</summary>
        private void SmallSkull(Segment s, Vector3 at, float yaw)
        {
            var k = Kit;
            var p = k.Pivot(s.Static, "SkullBones", at, new Vector3(0, yaw, 0));
            var bone = Color.Lerp(DustyBone, s.Theme.Stone, 0.3f);
            for (int i = -1; i <= 1; i += 2)
            {
                k.Pill(p, new Vector3(0, 0.04f, 0.05f), new Vector3(0.06f, 0.24f, 0.06f), bone, new Vector3(0, i * 38f, 90));
                for (int end = -1; end <= 1; end += 2)
                {
                    var dir = Quaternion.Euler(0, i * 38f, 0) * Vector3.right;
                    k.Ball(p, new Vector3(0, 0.04f, 0.05f) + dir * (end * 0.23f), Vector3.one * 0.085f, bone);
                }
            }

            Skull(p, new Vector3(0, 0.03f, -0.03f), 0.27f, 0f, DustyBone, Palette.Night);
            k.Shadow(p, Vector3.zero, 0.8f, 0.4f);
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

        /// <summary>Two clay urns, one cracked.</summary>
        private void Urns(Segment s, Vector3 at)
        {
            var k = Kit;
            var clay = Palette.Hex(0x5E4454);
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
