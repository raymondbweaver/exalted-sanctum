using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace db
{
public static class Utils
{
    public static int FromString(string x)
    {
        if (x.StartsWith("0x")) return int.Parse(x.Substring(2), NumberStyles.HexNumber);
        return int.Parse(x);
    }

    public static List<int> StringListToIntList(List<string> strList)
    {
        var ret = new List<int>();
        foreach (string i in strList)
        {
            try
            {
                ret.Add(Convert.ToInt32(i));
            }
            catch
            {
            }
        }
        return ret;
    }

    public static string GetCommaSepString<T>(T[] arr)
    {
        var ret = new StringBuilder();
        for (int i = 0; i < arr.Length; i++)
        {
            if (i != 0) ret.Append(", ");
            ret.Append(arr[i]);
        }
        return ret.ToString();
    }

    public static int[] FromCommaSepString32(string x)
    {
        return x.Split(',').Select(_ => FromString(_.Trim())).ToArray();
    }

    public static ushort[] FromCommaSepString16(string x)
    {
        return x.Split(',').Select(_ => (ushort) FromString(_.Trim())).ToArray();
    }

    public static string ToSafeText(this string str)
    {
        return Encoding.ASCII.GetString(
            Encoding.Convert(
                Encoding.UTF8,
                Encoding.GetEncoding(
                    Encoding.ASCII.EncodingName,
                    new EncoderReplacementFallback(string.Empty),
                    new DecoderExceptionFallback()
                    ),
                Encoding.UTF8.GetBytes(str)
                )
            );
    }
}

public static class WordFilter
{
    static readonly System.Text.RegularExpressions.Regex notKept = new System.Text.RegularExpressions.Regex("[^a-zA-Z0-9.,_]");

    public static bool Offensive(string s, System.Text.RegularExpressions.Regex filter)
    {
        if (filter == null || string.IsNullOrEmpty(s)) return false;
        string kept = notKept.Replace(s, "");
        return filter.IsMatch(kept.ToLowerInvariant()) || filter.IsMatch(s.ToLowerInvariant()) || filter.IsMatch(kept) || filter.IsMatch(s);
    }

    public static string Mask(string s, System.Text.RegularExpressions.Regex filter)
    {
        if (filter == null || string.IsNullOrEmpty(s) || !Offensive(s, filter)) return s;
        var hide = new bool[s.Length];
        var index = new List<int>();
        var kept = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
            if (char.IsLetterOrDigit(s[i]) && s[i] < 128 || s[i] == '.' || s[i] == ',' || s[i] == '_') { kept.Append(char.ToLowerInvariant(s[i])); index.Add(i); }
        foreach (System.Text.RegularExpressions.Match m in filter.Matches(kept.ToString()))
            if (m.Length > 0)
                for (int i = index[m.Index]; i <= index[m.Index + m.Length - 1]; i++) hide[i] = true;
        foreach (System.Text.RegularExpressions.Match m in filter.Matches(s.ToLowerInvariant()))
            for (int i = m.Index; i < m.Index + m.Length; i++) hide[i] = true;
        var o = new StringBuilder(s);
        for (int i = 0; i < s.Length; i++) if (hide[i]) o[i] = '*';
        return o.ToString();
    }
}
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
