#pragma warning disable S3903
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebBuild
{
    private static readonly bool Test = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-exaltedsanctumTest") >= 0;
    private static readonly string Output = Test ? "BuildWebTest" : "BuildWeb";
    private const string Stage = "BuildWebStage";
    private const string Source = "Assets/StreamingAssets";

    [MenuItem("Exalted Sanctum/Build web player")]
    public static void Build()
    {
        if (!File.Exists("Assets/Scenes/Main.unity")) { Debug.LogError("Assets/Scenes/Main.unity is missing: make a Windows build once first"); EditorApplication.Exit(1); return; }
        PlayerSettings.companyName = "Exalted Sanctum";
        PlayerSettings.productName = "Exalted Sanctum";
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.WebGL.template = "PROJECT:ExaltedSanctum";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Master);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSpeed);
        Debug.Log("Web build: IL2CPP " + PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL) + ", " + PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.WebGL));

        if (Directory.Exists(Stage)) Directory.Delete(Stage, true);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = Stage,
            target = BuildTarget.WebGL,
            extraScriptingDefines = Test ? new[] { "EXALTEDSANCTUM_TEST" } : null,
            options = BuildOptions.None
        });
        bool ok = report.summary.result == BuildResult.Succeeded;
        if (ok) ok = PackStreamingAssets(Path.Combine(Stage, "StreamingAssets"));
        if (ok)
        {
            if (Directory.Exists(Output)) Directory.Delete(Output, true);
            Directory.Move(Stage, Output);
        }
        Debug.Log("Build result: " + (ok ? report.summary.result.ToString() : "Failed") + ", size " + (report.summary.totalSize / 1024 / 1024) + " MB, errors " + report.summary.totalErrors);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static bool PackStreamingAssets(string streaming)
    {
        var entries = new List<KeyValuePair<string, byte[]>>();
        long packed = 0;
        foreach (var full in Directory.GetFiles(Source, "*", SearchOption.AllDirectories))
        {
            if (full.EndsWith(".meta")) continue;
            var rel = full.Substring(Source.Length + 1).Replace('\\', '/');
            bool audio = rel.StartsWith("Audio/") && !rel.EndsWith(".txt");
            byte[] bytes = audio ? null : File.ReadAllBytes(full);
            if (bytes != null) packed += bytes.Length;
            entries.Add(new KeyValuePair<string, byte[]>(rel, bytes));
        }
        foreach (var e in entries)
        {
            var copy = Path.Combine(streaming, e.Key);
            if (e.Value != null && File.Exists(copy)) File.Delete(copy);
        }
        foreach (var dir in Directory.GetDirectories(streaming, "*", SearchOption.AllDirectories))
            if (Directory.Exists(dir) && Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length == 0) Directory.Delete(dir, true);
        var archive = Path.Combine(streaming, ExaltedSanctum.Game.WebArchive.FileName);
        using (var file = File.Create(archive))
        using (var gzip = new GZipStream(file, System.IO.Compression.CompressionLevel.Optimal))
            ExaltedSanctum.Game.WebArchive.Write(gzip, entries);
        Debug.Log("Web build: " + entries.Count + " files in " + archive + " (" + packed / 1024 / 1024 + " MB, " + new FileInfo(archive).Length / 1024 / 1024 + " MB gzip), the audio loose");
        return true;
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
