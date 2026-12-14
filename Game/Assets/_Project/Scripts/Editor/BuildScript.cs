using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>Batch: tools/unity.ps1 -Method Cinema.Editor.BuildScript.BuildWindows</summary>
    public static class BuildScript
    {
        private const string OutputPath = "Builds/Windows/CinemaSimulator.exe";

        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            Debug.Log($"[Cinema] Build {summary.result}: {summary.outputPath} " +
                      $"({summary.totalErrors} errors, {summary.totalSize / (1024 * 1024)} MB)");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
