#pragma warning disable S3903
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class TmpSetup
{
    const string FontDir = "Assets/TextMesh Pro/Resources/Fonts & Materials";
    const string SdfPath = FontDir + "/ChronoType SDF.asset";
    const string NumbersPath = FontDir + "/ChronoType GUI Numbers.mat";

    [MenuItem("Exalted Sanctum/TMP 1 - Import essentials")]
    public static void ImportEssentials()
    {
        var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        string pkg = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
        AssetDatabase.importPackageCompleted += name => { Debug.Log("TMP essentials imported from " + pkg); if (Application.isBatchMode) EditorApplication.Exit(0); };
        AssetDatabase.importPackageFailed += (name, error) => { Debug.LogError("TMP essentials import failed: " + error); if (Application.isBatchMode) EditorApplication.Exit(1); };
        UnityEditor.AssetPackage.Package.Import(pkg, false);
    }

    [MenuItem("Exalted Sanctum/TMP 2 - Make ChronoType SDF")]
    public static void MakeChronoTypeSdf()
    {
        var src = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/ChronoType.ttf");
        if (src == null) { Debug.LogError("ChronoType.ttf not found"); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        Directory.CreateDirectory(FontDir);
        var fa = TMP_FontAsset.CreateFontAsset(src, 81, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        fa.name = "ChronoType SDF";
        var chars = new System.Text.StringBuilder();
        for (char c = ' '; c <= '~'; c++) chars.Append(c);
        for (int c = 0xA0; c <= 0xFF; c++) chars.Append((char)c);
        string missing;
        fa.TryAddCharacters(chars.ToString(), out missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(fa, SdfPath);
        fa.material.name = "ChronoType SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        foreach (var t in fa.atlasTextures) { t.name = "ChronoType SDF Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
        EditorUtility.SetDirty(fa);

        var numbers = new Material(fa.material) { name = "ChronoType GUI Numbers" };
        numbers.SetFloat(ShaderUtilities.ID_FaceDilate, 0.19f);
        numbers.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.17f);
        numbers.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        numbers.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        numbers.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.4f));
        numbers.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.69f);
        numbers.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.32f);
        numbers.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0); numbers.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0);
        ShaderUtilities.UpdateShaderRatios(numbers);
        AssetDatabase.DeleteAsset(NumbersPath);
        AssetDatabase.CreateAsset(numbers, NumbersPath);
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoType SDF written: " + fa.characterTable.Count + " characters, gradient scale " + fa.material.GetFloat(ShaderUtilities.ID_GradientScale)
                  + ", ascent " + fa.faceInfo.ascentLine + ", descent " + fa.faceInfo.descentLine + ", line " + fa.faceInfo.lineHeight + ", point " + fa.faceInfo.pointSize
                  + ", missing \"" + missing + "\"");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
