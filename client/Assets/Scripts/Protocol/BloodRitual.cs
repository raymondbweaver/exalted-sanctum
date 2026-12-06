using System;

namespace ExaltedSanctum.Protocol
{
    public static class BloodRitual
    {
        public const byte Kind = 2;
        public const int Levels = 10;

        private static readonly string[] ids =
        {
            "5027802235043840", "6078214115459072", "5522316850659328", "5522027208802304", "6150137520357376",
            "5686536535834624", "5983284667908096", "5556284807479296", "5260092370354176", "6261236982906880"
        };
        private static readonly float[] hp = { 0.8f, 0.85f, 0.9f, 0.95f, 0.98f, 1.02f, 1.05f, 1.1f, 1.15f, 1.2f };
        private static readonly float[] damage = { 1.24f, 1.18f, 1.14f, 1.08f, 1.05f, 0.96f, 0.92f, 0.88f, 0.82f, 0.78f };
        private static readonly float[] loot = { 1.25f, 1.15f, 1.1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };

        public static bool Valid(int level) { return level >= 1 && level <= Levels; }
        public static string Id(int level) { return Valid(level) ? ids[level - 1] : ""; }
        public static int LevelOf(string id) { int i = Array.IndexOf(ids, id); return i + 1; }

        public static float Hp(int level) { return Valid(level) ? hp[level - 1] : 1f; }
        public static float Damage(int level) { return Valid(level) ? damage[level - 1] : 1f; }
        public static float Loot(int level) { return Valid(level) ? loot[level - 1] : 1f; }

        public static int HpChange(int maxHp, int level) { return (int)Math.Round(maxHp * (Hp(level) - 1f)); }

        public static string[] Lines(int level)
        {
            var lines = new System.Collections.Generic.List<string>();
            Line(lines, Hp(level), "HP");
            Line(lines, Damage(level), "Damage");
            Line(lines, Loot(level), "Loot Drop");
            return lines.ToArray();
        }

        private static void Line(System.Collections.Generic.List<string> lines, float mult, string what)
        {
            int percent = (int)Math.Round((mult - 1f) * 100f);
            if (percent != 0) lines.Add(Math.Abs(percent) + "% " + what + (percent > 0 ? " Bonus" : " Penalty"));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
