using System;
using System.Globalization;

namespace db
{
    public sealed class PluginSum
    {
        public struct Values
        {
            public double Round;
            public double Players;
            public double Hp;
            public Random Dice;
        }

        public const int MaxLength = 100;
        private const int MaxDeep = 20;

        private readonly string text;
        private int at, deep;
        private Func<Values, double> value;

        public bool Constant { get; private set; }

        private PluginSum(string text) { this.text = text; Constant = true; }

        public static PluginSum Parse(string text, out string why)
        {
            why = null;
            if (text.Length > MaxLength) { why = "it is longer than " + MaxLength + " characters"; return null; }
            var s = new PluginSum(text);
            try
            {
                s.value = s.Sum();
                if (s.Next() != '\0') throw new FormatException("\"" + text.Substring(s.at) + "\" is not expected there");
                return s;
            }
            catch (FormatException e) { why = e.Message; return null; }
        }

        public static PluginSum Of(double number) { return new PluginSum("") { value = v => number }; }

        public PluginParam Within { get; set; }

        public double In(Values v)
        {
            double n = Eval(v);
            if (Within.Type == PluginParamType.Angle) return n % 360;
            if (Within.Type == PluginParamType.WholeSum) n = Math.Round(n);
            return Math.Max(Within.Min, Math.Min(Within.Max, n));
        }

        public double Eval(Values v)
        {
            double n = value(v);
            return double.IsNaN(n) || double.IsInfinity(n) ? 0 : n;
        }

        private char Next()
        {
            while (at < text.Length && text[at] == ' ') at++;
            return at < text.Length ? text[at] : '\0';
        }

        private bool Take(char c)
        {
            if (Next() != c) return false;
            at++;
            return true;
        }

        private Func<Values, double> Sum()
        {
            var left = Product();
            for (;;)
            {
                Func<Values, double> a = left, b;
                if (Take('+')) { b = Product(); left = v => a(v) + b(v); }
                else if (Take('-')) { b = Product(); left = v => a(v) - b(v); }
                else return left;
            }
        }

        private Func<Values, double> Product()
        {
            var left = One();
            for (;;)
            {
                Func<Values, double> a = left, b;
                if (Take('*')) { b = One(); left = v => a(v) * b(v); }
                else if (Take('/')) { b = One(); left = v => a(v) / b(v); }
                else return left;
            }
        }

        private Func<Values, double> One()
        {
            if (++deep > MaxDeep) throw new FormatException("its brackets and signs lie more than " + MaxDeep + " deep");
            try
            {
                if (Take('-')) { var of = One(); return v => -of(v); }
                if (Take('('))
                {
                    var inside = Sum();
                    if (!Take(')')) throw new FormatException("a ) is missing");
                    return inside;
                }
                int from = at;
                while (at < text.Length && (char.IsAsciiLetterOrDigit(text[at]) || text[at] == '.')) at++;
                string word = text.Substring(from, at - from);
                double number;
                if (word.Length > 0 && (char.IsAsciiDigit(word[0]) || word[0] == '.') && double.TryParse(word, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number))
                    return v => number;
                Constant = false;
                switch (word)
                {
                    case "round": return v => v.Round;
                    case "players": return v => v.Players;
                    case "hp": return v => v.Hp;
                    case "random": return v => v.Dice.NextDouble();
                    case "": throw new FormatException(at < text.Length ? "\"" + text.Substring(at) + "\" is not expected there" : "it ends too soon");
                    default: throw new FormatException("\"" + word + "\" is not a number, round, players, hp or random");
                }
            }
            finally { deep--; }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
