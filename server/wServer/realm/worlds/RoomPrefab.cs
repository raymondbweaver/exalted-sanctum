namespace wServer.realm.worlds
{
    public sealed class RoomPrefab
    {
        public string Name;
        public string Capture;
        public int CaptureX, CaptureY;
        public int SpotX, SpotY;
        public int DoorX = -1, DoorWidth;
        public string[] Cells;
        public string[] Rows;
        public bool Wide;

        public int Width { get { return Wide ? Rows[0].Length / 2 : Rows[0].Length; } }
        public int Height { get { return Rows.Length; } }
        public string Cell(int x, int y)
        {
            if (!Wide) return Cells[Alphabet.IndexOf(Rows[y][x])];
            return Cells[Alphabet.IndexOf(Rows[y][2 * x]) * Alphabet.Length + Alphabet.IndexOf(Rows[y][2 * x + 1])];
        }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
