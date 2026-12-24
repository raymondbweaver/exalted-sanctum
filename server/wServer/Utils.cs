using System;

namespace wServer
{
    internal static class StringUtils
    {
        public static bool ContainsIgnoreCase(this string self, string val)
        {
            return self.IndexOf(val, StringComparison.InvariantCultureIgnoreCase) != -1;
        }

        public static bool EqualsIgnoreCase(this string self, string val)
        {
            return self.Equals(val, StringComparison.InvariantCultureIgnoreCase);
        }
    }

    internal static class MathsUtils
    {
        public static double Dist(double x1, double y1, double x2, double y2)
        {
            return Math.Sqrt((x1 - x2)*(x1 - x2) + (y1 - y2)*(y1 - y2));
        }

        public static double DistSqr(double x1, double y1, double x2, double y2)
        {
            return (x1 - x2)*(x1 - x2) + (y1 - y2)*(y1 - y2);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
