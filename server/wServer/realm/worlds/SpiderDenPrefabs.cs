namespace wServer.realm.worlds
{
    public static class SpiderDenPrefabs
    {
        public const int Radius = 21;
        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public static readonly string[] Cells =
        {
            "|",
            "|Spider Wall Decor",
            "|Spider Wall Eyes",
            "|Spider Wall",
            "Spider Dirt Clean|",
            "Spider Dirt Clean|Spider Foliage",
            "Spider Dirt Clean|Spider Web",
            "Spider Dirt Clean|Spider Ground Rocks",
            "Spider Dirt Clean|Spider Ground Blood",
            "Spider Dirt Clean|Spider Remnants",
        };

        public static readonly string[] Rows =
        {
            "...........................................",
            "...........................................",
            ".................ABCCCACCA.................",
            ".............CCACADDEDDDFCBCCA.............",
            "..............FDDDDDDDDDDDDDFACC...........",
            "............DDDDDDDGGGDDDDDDDDDBAA.........",
            "..........FDDDGDHGGGDDDDDGGEDDDDDCA........",
            ".........DDDDGEDIDDDDDDDDDDGDGDDDDAC.......",
            "........DDDDDDDDDDDDDDIDDDGGEDDDDDFBC......",
            ".......FDDD.FDGDDDDDDDDDDDDDGDFCDDDDCB.....",
            ".....ADDDDFCDGDDDDDDDDDDDDDDDDDCAFDDFC.....",
            "....CCDDDDDDDDDDDDDDDDDDDDDDDDDDIDGDDCA....",
            "....CFDDGDDDDDDDDDDDDDDDDDDDDDDDDDDDDDC....",
            "...BADDDGIDDDDDDDIDDDDDDDDDIDDDDDDGEDDCC...",
            "...CFDDGDDDDDDDDDDDDDDDDDDDDDDDDDDGGDDFC...",
            "...CDDDEGDDDDDDDDDDDDDDDDDDDDDDDDDDGDDDB...",
            "...CDGDDGDDDDDIDDDDDDDIDDDDDIDDDDDDIDDEC...",
            "..CADDDDDDDDDDDDDDDDGDDDDDDDDDDDDHDGDDDAC..",
            "..CDDDGDDDDDDDDDDDHDDDHIDDDDDDDDDDDDDDDFA..",
            "..ADEDGDDDDDDDDDDIDDDDDHDDDDDDDDDDDDGDDDC..",
            "..CDDGDGDDIDDDDDDDDGDHDDDDDDDDDDDDDDDDDFC..",
            "..AFDGDDDDDDDDDDDDDDIDGDIDDDDDDDDDDDDDDDC..",
            "..CFDGAFDDDDDDDDDDDDHDDDDDDDDDDDDDDDDGDDC..",
            "..ADDDHDDDDDDDDDIDGDDDIDHDDDDDDDIDDDDGDEA..",
            "..CDDDDDDDDDDDDDDDDIDDHDDIDDDDDDDDDEDDDFC..",
            "..CBDGDDDDDDIDDDDDHDDDDDDDDDDDDDDDDDGGDCC..",
            "...CDDDDDDDDDDDDDDDDDDDGDDDDDDDDDDDGDDDA...",
            "...CFDEGDDDDDDDDDDDDDDIDDDDDDDDDDDDGGDDC...",
            "...BDDDGDDDDDDDDDDDDDDDDDDDIDDDDDDDDDDDC...",
            ".....DDGGDIDDDDDDIDDDDDDDDDDDDDDDDGIDDAC...",
            ".....DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDFC....",
            "......DDGDDDDDDDDDDDDIDDDDDDDIDCAFDGDCB....",
            "......FDDDD.FDDDDDDDDDDDDDDDDDDFCFDDEB.....",
            ".......DDDF.DDDDDDIDDDDDDDDDDDDGDDDDAC.....",
            "........DDDDGGDDDDDDDDDDDIDDDEDGDDFBC......",
            ".......BCEDDDDGDEDDDDDDDDDDGDDDDDDCB.......",
            "........BCDDDDDDDDDCFDHDDGGDDDDDFCA........",
            ".........BCCFDDDDGGDDDDGGGDDDDDABC.........",
            "...........ACAFDDDDDGDDDDDDDDCAB...........",
            ".............CCBCAFDDDDD...................",
            ".................CCCCB.....................",
            "...........................................",
            "...........................................",
        };

        public static string Cell(int dx, int dy) { return Cells[Alphabet.IndexOf(Rows[dy + Radius][dx + Radius])]; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
