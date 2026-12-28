using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The finished meshes of the last enemies built, by the enemy's id. Merging a figure's shapes and painting
    /// them is the long part of building it, and the same skeleton walks in again and again: the second one wears
    /// the meshes made for the first. Entries nobody wears go, the longest unused first, when there are more
    /// than <see cref="Most"/>.
    /// </summary>
    internal static class FigureCache
    {
        public const int Most = 14;

        internal sealed class Entry
        {
            public string Name;
            public Mesh[] Meshes;
            public int Worn;
            public int Turn;
        }

        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();
        private static int _turn;

        /// <summary>Figures kept.</summary>
        public static int Count => Entries.Count;

        /// <summary>
        /// The enemy being built, or null for a figure that is its own every time (an heir's shade, a mirror) or
        /// repaints itself (Galio). Set round the build by <see cref="CastBuilder.Enemy"/>.
        /// </summary>
        public static string Building { get; set; }

        /// <summary>The kept meshes of <paramref name="name"/> when there are exactly <paramref name="parts"/> of them.</summary>
        public static Entry Find(string name, int parts)
        {
            if (name == null || !Entries.TryGetValue(name, out var entry)) return null;
            bool whole = entry.Meshes.Length == parts;
            foreach (var mesh in entry.Meshes) whole &= mesh != null;
            if (whole)
            {
                entry.Turn = ++_turn;
                return entry;
            }

            Entries.Remove(name);
            if (entry.Worn <= 0) Drop(entry);
            return null;
        }

        /// <summary>Takes the meshes of freshly built parts over from their owners, for the next figure of that name.</summary>
        public static void Keep(string name, List<Renderer> parts)
        {
            if (name == null || Entries.ContainsKey(name)) return;
            var entry = new Entry { Name = name, Meshes = new Mesh[parts.Count], Turn = ++_turn };
            for (int i = 0; i < parts.Count; i++)
            {
                entry.Meshes[i] = parts[i].GetComponent<MeshFilter>().sharedMesh;
                // The part's own keeper would destroy the mesh with the part.
                var owner = parts[i].GetComponent<OwnedMesh>();
                if (owner != null) owner.Mesh = null;
                parts[i].gameObject.AddComponent<SharedFigure>().Wear(entry);
            }

            Entries[name] = entry;
            Trim();
        }

        public static void Release(Entry entry)
        {
            entry.Worn--;
            if (entry.Worn > 0) return;
            // Many kinds worn at once go over the limit; it is kept again as they leave, not only when a new kind comes.
            if (Entries.TryGetValue(entry.Name, out var kept) && kept == entry) Trim();
            else Drop(entry);
        }

        private static void Trim()
        {
            while (Entries.Count > Most)
            {
                Entry oldest = null;
                foreach (var entry in Entries.Values)
                {
                    if (entry.Worn <= 0 && (oldest == null || entry.Turn < oldest.Turn)) oldest = entry;
                }

                if (oldest == null) return;
                Entries.Remove(oldest.Name);
                Drop(oldest);
            }
        }

        private static void Drop(Entry entry)
        {
            foreach (var mesh in entry.Meshes)
            {
                if (mesh == null) continue;
                if (Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
            }
        }
    }

    /// <summary>On a part that wears a mesh of <see cref="FigureCache"/>: gives it back when the part goes.</summary>
    internal sealed class SharedFigure : MonoBehaviour
    {
        private FigureCache.Entry _entry;

        public void Wear(FigureCache.Entry entry)
        {
            _entry = entry;
            entry.Worn++;
        }

        private void OnDestroy()
        {
            if (_entry != null) FigureCache.Release(_entry);
            _entry = null;
        }
    }
}
