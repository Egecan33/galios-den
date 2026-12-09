using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Builds the WebGL player into <c>docs/play</c> at the repository root,
    /// which GitHub Pages can serve. Batch mode:
    /// <c>-executeMethod GaliosDen.Editor.BuildScript.BuildWebGL</c>.
    /// </summary>
    public static class BuildScript
    {
        [MenuItem("Galio's Den/Build WebGL")]
        public static void BuildWebGL()
        {
            ProjectSetup.Run();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "play"));
            if (Directory.Exists(output)) Directory.Delete(output, true);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                locationPathName = output,
                options = BuildOptions.None,
            };

            // The ?gfx=info line names the build: its commit and time, in a file that lives only for the build.
            string stamp = Path.Combine(Application.dataPath, "GaliosDen", "Resources", "BuildStamp.txt");
            File.WriteAllText(stamp, Commit() + " " + System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + "Z");
            AssetDatabase.ImportAsset("Assets/GaliosDen/Resources/BuildStamp.txt");
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                AssetDatabase.DeleteAsset("Assets/GaliosDen/Resources/BuildStamp.txt");
            }

            var summary = report.summary;
            Debug.Log($"Galio's Den: WebGL build {summary.result}, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s -> {output}");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// Builds a macOS app for a download (<c>build/macos/Gabalio's Den.app</c> at the repository root):
        /// a portrait window, 540 by 960 to start, that can be resized. Unsigned. Batch mode:
        /// <c>-buildTarget OSXUniversal -executeMethod GaliosDen.Editor.BuildScript.BuildMacOS</c>.
        /// </summary>
        [MenuItem("Galio's Den/Build macOS")]
        public static void BuildMacOS()
        {
            ProjectSetup.Run();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "build", "macos"));
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.visibleInBackground = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.macRetinaSupport = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.egecanaktan.gabaliosden");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                locationPathName = Path.Combine(folder, "Gabalio's Den.app"),
                options = BuildOptions.None,
            };

            var summary = BuildPipeline.BuildPlayer(options).summary;
            Debug.Log($"Galio's Den: macOS build {summary.result}, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s -> {folder}");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>The repository's short commit, or "unknown" without git.</summary>
        private static string Commit()
        {
            try
            {
                var start = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
                {
                    WorkingDirectory = Application.dataPath, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true,
                };
                using (var git = System.Diagnostics.Process.Start(start))
                {
                    string commit = git.StandardOutput.ReadToEnd().Trim();
                    git.WaitForExit(5000);
                    return commit.Length > 0 ? commit : "unknown";
                }
            }
            catch (System.Exception)
            {
                return "unknown";
            }
        }
    }
}
