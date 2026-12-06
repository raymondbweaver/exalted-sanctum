namespace wServer.realm.worlds
{
    public static class PirateCavePrefabs
    {
        public sealed class Door
        {
            public readonly int X, Y, DX, DY;

            public Door(int x, int y, int dx, int dy)
            {
                X = x;
                Y = y;
                DX = dx;
                DY = dy;
            }
        }

        public sealed class Prefab
        {
            public int BossX, BossY;
            public Door[] Doors;
            public string[] Cells;
            public string[] Rows;

            public int Width { get { return Rows[0].Length; } }
            public int Height { get { return Rows.Length; } }
            public string Cell(int x, int y) { return Cells[Alphabet.IndexOf(Rows[y][x])]; }
        }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public static readonly Prefab Ship = new Prefab
        {
            BossX = 32,
            BossY = 10,
            Doors = new[] { new Door(16, 0, 0, -1), new Door(19, 20, 0, 1) },
            Cells = new[]
            {
                "|",
                "PC Dark Vertical Wood|PC Wood Wall",
                "PC Vertical Wood Edge L|",
                "PC Vertical Wood Edge R|",
                "PC Dark Vertical Wood Cracked 1|PC Wood Wall",
                "PC Dark Vertical Wood Cracked 2|PC Wood Wall",
                "PC Dark Vertical Wood Cracked 1|PC Painting R f",
                "PC Dark Vertical Wood|PC Painting L f",
                "PC Dark Vertical Wood Cracked 2|PC Torch Wall",
                "PC Dark Vertical Wood Cracked 1|PC Book Wall",
                "PC Dark Vertical Wood|PC Book Wall",
                "PC Dark Vertical Wood Cracked 2|PC Book Wall",
                "PC Dark Vertical Wood Cracked 1|PC Torch Wall",
                "PC Dark Vertical Wood Cracked 1|PC Painting R 5",
                "PC Dark Vertical Wood|PC Painting L 5",
                "PC Dark Vertical Wood|PC Dreadstump Cannon",
                "PC Dark Vertical Wood Cracked 1|",
                "PC Dark Vertical Wood Cracked 2|",
                "PC Dark Vertical Wood|PC Booze Barrel",
                "PC Dark Vertical Wood|",
                "PC Dark Vertical Wood Cracked 1|PC Vase",
                "PC Dark Vertical Wood Cracked 1|PC Fancy Bottle",
                "PC Dark Vertical Wood Cracked 2|PC Fancy Bottle",
                "PC Dark Vertical Wood Cracked 1|PC Booze Barrel",
                "PC Dark Vertical Wood Cracked 1|PC Crate",
                "PC Dark Vertical Wood|PC Crate",
                "PC Dark Vertical Wood Cracked 2|PC Vase",
                "PC Dark Vertical Wood|PC Fancy Bottle",
                "|PC Floating Crate",
                "PC Dark Vertical Wood|PC Torch Wall",
                "PC Dark Vertical Wood Cracked 2|PC Cage",
                "PC Dark Vertical Wood Cracked 2|PC Booze Barrel",
                "PC King Carpet|",
                "PC Dark Vertical Wood|PC Swag",
                "PC Dark Vertical Wood Cracked 2|PC Crate",
                "PC Dark Vertical Wood Cracked 1|PC Swag",
                "PC Dark Vertical Wood Cracked 1|PC Dreadstump Cannon",
                "PC King Carpet|PC Large Globe",
                "PC Dark Vertical Wood|PC Dreadstump Cannon Stern",
                "PC Dark Vertical Wood|PC Normal Bottle",
                "PC King Carpet|PC Hat",
                "PC Dark Vertical Wood Cracked 1|PC Dreadstump Cannon Stern",
                "PC King Carpet|PC Chest",
                "PC Dark Vertical Wood Cracked 1|PC Large Telescope",
                "PC Dark Vertical Wood Cracked 1|PC Stool",
                "PC Dark Vertical Wood Cracked 2|PC Large Boss Sail",
                "PC King Carpet|PC Stool",
                "PC Dark Vertical Wood|PC Vase",
                "PC Dark Vertical Wood Cracked 2|PC Dreadstump Cannon",
                "PC King Carpet|PC Large Telescope",
                "PC Dark Vertical Wood Cracked 2|PC Chest",
                "PC King Carpet|PC Hook",
                "PC Dark Vertical Wood Cracked 1|PC Normal Bottle",
                "PC Dark Vertical Wood Cracked 2|PC Painting L b",
                "PC Dark Vertical Wood Cracked 2|PC Painting R b",
                "PC Dark Vertical Wood|PC Painting L b"
            },
            Rows = new[]
            {
                "...............ABCDDDAEAEEEDDDDADDEAEEE.......",
                "..............EABCAADDAEAEDEAFGHIJKLMNEA......",
                ".............DAOPQQQRPSSPEQTSQQSUSPVPSSDE.....",
                "............DDQPQQPWSXXYSLZTSPPPPVaSVUSPHA..b.",
                "..........ADcPPPQQdSeXXYQASQSZfffffffPSgPDA...",
                ".........AAPQSQQSSSSSXhhQEPSSfffffffffQSiPAA..",
                ".......ADAjSPQQSPSSPQQSPSASPffffffffffkgSlAE..",
                "......DESSSPPPSQPSQSPdPPPcSQfffffffffffSigPDD.",
                "....AALQSmSSQQQPPPPSQSSQPSSTfffffffffnfPSoQLD.",
                "..ADASSSQPSSQSSPSSSPSPSffffffffffffffffffpiPKA",
                "EAEOSPqQQQPrSSQQQsSPQQSfffffffffffffffftpfiPID",
                "..ADEPPPmSPSPSPSQSSQSSQffffffffffffffffffpuSIA",
                "....AALQQSQSQPQSQQSSSPQSSSPefffffffffffQgoiLA.",
                "......AASPSQSQPSPSPSPSPPPLPPfffffffffffSiiSEA.",
                ".......AAAvSSQmSSPPSPSPSSDPQffffffffffwgxlAE..",
                ".........DASSPSSSQSPPSSmQAPPPfyfffffffQPSgDA..",
                "..........DAcSPSPPQSSSSPSEPSPRfffffffPSiQDA...",
                "............EDSPzSQPPSPSPcRePSSQQaPQUSQSLE....",
                ".............AEjSPPPPPPPPEWWeSSUQPVaPUSDE.....",
                "..............DEEDDBCDAAAEDDE01HJJIc21EA......",
                "...............AADDBCADAEEDADADDDEDEDEA......."
            }
        };

        public static readonly Prefab Hut = new Prefab
        {
            BossX = 0,
            BossY = 0,
            Doors = new[] { new Door(16, 3, 1, 0) },
            Cells = new[]
            {
                "|",
                "PC Dark Vertical Wood Cracked 1|PC Wood Wall",
                "PC Dark Vertical Wood Cracked 2|PC Wood Wall",
                "PC Dark Vertical Wood|PC Torch Wall",
                "PC Dark Vertical Wood Cracked 1|PC Torch Wall",
                "PC Dark Vertical Wood|PC Wood Wall",
                "PC Dark Vertical Wood Cracked 2|PC Torch Wall",
                "|PC Wood Wall",
                "PC Dark Vertical Wood|PC Small Painting",
                "PC Dark Vertical Wood|PC Booze Barrel",
                "PC Dark Vertical Wood Cracked 1|PC Booze Barrel",
                "PC Dark Vertical Wood Cracked 1|",
                "PC Dark Vertical Wood|PC Cage",
                "PC Dark Vertical Wood|",
                "PC Dark Vertical Wood Cracked 2|",
                "PC Dark Vertical Wood Cracked 1|PC Cage",
                "|PC Floating Booze",
                "PC Horizontal Wood Edge L|",
                "|PC Swag",
                "PC Horizontal Wood Edge R|",
                "PC Dark Vertical Wood Cracked 2|PC Swag",
                "|PC Normal Bottle",
                "PC Dark Vertical Wood|PC Crate",
                "PC Dark Vertical Wood|PC Stool",
                "PC Dark Vertical Wood Cracked 1|PC Swag",
                "PC Dark Vertical Wood Cracked 1|PC Stool",
                "PC Dark Vertical Wood Cracked 1|PC Normal Bottle",
                "PC Dark Vertical Wood Cracked 2|PC Vase",
                "PC Dark Vertical Wood|PC Crate S",
                "PC Dark Vertical Wood|PC Normal Bottle",
                "PC Dark Vertical Wood Cracked 2|PC Normal Bottle",
                "PC Dark Vertical Wood Cracked 2|PC Small Painting"
            },
            Rows = new[]
            {
                "....ABCDAEFGGDHAE",
                "....EIJKKLMMKNMOA",
                "....CJNKMNNMMNMKF",
                "..P.HNNM.NK.NKMNQ",
                "....EMMRKM..MKMNS",
                "BEFBBNTMU.KNMKMVD",
                "ENWXYKZU...KYMabB",
                "CMMYKK.K.McWEFFEE",
                "GMNNNKKKdMMNE....",
                "GMKNKZMKcMKMC....",
                "FMKKMMNNMKKMH....",
                "EMNKKMKMMKKaA....",
                "EAeCGGCAM..EB....",
                ".........X.K.....",
                "........N........"
            }
        };
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
