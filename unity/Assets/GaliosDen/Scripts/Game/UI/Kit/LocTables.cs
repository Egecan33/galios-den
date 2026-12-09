using GaliosDen.Core.Locale;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Loads the language tables (Resources/Loc/&lt;code&gt;.txt, gettext PO
    /// files) into <see cref="Loc"/>. English needs none: it is the source.
    /// </summary>
    public static class LocTables
    {
        private static bool _loaded;

        /// <summary>Loads every offered language's table once.</summary>
        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            foreach (string code in Loc.Offered)
            {
                if (code == Languages.English) continue;
                var asset = Resources.Load<TextAsset>("Loc/" + code);
                if (asset == null)
                {
                    Debug.LogWarning("No language table for " + code);
                    continue;
                }

                Loc.Register(LocTable.Parse(code, asset.text));
                Resources.UnloadAsset(asset);
            }

            // A test run can read every screen in one language: GALIOSDEN_LANG=tr.
            string pinned = System.Environment.GetEnvironmentVariable("GALIOSDEN_LANG");
            if (Loc.IsOffered(pinned)) Loc.Pin(pinned);
        }

        /// <summary>The language the text shows in for a saved choice: the choice when offered, else English.</summary>
        public static string TextLanguage(string saved) => Loc.IsOffered(saved) ? Languages.Normalize(saved) : Languages.English;
    }
}
