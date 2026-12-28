using GaliosDen.Core.Combat;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Where the keys' or the pad's finger is: a crosshair over a Weak Spot,
    /// or a ring on the thing that would be tapped now, with the number that
    /// taps each one directly on a keyboard. Drawn only while keys or a pad
    /// are in use, so a finger or a mouse never sees it.
    /// </summary>
    public sealed class KeyCursor : MonoBehaviour
    {
        private const int Most = 6;
        private const float Reach = 44f;

        private GestureInput _gestures;
        private RectTransform _cross;
        private ArcGraphic _crossRing;
        private readonly Image[] _hairs = new Image[4];
        private readonly Image[] _hairEdges = new Image[4];
        private ArcGraphic _ringEdge;
        private ArcGraphic _ring;
        private readonly RectTransform[] _numbers = new RectTransform[Most];
        private readonly Image[] _plates = new Image[Most];
        private readonly TextMeshProUGUI[] _digits = new TextMeshProUGUI[Most];
        private Vector2 _behind;
        private int _shown = -1;

        public static KeyCursor Create(UiKit ui, RectTransform parent, GestureInput gestures)
        {
            var root = Draw.Group(parent, "Key Cursor");
            var cursor = root.gameObject.AddComponent<KeyCursor>();
            cursor._gestures = gestures;
            cursor._cross = Draw.Group(root, "Crosshair");
            cursor._crossRing = Draw.Arc(cursor._cross, "Ring", Reach, 8f, Color.white);
            cursor._crossRing.Halo = 8f;
            for (int i = 0; i < 4; i++)
            {
                var way = i == 0 ? Vector2.up : i == 1 ? Vector2.right : i == 2 ? Vector2.down : Vector2.left;
                var size = i % 2 == 0 ? new Vector2(8f, 40f) : new Vector2(40f, 8f);
                cursor._hairEdges[i] = Draw.Image(cursor._cross, "HairEdge" + i, null, new Color(0.05f, 0.02f, 0.08f, 0.8f), way * (Reach + 12f), size + new Vector2(6f, 6f));
                cursor._hairs[i] = Draw.Image(cursor._cross, "Hair" + i, null, Color.white, way * (Reach + 12f), size);
            }

            cursor._ringEdge = Draw.Arc(root, "PickEdge", 90f, 20f, Color.white);
            cursor._ring = Draw.Arc(root, "Pick", 90f, 10f, Color.white);
            for (int i = 0; i < Most; i++)
            {
                cursor._numbers[i] = Draw.Group(root, "Number" + (i + 1));
                cursor._plates[i] = Draw.Sliced(cursor._numbers[i], "Plate", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(56f, 56f));
                cursor._plates[i].pixelsPerUnitMultiplier = 2f;
                cursor._digits[i] = Draw.Text(ui, cursor._numbers[i], "Digit", (i + 1).ToString(), 36f, Color.white, Vector2.zero, new Vector2(56f, 56f));
                TextPipe.Keep(cursor._digits[i]);
            }

            cursor.Hide();
            return cursor;
        }

        /// <summary>Called by the presenter each frame of a challenge, after the views have moved what they draw.</summary>
        public void Tick(ChallengeTheme theme, bool reducedMotion, float dt)
        {
            bool on = Controls.ByKeys && _gestures.Listening;
            bool cross = on && _gestures.KeyCursor(out _);
            int spot = on ? _gestures.KeySpot : -1;
            Draw.Show(_cross, cross);
            Draw.Show(_ring, spot >= 0);
            Draw.Show(_ringEdge, spot >= 0);
            if (cross)
            {
                _gestures.KeyCursor(out var at);
                _cross.anchoredPosition = at;
                bool over = _gestures.Targets.KeyCursorOver(at);
                _crossRing.color = over ? theme.Gold : theme.Ivory;
                for (int i = 0; i < 4; i++) _hairs[i].color = over ? theme.Gold : theme.Ivory;
            }

            if (spot < 0)
            {
                _shown = -1;
                Numbers(0);
                return;
            }

            var targets = _gestures.Targets;
            var to = targets.KeySpot(spot);
            // The ring glides to its new place; the tap goes to the new place at once.
            // Only the step from one to the next glides: when the camera moves the holes, the ring moves with its own.
            if (_shown < 0 || reducedMotion) _behind = Vector2.zero;
            else if (_shown != spot && _shown < targets.KeySpots) _behind += targets.KeySpot(_shown) - to;
            _behind *= Mathf.Exp(-dt * 30f);
            _shown = spot;
            float radius = targets.KeySpotRadius + 14f + (reducedMotion ? 0f : 4f * Mathf.Sin(Time.unscaledTime * 7f));
            _ringEdge.Radius = _ring.Radius = radius;
            _ringEdge.color = new Color(0.05f, 0.02f, 0.08f, 0.7f);
            _ring.color = theme.GoldPale;
            _ringEdge.rectTransform.anchoredPosition = _ring.rectTransform.anchoredPosition = to + _behind;
            Numbers(Controls.Last == ControlDevice.Keyboard ? Mathf.Min(Most, targets.KeySpots) : 0);
            for (int i = 0; i < Most && i < targets.KeySpots; i++)
            {
                if (!_numbers[i].gameObject.activeSelf) break;
                _numbers[i].anchoredPosition = targets.KeySpot(i) + new Vector2(0f, -targets.KeySpotRadius - 18f);
                _digits[i].color = i == spot ? theme.GoldPale : theme.Ivory;
            }
        }

        public void Hide()
        {
            Draw.Show(_cross, false);
            Draw.Show(_ring, false);
            Draw.Show(_ringEdge, false);
            Numbers(0);
            _shown = -1;
        }

        private void Numbers(int count)
        {
            for (int i = 0; i < Most; i++)
                if (_numbers[i].gameObject.activeSelf != i < count) _numbers[i].gameObject.SetActive(i < count);
        }
    }
}
