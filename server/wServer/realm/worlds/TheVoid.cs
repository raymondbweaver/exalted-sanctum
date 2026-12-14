using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public class TheVoid : World
    {
        public const string MAP = "wServer.realm.worlds.thevoid.jm";

        internal const int Mid = 36;
        internal const float MidX = 36.5f, MidY = 36.5f;
        internal const float BossX = 36.5f, BossY = 17.5f;
        internal const double PlatformReach = 17.5, OrbitReach = 18.5;

        public TheVoid()
        {
            Name = "The Void";
            Background = 0;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
        }

        internal readonly VoidShared Fight = new VoidShared();

        internal sealed class VoidShared
        {
            public int Down;
            public bool Paused, Sink;
            public bool ShootPaused;
        }

        private bool[,] disc;
        internal int Shrinks { get; private set; }
        internal bool Split1 { get; private set; }
        internal bool Split2 { get; private set; }

        internal double Orbit => OrbitReach - Shrinks;

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            disc = new bool[Map.Width, Map.Height];
            ushort platform = Ground("LH Void Platform");
            for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                    disc[x, y] = Map[x, y].TileId == platform;
            Add("LH Void Entity", BossX, BossY);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new TheVoid());
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        private ushort Ground(string id)
        {
            ushort t;
            return Manager.GameData.IdToTileType.TryGetValue(id, out t) ? t : (ushort) 0xffff;
        }

        private bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Map.Width && y < Map.Height;

        private void Set(int x, int y, ushort id)
        {
            if (!Inside(x, y) || id == 0xffff) return;
            var t = Map[x, y].Clone();
            if (t.TileId == id) return;
            t.TileId = id;
            Map[x, y] = t;
        }

        private bool IsPlatform(int x, int y) => Inside(x, y) && Map[x, y].TileId == Ground("LH Void Platform");

        internal void Landmarks(bool vertical)
        {
            string before = vertical ? "LH Void Landmark N" : "LH Void Landmark W", after = vertical ? "LH Void Landmark S" : "LH Void Landmark E";
            ushort a = Ground(before), c = Ground("LH Void Landmark C"), b = Ground(after);
            for (int d = -17; d <= 17; d++)
            {
                int x = vertical ? Mid : Mid + d, y = vertical ? Mid + d : Mid;
                if (IsPlatform(x, y)) Set(x, y, Math.Abs(d) <= 2 ? c : d < 0 ? a : b);
            }
        }

        internal void Banks(bool vertical)
        {
            ushort evil = Ground("Pure Evil");
            for (int d = -17; d <= 17; d++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = vertical ? Mid + side : Mid + d, y = vertical ? Mid + d : Mid + side;
                    if (IsPlatform(x, y)) Set(x, y, evil);
                }
            if (vertical) Split1 = true; else Split2 = true;
        }

        internal void Shrink()
        {
            var edge = new List<IntPoint>();
            for (int y = 1; y < Map.Height - 1; y++)
                for (int x = 1; x < Map.Width - 1; x++)
                {
                    if (!disc[x, y]) continue;
                    bool outer = false;
                    for (int dy = -1; dy <= 1 && !outer; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (!disc[x + dx, y + dy]) { outer = true; break; }
                    if (outer) edge.Add(new IntPoint(x, y));
                }
            ushort evil = Ground("Pure Evil");
            foreach (var p in edge)
            {
                disc[p.X, p.Y] = false;
                if (IsPlatform(p.X, p.Y)) Set(p.X, p.Y, evil);
            }
            Shrinks++;
        }

        internal void Consume()
        {
            ushort evil = Ground("Pure Evil");
            for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                    if (disc[x, y]) { disc[x, y] = false; if (IsPlatform(x, y)) Set(x, y, evil); }
            Shrinks++;
        }

        private static readonly int[][] PentRows =
        {
            new[] { -3, -2, 2 }, new[] { -2, -3, -1 }, new[] { -2, 1, 3 }, new[] { -1, -3, 3 }, new[] { 0, -3, 4 }, new[] { 1, -3, 3 },
            new[] { 2, -3, 3 }, new[] { 3, -2, 3 }, new[] { 4, -1, 1 }
        };

        private readonly List<Entity> laid = new List<Entity>();

        internal void PaintStep(int step)
        {
            var ids = new ushort[TheVoidFloors.Grounds.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = Ground(TheVoidFloors.Grounds[i]);
            sbyte[] s = TheVoidFloors.Steps[step];
            for (int i = 0; i + 2 < s.Length; i += 3) Set(Mid + s[i], Mid + s[i + 1], ids[s[i + 2]]);
            var keep = new List<Entity>();
            foreach (var e in laid)
                if (step == 4 && e.ObjectDesc.ObjectId == "shtrs The Cursed Crown") keep.Add(e);
                else if (e.Owner != null) LeaveWorld(e);
            laid.Clear();
            laid.AddRange(keep);
            if (step == 2)
            {
                int n = 0;
                foreach (var row in PentRows)
                    for (int x = row[1]; x <= row[2]; x++)
                    {
                        n++;
                        laid.Add(Add("LH Pent " + n, MidX + x, MidY + row[0]));
                    }
            }
        }

        internal void Crown()
        {
            Entity crown = Add("shtrs The Cursed Crown", MidX, MidY - 2);
            crown.SwitchToTree(new logic.State("still"));
            crown.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = -1 });
            laid.Add(crown);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
