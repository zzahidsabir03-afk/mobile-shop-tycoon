using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds a WebGL player of the ShopScene for hosting on GitHub Pages.
/// Usage (batchmode, same xvfb + /dev/shm rules as other Editor runs):
///   Unity -batchmode -projectPath ... -executeMethod WebGLBuild.Build -quit
/// Output: ~/workspace/mobile-shop-game/webgl-build/ (index.html + Build/ + TemplateData/)
/// </summary>
public static class WebGLBuild
{
    public static void Build()
    {
        // Scene is already built on disk (ShopScene.unity, fresh from the
        // last BuildShopScene run). Do NOT rebuild it here: a second Editor
        // pass wastes time and memory, and the WebGL player build is already
        // memory-heavy. If the scene file is stale, run BuildShopScene.Build
        // first, then this method.

        string outDir = Path.Combine(
            System.Environment.GetEnvironmentVariable("HOME"),
            "workspace/mobile-shop-game/webgl-build");

        if (Directory.Exists(outDir))
            Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);

        string[] scenes = { "Assets/Scenes/ShopScene.unity" };

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("WEBGL_BUILD_RESULT " + report.summary.result
            + " errors=" + report.summary.totalErrors
            + " warnings=" + report.summary.totalWarnings
            + " size=" + report.summary.totalSize
            + " path=" + outDir);
    }
}
