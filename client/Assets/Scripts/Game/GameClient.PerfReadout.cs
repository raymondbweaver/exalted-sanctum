using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        internal const string PerfReadoutOption = "perfReadout";
#if UNITY_WEBGL && !UNITY_EDITOR
        internal const bool PerfReadoutDefault = true;
        private static readonly string[] PerfLabels = { "FPS", "Tick", "Objects", "Memory", "Canvas" };
#else
        internal const bool PerfReadoutDefault = false;
        private static readonly string[] PerfLabels = { "FPS", "Tick", "Objects", "Memory" };
#endif
        private const float PerfW = 168f, PerfLine = 14f, PerfPad = 5f, PerfMargin = 8f;
        private readonly string[] perfValues = new string[PerfLabels.Length];
        private float perfAt;

        internal Rect PerfReadoutDrawn;

        private static string Mono(string s) { return TmpGui.Enabled ? "<mspace=0.56em>" + s + "</mspace>" : s; }

        private void DrawPerfReadout()
        {
            PerfReadoutDrawn = new Rect();
            if (!Options.Bool(PerfReadoutOption, PerfReadoutDefault)) return;
            if (Time.unscaledTime >= perfAt || string.IsNullOrEmpty(perfValues[0]))
            {
                perfAt = Time.unscaledTime + 0.25f;
                float dt = Mathf.Max(0.0001f, Time.smoothDeltaTime);
                perfValues[0] = Mono(Mathf.RoundToInt(1f / dt).ToString()) + "   " + Mono((dt * 1000f).ToString("F1")) + " ms";
                perfValues[1] = Mono(Mathf.RoundToInt(tickSeconds * 1000f).ToString()) + " ms   rtt " + Mono(lastRttMs >= 0 ? lastRttMs.ToString() : "-") + " ms";
                perfValues[2] = Mono(world.ObjectCount.ToString()) + "   bullets " + Mono(combat.BulletCount.ToString());
                perfValues[3] = Mono((System.GC.GetTotalMemory(false) / 1048576).ToString()) + " / " + Mono((UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576).ToString()) + " MB";
                if (perfValues.Length > 4) perfValues[4] = Mono(UnityEngine.Screen.width + "x" + UnityEngine.Screen.height) + "   x" + Mono(VideoSettings.CanvasScale().ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            }
            var oldMatrix = GUI.matrix;
            float k = Sidebar.Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            float gameW = (UnityEngine.Screen.width - Sidebar.PixelWidth) / k, h = UnityEngine.Screen.height / k;
            float boxH = PerfPad * 2f + PerfLine * PerfLabels.Length;
            var box = new Rect(gameW - PerfMargin - PerfW, h - PerfMargin - boxH, PerfW, boxH);
            HudArt.Sliced(box, "hud_keys_back", new Color(1f, 1f, 1f, 0xbf / 255f));
            var label = new Color32(0xB3, 0xB3, 0xB3, 255);
            for (int i = 0; i < PerfLabels.Length; i++)
            {
                var row = new Rect(box.x + PerfPad + 2f, box.y + PerfPad + PerfLine * i, PerfW - PerfPad * 2f - 4f, PerfLine);
                HudArt.Text(row, PerfLabels[i], 12f, label, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
                HudArt.Text(row, perfValues[i], 12f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Numbers);
            }
            PerfReadoutDrawn = box;
            GUI.matrix = oldMatrix;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
