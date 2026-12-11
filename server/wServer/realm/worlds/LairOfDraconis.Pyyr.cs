using System;

namespace wServer.realm.worlds
{
    public partial class LairOfDraconis
    {
        internal static readonly float[] PyyrEgg1 =
        {
            67.5f, 118.5f, 67.5f, 127.5f, 68.5f, 137.5f, 72.5f, 113.5f, 75.5f, 141.5f, 81.5f, 112.5f, 82.5f, 140.5f, 91.5f, 117.5f,
            93.5f, 137.5f, 95.5f, 127.5f
        };

        internal static readonly float[] PyyrEgg2 =
        {
            67.5f, 128.5f, 67.5f, 138.5f, 68.5f, 119.5f, 72.5f, 114.5f, 76.5f, 141.5f, 80.5f, 113.5f, 83.5f, 140.5f, 90.5f, 116.5f,
            92.5f, 138.5f, 95.5f, 126.5f
        };

        private static readonly float[] PyyrEggFake =
        {
            66.5f, 118.5f, 66.5f, 119.5f, 66.5f, 128.5f, 67.5f, 117.5f, 67.5f, 126.5f, 67.5f, 137.5f, 68.5f, 127.5f, 68.5f, 138.5f,
            71.5f, 113.5f, 71.5f, 115.5f, 73.5f, 112.5f, 74.5f, 141.5f, 75.5f, 140.5f, 75.5f, 142.5f, 76.5f, 142.5f, 79.5f, 114.5f,
            80.5f, 112.5f, 81.5f, 113.5f, 83.5f, 139.5f, 83.5f, 141.5f, 84.5f, 139.5f, 84.5f, 140.5f, 90.5f, 117.5f, 91.5f, 115.5f,
            91.5f, 116.5f, 92.5f, 137.5f, 93.5f, 138.5f, 94.5f, 137.5f, 95.5f, 128.5f, 95.5f, 129.5f, 96.5f, 128.5f
        };

        private static readonly int[] PyyrPatches =
        {
            -4, -7, -4, -6, -4, -5, -4, -4, -3, -4, -5, -6,
            5, -5, 6, -7, 6, -6, 6, -5, 7, -7,
            -7, 7, -6, 5, -6, 6, -6, 7, -5, 5, -5, 6,
            4, 3, 5, 3, 5, 4, 6, 4, 6, 5
        };

        private static readonly int[] PyyrDeathFlips = { -5, 4, 6, -8 };

        private static readonly int[] PyyrRocksWest = { -11, -2, -11, -1, -11, 0, -11, 1, -11, 2, -6, -1, -6, 1, -7, -1, -7, 0, -7, 1, -8, 0 };

        private static readonly float[] PyyrTornadoes = { 89.6f, 118.3f, 90.1f, 136.2f, 73.2f, 119.5f, 72.7f, 137.2f };

        private const int PyyrCx = 81, PyyrCy = 127;

        internal bool PyyrDiamondOn;

        private static bool PyyrRing(int dx, int dy)
        {
            int a = Math.Abs(dx), b = Math.Abs(dy);
            return a + b >= 7 && a + b <= 14 && a <= 11 && b <= 11;
        }

        private static int PyyrStep(int dx, int dy)
        {
            int a = Math.Abs(dx), b = Math.Abs(dy), sum = a + b, max = Math.Max(a, b);
            if (sum <= 6) return sum <= 2 ? 1 : sum == 3 ? 2 : sum <= 5 ? 3 : 4;
            if (max == 16 || sum >= 28) return 1;
            if (max == 15 || sum >= 24) return 2;
            if (max >= 13 || sum >= 18) return 3;
            return 4;
        }

        private void PyyrGround(int dx, int dy, ushort ground)
        {
            int x = PyyrCx + dx, y = PyyrCy + dy;
            if (Map[x, y].ObjType != 0) return;
            SetGround(x, y, ground);
        }

        private void PyyrFloodStep(int step, ushort ground)
        {
            for (int dx = -16; dx <= 16; dx++)
                for (int dy = -16; dy <= 16; dy++)
                    if (!PyyrRing(dx, dy) && PyyrStep(dx, dy) == step) PyyrGround(dx, dy, ground);
        }

        private void PyyrRingBack()
        {
            ushort red = Ground("LOD Red Tile");
            for (int dx = -11; dx <= 11; dx++)
                for (int dy = -11; dy <= 11; dy++)
                    if (PyyrRing(dx, dy)) PyyrGround(dx, dy, red);
        }

