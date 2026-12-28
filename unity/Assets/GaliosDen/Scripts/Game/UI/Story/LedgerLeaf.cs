using GaliosDen.Core.Story;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>A page of the ledger as a picture: the torn leaf and the drawing on it. Still, on a tile and on the sheet.</summary>
    public sealed class LedgerLeaf : MonoBehaviour
    {
        public int Number { get; private set; }

        public static LedgerLeaf Create(UiContext ui, RectTransform parent, float size, int number)
        {
            var centre = new Vector2(0.5f, 0.5f);
            var root = UiKit.Rect(parent, "Ledger", centre, Vector2.zero, new Vector2(size, size));
            var leaf = root.gameObject.AddComponent<LedgerLeaf>();
            leaf.Number = number;
            // Every page came loose its own way.
            root.localRotation = Quaternion.Euler(0f, 0f, ((number * 7) % 5 - 2) * 1.5f);
            var paper = new Vector2(size * LedgerArt.LeafAspect, size);
            ui.Chrome.Sprite(root, "Shade", LedgerArt.Leaf, centre, new Vector2(size * 0.018f, -size * 0.026f), paper, new Color(0f, 0f, 0f, 0.45f));
            ui.Chrome.Sprite(root, "Paper", LedgerArt.Leaf, centre, Vector2.zero, paper, Color.white);
            ui.Chrome.Sprite(root, "Drawing", LedgerArt.Sketch(number), centre, new Vector2(size * 0.02f, 0f), new Vector2(size * 0.62f, size * 0.62f), LedgerArt.InkOf(number));
            return leaf;
        }

        /// <summary>The Codex picture of a page: its own drawing, sealed as a lock until it is found.</summary>
        public static CodexPicture PictureOf(LedgerPage page)
        {
            int number = page.Number;
            return CodexPicture.Demo(page.Key, IconId.Scroll, UiColors.Gold, (ui, parent, size) => Create(ui, parent, size, number));
        }
    }
}
