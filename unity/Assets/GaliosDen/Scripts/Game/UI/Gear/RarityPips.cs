using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A row of small diamonds that counts an item's rarity: one for Common, five
    /// for Legendary. It says the rarity again without its colour, on every card.
    /// </summary>
    public sealed class RarityPips
    {
        private readonly Image[] _pips = new Image[GearRarities.Count];
        private readonly Image[] _backs = new Image[GearRarities.Count];
        private readonly RectTransform _root;
        private readonly float _pitch;

        private RarityPips(RectTransform root, float pitch)
        {
            _root = root;
            _pitch = pitch;
        }

        /// <summary>How many diamonds are lit (0 while hidden).</summary>
        public int Lit { get; private set; }

        public static RarityPips Create(Chrome chrome, RectTransform parent, Vector2 anchor, Vector2 position, float size)
        {
            float pitch = size * 1.12f;
            var root = UiKit.Rect(parent, "Pips", anchor, position, new Vector2(pitch * GearRarities.Count, size));
            var row = new RarityPips(root, pitch);
            var centre = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < row._pips.Length; i++)
            {
                row._backs[i] = chrome.Sprite(root, "Back" + i, UiArt.Diamond, centre, Vector2.zero, new Vector2(size * 1.4f, size * 1.4f), new Color(0.04f, 0.03f, 0.07f, 0.9f));
            }

            for (int i = 0; i < row._pips.Length; i++)
            {
                row._pips[i] = chrome.Sprite(root, "Pip" + i, UiArt.Diamond, centre, Vector2.zero, new Vector2(size, size), Color.white);
            }

            row.Hide();
            return row;
        }

        public void Show(GearRarity rarity, bool dim = false)
        {
            Lit = (int)rarity + 1;
            _root.gameObject.SetActive(true);
            var colour = Color.Lerp(GearUi.RarityColor(rarity), dim ? Color.black : Color.white, dim ? 0.35f : 0.3f);
            for (int i = 0; i < _pips.Length; i++)
            {
                bool on = i < Lit;
                var at = new Vector2((i - (Lit - 1) * 0.5f) * _pitch, 0f);
                _pips[i].enabled = on;
                _backs[i].enabled = on;
                _pips[i].rectTransform.anchoredPosition = at;
                _backs[i].rectTransform.anchoredPosition = at;
                _pips[i].color = colour;
            }
        }

        public void Hide()
        {
            Lit = 0;
            _root.gameObject.SetActive(false);
        }
    }
}