        internal void PyyrFlood(int startMs, bool patches)
        {
            ushort lava = Ground("Pyyr Lava");
            for (int step = 1; step <= 4; step++)
            {
                int s = step;
                Later(startMs + (s - 1) * 1200, () => PyyrFloodStep(s, lava));
            }
            if (!patches) return;
            Later(4800, () =>
            {
                for (int i = 0; i < PyyrPatches.Length; i += 2) PyyrGround(PyyrPatches[i], PyyrPatches[i + 1], lava);
            });
        }

        internal void PyyrRecede(int startMs)
        {
            ushort red = Ground("LOD Red Tile");
            for (int step = 4; step >= 1; step--)
            {
                int s = step;
                Later(startMs + (4 - s) * 600, () => PyyrFloodStep(s, red));
            }
        }

        partial void PyyrBirth()
        {
            PyyrDiamondOn = false;
            for (int i = 0; i < PyyrEgg1.Length; i += 2) Add("LOD Red Egg 1", PyyrEgg1[i], PyyrEgg1[i + 1]);
            for (int i = 0; i < PyyrEgg2.Length; i += 2) Add("LOD Red Egg 2", PyyrEgg2[i], PyyrEgg2[i + 1]);
            for (int i = 0; i < PyyrEggFake.Length; i += 2) Add("LOD Red Egg Fake", PyyrEggFake[i], PyyrEggFake[i + 1]);
            switch (First)
            {
                case LodDragon.Feargus:
                    for (int i = 0; i < PyyrTornadoes.Length; i += 2) Add("LOD Shade Tornado", PyyrTornadoes[i], PyyrTornadoes[i + 1]);
                    break;
                case LodDragon.Nikao:
                {
                    ushort ashes = Ground("LOD Ashes");
                    for (int dx = -11; dx <= 11; dx++)
                        for (int dy = -11; dy <= 11; dy++)
                            if (PyyrRing(dx, dy)) PyyrGround(dx, dy, ashes);
                    break;
                }
                case LodDragon.Limoz:
                {
                    ushort rock = Type("LOD Green Rock");
                    for (int i = 0; i < PyyrRocksWest.Length; i += 2)
                    {
                        int dx = PyyrRocksWest[i], dy = PyyrRocksWest[i + 1];
                        PyyrRock(dx, dy, rock);
                        PyyrRock(-dy, dx, rock);
                        PyyrRock(-dx, -dy, rock);
                        PyyrRock(dy, -dx, rock);
                    }
                    break;
                }
            }
        }

        private void PyyrRock(int dx, int dy, ushort type)
        {
            int x = PyyrCx + dx, y = PyyrCy + dy;
            var tile = Map[x, y].Clone();
            tile.ObjType = type;
            tile.ObjectDesc = Manager.GameData.ObjectDescs[type];
            if (tile.ObjId == 0) tile.ObjId = GetNextEntityId();
            Map[x, y] = tile;
        }

        partial void PyyrDeathLine()
        {
            PyyrDiamondOn = false;
            ushort red = Ground("LOD Red Tile"), lava = Ground("Pyyr Lava");
            Later(800, () =>
            {
                PyyrFloodStep(4, red);
                for (int i = 0; i < PyyrDeathFlips.Length; i += 2) PyyrGround(PyyrDeathFlips[i], PyyrDeathFlips[i + 1], lava);
            });
            Later(1400, () => PyyrFloodStep(3, red));
            Later(2000, () =>
            {
                PyyrFloodStep(2, red);
                PyyrRingBack();
            });
            Later(2600, () => PyyrFloodStep(1, red));
        }

        partial void PyyrDeath()
        {
            var statue = DeathStatueNow;
            PyyrSlide(statue);
            Later(2900, () =>
            {
                if (statue == null) return;
                ushort white = Ground("LOD White Tile");
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++) SetGround((int)statue.X + x, (int)statue.Y + y, white);
            });
            Later(1500, () => RemoveAll("LOD Shade Tornado"));
        }

        private void PyyrSlide(Entity statue)
        {
            Later(200, () =>
            {
                if (statue == null || statue.Owner != this) return;
                var d = Of(LodDragon.Pyyr);
                double dx = d.RoomX - statue.X, dy = d.RoomY - statue.Y, len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1.49) return;
                statue.Move(statue.X + (float)(dx / len * 1.5), statue.Y + (float)(dy / len * 1.5));
                statue.UpdateCount++;
                PyyrSlide(statue);
            });
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
