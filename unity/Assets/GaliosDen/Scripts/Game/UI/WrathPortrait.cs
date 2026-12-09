using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The secret boss's picture for the Codex: the gatekeeper's head and
    /// shoulders as a dark shape against a red glow, with his eye slots and
    /// the lantern in his mouth burning through it. It is a medallion like
    /// every other Codex picture, with the fire drawn under the icon and seen
    /// through the icon's holes. The eyes flicker on unscaled time, so they
    /// live under a paused game too.
    /// </summary>
    public sealed class WrathPortrait : MonoBehaviour
    {
        // The wrath colours of his model (GalioModel).
        private static readonly Color EyeRed = Palette.Hex(0xFF3B2E);
        private static readonly Color HaloRed = Palette.Hex(0xFF2A1F);
        private static readonly Color LanternHot = Palette.Hex(0xFF6A3A);
        private static readonly Color DeepRed = Palette.Hex(0xA8141A);
        private static readonly Color Night = Palette.Hex(0x3A0D12);
        private static readonly Color Stone = Palette.Hex(0x0B060C);

        // The icon is drawn over [-IconReach, IconReach] (UiArt), and the slots below are in its units (Icons.GatekeeperShape).
        private const float IconReach = 1.04f;
        private const float EyeX = 0.18f;
        private const float EyeY = 0.06f;

        private Image _eyes;
        private Image _lantern;
        private readonly Image[] _halos = new Image[2];
        private float _seed;

        public Medallion Medallion { get; private set; }

        /// <summary>Builds the picture <paramref name="size"/> pixels across at <paramref name="position"/> from <paramref name="anchor"/>.</summary>
        public static WrathPortrait Create(UiContext ui, Transform parent, Vector2 anchor, Vector2 position, float size)
        {
            var medallion = ui.Chrome.Medallion(parent, "WrathPortrait", anchor, position, size, IconId.Gatekeeper, Night, Stone);
            var portrait = medallion.gameObject.AddComponent<WrathPortrait>();
            portrait.Medallion = medallion;
            portrait.Build(ui, size);
            return portrait;
        }

        private void Build(UiContext ui, float size)
        {
            var centre = new Vector2(0.5f, 0.5f);
            float unit = size / (2f * IconReach);
            var root = Medallion.transform;
            Medallion.SetGlow(HaloRed, 0.3f);

            // He fills the frame: the icon is clipped to a circle just inside the face.
            Medallion.Icon.rectTransform.sizeDelta = new Vector2(size, size);

            // Under the icon: a glow behind him, and fire where the eye slots and the mouth slot are.
            // Both fire blocks are smaller than his skull, so only the slots show them.
            var back = ui.Chrome.Sprite(root, "Backlight", UiArt.Glow, centre, new Vector2(0, 0.05f * unit), new Vector2(size * 0.86f, size * 0.86f), DeepRed.WithAlpha(0.85f));
            _eyes = ui.Chrome.Sprite(root, "Eyes", null, centre, new Vector2(0, 0.05f * unit), new Vector2(0.68f * unit, 0.3f * unit), EyeRed);
            _lantern = ui.Chrome.Sprite(root, "Lantern", null, centre, new Vector2(0, -0.24f * unit), new Vector2(0.3f * unit, 0.16f * unit), LanternHot);
            int under = Medallion.Icon.transform.GetSiblingIndex();
            back.transform.SetSiblingIndex(under);
            _eyes.transform.SetSiblingIndex(under + 1);
            _lantern.transform.SetSiblingIndex(under + 2);

            // Over the icon, under the rim: the glow each eye throws on the stone around it.
            for (int i = 0; i < _halos.Length; i++)
            {
                float x = (i == 0 ? -EyeX : EyeX) * unit;
                _halos[i] = ui.Chrome.Sprite(root, "EyeGlow", UiArt.Glow, centre, new Vector2(x, EyeY * unit), new Vector2(0.62f * unit, 0.62f * unit), HaloRed.WithAlpha(0.5f));
                _halos[i].transform.SetSiblingIndex(Medallion.Rim.transform.GetSiblingIndex());
            }

            _seed = Random.value * 10f;
        }

        private void Update()
        {
            // A slow breath with a quick, small flicker on top.
            float t = Time.unscaledTime + _seed;
            float glow = 0.82f + 0.12f * Mathf.Sin(t * 1.7f) + 0.06f * Mathf.Sin(t * 7.3f);
            _eyes.color = Color.Lerp(DeepRed, EyeRed, glow);
            _lantern.color = Color.Lerp(DeepRed, LanternHot, glow);
            for (int i = 0; i < _halos.Length; i++) _halos[i].color = HaloRed.WithAlpha(0.5f * glow);
        }
    }
}
