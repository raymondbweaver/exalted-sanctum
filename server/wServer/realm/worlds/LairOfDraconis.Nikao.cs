using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class LairOfDraconis
    {
        private const int NkLeft = 112, NkTop = 65, NkRight = 144, NkBottom = 97, NkX = 128, NkY = 81;

        private readonly List<float[]> nikaoPools = new List<float[]>();
        private Entity nikaoHelper;
        private int nikaoBirth;

        private static readonly string[] NikaoP4Rows =
        {
            "FFFFFHHHHHHHHHHHHHHHHHHHHHHHFFFFF",
            "FFFFFFHHHHHHHHHHHHHHHHHHHHHFFFFFF",
            "FFFFFFFHHHHHHHHHHHHHHHHHHHFFFFFFF",
            "FFFFFFFFHHHHHHHHHHHHHHHHHFFFFFFFF",
            "FFFFFFFFFHHHHHHHHHHHHHHHFFFFFFFFF",
            "HFFFFFFFFFHHHFFFFFFFHHHFFFFFFFFFH",
            "HHFFFFFFFFFFFFFFFFFFFFFFFFFFFFFHH",
            "HHHFFFFFFFFFFFFFFFFFFFFFFFFFFFHHH",
            "HHHHFFFFFFFFFFFFFFFFFFFFFFFFFHHHH",
            "HHHHHFFFFFFFFFHHHHHFFFFFFFFFHHHHH",
            "HHHHHHFFFFFFHHHHHHHHHFFFFFFHHHHHH",
            "HHHHHHFFFFFHHHHHHHHHHHFFFFFHHHHHH",
            "HHHHHHFFFFHHHHHHHHHHHHHFFFFHHHHHH",
            "HHHHHFFFFFHHHHHHHHHHHHHFFFFFHHHHH",
            "HHHHHFFFFHHHHHHHHHHHHHHHFFFFHHHHH",
            "HHHHHFFFFHHHHHHHFHHHHHHHFFFFHHHHH",
            "HHHHHFFFFHHHHHHFFFHHHHHHFFFFHHHHH"
        };

        private ushort NikaoHazard()
        {
            if (First == LodDragon.Pyyr) return Ground("LOD Really Hot Water");
            if (First == LodDragon.Feargus) return Ground("LOD Icey Ice");
            if (First == LodDragon.Limoz) return Ground("LOD Mud");
            return Ground("LOD Water");
        }

        private bool NikaoP4Hazard(int x, int y)
        {
            int row = y <= NkY ? y - NkTop : 2 * NkY - y - NkTop;
            return NikaoP4Rows[row][x - NkLeft] == 'H';
        }

        private static bool NikaoBorder(int x, int y)
        {
            int dx = Math.Min(x - NkLeft, NkRight - x), dy = Math.Min(y - NkTop, NkBottom - y);
            return dx < 3 || dy < 3 || dx + dy <= 7;
        }

        private static int NikaoManhattan(int x, int y) { return Math.Abs(x - NkX) + Math.Abs(y - NkY); }

        partial void NikaoBirth()
        {
            nikaoBirth++;
            nikaoPools.Clear();
            nikaoHelper = Add("LOD Nikao Helper", NkX + 0.5f, NkY + 0.5f);
            float[] at = { 119.5f, 81.5f, 137.5f, 81.5f, 123.5f, 74.5f, 133.5f, 74.5f, 123.5f, 88.5f, 133.5f, 88.5f };
            for (int i = 0; i < at.Length; i += 2)
            {
                var egg = Add("LOD Blue Egg", at[i], at[i + 1]);
                egg.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                egg.SetPresentationStyle("SetAlt1", now);
                for (int k = 1; k <= 13; k++)
                {
                    int size = Math.Max(0, 140 - 11 * k);
                    Later(200 * k, () =>
                    {
                        egg.Size = size;
                        egg.UpdateCount++;
                    });
                }
                Later(2700, () => Remove(egg));
            }
        }

        internal void NikaoFlood()
        {
            ushort h = NikaoHazard();
            for (int x = NkLeft; x <= NkRight; x++)
                for (int y = NkTop; y <= NkBottom; y++)
                    if (NikaoBorder(x, y) || NikaoManhattan(x, y) <= 3) SetGround(x, y, h);
        }

        internal void NikaoPools()
        {
            ushort h = NikaoHazard(), floor = Ground("LOD Blue Tile");
            Later(3000, () =>
            {
                NikaoPlacePools();
                var nikao = CurrentDragon;
                if (nikao == null || nikao.Owner != this) return;
                NikaoFlash(nikao, 0.5f, 4, 0xFC6600);
                foreach (var p in nikaoPools) NikaoThrow(nikao, p[0], p[1], 0xFFC600, 1.0f);
            });
            Later(2000, () =>
            {
                for (int x = NkX - 3; x <= NkX + 3; x++)
                    for (int y = NkY - 3; y <= NkY + 3; y++)
                        if (NikaoManhattan(x, y) <= 3 && (Math.Abs(x - NkX) > 1 || Math.Abs(y - NkY) > 1)) SetGround(x, y, floor);
            });
            Later(4000, () =>
            {
                if (nikaoPools.Count == 0) NikaoPlacePools();
                foreach (var p in nikaoPools) SetGround((int)p[0], (int)p[1], h);
                NikaoSurface(NkX + 0.5f, NkY + 0.5f);
            });
            Later(4600, () =>
            {
                foreach (var p in nikaoPools)
                    for (int x = -1; x <= 1; x++)
                        for (int y = -1; y <= 1; y++) SetGround((int)p[0] + x, (int)p[1] + y, h);
            });
        }

        private void NikaoPlacePools()
        {
            nikaoPools.Clear();
            var rand = wServer.logic.Behavior.Random;
            for (int tries = 0; tries < 2000 && nikaoPools.Count < 7; tries++)
            {
                int x = rand.Next(117, 140), y = rand.Next(71, 93);
                if (Math.Max(Math.Abs(x - NkX), Math.Abs(y - NkY)) < 4) continue;
                if (nikaoPools.Any(p => Math.Max(Math.Abs(x - (int)p[0]), Math.Abs(y - (int)p[1])) < 5)) continue;
                nikaoPools.Add(new[] { x + 0.5f, y + 0.5f });
            }
        }

        private void NikaoThrow(Entity nikao, float x, float y, uint colour, float seconds)
        {
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, TargetId = nikao.Id, PosA = new Position { X = x, Y = y },
                PosB = new Position { X = nikao.X, Y = nikao.Y }, Color = new ARGB(colour), Duration = seconds
            }, null);
        }

        private void NikaoFlash(Entity nikao, float period, int times, uint colour)
        {
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = nikao.Id, PosA = new Position { X = period, Y = times }, Color = new ARGB(colour)
            }, null);
        }

        internal List<float[]> NikaoSpots()
        {
            var spots = new List<float[]>(nikaoPools);
            spots.Add(new[] { NkX + 0.5f, NkY + 0.5f });
            return spots;
        }

        internal void NikaoSurface(float px, float py)
        {
            if (First != LodDragon.Feargus) return;
            ushort water = Ground("LOD Water");
            int x = (int)px, y = (int)py;
            SetGround(x, y, water);
            SetGround(x - 1, y, water);
            SetGround(x + 1, y, water);
            SetGround(x, y - 1, water);
            SetGround(x, y + 1, water);
        }

        internal void NikaoP4()
        {
            var nikao = CurrentDragon;
            int birth = nikaoBirth;
            Later(4000, () => { if (nikao != null && nikao.Owner == this && birth == nikaoBirth) NikaoFlash(nikao, 3, 1, 0x0000FF); });
            Later(9090, () =>
            {
                if (nikao == null || nikao.Owner != this || birth != nikaoBirth || NikaoBody.Of(nikao) != NikaoMode.P4) return;
                foreach (var d in new[] { -10f, 10f })
                    foreach (var e in new[] { -10f, 10f })
                    {
                        float x = NkX + 0.5f + e, y = NkY + 0.5f + d;
                        NikaoThrow(nikao, x, y, 0x68DEFF, 1.6f);
                        Later(1600, () => { if (nikao.Owner == this && birth == nikaoBirth && NikaoBody.Of(nikao) == NikaoMode.P4) Add("LOD Blue Egg", x, y); });
                    }
            });
            ushort h = NikaoHazard(), floor = Ground("LOD Blue Tile"), water = Ground("LOD Water");
            Action<Func<int, int, bool>> layout = part =>
            {
                for (int x = NkLeft; x <= NkRight; x++)
                    for (int y = NkTop; y <= NkBottom; y++)
                        if (part(x, y)) SetGround(x, y, NikaoP4Hazard(x, y) ? h : floor);
            };
            Later(2000, () =>
            {
                for (int x = NkLeft; x <= NkRight; x++)
                    for (int y = NkTop; y <= NkBottom; y++)
                    {
                        if (NikaoBorder(x, y)) continue;
                        ushort g = Map[x, y].TileId;
                        if (g == h || g == water) SetGround(x, y, floor);
                    }
                layout((x, y) => Math.Abs(x - NkX) <= 1 && Math.Abs(y - NkY) <= 1);
            });
            Later(2800, () => layout((x, y) => NikaoManhattan(x, y) <= 3));
            Later(5300, () => layout((x, y) => (x - NkX) * (x - NkX) + (y - NkY) * (y - NkY) <= 56));
            Later(8100, () => layout((x, y) => true));
            string circle = First == LodDragon.Feargus ? "SetAlt1" : First == LodDragon.Limoz ? "SetAlt3" : First == LodDragon.Pyyr ? "SetAlt4" : "SetAlt2";
            Later(4000, () => { if (nikaoHelper != null) nikaoHelper.SetPresentationStyle(circle, now); });
            Later(9100, () => { if (nikaoHelper != null) nikaoHelper.SetPresentationStyle("", now); });
        }

        partial void NikaoDeathLine()
        {
            var nikao = CurrentDragon;
            if (nikao != null) NikaoBody.Set(nikao, NikaoMode.Dying);
            ushort h = NikaoHazard(), floor = Ground("LOD Blue Tile"), water = Ground("LOD Water");
            Later(2200, () =>
            {
                for (int x = NkLeft; x <= NkRight; x++)
                    for (int y = NkTop; y <= NkBottom; y++)
                    {
                        ushort g = Map[x, y].TileId;
                        if (g == h || g == water) SetGround(x, y, floor);
                    }
            });
            ushort eggType = Type("LOD Blue Egg");
            foreach (var egg in Enemies.Values.Where(en => en.ObjectType == eggType).ToList())
            {
                var en = egg;
                for (int k = 1; k <= 13; k++)
                {
                    int size = Math.Max(0, 180 - 14 * k);
                    Later(200 * k, () =>
                    {
                        en.Size = size;
                        en.UpdateCount++;
                    });
                }
                Later(2800, () => Remove(en));
            }
        }

        partial void NikaoDeath()
        {
            var statue = DeathStatueNow;
            for (int i = 1; i <= 4; i++)
            {
                string style = "SetAlt" + i;
                Later(2400 + 200 * (i - 1), () => { if (statue != null && statue.Owner == this) statue.SetPresentationStyle(style, now); });
            }
            Later(3000, () =>
            {
                ushort white = Ground("LOD White Tile");
                for (int x = NkX - 1; x <= NkX + 1; x++)
                    for (int y = NkY - 1; y <= NkY + 1; y++) SetGround(x, y, white);
            });
            var helper = nikaoHelper;
            nikaoHelper = null;
            Later(4000, () => Remove(helper));
            RemoveAll("LOD Nikao Shot Spawner 1", "LOD Nikao Shot Spawner 2", "LOD Azure Soul Shard");
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
