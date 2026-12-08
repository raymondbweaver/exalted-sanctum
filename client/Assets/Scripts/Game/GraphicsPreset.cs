using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class GraphicsPreset
    {
        public const string Option = "gfxPreset";
        public const int Low = 0, High = 1;
        public static readonly string[] Names = { "Low", "High" };

        public static int Current
        {
            get
            {
                return Mathf.Clamp(Options.Int(Option, Default), Low, High);
            }
        }

        public static int Default { get { return Options.Bool("lowQuality", false) || Integrated || Offload.NoThreads ? Low : High; } }

        public static string Name(int preset) { return Names[Mathf.Clamp(preset, Low, High)]; }

        public static bool Halos { get { return Current == High && Options.Bool("drawShadows", true); } }

        private static int integrated = -1;
        public static bool Integrated
        {
            get
            {
                if (integrated < 0) integrated = IsIntegrated(SystemInfo.graphicsDeviceName, SystemInfo.graphicsDeviceVendorID, SystemInfo.graphicsMemorySize) ? 1 : 0;
                return integrated == 1;
            }
        }

        public static bool IsIntegrated(string name, int vendor, int memoryMb)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n.Contains("basic render") || n.Contains("llvmpipe") || n.Contains("swiftshader")) return true;
            if (vendor == 0x8086) return !System.Text.RegularExpressions.Regex.IsMatch(n, @"\barc\b.*\b[ab]\d{3}", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromMilliseconds(100));
            if (vendor == 0x1002) return n.Contains("graphics") && !n.Contains(" rx ") && !n.Contains("radeon pro") || n.Contains("vega") && !n.Contains("rx vega") && !n.Contains("vega 56") && !n.Contains("vega 64");
            if (vendor == 0x10DE) return memoryMb > 0 && memoryMb < 1024;
            if (n.Contains("adreno") || n.Contains("mali") || n.Contains("apple")) return true;
            return memoryMb > 0 && memoryMb < 1024;
        }

        public static void Apply()
        {
            int level = Current == Low ? System.Array.IndexOf(QualitySettings.names, "Low") : QualitySettings.names.Length - 1;
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
            VideoSettings.ApplyFrameRate();
            Debug.Log("[gfx] " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ", " + SystemInfo.graphicsMemorySize + " MB, "
                + (Integrated ? "integrated" : "discrete") + "): " + Name(Current) + (Options.Int(Option, -1) < 0 ? " (not picked yet)" : "")
                + ", Unity quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
