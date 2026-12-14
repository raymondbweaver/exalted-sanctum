using System;
using System.Linq;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class LairOfDraconis
    {
        private const int FgLeft = 112, FgTop = 158, FgRight = 144, FgBottom = 190, FgX = 128, FgY = 174;

        private static readonly float[] FgEggs = { 120.5f, 163.5f, 118.5f, 167.5f, 136.5f, 163.5f, 138.5f, 167.5f, 118.5f, 181.5f, 120.5f, 185.5f, 136.5f, 185.5f, 138.5f, 181.5f };

        private static readonly string[] FgShrunk =
        {
            "...o.o...o.o...",
            ".o..ooooooo..o.",
            "..oo..ooo..oo..",
            "oo....ooo....oo",
            "..oo..ooo..oo..",
            ".o..ooooooo..o.",
            "...o.o...o.o..."
        };

        private static readonly int[] FgGreenWedge = { -1, -1, -1, -1, -1, -1, -1, -1, 1, 2, 2, 2, 3, 4, 6, 16, 16 };
        private static readonly int[] FgGreenOuter = { 8, 8, 9, 12, 13, 14, 14, 15, 15, 15, 14, 14, 13, 12, 10, 0, 0 };
        private static readonly int[] FgPatchX = { 0, -8, 8, -8, 8 }, FgPatchY = { 0, -8, -8, 8, 8 };
        private readonly int[] fgPatch = new int[5];

        private static readonly string[] FgEdges = { "", " TL", " TR", " BL", " BR", " Up", " Down", " Left", " Right", " Inner TL", " Inner TR", " Inner BL", " Inner BR" };

        private ushort[,] fgFloor;
        private int fgRun;
        internal bool FeargusWindOn;
        internal bool FeargusDying;

        private string FgColour
        {
            get
            {
                if (First == LodDragon.Pyyr) return "Red";
                if (First == LodDragon.Nikao) return "Blue";
                if (First == LodDragon.Limoz) return "Green";
                return "Black";
            }
        }

        internal void FeargusFrost(float px, float py)
        {
            int x = (int)px, y = (int)py;
            ushort frost = Ground("Tear Frost"), was = Map[x, y].TileId;
            if (was == frost) return;
            SetGround(x, y, frost);
            Later(3000, () => { if (Map[x, y].TileId == frost) SetGround(x, y, was); });
        }

        partial void FeargusBirth()
        {
            fgRun++;
            FeargusWindOn = false;
            FeargusDying = false;
            fgFloor = new ushort[FgRight - FgLeft + 1, FgBottom - FgTop + 1];
            for (int x = FgLeft; x <= FgRight; x++)
                for (int y = FgTop; y <= FgBottom; y++) fgFloor[x - FgLeft, y - FgTop] = Map[x, y].TileId;
            foreach (var wind in new[] { "LOD Feargus Wind N", "LOD Feargus Wind E", "LOD Feargus Wind S", "LOD Feargus Wind W" })
            {
                ushort type = Type(wind);
                foreach (var e in Enemies.Values)
                    if (e.ObjectType == type && !SeenEverywhere.Contains(e)) SeenEverywhere.Add(e);
            }
            for (int i = 0; i < FgEggs.Length; i += 2)
                Add("LOD Obsidian Soul Shard", FgEggs[i], FgEggs[i + 1]).ForceConditionEffect(ConditionEffectIndex.Invincible, true);
        }

        internal void FeargusShardsWake()
        {
            ushort shard = Type("LOD Obsidian Soul Shard");
            var all = Enemies.Values.Where(e => e.ObjectType == shard).OrderBy(e => Guid.NewGuid()).ToList();
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                Later(1200 + 600 * i, () => s.ForceConditionEffect(ConditionEffectIndex.Invincible, false));
            }
        }

        internal void FeargusArena()
        {
            int run = fgRun;
            ushort black = Ground("LOD Black Tile"), dark = Ground("LOD White Tile Dark");
            for (int x = 121; x <= 135; x++)
                for (int y = 169; y <= 179; y++)
                {
                    bool o = y >= 171 && y <= 177 && FgShrunk[y - 171][x - 121] == 'o';
                    SetGround(x, y, o ? dark : black);
                }
            Later(1600, () =>
            {
                if (run != fgRun) return;
                for (int x = 121; x <= 135; x++)
                    for (int y = 169; y <= 179; y++) SetGround(x, y, y == FgY ? dark : black);
            });
            Later(3200, () =>
            {
                if (run != fgRun) return;
                FgLay((dx, dy) => FgMiasma(dx, dy) && (Math.Max(Math.Abs(dx), Math.Abs(dy)) >= 15 || Math.Max(Math.Abs(dx), Math.Abs(dy)) <= 3));
            });
            Later(4700, () =>
            {
                if (run != fgRun) return;
                if (FgColour == "Green")
                {
                    fgPatch[0] = 2; fgPatch[1] = 1; fgPatch[2] = 0; fgPatch[3] = 1; fgPatch[4] = 2;
                    FgSwitch(run);
                }
                FgLay(FgMiasma);
            });
        }

        private void FgSwitch(int run)
        {
            Later(1000 + FgRandom.Next(3001), () =>
            {
                if (run != fgRun) return;
                int n = 2 + FgRandom.Next(2);
                foreach (int i in Enumerable.Range(0, 5).OrderBy(i => Guid.NewGuid()).Take(n))
                    fgPatch[i] = (fgPatch[i] + 1 + FgRandom.Next(2)) % 3;
                FgLay(FgMiasma);
                FgSwitch(run);
            });
        }

        private static Random FgRandom { get { return wServer.logic.Behavior.Random; } }

        private bool FgMiasma(int dx, int dy)
        {
            int ax = Math.Abs(dx), ay = Math.Abs(dy);
            switch (FgColour)
            {
                case "Red":
                    return ax + ay <= 6 && ax <= 5 && ay <= 5 || !(ax + ay <= 14 && ax <= 11 && ay <= 11);
                case "Blue":
                    if (ax >= 13 || ay >= 13 || ax + ay >= 23) return true;
                    return Near(dx, dy, 0, 0) || Near(dx, dy, -7, -4) || Near(dx, dy, 4, -7) || Near(dx, dy, 7, 4) || Near(dx, dy, -4, 7);
                case "Green":
                    if (ax <= FgGreenWedge[ay] || ax >= FgGreenOuter[ay]) return true;
                    for (int i = 0; i < 5; i++)
                    {
                        int px = Math.Abs(dx - FgPatchX[i]), py = Math.Abs(dy - FgPatchY[i]);
                        if (fgPatch[i] == 1 && px <= 1 && py <= 1) return true;
                        if (fgPatch[i] == 2 && px <= 3 && py <= 3 && !(px == 3 && py == 3)) return true;
                    }
                    return false;
                default:
                    if (ay == 16 || ax >= (ay == 15 ? 5 : ay == 14 ? 7 : ay == 13 ? 8 : 9)) return true;
                    return ax <= 3 && ay <= 8 || ax <= 2 && ay == 9 || ax <= 1 && ay == 10;
            }
        }

        private static bool Near(int dx, int dy, int cx, int cy) { return Math.Abs(dx - cx) <= 2 && Math.Abs(dy - cy) <= 2; }

        private void FgLay(Func<int, int, bool> region)
        {
            string colour = FgColour;
            bool swap = colour == "Green";
            var tiles = FgEdges.Select(s => Ground("LOD Miasma " + colour + s)).ToArray();
            ushort black = Ground("LOD Black Tile");
            Func<int, int, bool> inside = (x, y) => x < FgLeft || x > FgRight || y < FgTop || y > FgBottom || region(x - FgX, y - FgY);
            for (int x = FgLeft; x <= FgRight; x++)
                for (int y = FgTop; y <= FgBottom; y++)
                {
                    if (!inside(x, y)) { SetGround(x, y, black); continue; }
                    bool u = inside(x, y - 1), d = inside(x, y + 1), l = inside(x - 1, y), r = inside(x + 1, y);
                    int k;
                    if (!u && !l) k = 1;
                    else if (!u && !r) k = 2;
                    else if (!d && !l) k = 3;
                    else if (!d && !r) k = 4;
                    else if (!u) k = swap ? 6 : 5;
                    else if (!d) k = swap ? 5 : 6;
                    else if (!l) k = swap ? 8 : 7;
                    else if (!r) k = swap ? 7 : 8;
                    else if (!inside(x - 1, y - 1)) k = 9;
                    else if (!inside(x + 1, y - 1)) k = 10;
                    else if (!inside(x - 1, y + 1)) k = 11;
                    else if (!inside(x + 1, y + 1)) k = 12;
                    else k = 0;
                    SetGround(x, y, tiles[k]);
                }
        }

        partial void FeargusDeathLine()
        {
            FeargusDying = true;
            if (FgColour == "Green")
            {
                int run = fgRun;
                Later(1200, () => { if (run == fgRun) FgRestore(); });
            }
        }

        partial void FeargusDeath()
        {
            int run = fgRun;
            FeargusDying = false;
            Later(200, () =>
            {
                FeargusWindOn = false;
                RemoveAll(First == LodDragon.Pyyr ? "LOD Feargus Wind W" : First == LodDragon.Nikao ? "LOD Feargus Wind S"
                    : First == LodDragon.Limoz ? "LOD Feargus Wind E" : "LOD Feargus Wind N");
                if (run == fgRun) FgRestore();
            });
        }

        private void FgRestore()
        {
            fgRun++;
            if (fgFloor == null) return;
            for (int x = FgLeft; x <= FgRight; x++)
                for (int y = FgTop; y <= FgBottom; y++) SetGround(x, y, fgFloor[x - FgLeft, y - FgTop]);
            ushort white = Ground("LOD White Tile");
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++) SetGround(FgX + x, FgY + y, white);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
