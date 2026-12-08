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

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"Galio's Den: WebGL build {summary.result}, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s -> {output}");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
