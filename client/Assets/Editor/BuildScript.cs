#pragma warning disable S3903
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    private static string OutputExe { get { var o = System.Environment.GetEnvironmentVariable("EXALTEDSANCTUM_OUT"); return string.IsNullOrEmpty(o) ? "BuildNew/ExaltedSanctum.exe" : o; } }

    private static bool Arg(string name) { return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), name) >= 0; }

    [MenuItem("Exalted Sanctum/Build Windows player")]
    public static void BuildWindows()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists("Assets/Scenes/Main.unity"))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        }

        PlayerSettings.companyName = "Exalted Sanctum";
        PlayerSettings.productName = "Exalted Sanctum";
        PlayerSettings.defaultScreenWidth = 2560;
        PlayerSettings.defaultScreenHeight = 1600;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        ApplyBranding();

        bool deploy = Arg("-exaltedsanctumDeploy");
        var defines = new List<string>();
        if (Arg("-exaltedsanctumTest")) defines.Add("EXALTEDSANCTUM_TEST");
        if (deploy) defines.Add("EXALTEDSANCTUM_DEPLOY");
        string packs = Path.GetFullPath("Temp/DeployPacks");
        var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
        BuildReport report;
        try
        {
            if (deploy)
            {
                if (!BuildPacks(packs)) { EditorApplication.Exit(1); return; }
                if (Il2CppInstalled())
                {
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
                    PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Standalone, Il2CppCompilerConfiguration.Master);
                    PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Standalone, Il2CppCodeGeneration.OptimizeSpeed);
                }
                else Debug.LogWarning("Deploy build: Unity's Windows IL2CPP module is not installed, so the code stays Mono (Assembly-CSharp.dll can be decompiled). "
                    + "Unity Hub, Installs, 6000.6.12f1, Add modules: Windows Build Support (IL2CPP).");
                Debug.Log("Deploy build: scripting backend " + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) + ", IL2CPP "
                    + PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.Standalone) + ", " + PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.Standalone));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputExe));
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = OutputExe,
                target = BuildTarget.StandaloneWindows64,
                options = (Arg("-exaltedsanctumDev") ? BuildOptions.Development : BuildOptions.None)
                    | (Arg("-exaltedsanctumScriptsOnly") ? BuildOptions.BuildScriptsOnly : BuildOptions.None),
                extraScriptingDefines = defines.ToArray()
            });
            if (deploy && report.summary.result == BuildResult.Succeeded) FinishDeploy(packs);
        }
        finally
        {
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != backend) PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend);
        }

        Debug.Log("Build result: " + report.summary.result + ", size " + (report.summary.totalSize / 1024 / 1024) + " MB, errors " + report.summary.totalErrors);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    private static void ApplyBranding()
    {
        const string iconPath = "Assets/Branding/Icon.png";
        var iconImporter = AssetImporter.GetAtPath(iconPath) as TextureImporter;
        if (iconImporter != null && (iconImporter.textureCompression != TextureImporterCompression.Uncompressed || iconImporter.mipmapEnabled || !iconImporter.isReadable))
        {
            iconImporter.textureCompression = TextureImporterCompression.Uncompressed; iconImporter.mipmapEnabled = false; iconImporter.isReadable = true;
            iconImporter.SaveAndReimport();
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (icon == null) Debug.LogWarning("Branding: " + iconPath + " is missing, the player keeps Unity's icon");
        else
        {
            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, sizes.Length).ToArray(), IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        Debug.Log("Branding: icon " + (icon != null ? icon.width + "x" + icon.height : "none") + ", Unity splash off (the client draws its own)");
    }

    private static bool Il2CppInstalled()
    {
        var engines = Path.Combine(Path.GetDirectoryName(EditorApplication.applicationPath), "Data/PlaybackEngines/windowsstandalonesupport/Variations");
        return Directory.Exists(Path.Combine(engines, "win64_player_nondevelopment_il2cpp"));
    }

    public const string Staging = "Assets/DeployPacks";

    public const float MusicQuality = 0.7f;

    private const string Source = "Assets/StreamingAssets";

    private static bool BuildPacks(string output)
    {
        var tracks = MusicMapTracks();
        var files = new List<string>(); var sfx = new List<string>(); var music = new List<string>();
        var index = new List<string>();
        var dropped = new List<string>();
        if (Directory.Exists(Staging)) AssetDatabase.DeleteAsset(Staging);
        try
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var full in Directory.GetFiles(Source, "*", SearchOption.AllDirectories))
                {
                    if (full.EndsWith(".meta")) continue;
                    var rel = full.Substring(Source.Length + 1).Replace('\\', '/');
                    string staged;
                    if (rel.StartsWith("Audio/music/"))
                    {
                        if (!tracks.Contains(Path.GetFileNameWithoutExtension(rel).ToLowerInvariant())) { dropped.Add(rel); continue; }
                        staged = Staging + "/music/" + rel.Substring("Audio/music/".Length); music.Add(staged);
                    }
                    else if (rel.StartsWith("Audio/sfx/")) { staged = Staging + "/sfx/" + rel.Substring("Audio/sfx/".Length); sfx.Add(staged); }
                    else { staged = Staging + "/files/" + rel + ".bytes"; files.Add(staged); }
                    Directory.CreateDirectory(Path.GetDirectoryName(staged));
                    File.Copy(full, staged, true);
                    index.Add(rel);
                }
                File.WriteAllText(Staging + "/index.bytes", string.Join("\n", index.ToArray()));
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            System.Func<string, string> address = staged =>
            {
                var rel = staged.Substring(Staging.Length + 1);
                if (rel.StartsWith("files/")) return rel.Substring(6, rel.Length - 6 - ".bytes".Length).ToLowerInvariant();
                return ("Audio/" + rel).ToLowerInvariant();
            };
            var filesPack = new AssetBundleBuild { assetBundleName = "files.pak", assetNames = new[] { Staging + "/index.bytes" }.Concat(files).ToArray(),
                addressableNames = new[] { ExaltedSanctum.Game.PackCipher.IndexName }.Concat(files.Select(address)).ToArray() };
            var sfxPack = new AssetBundleBuild { assetBundleName = "sfx.pak", assetNames = sfx.ToArray(), addressableNames = sfx.Select(address).ToArray() };
            var musicPack = new AssetBundleBuild { assetBundleName = "music.pak", assetNames = music.ToArray(), addressableNames = music.Select(address).ToArray() };

            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(output + "/lz4"); Directory.CreateDirectory(output + "/raw");
            var common = BuildAssetBundleOptions.DisableWriteTypeTree | BuildAssetBundleOptions.StrictMode;
            if (BuildPipeline.BuildAssetBundles(output + "/lz4", new[] { filesPack, sfxPack }, common | BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64) == null
                || BuildPipeline.BuildAssetBundles(output + "/raw", new[] { musicPack }, common | BuildAssetBundleOptions.UncompressedAssetBundle, BuildTarget.StandaloneWindows64) == null)
            {
                Debug.LogError("Deploy build: building the packs failed");
                return false;
            }
        }
        finally
        {
            AssetDatabase.DeleteAsset(Staging);
            if (File.Exists(Staging + ".meta")) File.Delete(Staging + ".meta");
        }

        Debug.Log("Deploy build: " + files.Count + " files, " + sfx.Count + " sound effects and " + music.Count + " tracks packed; tracks no music-map line picks, left out: "
            + (dropped.Count == 0 ? "none" : string.Join(", ", dropped.Select(Path.GetFileNameWithoutExtension).ToArray())));
        foreach (var pack in Packs(output)) Debug.Log("Deploy build: " + Path.GetFileName(pack) + " " + (new FileInfo(pack).Length / 1024) + " KB");
        return true;
    }

    private static IEnumerable<string> Packs(string output)
    {
        return new[] { output + "/lz4/files.pak", output + "/lz4/sfx.pak", output + "/raw/music.pak" };
    }

    private static HashSet<string> MusicMapTracks()
    {
        var tracks = new HashSet<string>();
        foreach (var raw in File.ReadAllLines(Source + "/Audio/music-map.txt"))
        {
            var line = raw.Trim();
            int eq = line.IndexOf('=');
            if (line.Length == 0 || line[0] == '#' || eq <= 0) continue;
            foreach (var t in line.Substring(eq + 1).Split('|')) tracks.Add(t.Trim().ToLowerInvariant());
        }
        return tracks;
    }

    private static void FinishDeploy(string packs)
    {
        var exe = Path.GetFullPath(OutputExe);
        var folder = Path.GetDirectoryName(exe);
        var data = Path.Combine(folder, Path.GetFileNameWithoutExtension(exe) + "_Data");
        var streaming = Path.Combine(data, "StreamingAssets");
        if (Directory.Exists(streaming)) Directory.Delete(streaming, true);
        Directory.CreateDirectory(streaming);
        var buffer = new byte[1 << 20];
        foreach (var pack in Packs(packs))
        {
            using (var from = File.OpenRead(pack))
            using (var to = File.Create(Path.Combine(streaming, Path.GetFileName(pack))))
            {
                long position = 0;
                int n;
                while ((n = from.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ExaltedSanctum.Game.PackCipher.Apply(buffer, 0, n, position);
                    to.Write(buffer, 0, n);
                    position += n;
                }
            }
        }
        Directory.Delete(packs, true);

        var removed = new List<string>();
        foreach (var d in Directory.GetDirectories(folder))
            if (d.EndsWith("_DoNotShip") || d.EndsWith("_ButDontShipItWithYourGame")) { Directory.Delete(d, true); removed.Add(Path.GetFileName(d)); }
        var mono = Path.Combine(folder, "MonoBleedingEdge/etc/mono");
        foreach (var d in new[] { "2.0", "4.0", "4.5/Browsers", "mconfig" }) if (Directory.Exists(Path.Combine(mono, d))) { Directory.Delete(Path.Combine(mono, d), true); removed.Add("MonoBleedingEdge/etc/mono/" + d); }
        foreach (var f in new[] { "browscap.ini", "4.5/DefaultWsdlHelpGenerator.aspx", "4.5/web.config" }) if (File.Exists(Path.Combine(mono, f))) { File.Delete(Path.Combine(mono, f)); removed.Add("MonoBleedingEdge/etc/mono/" + f); }
        foreach (var f in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            if (f.EndsWith(".pdb") || (f.EndsWith(".xml") && !f.Replace('\\', '/').Contains("/etc/mono/"))) { File.Delete(f); removed.Add(f.Substring(folder.Length + 1)); }
        Debug.Log("Deploy build: removed " + (removed.Count == 0 ? "nothing" : string.Join(", ", removed.ToArray())));
    }
}

public sealed class DeployPackImport : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(BuildScript.Staging + "/")) return;
        var importer = (AudioImporter)assetImporter;
        bool music = assetPath.StartsWith(BuildScript.Staging + "/music/");
        var s = importer.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = music || assetPath.EndsWith(".ogg") ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        s.quality = music ? BuildScript.MusicQuality : 1f;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        s.preloadAudioData = !music;
        importer.defaultSampleSettings = s;
        importer.forceToMono = false;
        importer.loadInBackground = false;
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
