using System;
using System.Collections.Generic;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public static class KeyRefine
    {
        public const byte Upgrade = 1, Reroll = 3;
        public const int UpgradePrice = 20, RerollPrice = 16, LockPrice = 8;

        public static readonly string[] Grades = { "D", "C", "B", "A", "S" };

        public static int GradeIndex(string grade) { return grade == null ? -1 : Array.IndexOf(Grades, grade); }

        public static string NextGrade(string grade)
        {
            int i = GradeIndex(grade);
            if (string.IsNullOrEmpty(grade)) return Grades[0];
            return i >= 0 && i + 1 < Grades.Length ? Grades[i + 1] : null;
        }

        public static int Price(byte action, int locks)
        {
            return (action == Upgrade ? UpgradePrice : RerollPrice) + LockPrice * Math.Max(0, locks);
        }

        public static string Text(string grade, IEnumerable<string> ids)
        {
            if (string.IsNullOrEmpty(grade)) return "";
            var sb = new StringBuilder();
            foreach (var id in ids) sb.Append(id).Append(';');
            return sb.Append('|').Append(grade).ToString();
        }

        public static bool Parse(string text, out string grade, out List<string> ids)
        {
            grade = null;
            ids = new List<string>();
            if (string.IsNullOrEmpty(text)) return false;
            int bar = text.IndexOf('|');
            if (bar < 0) return false;
            grade = text.Substring(bar + 1).Trim();
            foreach (var n in text.Substring(0, bar).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) ids.Add(n.Trim());
            return grade.Length > 0;
        }

        public static string Encode(string grade, IList<int> types)
        {
            if (string.IsNullOrEmpty(grade)) return "";
            var b = new byte[4 + 2 * types.Count];
            b[0] = 0;
            b[1] = 1;
            b[2] = (byte)grade[0];
            b[3] = (byte)types.Count;
            for (int i = 0; i < types.Count; i++)
            {
                b[4 + 2 * i] = (byte)(types[i] & 0xFF);
                b[5 + 2 * i] = (byte)((types[i] >> 8) & 0xFF);
            }
            return Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_');
        }

        public static bool Decode(string data, out string grade, out List<int> types)
        {
            grade = null;
            types = new List<int>();
            if (string.IsNullOrEmpty(data)) return false;
            byte[] b;
            try { b = Convert.FromBase64String(data.Replace('-', '+').Replace('_', '/')); }
            catch (FormatException) { return false; }
            if (b.Length < 4 || b[0] != 0 || b[1] != 1 || b.Length < 4 + 2 * b[3]) return false;
            grade = ((char)b[2]).ToString();
            for (int i = 0; i < b[3]; i++) types.Add(b[4 + 2 * i] | (b[5 + 2 * i] << 8));
            return true;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
