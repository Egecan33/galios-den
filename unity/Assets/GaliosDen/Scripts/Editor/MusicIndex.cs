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
            // Each name with its length in seconds: the game needs it before the browser can tell it (see MusicPlayer.TickOnce).
            var lines = files.Select(f => Path.GetFileNameWithoutExtension(f) + "\t"
                + Mp3Length.Seconds(File.ReadAllBytes(f)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            string text = string.Join("\n", lines) + "\n";
            string path = Folder + "/tracks.txt";
            if (File.Exists(path) && File.ReadAllText(path) == text) return;
            File.WriteAllText(path, text);
            Debug.Log("Music index: " + string.Join(", ", names));
        }
    }
}
