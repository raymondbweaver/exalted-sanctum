using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.logic.behaviors
{
    internal class JotunnShockwaves : Behavior
    {
        private const string Kind = "Jotunn Shockwave";
        private const double Spacing = 2.5;
        private readonly int firstMs, periodMs, fuseMs, stepMs;

        public JotunnShockwaves(int firstMs, int periodMs, int fuseMs, int stepMs)
        {
            this.firstMs = firstMs;
            this.periodMs = periodMs;
            this.fuseMs = fuseMs;
            this.stepMs = stepMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(firstMs, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time) && host.Owner != null)
            {
                double a = Random.NextDouble() * 2 * Math.PI;
                for (int i = 0; i < 9; i++)
                {
                    int k = i == 0 ? 0 : (i % 2 == 1 ? -(i + 1) / 2 : i / 2);
                    Entity w = Entity.Resolve(host.Manager, Kind);
                    w.Move((float)(host.X + k * Spacing * Math.Cos(a)), (float)(host.Y + k * Spacing * Math.Sin(a)));
                    JotunnShockwaveFire.Fuses.AddOrUpdate(w, new JotunnShockwaveFire.Fuse { Ms = fuseMs + i * stepMs });
                    host.Owner.EnterWorld(w);
                }
                cool = Cooldown.Rearm(cool, periodMs, time);
            }
            state = cool;
        }
    }

    internal class JotunnShockwaveFire : Behavior, IShootsProjectiles
    {
        internal sealed class Fuse { public int Ms; }
        internal static readonly ConditionalWeakTable<Entity, Fuse> Fuses = new ConditionalWeakTable<Entity, Fuse>();
        private const int GoneMs = 400;

        private sealed class FireState { public int Left; public bool Fired; }

        public IEnumerable<int> ProjectileIds { get { yield return 0; yield return 1; yield return 2; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Fuse f;
            state = new FireState { Left = Fuses.TryGetValue(host, out f) ? f.Ms : 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (FireState)state;
            s.Left -= time.thisTickTimes;
            if (s.Left > 0 || host.Owner == null) return;
            if (s.Fired)
            {
                host.Owner.LeaveWorld(host);
                return;
            }
            s.Fired = true;
            s.Left = GoneMs;
            double a = Random.NextDouble() * 2 * Math.PI, gap = 120 * Math.PI / 180;
            GalleonShots.Ring(host, time, 0, 3, gap, a);
            if (!Alive(host, "New Frosted Troll")) GalleonShots.Ring(host, time, 1, 3, gap, a + Math.PI / 3);
            if (!Alive(host, "New Frosted Ogre")) GalleonShots.Ring(host, time, 2, 3, gap, a - Math.PI / 6);
        }

        private static bool Alive(Entity host, string kind)
        {
            ushort type;
            return host.Manager.GameData.IdToObjectType.TryGetValue(kind, out type) && host.GetNearestEntity(40, type) != null;
        }
    }

    internal class LeaveBehind : Behavior
    {
        private readonly string kind;
        private readonly int periodMs;

        public LeaveBehind(string kind, int periodMs)
        {
            this.kind = kind;
            this.periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time) && host.Owner != null)
            {
                Entity e = Entity.Resolve(host.Manager, kind);
                e.Move((int)host.X + 0.5f, (int)host.Y + 0.5f);
                host.Owner.EnterWorld(e);
                cool = Cooldown.Rearm(cool, periodMs, time);
            }
            state = cool;
        }
    }

    internal class JotunnFrostPatch : Behavior
    {
        private readonly int lastMs;

        public JotunnFrostPatch(int lastMs)
        {
            this.lastMs = lastMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            ushort rock, frost;
            if (world == null || !world.Manager.GameData.IdToTileType.TryGetValue("Jotunn Rock", out rock) ||
                !world.Manager.GameData.IdToTileType.TryGetValue("Jotunn Frost", out frost))
                return;
            var turned = new List<IntPoint>();
            int cx = (int)host.X, cy = (int)host.Y;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (Math.Abs(dx) + Math.Abs(dy) > 2 || x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height || world.Map[x, y].TileId != rock) continue;
                    Set(world, x, y, frost);
                    turned.Add(new IntPoint(x, y));
                }
            world.Timers.Add(new WorldTimer(lastMs, (w, t) =>
            {
                foreach (IntPoint p in turned)
                    if (w.Map[p.X, p.Y].TileId == frost) Set(w, p.X, p.Y, rock);
                if (host.Owner == w) w.LeaveWorld(host);
            }));
        }

        internal static void Set(World world, int x, int y, ushort type)
        {
            WmapTile tile = world.Map[x, y].Clone();
            tile.TileId = type;
            world.Map[x, y] = tile;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class JotunnMapClean : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            ushort jotunn, rock, frost;
            if (world == null || !world.Manager.GameData.IdToObjectType.TryGetValue("Jotunn", out jotunn) ||
                host.GetNearestEntity(40, jotunn) != null)
                return;
            if (world.Manager.GameData.IdToTileType.TryGetValue("Jotunn Rock", out rock) &&
                world.Manager.GameData.IdToTileType.TryGetValue("Jotunn Frost", out frost))
                for (int y = (int)host.Y - 18; y <= (int)host.Y + 18; y++)
                    for (int x = (int)host.X - 18; x <= (int)host.X + 18; x++)
                        if (x >= 0 && y >= 0 && x < world.Map.Width && y < world.Map.Height && world.Map[x, y].TileId == frost)
                            JotunnFrostPatch.Set(world, x, y, rock);
            world.LeaveWorld(host);
        }
    }

    internal class SeenRealmWide : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => e.Host.Owner?.SeenEverywhere.Remove(e.Host);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner != null && !host.Owner.SeenEverywhere.Contains(host)) host.Owner.SeenEverywhere.Add(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
