using System;

namespace wServer.realm
{
    public static class Season
    {
        public static bool WinterActive => WinterAt(DateTime.UtcNow, Program.Settings.GetValue<string>("winter", "auto"));

        public static bool WinterAt(DateTime utc, string setting = "auto")
        {
            if (string.Equals(setting, "on", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(setting, "off", StringComparison.OrdinalIgnoreCase)) return false;
            return utc.Month == 12 || (utc.Month == 1 && utc.Day <= 30);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
