using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Small notes that are kept the moment they are written, also while the
    /// page is being closed. The browser build's save goes to IndexedDB, which
    /// writes a little later: a tab closed right after may lose the last line.
    /// localStorage does not wait. The cloud save writes down here what it is
    /// about to send, or a player with one device would be told of another.
    /// Off the web the save's own store does not wait either, and this does
    /// nothing.
    /// </summary>
    public static class PageNotes
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string GaliosDen_ReadNote(string key);
        [DllImport("__Internal")] private static extern void GaliosDen_WriteNote(string key, string text);
#endif

        /// <summary>Test hook: stands in for the page's notes.</summary>
        public static Dictionary<string, string> PageOverride { get; set; }

        /// <summary>The note under <paramref name="key"/>; empty when there is none or the page keeps none (a private window).</summary>
        public static string Read(string key)
        {
            if (PageOverride != null) return PageOverride.TryGetValue(key, out var text) ? text : string.Empty;
#if UNITY_WEBGL && !UNITY_EDITOR
            return GaliosDen_ReadNote(key) ?? string.Empty;
#else
            return string.Empty;
#endif
        }

        /// <summary>Keeps <paramref name="text"/>; an empty one takes the note away.</summary>
        public static void Write(string key, string text)
        {
            if (PageOverride != null)
            {
                if (string.IsNullOrEmpty(text)) PageOverride.Remove(key);
                else PageOverride[key] = text;
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_WriteNote(key, text ?? string.Empty);
#endif
        }
    }
}
