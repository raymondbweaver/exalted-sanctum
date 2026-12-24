using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Game;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal class DeadwaterHealthScale : Behavior
    {
        private readonly double share;

        public DeadwaterHealthScale(double sharePerPlayer)
        {
            share = sharePerPlayer;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            int players = Math.Max(1, host.Owner.Players.Count);
            int counted = state == null ? 1 : (int)state;
            if (players > counted)
            {
                int add = (int)(enemy.BaseMaxHP * share) * (players - counted);
                enemy.MaxHP += add;
                enemy.HP += add;
                host.UpdateCount++;
                counted = players;
            }
            state = counted;
        }
    }

    internal class DeadwaterCannon : Behavior
    {
        private readonly int[] projectiles;
        private readonly int coolDown;
        private readonly int coolDownOffset;
        private readonly double range;

        private sealed class CannonState
        {
            public double? Angle;
            public int Cool;
        }

        public DeadwaterCannon(int coolDown, int coolDownOffset = 0, double range = 35, params int[] projectiles)
        {
            this.projectiles = projectiles.Length == 0 ? new[] { 0 } : projectiles;
            this.coolDown = coolDown;
            this.coolDownOffset = coolDownOffset;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var old = state as CannonState;
            state = new CannonState { Angle = old?.Angle, Cool = coolDownOffset < 0 ? Random.Next(coolDown) : coolDownOffset };
        }

        internal static double Aim(Entity host)
        {
            int x = (int)host.X, y = (int)host.Y;
            double angle;
            var docks = host.Owner as DeadwaterDocks;
            if (docks != null && host.ObjectDesc.ObjectId == "DWD Cannon" && docks.CannonAngle(x, y, out angle)) return angle;
            var jon = host.GetNearestEntity(30, host.Manager.GameData.IdToObjectType["DWD Jon Bilgewater the Pirate King"]) as Enemy;
            if (jon != null && host.ObjectDesc.ObjectId == "DWD Bilgewater Cannon 1")
                return host.X < jon.SpawnPoint.X ? 0 : 180;
            double best = 0;
            int most = -1;
            foreach (var (dx, dy, a) in new[] { (1, 0, 0.0), (0, 1, 90.0), (-1, 0, 180.0), (0, -1, 270.0) })
            {
                int n = 0;
                for (int i = 1; i <= 10; i++)
                {
                    int tx = x + dx * i, ty = y + dy * i;
                    if (tx < 0 || ty < 0 || tx >= host.Owner.Map.Width || ty >= host.Owner.Map.Height) break;
                    var tile = host.Owner.Map[tx, ty];
                    if (tile.ObjType != 0) break;
                    TileDesc desc;
                    if (!host.Manager.GameData.Tiles.TryGetValue(tile.TileId, out desc) || desc.NoWalk || desc.MaxDamage > 0) continue;
                    n++;
                }
                if (n > most) { most = n; best = a; }
            }
            return best;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var cs = state as CannonState;
            if (cs == null || host.Owner == null) return;
            if (cs.Angle == null) cs.Angle = Aim(host);
            cs.Cool -= time.thisTickTimes;
            if (cs.Cool > 0) return;
            if (host.GetNearestEntity(range, null) == null) { cs.Cool = 200; return; }
            Fire(host, projectiles[projectiles.Length == 1 ? 0 : Random.Next(projectiles.Length)], cs.Angle.Value, time);
            cs.Cool += coolDown;
            if (cs.Cool < -time.thisTickTimes) cs.Cool = coolDown;
        }

        internal static void Fire(Entity host, int id, double angle, RealmTime time)
        {
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double a = angle * Math.PI / 180;
            ShotStart.FireOffset(host, desc, 0.5 * Math.Cos(a), 0.5 * Math.Sin(a), pos =>
            {
                var prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)a);
                host.Owner.EnterWorld(prj);
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prj.ProjectileId,
                    OwnerId = host.Id,
                    Position = pos,
                    Angle = (float)a,
                    Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType,
                    AngleIncrement = 0,
                    NumShots = 1,
                }, null);
            });
        }

    }

    internal class JonSideCannon : Behavior
    {
        private static readonly double[] GapDeciles = { 1.62, 4.25, 6.23, 7.05, 8.06, 9.28, 10.49, 11.5, 13.31, 15.54, 22.96 };
        public const int LoadMs = 4040, FirstSpreadMs = 9310, KindMs = 15000;
        private readonly double range;

        private sealed class S
        {
            public int Ms, Cool;
            public double? Angle;
            public int Second;
        }

        public JonSideCannon(double range) { this.range = range; }

        internal static int Gap()
        {
            double u = Random.NextDouble() * 10;
            int i = Math.Min(9, (int)u);
            return (int)(1000 * (GapDeciles[i] + (u - i) * (GapDeciles[i + 1] - GapDeciles[i])));
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var docks = host.Owner as DeadwaterDocks;
            int second = Random.Next(2) == 0 ? 2 : 3;
            if (docks != null)
            {
                if (docks.JonCannonKind == 0) docks.JonCannonKind = second;
                second = docks.JonCannonKind;
            }
            state = new S { Cool = LoadMs + Random.Next(FirstSpreadMs), Second = second };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            if (s.Angle == null) s.Angle = DeadwaterCannon.Aim(host);
            s.Ms += time.thisTickTimes;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            if (host.GetNearestEntity(range, null) == null) { s.Cool = 200; return; }
            int kind = s.Ms < LoadMs + KindMs ? 0 : s.Ms < LoadMs + 2 * KindMs ? s.Second : 4;
            DeadwaterCannon.Fire(host, kind, s.Angle.Value, time);
            s.Cool += Gap();
        }
    }

    internal class DeadwaterShipBreak : Behavior
    {
        private const int BreakMs = 2250;
        private const int Burst = 20;
        private const int TrickleMs = 10000;
        private static readonly string[] Cracks = { "DWD King Wood Crack 1", "DWD King Wood Crack 2", "DWD King Wood Crack 3", "DWD King Wood Crack 4" };
        private static readonly int[,] CrackedWalls =
        {
            { -12, -14 }, { -6, -14 }, { 6, -14 }, { -14, -12 }, { 14, -11 }, { -14, -10 }, { 14, -9 }, { -14, -8 }, { 14, -7 }, { -14, -6 },
            { -14, -5 }, { 14, -5 }, { -14, -3 }, { 14, -2 }, { -14, -1 }, { 14, 0 }, { -14, 1 }, { 14, 1 }, { -14, 3 }, { -14, 4 }, { 14, 4 },
            { -14, 6 }, { -14, 7 }, { 14, 7 }, { -14, 9 }, { -14, 10 }, { 14, 10 }, { -14, 11 }, { 14, 11 }, { -13, 12 }, { -10, 12 },
            { -9, 12 }, { -7, 12 }, { -5, 12 }, { -3, 12 }, { -1, 12 }, { 1, 12 }, { 3, 12 }, { 4, 12 }, { 5, 12 }, { 7, 12 }, { 8, 12 },
            { 10, 12 }, { 12, 12 }
        };
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, List<Entity>> Laid =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, List<Entity>>();
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, List<IntPoint>> Hull =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, List<IntPoint>>();

        private readonly int lay;
        private readonly int sink;

        public DeadwaterShipBreak(int lay, int sink)
        {
            this.lay = lay;
            this.sink = sink;
        }

        internal static IEnumerable<IntPoint> Room(Enemy jon, int left = 11, int top = 10, int right = 11, int bottom = 9)
        {
            int cx = (int)jon.SpawnPoint.X, cy = (int)jon.SpawnPoint.Y;
            for (int y = cy - top; y <= cy + bottom; y++)
                for (int x = cx - left; x <= cx + right; x++)
                    yield return new IntPoint(x, y);
        }

        private static bool Inside(World w, int x, int y) => x >= 0 && y >= 0 && x < w.Map.Width && y < w.Map.Height;

        private static void SetGround(World w, int x, int y, ushort type)
        {
            if (!Inside(w, x, y)) return;
            var t = w.Map[x, y].Clone();
            t.TileId = type;
            w.Map[x, y] = t;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            var jon = host as Enemy;
            if (w == null || jon == null) return;
            var dat = host.Manager.GameData;
            ushort wood = dat.IdToTileType["DWD King Wood"], cracked = dat.IdToTileType["DWD King Wood Crack"],
                water = dat.IdToTileType["DWD Water"], noWalk = dat.IdToTileType["DWD King Wood NoWalk"], dark = dat.IdToTileType["DWD Dark Water"];
            var laid = Laid.GetOrCreateValue(host);

            foreach (var crack in laid)
            {
                int x = (int)crack.X, y = (int)crack.Y;
                if (crack.Owner != null) w.LeaveWorld(crack);
                var anim = Entity.Resolve(host.Manager, crack.ObjectDesc.ObjectId + " Anim");
                anim.Move(crack.X, crack.Y);
                w.EnterWorld(anim);
                if (w.Map[x, y].TileId == wood) SetGround(w, x, y, cracked);
                var moving = anim;
                w.Timers.Add(new WorldTimer(BreakMs, (world, t) =>
                {
                    if (world.Map[x, y].TileId == cracked) SetGround(world, x, y, water);
                    if (moving.Owner != null) world.LeaveWorld(moving);
                }));
            }
            laid.Clear();

            var free = Room(jon).Where(p => Inside(w, p.X, p.Y) && w.Map[p.X, p.Y].TileId == wood && w.Map[p.X, p.Y].ObjType == 0)
                .OrderBy(p => Random.Next()).Take(lay).ToList();
            foreach (var p in free)
            {
                var crack = Entity.Resolve(host.Manager, Cracks[Random.Next(Cracks.Length)]);
                crack.Move(p.X + 0.5f, p.Y + 0.5f);
                w.EnterWorld(crack);
                laid.Add(crack);
            }

            if (sink == 0) return;
            List<IntPoint> hull;
            if (!Hull.TryGetValue(host, out hull))
            {
                hull = Room(jon, 14, 15, 14, 12).Where(p => Inside(w, p.X, p.Y) && w.Map[p.X, p.Y].TileId == noWalk)
                    .OrderBy(p => p.X > jon.SpawnPoint.X).ThenBy(p => Random.Next()).ToList();
                Hull.Add(host, hull);
            }
            int share = sink < 0 ? hull.Count : Math.Min(sink, hull.Count);
            var now = hull.Take(share).ToList();
            hull.RemoveRange(0, share);
            bool last = hull.Count == 0;
            int cx = (int)jon.SpawnPoint.X, cy = (int)jon.SpawnPoint.Y;
            int lastAt = 0;
            var at = new int[now.Count];
            for (int i = 0; i < now.Count; i++)
            {
                at[i] = i < Burst ? 1 : 1000 + Random.Next(TrickleMs - 1000);
                lastAt = Math.Max(lastAt, at[i]);
            }
            for (int i = 0; i < now.Count; i++)
            {
                var p = now[i];
                bool final = last && at[i] == lastAt;
                w.Timers.Add(new WorldTimer(at[i], (world, t) =>
                {
                    if (world.Map[p.X, p.Y].TileId == noWalk) SetGround(world, p.X, p.Y, dark);
                    for (int k = 0; k < CrackedWalls.GetLength(0); k++)
                    {
                        int x = cx + CrackedWalls[k, 0], y = cy + CrackedWalls[k, 1];
                        if (final || (Math.Abs(x - p.X) <= 1 && Math.Abs(y - p.Y) <= 1)) CrackWall(world, x, y);
                    }
                }));
            }
        }

        private static void CrackWall(World w, int x, int y)
        {
            if (!Inside(w, x, y)) return;
            var dat = w.Manager.GameData;
            ushort whole = dat.IdToObjectType["DWD Ship Wall"], broken = dat.IdToObjectType["DWD Ship Wall Cracked"];
            var tile = w.Map[x, y];
            if (tile.ObjType == whole)
            {
                var gone = tile.Clone();
                gone.ObjType = 0;
                w.Map[x, y] = gone;
                w.Timers.Add(new WorldTimer(1, (world, t) =>
                {
                    if (world.Map[x, y].ObjType != 0) return;
                    var back = world.Map[x, y].Clone();
                    back.ObjType = broken;
                    back.ObjId = world.GetNextEntityId();
                    back.ObjectDesc = dat.ObjectDescs[broken];
                    world.Map[x, y] = back;
                }));
                return;
            }
            var wall = w.StaticObjects.Values.FirstOrDefault(o => o.ObjectType == whole && (int)o.X == x && (int)o.Y == y);
            if (wall == null) return;
            w.LeaveWorld(wall);
            var crack = Entity.Resolve(w.Manager, "DWD Ship Wall Cracked");
            crack.Move(x + 0.5f, y + 0.5f);
            w.EnterWorld(crack);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class DeadwaterSealExit : Behavior
    {
        private static readonly int[] Steps = { 0, 1985, 3425, 4450 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            var jon = host as Enemy;
            if (w == null || jon == null) return;
            var dat = host.Manager.GameData;
            ushort wood = dat.IdToTileType["DWD King Wood"], noWalk = dat.IdToTileType["DWD King Wood NoWalk"];
            int cx = (int)jon.SpawnPoint.X, cy = (int)jon.SpawnPoint.Y;
            for (int k = 0; k < Steps.Length; k++)
            {
                int dx = 3 - k;
                w.Timers.Add(new WorldTimer(Steps[k] + 1, (world, t) =>
                {
                    foreach (int x in (dx == 0 ? new[] { cx } : new[] { cx - dx, cx + dx }))
                    {
                        for (int y = cy + 12; y <= cy + 18; y++)
                        {
                            if (y >= world.Map.Height || world.Map[x, y].ObjType != 0) continue;
                            var wall = Entity.Resolve(world.Manager, "DWD Ship Wall");
                            wall.Move(x + 0.5f, y + 0.5f);
                            world.EnterWorld(wall);
                        }
                        for (int y = cy + 10; y <= cy + 11; y++)
                        {
                            if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height || world.Map[x, y].TileId != wood) continue;
                            var tile = world.Map[x, y].Clone();
                            tile.TileId = noWalk;
                            world.Map[x, y] = tile;
                        }
                    }
                }));
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class DeadwaterReleaseParrots : Behavior
    {
        private readonly int delayMs, macaws;

        public DeadwaterReleaseParrots(int delayMs, int macaws)
        {
            this.delayMs = delayMs;
            this.macaws = macaws;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            var manager = host.Manager;
            var cage = host.GetNearestEntity(25, manager.GameData.IdToObjectType["DWD Parrot Cage"]);
            float x = cage?.X ?? host.X, y = cage?.Y ?? host.Y;
            w.Timers.Add(new WorldTimer(delayMs, (world, t) =>
            {
                if (host.Owner == null) return;
                foreach (var name in new[] { "DWD Massive Parrot" }.Concat(Enumerable.Repeat("DWD Macaw", macaws)))
                {
                    var bird = Entity.Resolve(manager, name);
                    bird.Move(x, y);
                    world.EnterWorld(bird);
                }
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class DeadwaterBlast : Behavior
    {
        private readonly float radius;
        private readonly int damage, effectMs, flightMs;
        private readonly ConditionEffectIndex effect;
        private readonly double range;
        private readonly uint color;
        private readonly bool armorPierce;
        private Cooldown coolDown;

        public DeadwaterBlast(double radius, int damage, Cooldown coolDown, double range = 0, int flightMs = 0, uint color = 0,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, double sight = 10, bool armorPierce = false)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.coolDown = coolDown.Normalize();
            this.range = range > 0 ? range : sight;
            this.flightMs = range > 0 ? flightMs : 0;
            this.color = color;
            this.effect = effect;
            this.effectMs = effectMs;
            this.armorPierce = armorPierce;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state as int? ?? 0) - time.thisTickTimes;
            if (cool <= 0 && host.Owner != null && !host.HasConditionEffect(ConditionEffects.Stunned))
            {
                var player = host.GetNearestEntity(range, null);
                if (player != null)
                {
                    var at = flightMs > 0 ? new Position { X = player.X, Y = player.Y } : new Position { X = host.X, Y = host.Y };
                    if (flightMs > 0)
                    {
                        host.Owner.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Throw,
                            Color = new ARGB(color),
                            TargetId = host.Id,
                            PosA = at,
                            PosB = new Position { X = host.X, Y = host.Y },
                            Duration = flightMs / 1000f,
                        }, null);
                        host.Owner.Timers.Add(new WorldTimer(flightMs, (world, t) => Blast(world, host, at)));
                    }
                    else
                        Blast(host.Owner, host, at);
                }
                cool = coolDown.Next(Random);
            }
            state = cool;
        }

        private void Blast(World world, Entity host, Position at)
        {
            if (world == null) return;
            world.BroadcastPacket(new AOEPacket
            {
                Position = at,
                Radius = radius,
                Damage = (ushort)damage,
                Effects = effect,
                EffectDuration = effectMs / 1000f,
                OriginType = host.ObjectType,
                ArmorPierce = armorPierce
            }, null);
            world.FoesAOE(at, radius, p =>
            {
                p.Damage(damage, host as Character, armorPierce);
                var e = p as Entity;
                if (effect != ConditionEffectIndex.Nothing && e != null)
                    e.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }
    }

    internal class DeadwaterBarrelBlast : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            w.BroadcastPacket(new AOEPacket { Position = at, Radius = 4.5f, Damage = 120, OriginType = host.ObjectType }, null);
            w.FoesAOE(at, 4.5f, p => p.Damage(120, host as Character, false));
            var self = host;
            w.Timers.Add(new WorldTimer(500, (world, t) => { if (self.Owner != null) world.LeaveWorld(self); }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class DeadwaterSandOnDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var w = e.Host.Owner;
                if (w == null) return;
                ushort sand = e.Host.Manager.GameData.IdToTileType["DWD Sand"];
                int cx = (int)e.Host.X, cy = (int)e.Host.Y, i = 0;
                foreach (var p in Enumerable.Range(0, 9).Select(k => new IntPoint(cx - 1 + k % 3, cy - 1 + k / 3)).OrderBy(p => Random.Next()).ToList())
                {
                    if (p.X < 0 || p.Y < 0 || p.X >= w.Map.Width || p.Y >= w.Map.Height || w.Map[p.X, p.Y].TileId == sand) continue;
                    var at = p;
                    w.Timers.Add(new WorldTimer(200 * i++ + 1, (world, t) =>
                    {
                        var tile = world.Map[at.X, at.Y];
                        if (tile.ObjType != 0) return;
                        var changed = tile.Clone();
                        changed.TileId = sand;
                        world.Map[at.X, at.Y] = changed;
                    }));
                }
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class DeadwaterCircle : CycleBehavior
    {
        private readonly float speed;
        private readonly float radius;

        public DeadwaterCircle(double speed, double radius)
        {
            this.speed = (float)speed;
            this.radius = (float)radius;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            var enemy = host as Enemy;
            if (enemy == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            float cx = enemy.SpawnPoint.X, cy = enemy.SpawnPoint.Y;
            double angle = host.X.CompareTo(cx) == 0 && host.Y.CompareTo(cy) == 0 ? 0 : Math.Atan2(host.Y - cy, host.X - cx);
            float step = host.GetSpeed(speed) * (time.thisTickTimes / 1000f);
            angle -= step / radius;
            var to = new Vector2(cx + (float)Math.Cos(angle) * radius, cy + (float)Math.Sin(angle) * radius) - new Vector2(host.X, host.Y);
            if (to.Length() > step) { to.Normalize(); to *= step; }
            host.ValidateAndMove(host.X + to.X, host.Y + to.Y);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal static class DeadwaterCrab
    {
        internal static bool OnShip(World w, float x, float y)
        {
            int tx = (int)x, ty = (int)y;
            if (w == null || tx < 0 || ty < 0 || tx >= w.Map.Width || ty >= w.Map.Height) return false;
            TileDesc desc;
            return w.Manager.GameData.Tiles.TryGetValue(w.Map[tx, ty].TileId, out desc) && desc.ObjectId != null && desc.ObjectId.StartsWith("DWD King");
        }

        internal static bool Step(Entity host, float tx, float ty)
        {
            float nx, ny;
            if (!Passability.Step((x, y) => host.Validate(x, y) && !OnShip(host.Owner, x, y), host.X, host.Y, tx, ty, out nx, out ny)) return false;
            host.Move(nx, ny);
            host.UpdateCount++;
            return true;
        }

        internal static Entity Prey(Entity host, double range)
        {
            return host.GetNearestEntity(range, true, p => !OnShip(host.Owner, p.X, p.Y));
        }
    }

    internal class DeadwaterCrabPatrol : Behavior
    {
        private const int StuckMs = 3000;
        private const int MaxSearch = 30000;

        private readonly float speed;

        public DeadwaterCrabPatrol(double speed)
        {
            this.speed = (float)speed;
        }

        private sealed class PatrolState
        {
            public int Target = -1, Last = -1, Stuck, Wait;
            public float BestDist = float.MaxValue;
            public List<IntPoint> Way = new List<IntPoint>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new PatrolState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as PatrolState;
            var docks = host.Owner as DeadwaterDocks;
            var spots = docks?.Layout?.RoomSpots;
            if (s == null || spots == null || spots.Count < 2 || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (s.Target < 0 && (s.Wait -= time.thisTickTimes) <= 0)
            {
                var near = Enumerable.Range(0, spots.Count).Where(i => i != s.Last)
                    .OrderBy(i => Dist(host, spots[i])).ToList();
                int here = near[0];
                if (Dist(host, spots[here]) < 9) { s.Last = here; near.RemoveAt(0); }
                var ways = Ways(host, spots);
                var open = near.Where(i => ways[i] != null).ToList();
                if (open.Count == 0) { s.Wait = StuckMs; return; }
                s.Target = open[Random.Next(Math.Min(3, open.Count))];
                s.Way = ways[s.Target];
                s.BestDist = float.MaxValue;
                s.Stuck = 0;
                if (s.Way.Count == 0) { s.Last = s.Target; s.Target = -1; return; }
            }
            if (s.Target < 0) return;
            if (s.Way.Count == 0) { s.Last = s.Target; s.Target = -1; return; }
            var to = s.Way[0];
            float dx = to.X + 0.5f - host.X, dy = to.Y + 0.5f - host.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.2f) { s.Way.RemoveAt(0); s.BestDist = float.MaxValue; return; }
            float step = Math.Min(d, host.GetSpeed(speed) * (time.thisTickTimes / 1000f));
            DeadwaterCrab.Step(host, host.X + dx / d * step, host.Y + dy / d * step);
            if (d < s.BestDist - 0.05f) { s.BestDist = d; s.Stuck = 0; }
            else if ((s.Stuck += time.thisTickTimes) >= StuckMs) { s.Last = -1; s.Target = -1; }
        }

        private static List<IntPoint>[] Ways(Entity host, List<int[]> spots)
        {
            var w = host.Owner;
            int sx = (int)host.X, sy = (int)host.Y, width = w.Map.Width;
            var from = new Dictionary<int, int> { { sx + sy * width, -1 } };
            var queue = new Queue<int>();
            queue.Enqueue(sx + sy * width);
            var ends = new int[spots.Count];
            for (int k = 0; k < ends.Length; k++) ends[k] = -1;
            int left = ends.Length;
            while (queue.Count > 0 && from.Count < MaxSearch && left > 0)
            {
                int i = queue.Dequeue(), x = i % width, y = i / width;
                for (int k = 0; k < ends.Length; k++)
                    if (ends[k] < 0 && Math.Abs(x - spots[k][0]) <= 1 && Math.Abs(y - spots[k][1]) <= 1) { ends[k] = i; left--; }
                foreach (var n in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int nx = x + n[0], ny = y + n[1], j = nx + ny * width;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= w.Map.Height || from.ContainsKey(j)) continue;
                    if (!host.Validate(nx + 0.5f, ny + 0.5f) || DeadwaterCrab.OnShip(w, nx + 0.5f, ny + 0.5f)) continue;
                    from[j] = i;
                    queue.Enqueue(j);
                }
            }
            var ways = new List<IntPoint>[spots.Count];
            for (int k = 0; k < ends.Length; k++)
            {
                if (ends[k] < 0) continue;
                var way = new List<IntPoint>();
                for (int i = ends[k]; i >= 0 && from[i] >= 0; i = from[i]) way.Insert(0, new IntPoint(i % width, i / width));
                ways[k] = way;
            }
            return ways;
        }

        private static float Dist(Entity host, int[] spot)
        {
            float dx = spot[0] + 0.5f - host.X, dy = spot[1] + 0.5f - host.Y;
            return dx * dx + dy * dy;
        }
    }

    internal class DeadwaterCrabChase : Behavior
    {
        private readonly float speed, range, stop;

        public DeadwaterCrabChase(double speed, double range, double stop)
        {
            this.speed = (float)speed;
            this.range = (float)range;
            this.stop = (float)stop;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            Crush(host);
            var prey = DeadwaterCrab.Prey(host, range);
            if (prey == null) return;
            float dx = prey.X - host.X, dy = prey.Y - host.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= stop) return;
            float step = Math.Min(d - stop, host.GetSpeed(speed) * (time.thisTickTimes / 1000f));
            DeadwaterCrab.Step(host, host.X + dx / d * step, host.Y + dy / d * step);
        }

        private static void Crush(Entity host)
        {
            var w = host.Owner;
            var dat = host.Manager.GameData;
            for (int y = (int)(host.Y - 1); y <= (int)(host.Y + 1); y++)
                for (int x = (int)(host.X - 1); x <= (int)(host.X + 1); x++)
                {
                    if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) continue;
                    if (Math.Abs(x + 0.5f - host.X) > 1.2f || Math.Abs(y + 0.5f - host.Y) > 1.2f) continue;
                    var tile = w.Map[x, y];
                    ObjectDesc desc;
                    if (tile.ObjType == 0 || !dat.ObjectDescs.TryGetValue(tile.ObjType, out desc)) continue;
                    if (!(desc.OccupySquare || desc.FullOccupy) || desc.ObjectId.Contains("Wall") || desc.Class == "Wall" || desc.Class == "CaveWall") continue;
                    var gone = tile.Clone();
                    gone.ObjType = 0;
                    w.Map[x, y] = gone;
                }
        }
    }

    internal class DeadwaterShipRefugeTransition : Transition
    {
        private readonly float range;
        private readonly int ms;

        public DeadwaterShipRefugeTransition(double range, int ms, string targetState) : base(targetState)
        {
            this.range = (float)range;
            this.ms = ms;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int held = state is int ? (int)state : 0;
            bool anyone = host.GetNearestEntity(range, true) != null;
            bool hiding = anyone && DeadwaterCrab.Prey(host, range) == null;
            held = hiding ? held + time.thisTickTimes : 0;
            state = held;
            return hiding && held >= ms;
        }
    }

    internal class DeadwaterFirstExposedTransition : Transition
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object> Staggered =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object>();

        public DeadwaterFirstExposedTransition(string targetState) : base(targetState)
        {
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            object done;
            if (!host.HasConditionEffect(ConditionEffects.Exposed) || Staggered.TryGetValue(host, out done)) return false;
            Staggered.Add(host, true);
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
