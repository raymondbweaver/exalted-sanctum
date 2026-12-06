namespace wServer.realm.worlds
{
    public sealed class SewerPrefab
    {
        public string Name, Kind, Capture;
        public int CaptureX, CaptureY;
        public int SpotX, SpotY;
        public string[] Doors, Objects, Cells, Rows;

        public int Width { get { return Rows[0].Length; } }
        public int Height { get { return Rows.Length; } }
        public string Cell(int x, int y) { return Cells[Alphabet.IndexOf(Rows[y][x])]; }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
