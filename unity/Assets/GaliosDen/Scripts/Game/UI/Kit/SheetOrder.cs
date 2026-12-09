using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The order sheets stack in when more than one is open over the Hall.
    /// Every sheet comes to the front through <see cref="Front"/>, which puts
    /// it above the open sheets of its own layer and lower ones, but never
    /// above a sheet of a higher layer. So the house naming at first launch
    /// is always the top card, a lesson sits over the sheet it explains, and a
    /// sheet opened later cannot slide over either of them.
    /// </summary>
    public static class SheetOrder
    {
        /// <summary>Layers from the bottom up.</summary>
        public enum Layer
        {
            /// <summary>Ordinary sheets: Today, the pact, settings, an item, a match, the chronicle.</summary>
            Sheet = 0,

            /// <summary>A shrine pull or a pack opening, over the Armory and its sheets.</summary>
            Reveal = 1,

            /// <summary>A lesson card, over the sheet it explains.</summary>
            Lesson = 2,

            /// <summary>The house naming sheet: the first thing a new player answers, never under anything.</summary>
            FirstLaunch = 3,
        }

        private sealed class Tag : MonoBehaviour
        {
            public Layer Layer;
        }

        /// <summary>Brings <paramref name="root"/> to the front of its layer.</summary>
        public static void Front(Transform root, Layer layer)
        {
            if (root == null) return;
            var tag = root.GetComponent<Tag>();
            if (tag == null) tag = root.gameObject.AddComponent<Tag>();
            tag.Layer = layer;
            var parent = root.parent;
            root.SetAsLastSibling();
            if (parent == null) return;

            // Step down under every sibling of a higher layer.
            int index = parent.childCount - 1;
            for (int i = parent.childCount - 2; i >= 0; i--)
            {
                var other = parent.GetChild(i).GetComponent<Tag>();
                if (other != null && other.Layer > layer) index = i;
            }

            root.SetSiblingIndex(index);
        }

        /// <summary>The layer <paramref name="root"/> was last brought forward in; <see cref="Layer.Sheet"/> when never.</summary>
        public static Layer LayerOf(Transform root)
        {
            var tag = root != null ? root.GetComponent<Tag>() : null;
            return tag != null ? tag.Layer : Layer.Sheet;
        }

        /// <summary>True while a sheet of a layer above <paramref name="layer"/> is open beside <paramref name="root"/>.</summary>
        public static bool Covered(Transform root, Layer layer)
        {
            var parent = root != null ? root.parent : null;
            if (parent == null) return false;
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child == root || !child.gameObject.activeSelf) continue;
                var other = child.GetComponent<Tag>();
                if (other != null && other.Layer > layer) return true;
            }

            return false;
        }
    }
}
