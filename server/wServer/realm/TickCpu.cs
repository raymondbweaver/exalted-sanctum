using System;
using System.Runtime.InteropServices;

namespace wServer.realm
{
    internal static class TickCpu
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")]
        private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);
        [DllImport("kernel32.dll")]
        private static extern bool QueryThreadCycleTime(IntPtr thread, out ulong cycles);

        private static readonly bool windows = Environment.OSVersion.Platform == PlatformID.Win32NT;

        public static long Time()
        {
            if (!windows) return -1;
            try
            {
                long c, e, k, u;
                return GetThreadTimes(GetCurrentThread(), out c, out e, out k, out u) ? k + u : -1;
            }
            catch (Exception) { return -1; }
        }

        public static long Cycles()
        {
            if (!windows) return -1;
            try
            {
                ulong c;
                return QueryThreadCycleTime(GetCurrentThread(), out c) ? (long) c : -1;
            }
            catch (Exception) { return -1; }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
