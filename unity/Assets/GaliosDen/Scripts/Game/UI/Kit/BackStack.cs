using System;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The sheets that Escape (a desktop key) and Android's back button close.
    /// Every sheet, card and overlay that can be closed registers here once,
    /// with how to tell it is open and how to close it. A press closes only
    /// the sheet drawn on top (the last in draw order among the open ones),
    /// never the one under it. A sheet that must not be left (the first house
    /// naming, a card still being read) still takes the press and ignores it,
    /// so nothing under it moves. The director asks first; only when no sheet
    /// is open does the key pause a fight, or leave the app on Android.
    /// </summary>
    public static class BackStack
    {
        private sealed class Entry
        {
            public Transform Root;
            public Func<bool> Open;
            public Action Close;
        }

        private static readonly List<Entry> Entries = new List<Entry>();

        /// <summary>
        /// Registers a sheet: <paramref name="root"/> is what it shows (its draw
        /// order decides which sheet is on top), <paramref name="open"/> says it
        /// is up, and <paramref name="close"/> closes it as a tap on its X would
        /// (or does nothing, when the sheet cannot be left yet).
        /// </summary>
        public static void Register(Transform root, Func<bool> open, Action close)
        {
            if (root == null || open == null || close == null) return;
            Entries.Add(new Entry { Root = root, Open = open, Close = close });
        }

        /// <summary>True while any registered sheet is up.</summary>
        public static bool AnyOpen => Top() != null;

        /// <summary>The name of the sheet on top, or null (tests and the playtest bridge).</summary>
        public static string TopName => Top()?.Root.name;

        /// <summary>The sheet on top, or null: the keys' tabs and lists stay inside it.</summary>
        public static Transform TopRoot => Top()?.Root;

        /// <summary>Closes the sheet on top. False when no sheet was open, so the press is the caller's.</summary>
        public static bool CloseTop()
        {
            var top = Top();
            if (top == null) return false;
            top.Close();
            return true;
        }

        private static Entry Top()
        {
            Entry best = null;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                var entry = Entries[i];
                if (entry.Root == null)
                {
                    Entries.RemoveAt(i);
                    continue;
                }

                if (!entry.Root.gameObject.activeInHierarchy) continue;
                bool open;
                try
                {
                    open = entry.Open();
                }
                catch (MissingReferenceException)
                {
                    open = false;
                }

                if (!open) continue;
                if (best == null || DrawnLater(entry.Root, best.Root)) best = entry;
            }

            return best;
        }

        /// <summary>
        /// Draw order: the root canvas's sorting order first, then the sibling
        /// index of every parent from the canvas down. Later in that order is
        /// drawn later, so on top. Asked every frame while keys walk a menu, so
        /// it makes nothing new.
        /// </summary>
        private static bool DrawnLater(Transform a, Transform b)
        {
            int orderA = Order(a), orderB = Order(b);
            if (orderA != orderB) return orderA > orderB;
            int depthA = Depth(a), depthB = Depth(b);
            bool deeper = depthA > depthB;
            for (; depthA > depthB; depthA--) a = a.parent;
            for (; depthB > depthA; depthB--) b = b.parent;
            if (a == b) return deeper; // one lies inside the other
            while (a.parent != b.parent)
            {
                a = a.parent;
                b = b.parent;
            }

            return a.GetSiblingIndex() > b.GetSiblingIndex();
        }

        private static int Order(Transform t)
        {
            var canvas = t.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas.sortingOrder : 0;
        }

        private static int Depth(Transform t)
        {
            int depth = 0;
            for (var at = t.parent; at != null; at = at.parent) depth++;
            return depth;
        }
    }
}
