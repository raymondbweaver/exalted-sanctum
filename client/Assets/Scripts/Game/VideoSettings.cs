using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class VideoSettings
    {
        public const string WindowOption = "window";
        public const string FullOption = "windowFull";
        public const string FrameCapOption = "fpsCap";
        public const string VSyncOption = "vSync";
        public const string RenderScaleOption = "webScale";
        private const string WinW = "winW", WinH = "winH", WinX = "winX", WinY = "winY", WinDisplay = "winDisplay";

        public const int Fullscreen = 0, Windowed = 1, Borderless = 2;
        public static readonly string[] WindowModes = { "Fullscreen", "Windowed", "Borderless Window" };
        public static readonly int[] FrameCaps = { 60, 120, 144, 240, -1 };
        public static readonly string[] FrameCapNames = { "60", "120", "144", "240", "Unlimited" };
        public const int FrameCapDefault = 1;
        public const bool VSyncDefault = true;
        public static readonly string[] VSyncNames = { "Don't Sync", "Every VBlank", "Every Second VBlank" };
        public static readonly string[] RenderScaleNames = { "Sharp", "Full Detail", "Smooth" };
        private static readonly Vector2Int DefaultWindow = new Vector2Int(1600, 1000);

        public static int Mode { get { return Mathf.Clamp(Options.Int(WindowOption, Fullscreen), 0, WindowModes.Length - 1); } }
        public static int FrameCap { get { return FrameCaps[Mathf.Clamp(Options.Int(FrameCapOption, FrameCapDefault), 0, FrameCaps.Length - 1)]; } }
        public static bool VSync { get { return VSyncCount > 0; } }
        public static int VSyncCount { get { return Mathf.Clamp(Options.Int(VSyncOption, VSyncDefault ? 1 : 0), 0, VSyncNames.Length - 1); } }
        public static int RenderScale { get { return Mathf.Clamp(Options.Int(RenderScaleOption, 0), 0, RenderScaleNames.Length - 1); } }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void EsRenderScale(int mode);
        [DllImport("__Internal")] private static extern float EsCanvasScale();
        [DllImport("__Internal")] private static extern void EsToggleFullscreen();
#endif

        public static void ApplyRenderScale()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            EsRenderScale(RenderScale);
#endif
        }

        public static float CanvasScale()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return EsCanvasScale();
#else
            return 0f;
#endif
        }

        private static int checkRun = -1;
        public static bool CheckRun
        {
            get
            {
                if (checkRun < 0) checkRun = Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(), "-logFile") >= 0 ? 1 : 0;
                return checkRun == 1;
            }
        }
        public static int CheckFrameRate
        {
            get { int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value); return hz >= 30 ? hz : 120; }
        }
        public static bool OwnsWindow { get { return !Application.isEditor && !CheckRun && Application.platform != RuntimePlatform.WebGLPlayer; } }

        private static bool placePending;
        private static float settledAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void BeforeFirstFrame()
        {
            if (!OwnsWindow) return;
            ApplyWindow();
            ApplyFrameRate();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartWatching()
        {
            ApplyRenderScale();
            if (!OwnsWindow) return;
            var go = new GameObject("VideoSettings");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        public static FullScreenMode UnityMode(int mode)
        {
            return mode == Windowed ? FullScreenMode.Windowed : mode == Borderless ? FullScreenMode.FullScreenWindow : FullScreenMode.ExclusiveFullScreen;
        }

        private static Vector2Int ChosenResolution()
        {
            var parts = OptionRows.Resolutions[Mathf.Clamp(Options.Int("res", 0), 0, OptionRows.Resolutions.Length - 1)].Split('x');
            return new Vector2Int(int.Parse(parts[0].Trim()), int.Parse(parts[1].Trim()));
        }

        private static Vector2Int Fit(Vector2Int size)
        {
            int dw = Display.main.systemWidth, dh = Display.main.systemHeight;
            if (dw <= 0 || dh <= 0) return size;
            return new Vector2Int(Mathf.Clamp(size.x, 640, dw), Mathf.Clamp(size.y, 400, dh));
        }

        public static Vector2Int WindowSize()
        {
            int w = Options.Int(WinW, 0), h = Options.Int(WinH, 0);
            return w > 0 && h > 0 ? new Vector2Int(w, h) : DefaultWindow;
        }

        public static void ApplyWindow()
        {
            if (!OwnsWindow) return;
            int mode = Mode;
            Vector2Int size;
            if (mode == Windowed) size = Fit(WindowSize());
            else size = Fit(ChosenResolution());
            Screen.SetResolution(size.x, size.y, UnityMode(mode));
            placePending = mode == Windowed;
            settledAt = Time.unscaledTime + 2f;
        }

        public static void ApplyFrameRate()
        {
            if (CheckRun) { QualitySettings.vSyncCount = 0; return; }
            ApplyFrameRateNow();
        }

        internal static void ApplyFrameRateNow()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) { QualitySettings.vSyncCount = Mathf.Max(1, VSyncCount); Application.targetFrameRate = -1; return; }
            QualitySettings.vSyncCount = VSyncCount;
            Application.targetFrameRate = FrameCap;
        }

        public static void OptionChanged(string name)
        {
            if (name == RenderScaleOption) { ApplyRenderScale(); return; }
            if (name == "res" && Mode == Windowed)
            {
                var r = ChosenResolution();
                Options.SetInt(WinW, r.x); Options.SetInt(WinH, r.y);
            }
            if (name == WindowOption && Mode != Windowed) Options.SetInt(FullOption, Mode);
            if (name == WindowOption || name == "res") ApplyWindow();
            else ApplyFrameRate();
            Save();
        }

        public static void ToggleFullscreen()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            EsToggleFullscreen();
