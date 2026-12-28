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
            // GALIOSDEN_WEB_OUT sends a trial build elsewhere, so the published one stays as it is.
            string elsewhere = System.Environment.GetEnvironmentVariable("GALIOSDEN_WEB_OUT");
            string output = string.IsNullOrEmpty(elsewhere)
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "play"))
                : Path.GetFullPath(elsewhere);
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
            string built = Commit() + " " + System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + "Z";
            File.WriteAllText(stamp, built);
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
            if (summary.result == BuildResult.Succeeded) OfflineCopy.Write(output, built);
            Debug.Log($"Galio's Den: WebGL build {summary.result}, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s -> {output}");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// Builds a macOS app for a download (<c>build/macos/Gabalio's Den.app</c> at the repository root):
        /// a window, 1280 by 800 to start, that can be resized or fill the screen. Unsigned. Batch mode:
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
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 800;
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
            // Read from .git first: the editor in batch mode may not find a git program on its PATH.
            string read = CommitFromGitFolder();
            if (read != null) return read;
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

        /// <summary>HEAD's short commit read straight from the repository's .git folder (a worktree's .git file too), or null.</summary>
        internal static string CommitFromGitFolder()
        {
            try
            {
                var dir = new DirectoryInfo(Application.dataPath);
                while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, ".git")) && !File.Exists(Path.Combine(dir.FullName, ".git"))) dir = dir.Parent;
                if (dir == null) return null;
                string git = Path.Combine(dir.FullName, ".git");
                string common = git;
                if (File.Exists(git))
                {
                    // A worktree: ".git" names its own folder, which names the shared one.
                    git = File.ReadAllText(git).Trim().Substring("gitdir:".Length).Trim();
                    string commonFile = Path.Combine(git, "commondir");
                    common = File.Exists(commonFile) ? Path.GetFullPath(Path.Combine(git, File.ReadAllText(commonFile).Trim())) : git;
                }

                string head = File.ReadAllText(Path.Combine(git, "HEAD")).Trim();
                string sha = head;
                if (head.StartsWith("ref:"))
                {
                    string name = head.Substring(4).Trim();
                    string loose = Path.Combine(common, name);
                    sha = null;
                    if (File.Exists(loose)) sha = File.ReadAllText(loose).Trim();
                    else if (File.Exists(Path.Combine(common, "packed-refs")))
                    {
                        foreach (var line in File.ReadAllLines(Path.Combine(common, "packed-refs")))
                        {
                            if (line.EndsWith(" " + name)) sha = line.Substring(0, line.IndexOf(' '));
                        }
                    }
                }

                return sha != null && sha.Length >= 7 ? sha.Substring(0, 7) : null;
            }
            catch (System.Exception)
            {
                return null;
            }
        }
    }
}
