using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>What a medal is struck in. Iron is the blank: it hangs there until the feat is done.</summary>
    public enum MedalMetal
    {
        Iron,
        Bronze,
        Silver,
        Gold,
    }

    /// <summary>
    /// A struck medal on a ribbon: a round face with a raised, beaded rim, and an
    /// icon standing up out of it (a lit edge above, a dark one below, the metal
    /// between). One grey texture does for every metal; the colour is the tint.
    /// </summary>
    public sealed class Medal : MonoBehaviour
    {
        private const int Pixels = 256;

        private static Sprite _blank;

        private Image _ribbonLeft, _ribbonRight, _face, _low, _high, _mid, _glow;

        public RectTransform Rect => (RectTransform)transform;

        public MedalMetal Metal { get; private set; }

        /// <summary>The metal a feat is struck in, by what it pays.</summary>
        public static MedalMetal MetalOf(FeatInfo feat) => feat.RewardGold > 500 ? MedalMetal.Gold : feat.RewardGold > 200 ? MedalMetal.Silver : MedalMetal.Bronze;

        public static Medal Create(UiContext ui, Transform parent, string name, Vector2 anchor, Vector2 position, float size)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, new Vector2(size, size));
            var medal = rt.gameObject.AddComponent<Medal>();
            var middle = new Vector2(0.5f, 0.5f);
            var chrome = ui.Chrome;
            medal._glow = chrome.Sprite(rt, "Glow", UiArt.Glow, middle, Vector2.zero, Vector2.one * size * 1.7f, Color.clear);
            medal._ribbonLeft = chrome.Sprite(rt, "Ribbon", UiArt.FillSmall, middle, new Vector2(-size * 0.13f, size * 0.52f), new Vector2(size * 0.24f, size * 0.46f), Color.white, true);
            medal._ribbonRight = chrome.Sprite(rt, "Ribbon", UiArt.FillSmall, middle, new Vector2(size * 0.13f, size * 0.52f), new Vector2(size * 0.24f, size * 0.46f), Color.white, true);
            medal._ribbonLeft.rectTransform.localRotation = Quaternion.Euler(0, 0, 16f);
            medal._ribbonRight.rectTransform.localRotation = Quaternion.Euler(0, 0, -16f);
            foreach (var ribbon in new[] { medal._ribbonLeft, medal._ribbonRight }) ribbon.pixelsPerUnitMultiplier = 4f;
            medal._face = chrome.Sprite(rt, "Face", Blank, middle, Vector2.zero, Vector2.one * size, Color.white);
            float lift = size * 0.014f;
            float icon = size * 0.46f;
            medal._low = chrome.Icon(rt, "Low", IconId.Star, middle, new Vector2(lift, -lift * 1.3f), icon, Color.black);
            medal._high = chrome.Icon(rt, "High", IconId.Star, middle, new Vector2(-lift * 0.8f, lift), icon, Color.white);
            medal._mid = chrome.Icon(rt, "Mid", IconId.Star, middle, Vector2.zero, icon, Color.white);
            return medal;
        }

        /// <param name="ribbon">The house's colour; an iron blank hangs on a grey one.</param>
        public void Set(IconId icon, MedalMetal metal, Color ribbon)
        {
            Metal = metal;
            Color face, high, low;
            switch (metal)
            {
                case MedalMetal.Gold: face = Palette.Hex(0xFFC94F); high = Palette.Hex(0xFFF3B8); low = Palette.Hex(0x7A4710); break;
                case MedalMetal.Silver: face = Palette.Hex(0xD3DAEE); high = Palette.Hex(0xFFFFFF); low = Palette.Hex(0x4C5270); break;
                case MedalMetal.Bronze: face = Palette.Hex(0xE0905A); high = Palette.Hex(0xFFD3A6); low = Palette.Hex(0x6A3018); break;
                default: face = Palette.Hex(0x5A5268); high = Palette.Hex(0x7E7590); low = Palette.Hex(0x1E1828); break;
            }

            bool struck = metal != MedalMetal.Iron;
            _face.color = face;
            foreach (var layer in new[] { _low, _high, _mid }) layer.sprite = UiArt.Icon(icon);
            _low.color = low.WithAlpha(0.9f);
            _high.color = high.WithAlpha(struck ? 0.95f : 0.6f);
            _mid.color = Color.Lerp(face, high, struck ? 0.12f : 0f);
            var cloth = struck ? ribbon : Palette.Hex(0x3A3346);
            _ribbonLeft.color = Color.Lerp(cloth, Color.black, 0.12f);
            _ribbonRight.color = Color.Lerp(cloth, Color.black, 0.34f);
            _glow.color = metal == MedalMetal.Gold ? face.WithAlpha(0.22f) : Color.clear;
        }

        /// <summary>Turns once on its ribbon, the way a thing does when it is picked up to look at.</summary>
        public void Turn()
        {
            if (Motion.Reduced) return;
            _turn = 0f;
            enabled = true;
        }

        private const float TurnSeconds = 0.6f;

        private float _turn = -1f;

        private void Update()
        {
            if (_turn < 0f)
            {
                enabled = false;
                return;
            }

            _turn += Time.unscaledDeltaTime / TurnSeconds;
            float t = Mathf.Clamp01(_turn);
            float left = (1f - t) * (1f - t);
            Rect.localScale = new Vector3(Mathf.Max(0.06f, Mathf.Abs(Mathf.Cos(left * Mathf.PI * 2f))), 1f, 1f);
            if (t < 1f) return;
            Rect.localScale = Vector3.one;
            _turn = -1f;
        }

        private void OnDisable()
        {
            if (_turn < 0f) return;
            _turn = -1f;
            Rect.localScale = Vector3.one;
        }

        /// <summary>The blank: a rim, a ring of beads, a dished field, lit from the upper left. Grey, 256 pixels, drawn once.</summary>
        private static Sprite Blank
        {
            get
            {
                if (_blank != null) return _blank;
                var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, true) { name = "Medal", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                // The relief first, one pixel wider all round; the light then reads its slopes.
                const int wide = Pixels + 2;
                var relief = new float[wide * wide];
                for (int y = 0; y < wide; y++)
                {
                    for (int x = 0; x < wide; x++) relief[y * wide + x] = Height((x - 0.5f) / Pixels * 2f - 1f, (y - 0.5f) / Pixels * 2f - 1f);
                }

                var pixels = new Color32[Pixels * Pixels];
                for (int y = 0; y < Pixels; y++)
                {
                    for (int x = 0; x < Pixels; x++)
                    {
                        float px = (x + 0.5f) / Pixels * 2f - 1f, py = (y + 0.5f) / Pixels * 2f - 1f;
                        float r = Mathf.Sqrt(px * px + py * py);
                        int at = (y + 1) * wide + x + 1;
                        float dx = relief[at + 1] - relief[at - 1], dy = relief[at + wide] - relief[at - wide];
                        // Light over the left shoulder, plus a broad soft one so nothing goes black.
                        float lit = 0.66f + (dx * 0.55f - dy * 0.75f) * 11f;
                        // A band of sheen across the field, as on worn metal.
                        float across = (px * 0.6f + py * 0.8f - 0.22f) * 3.2f;
                        float band = Mathf.Exp(-across * across) * 0.14f;
                        float v = Mathf.Clamp(lit + (r < 0.72f ? band : 0f), 0.2f, 1f);
                        byte g = (byte)(v * 255f);
                        pixels[y * Pixels + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01((0.985f - r) * Pixels * 0.5f) * 255f));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                _blank = Sprite.Create(texture, new Rect(0, 0, Pixels, Pixels), new Vector2(0.5f, 0.5f), 100f);
                _blank.name = "Medal";
                return _blank;
            }
        }

        private static float Height(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float rim = Bump(r, 0.92f, 0.075f) * 0.07f;
            float inner = Bump(r, 0.735f, 0.025f) * 0.02f;
            // Thirty-six beads between the two rings.
            float a = Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 36f;
            float da = (a - Mathf.Round(a)) / 36f * Mathf.PI * 2f * 0.81f;
            float dr = r - 0.81f;
            float bead = Mathf.Sqrt(Mathf.Max(0f, 0.034f * 0.034f - da * da - dr * dr)) * 0.8f;
            float dish = r < 0.72f ? r * r * 0.035f : 0f;
            return rim + inner + bead + dish;
        }

        private static float Bump(float r, float at, float half)
        {
            float t = Mathf.Clamp01(1f - Mathf.Abs(r - at) / half);
            return t * t * (3f - 2f * t);
        }
    }
}
