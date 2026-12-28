using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The gate key by itself: the iron key Galio wears down his back, as he
    /// holds it out in the scene of his fall and as it hangs beside the gate in
    /// the Hall afterwards. One baked mesh, about 2.7 units long: the wards at
    /// the origin, the bow at the top. More brass than on his back, so it still
    /// reads as a key at the size of a thumbnail.
    /// </summary>
    public static class GateKey
    {
        /// <summary>From the wards to the top of the bow.</summary>
        public const float Length = 2.7f;

        /// <summary>The middle of the bow, where a hook or a hand holds it.</summary>
        public const float Bow = 2.42f;

        private static Mesh _mesh;

        public static Mesh Mesh(WorldKit kit)
        {
            if (_mesh != null) return _mesh;
            var iron = Color.Lerp(Palette.GalioIron, Palette.Hex(0x8A7F96), 0.55f);
            var light = Palette.Hex(0xA9A0B8);
            var brass = Palette.Hex(0xE2A246);
            _mesh = kit.Model("GD_GateKey", root =>
            {
                kit.Solid(root, GalioShapes.Block, new Vector3(-0.17f, 0.02f, 0), new Vector3(0.32f, 0.13f, 0.1f), brass, default, 0.12f);
                kit.Solid(root, GalioShapes.Block, new Vector3(-0.21f, 0.27f, 0), new Vector3(0.4f, 0.13f, 0.1f), brass, default, 0.12f);
                kit.Solid(root, GalioShapes.Block, new Vector3(-0.12f, 0.15f, 0), new Vector3(0.1f, 0.14f, 0.105f), brass, default, 0.12f);
                kit.Solid(root, GalioShapes.Block, new Vector3(0, 1.04f, 0), new Vector3(0.13f, 2.16f, 0.12f), iron);
                for (int i = 0; i < 2; i++)
                {
                    float y = 0.72f + i * 0.62f;
                    kit.Solid(root, GalioShapes.Block, new Vector3(0, y, 0), new Vector3(0.24f, 0.1f, 0.18f), brass, default, 0.12f);
                }

                kit.Solid(root, GalioShapes.Block, new Vector3(0, 2.08f, 0), new Vector3(0.22f, 0.13f, 0.16f), brass, default, 0.12f);
                // The bow: an eight-sided ring, open in the middle so a hook goes through it.
                const int sides = 8;
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                    var at = new Vector3(Mathf.Sin(a) * 0.25f, Bow + Mathf.Cos(a) * 0.25f, 0);
                    kit.Solid(root, GalioShapes.Block, at, new Vector3(0.24f, 0.11f, 0.13f), i % 2 == 0 ? brass : light, new Vector3(0, 0, -a * Mathf.Rad2Deg), i % 2 == 0 ? 0.12f : 0f);
                }
            });
            return _mesh;
        }
    }
}
