namespace wServer.realm.worlds
{
    public sealed class DavyPrefab
    {
        public string Name, Kind, Capture;
        public char Colour, Side;
        public int CaptureX, CaptureY, Door;
        public string Key, Treasure, Spot;
        public string[] Lanterns, Pirates, Objects, Cells, Rows;

        public int Width { get { return Rows[0].Length; } }
        public int Height { get { return Rows.Length; } }
        public string Cell(int x, int y) { return Cells[Alphabet.IndexOf(Rows[y][x])]; }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public static float[] Point(string s)
        {
            var p = s.Split(',');
            return new[] { float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) };
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
