using System.IO;
using System.Linq;
using GaliosDen.Game.Audio;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Keeps StreamingAssets/Music/tracks.txt in step with the mp3 files beside
    /// it (one track a line: its name, a tab, its length in seconds), when the editor loads and before every
    /// build, so dropping a file in the folder is all it takes to add a track.
    /// </summary>
    [InitializeOnLoad]
    public sealed class MusicIndex : IPreprocessBuildWithReport
    {
        private const string Folder = "Assets/StreamingAssets/Music";

        static MusicIndex() => Write();

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => Write();

        [MenuItem("Galio's Den/Refresh Music Index")]
        public static void Write()
        {
            if (!Directory.Exists(Folder)) return;
            var files = Directory.GetFiles(Folder, "*.mp3").OrderBy(f => Path.GetFileNameWithoutExtension(f)).ToArray();
            var names = files.Select(Path.GetFileNameWithoutExtension).ToArray();
            string path = Folder + "/tracks.txt";
            string old = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            Write(path, old, Lines(files, old));
            Debug.Log("Music index: " + string.Join(", ", names));
        }

        /// <summary>
        /// One line a track: key, tab, title, tab, length in seconds. The
        /// titles written in the old file are kept (the owner renames a track
        /// by editing its line); a new track's title is left empty and the game
        /// makes one from the file's name. The length is counted from the mp3:
        /// the game needs it before the browser can tell it (see MusicPlayer.TickOnce).
        /// </summary>
        public static string Lines(string[] files, string old)
        {
            var titles = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var line in old.Split('\n'))
            {
                var parts = line.TrimEnd('\r').Split('\t');
                if (parts.Length == 3 && parts[1].Trim().Length > 0) titles[parts[0].Trim()] = parts[1].Trim();
            }

            var lines = files.Select(f =>
            {
                string key = Path.GetFileNameWithoutExtension(f);
                titles.TryGetValue(key, out var title);
                return key + "\t" + (title ?? string.Empty) + "\t"
                    + Mp3Length.Seconds(File.ReadAllBytes(f)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            });
            return "# key<TAB>title<TAB>seconds. Rename a track by editing its title; the editor keeps titles and counts the lengths.\n"
                + string.Join("\n", lines) + "\n";
        }

        private static void Write(string path, string old, string text)
        {
            if (old == text) return;
            File.WriteAllText(path, text);
        }
    }
}
