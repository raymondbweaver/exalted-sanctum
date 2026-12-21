using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace wServer.realm
{
    internal sealed class TickTimer : WaitHandle
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeWaitHandle CreateWaitableTimerExW(IntPtr attributes, string name, uint flags, uint access);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long dueTime, int period, IntPtr completion, IntPtr arg, bool resume);

        private const uint HIGH_RESOLUTION = 0x2, ALL_ACCESS = 0x1F0003;

        public static readonly long SpinTicks = Stopwatch.Frequency * 600 / 1000000;

        private TickTimer(SafeWaitHandle handle) { SafeWaitHandle = handle; }

        public static TickTimer Create()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return null;
            try
            {
                var h = CreateWaitableTimerExW(IntPtr.Zero, null, HIGH_RESOLUTION, ALL_ACCESS);
                if (h == null || h.IsInvalid) return null;
                return new TickTimer(h);
            }
            catch (Exception) { return null; }
        }

        public bool Arm(long stopwatchTicks)
        {
            long due = -Math.Max(1, stopwatchTicks * 10000000 / Stopwatch.Frequency);
            return SetWaitableTimer(SafeWaitHandle, ref due, 0, IntPtr.Zero, IntPtr.Zero, false);
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
