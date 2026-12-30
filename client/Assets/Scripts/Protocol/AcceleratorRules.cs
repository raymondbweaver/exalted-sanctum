using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public sealed class Accelerator
    {
        public string Id = "";
        public string Labels = "";
        public string DustTypes = "";
        public float Mult;
        public long EndUnix;
        public string Display = "";

        public int Season;

        public string Key { get { return AcceleratorRules.KeyOf(Id, Labels) + (Season > 0 ? ":season" : ""); } }

        public bool Running(long nowUnix) { return EndUnix > nowUnix && (Season == 0 || Season == AcceleratorRules.RunningSeason); }

        public bool ForLabel(string[] itemLabels)
        {
            if (Labels.Length == 0) return true;
            if (itemLabels == null) return false;
            foreach (var want in Labels.Split(','))
                foreach (var have in itemLabels)
                    if (string.Equals(want.Trim(), have.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public bool ForDust(string dustKey)
        {
            if (DustTypes.Length == 0) return true;
            foreach (var t in DustTypes.Split(','))
                if (string.Equals(t.Trim(), dustKey + "Dust", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }

    public static class AcceleratorRules
    {
        public const string DustVolume = "DROPDUSTVOLUMEBOOST", ItemSlot = "ITEMSLOTCHANCE", DropLoot = "DROPLOOTBOOST",
            Bxp = "BXPBOOST", TierLoot = "TIEREDLOOTBOOST";

        private static readonly string[] Retired = { "LOOTDROPPOTION", "LOOTTIERPOTION" };

        public const string ActivateError = "Accelerator activation error";

        public const string SeasonError = "Accelerator activation error: Seasonal accelerator can not be activated without an active season";

        public static bool Runs(string id) { return id == DustVolume || id == ItemSlot || id == DropLoot || id == Bxp || id == TierLoot; }

        public static volatile int RunningSeason;

        public const long SeasonEnd = 253402300799;

        public static string KeyOf(string id, string labels) { return string.IsNullOrEmpty(labels) ? id : id + ":" + labels; }

        public static long Now() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }

        public static List<Accelerator> Parse(string column, long nowUnix)
        {
            var list = new List<Accelerator>();
            foreach (var entry in (column ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = entry.Split('|');
                float mult;
                long end;
                int season;
                if (f.Length < 6 || f[0].Length == 0 || !float.TryParse(f[3], NumberStyles.Float, CultureInfo.InvariantCulture, out mult) ||
                    !long.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out end) || end <= nowUnix) continue;
                if (Array.IndexOf(Retired, f[0]) >= 0) continue;
                list.Add(new Accelerator { Id = f[0], Labels = f[1], DustTypes = f[2], Mult = mult, EndUnix = end, Display = f[5], Season = f.Length > 6 && int.TryParse(f[6], out season) ? season : 0 });
            }
            return list;
        }

        public static string Write(List<Accelerator> list)
        {
            var sb = new StringBuilder();
            foreach (var a in list)
            {
                if (sb.Length > 0) sb.Append(';');
                sb.Append(Clean(a.Id)).Append('|').Append(Clean(a.Labels)).Append('|').Append(Clean(a.DustTypes)).Append('|')
                  .Append(a.Mult.ToString("R", CultureInfo.InvariantCulture)).Append('|').Append(a.EndUnix.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Clean(a.Display));
                if (a.Season > 0) sb.Append('|').Append(a.Season.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private static string Clean(string s) { return (s ?? "").Replace('|', '/').Replace(';', ','); }

        public enum StartResult { Started, Extended, AlreadyRunning }

        public static StartResult Start(List<Accelerator> list, Accelerator add, int minutes, bool timeStack, long nowUnix)
        {
            list.RemoveAll(a => !a.Running(nowUnix));
            var same = list.Find(a => a.Key == add.Key);
            if (same == null)
            {
                add.EndUnix = add.Season > 0 ? SeasonEnd : nowUnix + minutes * 60L;
                list.Add(add);
                return StartResult.Started;
            }
            if (!timeStack) return StartResult.AlreadyRunning;
            same.EndUnix += minutes * 60L;
            return StartResult.Extended;
        }

        public static float DustMult(List<Accelerator> list, string dustKey, long nowUnix)
        {
            float m = 1;
            if (list != null)
                foreach (var a in list)
                    if (a.Id == DustVolume && a.Running(nowUnix) && a.ForDust(dustKey)) m += a.Mult;
            return m;
        }

        public static float SlotMult(List<Accelerator> list, long nowUnix)
        {
            float m = 1;
            if (list != null)
                foreach (var a in list)
                    if (a.Id == ItemSlot && a.Running(nowUnix)) m += a.Mult;
            return m;
        }

        public static float BxpMult(List<Accelerator> list, long nowUnix)
        {
            float m = 1;
            if (list != null)
                foreach (var a in list)
                    if (a.Id == Bxp && a.Running(nowUnix)) m += a.Mult;
            return m;
        }

        public static bool ClassLoot(List<Accelerator> list, long nowUnix) { return list != null && list.Exists(a => a.Id == TierLoot && a.Season > 0 && a.Running(nowUnix)); }

        public static float LootMult(List<Accelerator> list, string[] itemLabels, long nowUnix)
        {
            float m = 1;
            if (list != null)
                foreach (var a in list)
                    if (a.Id == DropLoot && a.Running(nowUnix) && a.Labels.Length > 0 && a.ForLabel(itemLabels)) m += a.Mult;
            return m;
        }

        public const long LeftDays = 86400, LeftHours = 3600;

        public static string Left(long seconds)
        {
            if (seconds < 0) return "until the end of the season";
            long d = seconds / 86400, h = seconds % 86400 / 3600, m = seconds % 3600 / 60;
            if (seconds >= LeftDays) return d + "d" + (h == 0 && m == 0 ? "" : " " + h + "h");
            if (seconds >= LeftHours) return (seconds / 3600) + "h" + (m == 0 ? "" : " " + m + "m");
            return Math.Max(1, seconds / 60) + "m";
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
