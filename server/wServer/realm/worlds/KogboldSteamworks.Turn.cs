using System;
using System.Collections.Generic;
using System.Linq;

namespace wServer.realm.worlds
{
    public partial class KogboldSteamworks
    {
        private sealed class BossTurn
        {
            public string Name;
            public int[] M;
            public int Ox, Oy, Weight;
            public Dictionary<string, string> Decor;
            public Dictionary<ushort, ushort> Tiles;
        }

        private static Dictionary<string, string> Pairs(params string[] p)
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i + 1 < p.Length; i += 2) { d["KSW " + p[i]] = "KSW " + p[i + 1]; d["KSW " + p[i + 1]] = "KSW " + p[i]; }
            return d;
        }

        private static readonly BossTurn[] Turns =
        {
            new BossTurn { Name = "machine", M = new[] { 1, 0, 0, 1 }, Weight = 2, Decor = new Dictionary<string, string>() },
            new BossTurn { Name = "machine-turned", M = new[] { 0, 1, 1, 0 }, Ox = 202, Oy = 42, Weight = 1,
                Decor = Pairs("Iron Path Vertical", "Iron Path Horizontal", "Iron Bend TR", "Iron Bend BL", "Iron Edge Top", "Iron Edge Left",
                    "Iron Edge Right", "Iron Edge Bottom", "Small Steel Cover 2", "Small Steel Cover 3") },
            new BossTurn { Name = "machine-mirrored", M = new[] { -1, 0, 0, 1 }, Ox = 473, Oy = 136, Weight = 1,
                Decor = Pairs("Iron Bend TR", "Iron Bend TL", "Iron Bend BR", "Iron Bend BL", "Iron Edge Left", "Iron Edge Right",
                    "Small Steel Cover 1", "Small Steel Cover 2", "Small Steel Cover 3", "Small Steel Cover 4") }
        };

        internal int TurnPick = -1;

        private BossTurn turn = Turns[0];

        internal string TurnName { get { return turn.Name; } }

        private BossTurn PickTurn(Random rnd)
        {
            if (TurnPick >= 0 && TurnPick < Turns.Length) return Turns[TurnPick];
            int roll = rnd.Next(Turns.Sum(t => t.Weight));
            foreach (var t in Turns)
                if ((roll -= t.Weight) < 0) return t;
            return Turns[0];
        }

        internal void ToWorld(ref float x, ref float y)
        {
            var m = turn.M;
            float nx = m[0] * x + m[1] * y + turn.Ox, ny = m[2] * x + m[3] * y + turn.Oy;
            x = nx;
            y = ny;
        }

        internal void ToParty(ref float x, ref float y)
        {
            var m = turn.M;
            float dx = x - turn.Ox, dy = y - turn.Oy;
            x = m[0] * dx + m[2] * dy;
            y = m[1] * dx + m[3] * dy;
        }

        private float WorldX(float x, float y) { ToWorld(ref x, ref y); return x; }
        private float WorldY(float x, float y) { ToWorld(ref x, ref y); return y; }

        private void TileToWorld(ref int x, ref int y)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            ToWorld(ref fx, ref fy);
            x = (int)Math.Floor(fx);
            y = (int)Math.Floor(fy);
        }

        internal double AngleToWorld(double degrees)
        {
            var m = turn.M;
            double r = degrees * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r);
            return Math.Atan2(m[2] * c + m[3] * s, m[0] * c + m[1] * s) * 180 / Math.PI;
        }

        private ushort TurnedGround(string name)
        {
            name = name.Trim();
            string to;
            if (turn.Decor.TryGetValue(name, out to)) name = to;
            else if (turn.M[0] != 1 || turn.M[3] != 1)
            {
                ushort g = Ground(Turned(name, turn.M));
                if (g != 0) return g;
            }
            return Ground(name);
        }

        private void BossGround(int x, int y, ushort ground)
        {
            TileToWorld(ref x, ref y);
            SetGround(x, y, ground);
        }

        private void BossObject(int x, int y, ushort type)
        {
            TileToWorld(ref x, ref y);
            PutObject(x, y, type);
        }

        private Entity BossAdd(string name, float x, float y)
        {
            ToWorld(ref x, ref y);
            return Add(name, x, y);
        }

        internal bool InBoss(Entity e, float left, float top, float right, float bottom)
        {
            float x = e.X, y = e.Y;
            ToParty(ref x, ref y);
            return x >= left && x <= right + 1 && y >= top && y <= bottom + 1;
        }

        internal float MiddleX { get { return WorldX(MachineMiddleX, MachineMiddleY); } }
        internal float MiddleY { get { return WorldY(MachineMiddleX, MachineMiddleY); } }

        internal float RoomLeft { get { return Math.Min(WorldX(MachineLeft, MachineTop), WorldX(MachineRight, MachineBottom)); } }
        internal float RoomRight { get { return Math.Max(WorldX(MachineLeft, MachineTop), WorldX(MachineRight, MachineBottom)); } }
        internal float RoomTop { get { return Math.Min(WorldY(MachineLeft, MachineTop), WorldY(MachineRight, MachineBottom)); } }
        internal float RoomBottom { get { return Math.Max(WorldY(MachineLeft, MachineTop), WorldY(MachineRight, MachineBottom)); } }

        private static Piece TurnedMachine(BossTurn t)
        {
            if (t.M[0] == 1 && t.M[3] == 1) return machinePiece;
            var p = machinePiece;
            Func<int, int, int> to = (x, y) =>
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                int nx = (int)Math.Floor(t.M[0] * fx + t.M[1] * fy + t.Ox), ny = (int)Math.Floor(t.M[2] * fx + t.M[3] * fy + t.Oy);
                return nx + ny * Size;
            };
            var d = p.Doors[0];
            var at = At(d);
            int door = to(at.X, at.Y);
            var step = Step(d.Side);
            int sx = t.M[0] * step.X + t.M[1] * step.Y, sy = t.M[2] * step.X + t.M[3] * step.Y;
            char side = sx > 0 ? 'E' : sx < 0 ? 'W' : sy > 0 ? 'S' : 'N';
            int dx = door % Size, dy = door / Size;
            return new Piece
            {
                Name = t.Name, Kind = p.Kind, Room = p.Room, Map = p.Map, Left = p.Left, Top = p.Top, Right = p.Right, Bottom = p.Bottom,
                SeedX = p.SeedX, SeedY = p.SeedY, From = p.Cells, Turn = t,
                Cells = p.Cells.Select(c => to(c % Size, c / Size)).ToArray(),
                Doors = new[] { new Doorway { Side = side, Line = side == 'E' || side == 'W' ? dx : dy, Mid = side == 'E' || side == 'W' ? dy : dx } }
            };
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
