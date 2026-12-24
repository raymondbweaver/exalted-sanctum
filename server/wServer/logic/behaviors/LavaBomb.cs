using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.terrain;

namespace wServer.logic.behaviors
{
    internal class LavaBomb : Behavior
    {
        private const string Blend = "Abyss Lava Blend", FortLava = "Abyss Fort Tile Lava", Fort = "Abyss Fort Tile",
            Clean = "Abyss Fort Tile Clean", Checker = "Abyss Fort Tile Checkboard";
        private static readonly string[] Floors = {Fort, Clean, Checker, "Abyss Fort Tile Dual", "Abyss Fort Tile Symbol", "Abyss Fort Tile Dark"};

        private static readonly float[] SpotX = {4, 4.6f, 0, -4.6f, -4, -4.6f, 0, 4.6f};
        private static readonly float[] SpotY = {0, -4.6f, -4, -4.6f, 0, 4.6f, 4, 4.6f};
        private static readonly int[][] Rings =
        {
            new[] {0, 0},
            new[] {1, 0, -1, 0, 0, 1, 0, -1},
            new[] {1, 1, -1, 1, 1, -1, -1, -1},
            new[] {2, 0, -2, 0, 0, 2, 0, -2},
            new[] {2, 1, 2, -1, -2, 1, -2, -1, 1, 2, -1, 2, 1, -2, -1, -2},
        };

        private static readonly ConditionalWeakTable<Entity, List<Patch>> Patches = new ConditionalWeakTable<Entity, List<Patch>>();

        private readonly Cooldown coolDown;
        private readonly int coolDownOffset;
        private readonly bool round;

        private sealed class BombState
        {
            public int Cool, Next;
        }

        public LavaBomb(Cooldown coolDown, int coolDownOffset = 0, bool round = false)
        {
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.round = round;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BombState {Cool = Cooldown.OnEntry(coolDownOffset, time), Next = 2};
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (BombState) state;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            int spot = round ? s.Next : Random.Next(SpotX.Length);
            if (round) s.Next = (s.Next + SpotX.Length - 1)%SpotX.Length;
            Throw(host, host.X + SpotX[spot], host.Y + SpotY[spot]);
            s.Cool += coolDown.Next(Random);
        }

        private static void Throw(Entity host, float tx, float ty)
        {
            World w = host.Owner;
            if (w == null) return;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xffffc600),
                TargetId = host.Id,
                PosA = new Position {X = tx, Y = ty},
                PosB = new Position {X = host.X, Y = host.Y},
                Duration = 1.6f,
            }, null);
            var patch = new Patch(w, (int) tx, (int) ty);
            if (patch.Count == 0) return;
            Patches.GetOrCreateValue(host).Add(patch);
            w.Timers.Add(new WorldTimer(1800, (ww, t) => patch.Warn()));
            w.Timers.Add(new WorldTimer(2400, (ww, t) => patch.Lava(0, false)));
            w.Timers.Add(new WorldTimer(3000, (ww, t) => { patch.Lava(1, false); patch.Lava(0, true); }));
            w.Timers.Add(new WorldTimer(3600, (ww, t) => { patch.Lava(2, true); patch.Lava(3, false); patch.Lava(1, true); }));
            w.Timers.Add(new WorldTimer(4400, (ww, t) => { patch.Lava(4, false); patch.Lava(3, true); }));
            w.Timers.Add(new WorldTimer(5400, (ww, t) => { patch.Lava(4, true); patch.Done = true; }));
            w.Timers.Add(new WorldTimer(9500, (ww, t) => patch.Revert()));
        }

        internal static void Clear(Entity host, bool all)
        {
            List<Patch> list;
            if (!Patches.TryGetValue(host, out list)) return;
            foreach (Patch p in list)
                if (all || p.Done) p.Revert(all);
            if (all) list.Clear();
        }

        private sealed class Patch
        {
            private readonly World world;
            private readonly List<IntPoint>[] tiles = new List<IntPoint>[Rings.Length];
            private readonly Dictionary<IntPoint, ushort> before = new Dictionary<IntPoint, ushort>();
            private readonly ushort blend, fortLava, fort, clean, checker;
            public bool Done, Reverted, Cancelled;
            public int Count { get { return before.Count; } }

            public Patch(World w, int cx, int cy)
            {
                world = w;
                var dat = w.Manager.GameData;
                blend = dat.IdToTileType[Blend];
                fortLava = dat.IdToTileType[FortLava];
                fort = dat.IdToTileType[Fort];
                clean = dat.IdToTileType[Clean];
                checker = dat.IdToTileType[Checker];
                var floors = new HashSet<ushort>();
                foreach (string f in Floors) floors.Add(dat.IdToTileType[f]);
                for (int r = 0; r < Rings.Length; r++)
                {
                    tiles[r] = new List<IntPoint>();
                    for (int i = 0; i < Rings[r].Length; i += 2)
                    {
                        int x = cx + Rings[r][i], y = cy + Rings[r][i + 1];
                        if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) continue;
                        WmapTile tile = w.Map[x, y];
                        if (!floors.Contains(tile.TileId) || tile.ObjType != 0) continue;
                        tiles[r].Add(new IntPoint(x, y));
                        before[new IntPoint(x, y)] = tile.TileId;
                    }
                }
            }

            private void Set(IntPoint p, ushort id)
            {
                WmapTile tile = world.Map[p.X, p.Y].Clone();
                if (tile.TileId == id) return;
                tile.TileId = id;
                world.Map[p.X, p.Y] = tile;
            }

            public void Warn()
            {
                if (Cancelled) return;
                foreach (IntPoint p in tiles[4])
                    if (before[p] == clean) { Set(p, fort); before[p] = fort; }
            }

            public void Lava(int ring, bool full)
            {
                if (Cancelled) return;
                foreach (IntPoint p in tiles[ring])
                    Set(p, full || before[p] == checker ? blend : fortLava);
            }

            public void Revert(bool fast = false)
            {
                if (Reverted) return;
                Reverted = Cancelled = true;
                for (int r = Rings.Length - 1; r >= 0; r--)
                {
                    int ring = r, step = Rings.Length - 1 - r;
                    world.Timers.Add(new WorldTimer(fast ? 200 : 200*step + 1, (w, t) =>
                    {
                        foreach (IntPoint p in tiles[ring]) Set(p, before[p] == checker ? checker : fortLava);
                    }));
                    world.Timers.Add(new WorldTimer(fast ? 400 : 200*step + 200, (w, t) =>
                    {
                        foreach (IntPoint p in tiles[ring]) Set(p, before[p]);
                    }));
                }
            }
        }
    }

    internal class ClearLavaBombs : Behavior
    {
        private readonly bool onDeath;

        public ClearLavaBombs(bool onDeath = false)
        {
            this.onDeath = onDeath;
        }

        protected internal override void Resolve(State parent)
        {
            if (onDeath)
                parent.Death += (sender, e) => LavaBomb.Clear(e.Host, true);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (!onDeath) LavaBomb.Clear(host, false);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