#else
            if (Mode == Windowed) Options.SetInt(WindowOption, Mathf.Clamp(Options.Int(FullOption, Fullscreen), 0, WindowModes.Length - 1) == Borderless ? Borderless : Fullscreen);
            else { Options.SetInt(FullOption, Mode); Options.SetInt(WindowOption, Windowed); }
            if (OwnsWindow) ApplyWindow();
            else Screen.SetResolution(Mode == Windowed ? DefaultWindow.x : 2560, Mode == Windowed ? DefaultWindow.y : 1600, Mode == Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            Save();
#endif
        }

        private static void Save()
        {
            if (!OwnsWindow) return;
            try { PlayerPrefs.Save(); } catch { }
        }

        private static bool Record()
        {
            if (!OwnsWindow || Time.unscaledTime < settledAt) return false;
            bool changed = false;
            var now = Screen.fullScreenMode;
            bool windowed = now == FullScreenMode.Windowed || now == FullScreenMode.MaximizedWindow;
            if (windowed != (Mode == Windowed))
            {
                if (windowed) { Options.SetInt(FullOption, Mode); Options.SetInt(WindowOption, Windowed); }
                else Options.SetInt(WindowOption, now == FullScreenMode.ExclusiveFullScreen ? Fullscreen : Borderless);
                changed = true;
            }
            if (!windowed || placePending) return changed;
            if (Put(WinW, Screen.width)) changed = true;
            if (Put(WinH, Screen.height)) changed = true;
            var layout = new List<DisplayInfo>();
            Screen.GetDisplayLayout(layout);
            int display = layout.IndexOf(Screen.mainWindowDisplayInfo);
            var pos = Screen.mainWindowPosition;
            if (display >= 0)
            {
                if (Put(WinDisplay, display)) changed = true;
                if (Put(WinX, pos.x)) changed = true;
                if (Put(WinY, pos.y)) changed = true;
            }
            return changed;
        }

        private static bool Put(string name, int v)
        {
            if (Options.Int(name, int.MinValue) == v) return false;
            Options.SetInt(name, v);
            return true;
        }

        private static void Place()
        {
            placePending = false;
            int display = Options.Int(WinDisplay, -1);
            var layout = new List<DisplayInfo>();
            Screen.GetDisplayLayout(layout);
            if (display < 0 || display >= layout.Count) return;
            var d = layout[display];
            int x = Mathf.Clamp(Options.Int(WinX, 0), 0, Mathf.Max(0, d.width - 200));
            int y = Mathf.Clamp(Options.Int(WinY, 0), 0, Mathf.Max(0, d.height - 200));
            Screen.MoveMainWindowTo(d, new Vector2Int(x, y));
        }

        private sealed class Watcher : MonoBehaviour
        {
            private float nextLook, saveAt = -1f;

            private void Update()
            {
                if (placePending && Screen.fullScreenMode == FullScreenMode.Windowed && Time.unscaledTime >= settledAt - 1.5f) { Place(); settledAt = Time.unscaledTime + 0.5f; }
                if (Time.unscaledTime < nextLook) return;
                nextLook = Time.unscaledTime + 0.5f;
                if (Record()) saveAt = Time.unscaledTime + 1f;
                if (saveAt >= 0f && Time.unscaledTime >= saveAt) { saveAt = -1f; Save(); }
            }

            private void OnApplicationQuit() { Record(); Save(); }
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
