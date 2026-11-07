using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the jam submission with one menu click, into Builds/WebGL.</summary>
public static class WebBuild
{
    const string OutputFolder = "Builds/WebGL";
    const string Scene = "Assets/Scenes/Battle.unity";
    const string ProductName = "Lucky Roll";
    const string Template = "PROJECT:LuckyRoll";
    const int ViewWidth = 1280;
    const int ViewHeight = 720;

    [MenuItem("Tools/Lucky Roll/Build WebGL")]
    public static void Build()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.WebGL.template = Template;
        PlayerSettings.defaultWebScreenWidth = ViewWidth;
        PlayerSettings.defaultWebScreenHeight = ViewHeight;

        // Gzip with the fallback runs on any host, with or without the right compression headers.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = OutputFolder,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        BuildSummary summary = report.summary;
        Debug.Log($"WEB BUILD {summary.result}: {summary.totalSize / (1024 * 1024)} MB in " +
            $"{summary.totalTime.TotalMinutes:0.0} minutes, {summary.totalErrors} errors");

        if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
