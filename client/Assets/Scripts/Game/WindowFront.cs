using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class WindowFront : MonoBehaviour
    {
        private const float After = 2.5f;
        private float at;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!VideoSettings.OwnsWindow && !TestRun) return;
            var go = new GameObject("WindowFront");
            DontDestroyOnLoad(go);
            go.AddComponent<WindowFront>().at = Time.unscaledTime + After;
        }

        private static bool TestRun
        {
            get { return false; }
        }

        private void Update()
        {
            if (Time.unscaledTime < at) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var hwnd = OwnWindow();
            bool before = hwnd != IntPtr.Zero && GetForegroundWindow() == hwnd;
            bool skip = TestRun && Array.IndexOf(Environment.GetCommandLineArgs(), "-nofront") >= 0;
            bool after = hwnd != IntPtr.Zero && (skip ? before : Raise(hwnd));
            if (TestRun)
            {
                Debug.Log("FRONTCHECK " + (hwnd == IntPtr.Zero ? "FAIL no window found" : (after ? "PASS" : "FAIL") + ": in front before " + before + ", after " + after + (skip ? " (not raised: -nofront)" : "")));
                Application.Quit();
            }
#endif
            Destroy(gameObject);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static bool Raise(IntPtr hwnd)
        {
            if (GetForegroundWindow() == hwnd) return true;
            try
            {
                uint me = GetCurrentThreadId();
                uint front = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
                bool attached = front != 0 && front != me && AttachThreadInput(me, front, true);
                if (IsIconic(hwnd)) ShowWindow(hwnd, 9);
                BringWindowToTop(hwnd);
                SetForegroundWindow(hwnd);
                if (attached) AttachThreadInput(me, front, false);
                if (GetForegroundWindow() != hwnd)
                {
                    SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0003 | 0x0040);
                    SetWindowPos(hwnd, new IntPtr(-2), 0, 0, 0, 0, 0x0003 | 0x0040);
                    SetForegroundWindow(hwnd);
                }
            }
            catch (Exception e) { Debug.LogWarning("WindowFront: " + e.Message); }
            return GetForegroundWindow() == hwnd;
        }

        private static IntPtr found;

        internal static IntPtr OwnWindow()
        {
            found = IntPtr.Zero;
            EnumThreadWindows(GetCurrentThreadId(), Look, IntPtr.Zero);
            return found;
        }

        private delegate bool EnumProc(IntPtr hwnd, IntPtr data);

        [AOT.MonoPInvokeCallback(typeof(EnumProc))]
        private static bool Look(IntPtr hwnd, IntPtr data)
        {
            var name = new StringBuilder(64);
            GetClassName(hwnd, name, name.Capacity);
            if (name.ToString() != "UnityWndClass" || !IsWindowVisible(hwnd)) return true;
            found = hwnd;
            return false;
        }

        [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumProc proc, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, IntPtr pid);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
#endif
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
