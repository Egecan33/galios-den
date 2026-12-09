using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Keeps StreamingAssets/Music/tracks.txt in step with the mp3 files beside
    /// it (one track name a line), when the editor loads and before every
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
            var names = Directory.GetFiles(Folder, "*.mp3").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();
            string text = string.Join("\n", names) + "\n";
            string path = Folder + "/tracks.txt";
            if (File.Exists(path) && File.ReadAllText(path) == text) return;
            File.WriteAllText(path, text);
            Debug.Log("Music index: " + string.Join(", ", names));
        }
    }
}
