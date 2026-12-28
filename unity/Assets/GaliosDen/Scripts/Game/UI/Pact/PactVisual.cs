using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A small looping picture of what a pact condition does, drawn beside its
    /// row in the sheet, its Codex entry and the pact's lesson cards: a timing
    /// ring shrinking for Narrow Path, a potion draining for Bitter Draughts,
    /// an elite gaining a second mark for Gilded Host, sand running for the
    /// hourglass. The Blight sigil, the bounty and the trophy have their own.
    /// Like <see cref="GestureDemo"/> it runs on unscaled time from kit art;
    /// with Reduced Motion it holds one still frame.
    /// </summary>
    public sealed class PactVisual : MonoBehaviour
    {
        public enum Extra
        {
            Sigil = 100,
            Bounty,
            Trophy,
        }

        private int _kind;
        private float _size;
        private Color _ink;
        private Image _plate, _glow, _icon, _ring, _ring2, _barBack, _bar, _mark, _mark2, _small;
        private float _phase;

        /// <summary>What it shows: a <see cref="PactConditionId"/> or an <see cref="Extra"/>.</summary>
        public int Kind => _kind;

        public static PactVisual Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, PactConditionId id, float size = 110f) =>
            Build(ui, parent, anchor, position, (int)id, PactArt.Ink(id), size);

        public static PactVisual Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, Extra extra, float size = 110f) =>
            Build(ui, parent, anchor, position, (int)extra, extra == Extra.Sigil ? PactArt.Blight : UiColors.Gold, size);

        private static PactVisual Build(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, int kind, Color ink, float size)
        {
            var rt = UiKit.Rect(parent, "PactVisual", anchor, position, new Vector2(size, size));
            var v = rt.gameObject.AddComponent<PactVisual>();
            v._kind = kind;
            v._ink = ink;
            v._size = size;
            v._phase = Random.value * 3f;
            v._glow = v.Piece(ui, rt, UiArt.Glow, 1.3f, ink.WithAlpha(0f));
            v._plate = v.Piece(ui, rt, UiArt.Disc, 1f, new Color(0.08f, 0.06f, 0.11f, 0.92f));
            v._ring2 = v.Piece(ui, rt, UiArt.RingThick, 0.6f, ink.WithAlpha(0f));
            v._ring = v.Piece(ui, rt, UiArt.RingThick, 0.6f, ink.WithAlpha(0f));
            v._barBack = v.Piece(ui, rt, UiArt.Pill, 0.1f, new Color(0, 0, 0, 0));
            v._bar = v.Piece(ui, rt, UiArt.Pill, 0.1f, ink.WithAlpha(0f));
            v._bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            v._icon = v.Piece(ui, rt, UiArt.Icon(IconFor(kind)), 0.5f, ink);
            v._mark = v.Piece(ui, rt, UiArt.Diamond, 0.16f, ink.WithAlpha(0f));
            v._mark2 = v.Piece(ui, rt, UiArt.Diamond, 0.16f, ink.WithAlpha(0f));
            v._small = v.Piece(ui, rt, UiArt.Icon(IconId.Coin), 0.2f, ink.WithAlpha(0f));
            v.Draw(0.6f);
            return v;
        }

        private static IconId IconFor(int kind)
        {
            switch (kind)
            {
                case (int)Extra.Sigil: return IconId.Blight;
                case (int)Extra.Bounty: return IconId.Vault;
                case (int)Extra.Trophy: return IconId.Feats;
                default: return PactArt.Icon((PactConditionId)kind);
            }
        }

        private Image Piece(UiContext ui, RectTransform parent, Sprite sprite, float scale, Color color)
        {
            var image = ui.Chrome.Sprite(parent, "Piece", sprite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_size * scale, _size * scale), color);
            image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            if (Motion.Reduced) return;
            Draw(Time.unscaledTime + _phase);
        }

        // ---------- Wax ----------

        private Image _cracks, _stamp;
        private float _burn;
        private Color _hot;

        /// <summary>How hot the seal is, 0 (cold wax) to 1 (tests read it).</summary>
        public float Burn => _burn;

        /// <summary>
        /// Turns the plate into a seal pressed in wax: grey and cold while the condition is not
        /// sworn, in the condition's colour once it is, with cracks that glow the more the hotter
        /// it burns. The picture keeps moving on it.
        /// </summary>
        public void Press(UiContext ui, Color wax, float burn)
        {
            var rt = (RectTransform)transform;
            if (_cracks == null)
            {
                _plate.sprite = WaxArt.Lump;
                Size(_plate, 1.22f, 1.22f);
                _plate.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (_kind * 47 % 21) - 10f);
                _cracks = Piece(ui, rt, WaxArt.Cracks, 1.22f, Color.clear);
                _cracks.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _kind * 77f);
                _cracks.transform.SetSiblingIndex(_plate.transform.GetSiblingIndex() + 1);
                // The stamp's own depth: the picture's shadow, down and to the right of it.
                _stamp = Piece(ui, rt, _icon.sprite, 0.5f, Color.black);
                _stamp.transform.SetSiblingIndex(_icon.transform.GetSiblingIndex());
            }

            _burn = Mathf.Clamp01(burn);
            bool lit = _burn > 0f;
            _plate.color = lit ? Color.Lerp(Color.Lerp(wax, Color.black, 0.42f), new Color(0.72f, 0.12f, 0.1f), 0.2f) : Color.Lerp(Palette.Hex(0x50465E), wax, 0.2f);
            _ink = lit ? Color.Lerp(wax, Color.white, 0.55f) : Color.Lerp(Palette.Hex(0x9A8FAA), wax, 0.35f);
            _hot = Color.Lerp(Palette.Hex(0xFFB24A), wax, 0.3f);
            Draw(Motion.Reduced ? 0.6f : Time.unscaledTime + _phase);
        }

        /// <summary>The heat runs through the cracks, never quite still.</summary>
        private void DrawWax(float time)
        {
            float flicker = 0.8f + 0.2f * Mathf.Sin(time * 2.3f) * Mathf.Sin(time * 3.7f + 1f);
            _cracks.color = _hot.WithAlpha(_burn <= 0f ? 0f : (0.35f + 0.65f * _burn) * flicker);
            _glow.color = _hot.WithAlpha(_burn * 0.55f * flicker);
            Size(_glow, 1.5f + _burn * 0.9f, 1.5f + _burn * 0.9f);
            var icon = _icon.rectTransform;
            var stamp = _stamp.rectTransform;
            stamp.anchoredPosition = icon.anchoredPosition + new Vector2(_size * 0.018f, -_size * 0.024f);
            stamp.sizeDelta = icon.sizeDelta;
            stamp.localScale = icon.localScale;
            stamp.localRotation = icon.localRotation;
            _stamp.color = new Color(0.05f, 0.02f, 0.05f, 0.6f * _icon.color.a);
        }

        private Vector2 At(float x, float y) => new Vector2(x * _size, y * _size);

        private void Size(Image image, float w, float h) => image.rectTransform.sizeDelta = new Vector2(w * _size, h * _size);

        private void Reset()
        {
            _glow.color = _ink.WithAlpha(0.12f);
            foreach (var piece in new[] { _ring, _ring2, _bar, _barBack, _mark, _mark2, _small }) piece.color = piece.color.WithAlpha(0f);
            _icon.color = _ink;
            _icon.rectTransform.anchoredPosition = Vector2.zero;
            _icon.rectTransform.localScale = Vector3.one;
            _icon.rectTransform.localRotation = Quaternion.identity;
            Size(_icon, 0.5f, 0.5f);
            _ring.rectTransform.localScale = Vector3.one;
            _ring2.rectTransform.localScale = Vector3.one;
            _ring.rectTransform.anchoredPosition = Vector2.zero;
        }

        /// <summary>A bar along the plate's foot, filled to <paramref name="fill"/> of <paramref name="width"/>.</summary>
        private void Bar(float fill, float width, Color color)
        {
            _barBack.color = new Color(0, 0, 0, 0.55f);
            _barBack.rectTransform.anchoredPosition = At(0f, -0.3f);
            Size(_barBack, width, 0.1f);
            _bar.color = color;
            _bar.rectTransform.anchoredPosition = At(-width * 0.5f, -0.3f);
            Size(_bar, Mathf.Max(0.06f, width * Mathf.Clamp01(fill)), 0.08f);
            _icon.rectTransform.anchoredPosition = At(0f, 0.08f);
            Size(_icon, 0.42f, 0.42f);
        }

        private void Draw(float time)
        {
            DrawPicture(time);
            if (_cracks != null) DrawWax(time);
        }

        private void DrawPicture(float time)
        {
            Reset();
            float t = time % 2f / 2f;
            float wave = 0.5f + 0.5f * Mathf.Sin(time * 3f);
            switch (_kind)
            {
                case (int)PactConditionId.WhettedFangs:
                    // The fang bites down; a red hit-mark flashes.
                    _icon.rectTransform.anchoredPosition = At(0f, Mathf.Lerp(0.14f, -0.02f, Bite(t)));
                    _mark.color = UiColors.Danger.WithAlpha(Bite(t));
                    _mark.rectTransform.anchoredPosition = At(0f, -0.28f);
                    break;
                case (int)PactConditionId.BloatedFlesh:
                    // An enemy's health bar grows past its old end.
                    Bar(1f, 0.36f + 0.24f * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.6f)), UiColors.Danger);
                    break;
                case (int)PactConditionId.BitterDraughts:
                    // A potion drains, and heals less as it does.
                    Bar(1f - Mathf.SmoothStep(0f, 1f, t), 0.6f, UiColors.Heal);
                    _icon.color = Color.Lerp(UiColors.Heal, _ink, t);
                    break;
                case (int)PactConditionId.WitheredHeir:
                    // The heir's health bar starts shorter.
                    Bar(1f, 0.6f - 0.22f * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.6f)), UiColors.Heal);
                    break;
                case (int)PactConditionId.GateToll:
                    // A coin slips away from the purse at the gate.
                    _small.color = UiColors.Gold.WithAlpha(1f - t);
                    _small.rectTransform.anchoredPosition = At(0.12f + 0.12f * t, -0.1f - 0.24f * t);
                    _icon.color = UiColors.Gold;
                    break;
                case (int)PactConditionId.QuickenedPulse:
                    // The beat comes faster.
                    float quick = time * 2.4f % 1f;
                    _ring.color = _ink.WithAlpha(1f - quick);
                    _ring.rectTransform.localScale = Vector3.one * (0.7f + quick * 0.6f);
                    break;
                case (int)PactConditionId.NarrowPath:
                    // The timing ring shrinks past where it used to close.
                    float close = Mathf.Min(1f, t * 1.5f);
                    _ring.color = _ink.WithAlpha(0.9f);
                    _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.55f, close);
                    _ring2.color = UiColors.Faint.WithAlpha(0.6f);
                    _ring2.rectTransform.localScale = Vector3.one * 0.8f;
                    _icon.color = _ink.WithAlpha(0.35f);
                    break;
                case (int)PactConditionId.ForkedTongues:
                    // Two rings close; one is a feint and breaks.
                    _ring.color = _ink.WithAlpha(0.9f);
                    _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.6f, Mathf.Min(1f, t * 2f));
                    _ring2.color = UiColors.Quirk.WithAlpha(t < 0.5f ? 0.8f : Mathf.Clamp01((1f - t) * 2f));
                    _ring2.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 0.75f, t);
                    _icon.color = _ink.WithAlpha(0.4f);
                    break;
                case (int)PactConditionId.VeiledDen:
                    // The ring fades halfway; a false one flickers beside it.
                    _ring.color = _ink.WithAlpha(t < 0.5f ? 0.9f : 0.9f * (1f - (t - 0.5f) * 2f));
                    _ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 0.6f, t);
                    _ring2.color = _ink.WithAlpha(0.35f * wave);
                    _ring2.rectTransform.localScale = Vector3.one * 0.95f;
                    _icon.color = _ink.WithAlpha(0.5f + 0.3f * wave);
                    break;
                case (int)PactConditionId.RustAndRot:
                    // The anvil rusts from gold to brown.
                    _icon.color = Color.Lerp(UiColors.Gold, Palette.Hex(0x8A4B2A), Mathf.SmoothStep(0f, 1f, t));
                    Bar(1f - 0.5f * Mathf.SmoothStep(0f, 1f, t), 0.6f, Palette.Hex(0xB0703A));
                    break;
                case (int)PactConditionId.StoneSkin:
                    // A GOOD blow glances off: the hit-mark comes out small.
                    float hit = Bite(t);
                    _mark.color = UiColors.Gold.WithAlpha(hit);
                    _mark.rectTransform.anchoredPosition = At(0.22f, 0.2f);
                    _mark.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 0.7f, hit);
                    _icon.rectTransform.localScale = Vector3.one * (1f - 0.06f * hit);
                    break;
                case (int)PactConditionId.GildedHost:
                    // An elite gains a second mark.
                    _mark.color = UiColors.Gold;
                    _mark.rectTransform.anchoredPosition = At(-0.14f, -0.3f);
                    _mark2.color = UiColors.Danger.WithAlpha(Mathf.Clamp01(t * 3f - 1f));
                    _mark2.rectTransform.anchoredPosition = At(0.14f, -0.3f);
                    _mark2.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, Mathf.Clamp01(t * 3f - 1f));
                    _icon.rectTransform.anchoredPosition = At(0f, 0.06f);
                    break;
                case (int)PactConditionId.BloodFury:
                    // Below half health, the foe flushes red and swells.
                    Bar(0.45f, 0.6f, UiColors.Danger);
                    _icon.color = Color.Lerp(_ink, UiColors.Danger, wave);
                    _icon.rectTransform.localScale = Vector3.one * (1f + 0.12f * wave);
                    _glow.color = UiColors.Danger.WithAlpha(0.15f + 0.25f * wave);
                    break;
                case (int)PactConditionId.SleepingRelics:
                    // The heirloom's gleam goes out.
                    _icon.color = Color.Lerp(UiColors.Gold, UiColors.Faint, Mathf.SmoothStep(0f, 1f, t));
                    _glow.color = UiColors.Gold.WithAlpha(0.3f * (1f - t));
                    break;
                case (int)PactConditionId.EndlessLitany:
                    // One more attack joins the chain.
                    _mark.color = _ink;
                    _mark.rectTransform.anchoredPosition = At(-0.2f, -0.3f);
                    _mark2.color = _ink.WithAlpha(Mathf.Clamp01(t * 3f - 1f));
                    _mark2.rectTransform.anchoredPosition = At(0.2f, -0.3f);
                    _small.color = _ink;
                    _small.sprite = UiArt.Diamond;
                    _small.rectTransform.anchoredPosition = At(0f, -0.3f);
                    Size(_small, 0.16f, 0.16f);
                    _icon.rectTransform.anchoredPosition = At(0f, 0.08f);
                    break;
                case (int)PactConditionId.WardensWrath:
                    // The crown gains a new point of light.
                    _mark.color = UiColors.Danger.WithAlpha(wave);
                    _mark.rectTransform.anchoredPosition = At(0f, 0.32f);
                    _glow.color = UiColors.Danger.WithAlpha(0.1f + 0.2f * wave);
                    break;
                case (int)PactConditionId.SealedGate:
                    // The lock snaps shut.
                    float snap = Bite(t);
                    _icon.rectTransform.anchoredPosition = At(0f, Mathf.Lerp(0.1f, 0f, snap));
                    _ring.color = _ink.WithAlpha(snap * 0.6f);
                    _ring.rectTransform.localScale = Vector3.one * (1f + snap * 0.3f);
                    break;
                case (int)PactConditionId.TaintedBlood:
                    // A dark drop falls into the veins.
                    _mark.color = UiColors.Burden.WithAlpha(1f - t);
                    _mark.rectTransform.anchoredPosition = At(0f, 0.36f - 0.5f * t);
                    break;
                case (int)PactConditionId.Hourglass:
                    // Sand runs; the bar of time empties.
                    Bar(1f - t, 0.6f, Palette.Hex(0xE8C46A));
                    _icon.rectTransform.localRotation = Quaternion.Euler(0, 0, t > 0.95f ? 180f * (t - 0.95f) / 0.05f : 0f);
                    break;
                case (int)PactConditionId.ColdHearth:
                    // The candle gutters out.
                    _icon.color = Color.Lerp(UiColors.Gold, UiColors.Faint, Mathf.SmoothStep(0f, 1f, t));
                    _glow.color = UiColors.Gold.WithAlpha(0.35f * (1f - t));
                    break;
                case (int)Extra.Bounty:
                    // A coin drops into the chest.
                    _small.color = UiColors.Gold.WithAlpha(t < 0.8f ? 1f : (1f - t) * 5f);
                    _small.rectTransform.anchoredPosition = At(0f, Mathf.Lerp(0.42f, 0.02f, Mathf.Min(1f, t * 1.4f)));
                    _icon.rectTransform.anchoredPosition = At(0f, -0.08f);
                    _glow.color = UiColors.Gold.WithAlpha(0.15f + 0.15f * wave);
                    break;
                case (int)Extra.Trophy:
                    // A shine crosses the trophy.
                    _icon.color = UiColors.Gold;
                    _mark.color = UiColors.Ivory.WithAlpha(Mathf.Sin(t * Mathf.PI));
                    _mark.rectTransform.anchoredPosition = At(Mathf.Lerp(-0.25f, 0.25f, t), Mathf.Lerp(-0.1f, 0.2f, t));
                    _glow.color = UiColors.Gold.WithAlpha(0.2f);
                    break;
                default:
                    // The Blight sigil: a slow turn and a breathing glow.
                    _icon.rectTransform.localRotation = Quaternion.Euler(0, 0, -time * 12f);
                    _icon.rectTransform.localScale = Vector3.one * 1.2f;
                    _glow.color = _ink.WithAlpha(0.15f + 0.25f * wave);
                    break;
            }
        }

        /// <summary>0 most of the loop, 1 for a short bite near its middle.</summary>
        private static float Bite(float t) => Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) * 6f);
    }
}
