using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal static class ThicketStates
    {
        internal static bool Force(Entity e, string stateName, RealmTime time)
        {
            Tuple<State, loot.Loot> def;
            if (e == null || e.CurrentState == null || !e.Manager.Behaviors.Definitions.TryGetValue(e.ObjectType, out def)) return false;
            var target = Find(def.Item1, stateName);
            if (target == null || e.CurrentState.Is(target)) return false;
            e.ExitState(time);
            e.SwitchTo(target);
            return true;
        }

        private static State Find(State state, string name)
        {
            if (state.Name == name) return state;
            foreach (State i in state.States)
            {
                var found = Find(i, name);
                if (found != null) return found;
            }
            return null;
        }

        internal static bool In(Entity e, string stateName)
        {
            for (var s = e == null ? null : e.CurrentState; s != null; s = s.Parent)
                if (s.Name != null && s.Name.StartsWith(stateName)) return true;
            return false;
        }

        internal static Entity Find(World w, string name)
        {
            return w == null ? null : w.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name);
        }
    }

    internal class ThicketBomb : Behavior
    {
        private readonly double radius, range, minRange;
        private readonly int damage, flightMs, effectMs, coolDownOffset;
        private readonly uint color;
        private readonly ConditionEffectIndex effect;
        private readonly Position[] offsets;
        private readonly bool allBeyond;
        private Cooldown coolDown;

        public ThicketBomb(double radius, int damage, uint color, int flightMs, Cooldown coolDown, double range = 12,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, Position[] offsets = null, double minRange = 0,
            bool allBeyond = false, int coolDownOffset = 0)
        {
            this.radius = radius;
            this.damage = damage;
            this.color = color;
            this.flightMs = flightMs;
            this.coolDown = coolDown.Normalize();
            this.range = range;
            this.effect = effect;
            this.effectMs = effectMs;
            this.offsets = offsets;
            this.minRange = minRange;
            this.allBeyond = allBeyond;
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDownOffset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            cool -= time.thisTickTimes;
            if (cool <= 0)
            {
                foreach (var at in Targets(host)) Throw(host, at, radius, damage, color, flightMs, effect, effectMs);
                cool += coolDown.Next(Random);
            }
            state = cool;
        }

        private IEnumerable<Position> Targets(Entity host)
        {
            if (offsets != null)
            {
                foreach (var o in offsets) yield return new Position { X = host.X + o.X, Y = host.Y + o.Y };
                yield break;
            }
            if (allBeyond)
            {
                foreach (var p in host.Owner.Players.Values.Where(p => p.Dist(host) >= minRange && p.Dist(host) <= range).ToList())
                    yield return new Position { X = p.X, Y = p.Y };
                yield break;
            }
            Entity target = null;
            double best = double.MaxValue;
            foreach (var p in host.Owner.Players.Values)
            {
                double d = p.Dist(host);
                if (d >= minRange && d <= range && d < best) { best = d; target = p; }
            }
            if (target != null) yield return new Position { X = target.X, Y = target.Y };
        }

        internal static void Throw(Entity host, Position at, double radius, int damage, uint color, int flightMs, ConditionEffectIndex effect,
            int effectMs)
        {
            var world = host.Owner;
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | color),
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f
            }, null);
            ushort origin = host.ObjectType;
            world.Timers.Add(new WorldTimer(flightMs, (w, t) => Blast(w, at, radius, damage, color, origin, host as Character, effect, effectMs)));
        }

        internal static void Blast(World w, Position at, double radius, int damage, uint color, ushort origin, Character from,
            ConditionEffectIndex effect, int effectMs)
        {
            w.BroadcastPacket(new AOEPacket
            {
                Position = at,
                Radius = (float)radius,
                Damage = (ushort)damage,
                Effects = effectMs > 0 ? effect : 0,
                EffectDuration = effectMs / 1000f,
                OriginType = origin,
                Color = (int)(color & 0xffffff)
            }, null);
            w.FoesAOE(at, (float)radius, p =>
            {
                p.Damage(damage, from, false);
                if (effectMs > 0) (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }
    }

    internal class LightningCrosshair : Behavior
    {
        internal enum Mode { Chase, Travel, Circle }

        private readonly Mode mode;
        private readonly double speed, stopRange, angle, distance, radius, trigger, angularSpeed;
        private readonly int waitMs;
        private readonly bool aroundXolotl, randomAngle;

        internal const double StrikeRadius = 2.5, KillRadius = 1.5;
        internal const int StrikeDamage = 300, PetrifyMs = 1800, FlashMs = 1000;
        internal const uint Yellow = 0xffff00;

        public LightningCrosshair(Mode mode, double speed, double stopRange = 1.6, double angle = 0, double distance = 0, double radius = 0,
            double trigger = 2.8, double angularSpeed = 0, bool aroundXolotl = false, int waitMs = 0, bool randomAngle = false)
        {
            this.mode = mode;
            this.speed = speed;
            this.stopRange = stopRange;
            this.angle = angle * Math.PI / 180;
            this.distance = distance;
            this.radius = radius;
            this.trigger = trigger;
            this.angularSpeed = angularSpeed * Math.PI / 180;
            this.aroundXolotl = aroundXolotl;
            this.waitMs = waitMs;
            this.randomAngle = randomAngle;
        }

        private sealed class Run
        {
            public int Step;
            public int Ms, Age;
            public double Done, Around, Angle;
            public bool Chasing;
            public Position Anchor;
            public Entity Xolotl;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var r = new Run { Anchor = new Position { X = host.X, Y = host.Y }, Chasing = mode == Mode.Chase,
                Angle = randomAngle ? Random.NextDouble() * 2 * Math.PI : angle };
            if (mode == Mode.Circle) r.Around = Random.NextDouble() * 2 * Math.PI;
            state = r;
        }

        private Position Centre(Entity host, Run r)
        {
            if (aroundXolotl)
            {
                if (r.Xolotl == null || r.Xolotl.Owner != host.Owner) r.Xolotl = ThicketStates.Find(host.Owner, "Xolotl the Lightning God");
                if (r.Xolotl != null) return new Position { X = r.Xolotl.X, Y = r.Xolotl.Y };
            }
            return r.Anchor;
        }

        private static void Toward(Entity host, double x, double y, double step)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4) return;
            double go = Math.Min(step, d);
            host.ValidateAndMove(host.X + (float)(dx / d * go), host.Y + (float)(dy / d * go));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = (Run)state;
            int dt = time.thisTickTimes;
            r.Age += dt;
            double step = speed * dt / 1000.0;
            switch (r.Step)
            {
                case 0:
                    if (r.Chasing)
                    {
                        var p = host.GetNearestEntity(30, null);
                        if (p != null)
                        {
                            if (p.Dist(host) <= stopRange) Stop(host, r);
                            else Toward(host, p.X, p.Y, step);
                        }
                    }
                    else if (mode == Mode.Travel)
                    {
                        double go = Math.Min(step, distance - r.Done);
                        host.ValidateAndMove(host.X + (float)(go * Math.Cos(r.Angle)), host.Y + (float)(go * Math.Sin(r.Angle)));
                        r.Done += go;
                        if (r.Done >= distance - 1e-6)
                        {
                            if (waitMs > 0) r.Step = 3;
                            else Stop(host, r);
                        }
                    }
                    else
                    {
                        var c = Centre(host, r);
                        r.Around += angularSpeed * dt / 1000.0;
                        Toward(host, c.X + radius * Math.Cos(r.Around), c.Y + radius * Math.Sin(r.Around), step);
                        if (host.GetNearestEntity(trigger, null) != null) r.Chasing = true;
                    }
                    host.UpdateCount++;
                    break;
                case 3:
                    if (r.Age >= waitMs || host.GetNearestEntity(trigger, null) != null) Stop(host, r);
                    break;
                case 1:
                    r.Ms -= dt;
                    if (r.Ms <= 0) Strike(host, r, time);
                    break;
                default:
                    r.Ms -= dt;
                    if (r.Ms <= 0 && host.Owner != null) host.Owner.LeaveWorld(host);
                    break;
            }
        }

        private static void Stop(Entity host, Run r)
        {
            r.Step = 1;
            r.Ms = FlashMs;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing,
                TargetId = host.Id,
                PosA = new Position { X = 0.2f, Y = 5 },
                Color = new ARGB(0xff000000 | Yellow)
            }, null);
        }

        private static void Strike(Entity host, Run r, RealmTime time)
        {
            r.Step = 2;
            r.Ms = 200;
            var w = host.Owner;
            var at = new Position { X = host.X, Y = host.Y };
            var strike = XolotlRoom.Add(w, "Lightning Strike", at.X, at.Y);
            ThicketBomb.Blast(w, at, StrikeRadius, StrikeDamage, Yellow, strike.ObjectType, host as Character, ConditionEffectIndex.Petrified, PetrifyMs);
            var xolotl = ThicketStates.Find(w, "Xolotl the Lightning God");
            if (xolotl != null && xolotl.Dist(host) <= KillRadius && ThicketStates.In(xolotl, "huff"))
                ThicketStates.Force(xolotl, "struck", time);
        }
    }

    internal class XolotlTargets : Behavior
    {
        private readonly string kind;
        private readonly int everyMs, firstMs;
        private readonly bool groups, near;

        public XolotlTargets(string kind, int everyMs, int firstMs = 0, bool groups = false, bool near = false)
        {
            this.kind = kind;
            this.everyMs = everyMs;
            this.firstMs = firstMs;
            this.groups = groups;
            this.near = near;
        }

        private static readonly string[][] Fours =
        {
            new[] { "Lightning Target N", "Lightning Target E", "Lightning Target S", "Lightning Target W" },
            new[] { "Lightning Target NE", "Lightning Target NW", "Lightning Target SE", "Lightning Target SW" }
        };

        private sealed class Beat { public int Cool, Count; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Beat { Cool = firstMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = (Beat)state;
            b.Cool -= time.thisTickTimes;
            if (b.Cool > 0) return;
            b.Cool += everyMs;
            if (groups)
            {
                foreach (var n in Fours[b.Count++ % 2]) XolotlRoom.Add(host.Owner, n, host.X, host.Y);
                return;
            }
            bool out_ = near
                ? host.Owner.Enemies.Values.Any(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == kind && e.Dist(host) < 7)
                : host.Owner.Enemies.Values.Any(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == kind);
            if (!out_) XolotlRoom.Add(host.Owner, kind, host.X, host.Y);
        }
    }

    internal class ThicketStyleCycle : Behavior
    {
        private readonly string[] styles;
        private readonly int stepMs;

        public ThicketStyleCycle(int stepMs, params string[] styles)
        {
            this.styles = styles;
            this.stepMs = stepMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            host.SetPresentationStyle(styles[0], time);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle("", time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms / stepMs;
            ms += time.thisTickTimes;
            if (ms / stepMs != before) host.SetPresentationStyle(styles[(ms / stepMs) % styles.Length], time);
            state = ms;
        }
    }

    internal class XolotlCoward : Behavior
    {
        private readonly double range;
        private readonly string[] lines;

        public XolotlCoward(double range, params string[] lines)
        {
            this.range = range;
            this.lines = lines;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0 && host.Owner.Players.Values.Any(p => p.Dist(host) >= range))
            {
                host.Owner.BroadcastPacket(new TextPacket
                {
                    Name = "#" + host.ObjectDesc.ObjectId,
                    ObjectId = host.Id,
                    Stars = -1,
                    BubbleTime = 3,
                    Recipient = "",
                    Text = lines[Random.Next(lines.Length)],
                    CleanText = ""
                }, null);
                cool = 12000;
            }
            state = Math.Max(cool, 0);
        }
    }

    internal class ThicketRoom : Behavior
    {
        internal enum Call { DoradoWoke, Chant, Flood1, Flood2, Flood1Later, Flood2Later, RealmPortal }

        private readonly Call call;

        public ThicketRoom(Call call)
        {
            this.call = call;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var room = host.Owner as IXolotlRoom;
            switch (call)
            {
                case Call.DoradoWoke:
                    var thicket = host.Owner as SecludedThicket;
                    if (thicket != null) thicket.DoradoWoke();
                    break;
                case Call.Chant:
                    if (room != null) room.XolotlChant();
                    break;
                case Call.Flood1Later:
                    if (room != null)
                    {
                        var w = host.Owner;
                        var c = room.XolotlCentre;
                        w.Timers.Add(new WorldTimer(20500, (ww, t) => XolotlRoom.Flood(ww, c, 1, 15, 99)));
                        w.Timers.Add(new WorldTimer(22500, (ww, t) => XolotlRoom.Flood(ww, c, 1, 0, 99)));
                    }
                    break;
                case Call.RealmPortal:
                    if (room != null) XolotlRoom.Add(host.Owner, "Realm Portal", room.XolotlCentre.X, room.XolotlCentre.Y);
                    break;
                case Call.Flood2Later:
                    if (room != null)
                    {
                        var c2 = room.XolotlCentre;
                        host.Owner.Timers.Add(new WorldTimer(1800, (ww, t) => XolotlRoom.Flood(ww, c2, 2)));
                    }
                    break;
                case Call.Flood1:
                case Call.Flood2:
                    if (room != null) XolotlRoom.Flood(host.Owner, room.XolotlCentre, call == Call.Flood1 ? 1 : 2);
                    break;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ThicketDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                var thicket = host.Owner as SecludedThicket;
                switch (host.ObjectDesc.ObjectId)
                {
                    case "Tezcacoatl the Great Basilisk":
                        if (thicket != null) thicket.TezDied();
                        break;
                    case "Bird Tribesman":
                    case "Insect Tribesman":
                    case "Demon Tribesman":
                        if (thicket != null) thicket.TribesmanDied(host.ObjectDesc.ObjectId.Split(' ')[0]);
                        break;
                    case "Lightning Totem":
                        XolotlRoom.Add(host.Owner, "Lightning Totem Rubble", host.X, host.Y);
                        break;
                    case "El Dorado":
                        if (thicket != null) thicket.DoradoDied(host);
                        break;
                    case "Xolotl the Lightning God":
                        var room = host.Owner as IXolotlRoom;
                        if (room != null) room.XolotlDied(host);
                        break;
                }
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ThicketSpawn : Behavior
    {
        private readonly string[] names;
        private readonly float dx, dy;

        public ThicketSpawn(float dx, float dy, params string[] names)
        {
            this.names = names;
            this.dx = dx;
            this.dy = dy;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            foreach (var n in names) XolotlRoom.Add(host.Owner, n, host.X + dx, host.Y + dy);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ThicketFlash : Behavior
    {
        private readonly uint color;
        private readonly float period, repeats;

        public ThicketFlash(uint color, double period, double repeats)
        {
            this.color = color;
            this.period = (float)period;
            this.repeats = (float)repeats;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing,
                TargetId = host.Id,
                PosA = new Position { X = period, Y = repeats },
                Color = new ARGB(0xff000000 | color)
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal static class ThicketFire
    {
        private static readonly Random Rng = new Random();

        internal static void From(Entity host, int id, Position pos, double angleDeg, RealmTime time, int count = 1, double gapDeg = 0)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Rng.Next(desc.MinDamage, desc.MaxDamage));
            double first = angleDeg * Math.PI / 180, gap = gapDeg * Math.PI / 180;
            byte bullet = 0;
            for (int i = 0; i < count; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                host.Owner.EnterWorld(prj);
                if (i == 0) bullet = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = bullet,
                OwnerId = host.Id,
                Position = pos,
                Angle = (float)first,
                Damage = (short)dmg,
                BulletType = (byte)desc.BulletType,
                AngleIncrement = (float)gap,
                NumShots = (byte)count
            }, null);
        }
    }

    internal class DoradoMark : Behavior
    {
        private readonly bool threeQuarters, either;

        public DoradoMark(bool threeQuarters, bool either = false)
        {
            this.threeQuarters = threeQuarters;
            this.either = either;
        }

        private sealed class Mark
        {
            public int Ms, Lines, Gold, Floor;
            public bool Quarter;
            public int Side;
        }

        private static readonly int[] FloorAt = { 200, 800, 1400, 2000, 2600, 4600 };
        private static readonly int[] GoldAt = { 2400, 3000, 3600, 4200 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var m = new Mark { Quarter = either ? Random.Next(2) == 1 : threeQuarters, Side = Random.Next(4) };
            state = m;
            var thicket = host.Owner as SecludedThicket;
            if (thicket != null) thicket.DemonGrid(SafeBox(m));
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var m = state as Mark;
            var thicket = host.Owner as SecludedThicket;
            if (m == null || thicket == null) return;
            if (m.Floor < FloorAt.Length) foreach (var b in Boxes(m)) thicket.MarkFloor(b[0], b[1], b[2], b[3], false);
            thicket.DemonGrid(null);
        }

        private const int L = SecludedThicket.TempleLeft, T = SecludedThicket.TempleTop + 1, R = SecludedThicket.TempleRight - 1,
            B = SecludedThicket.TempleBottom - 1, CX = 64, CY = 69;

        private static IEnumerable<int[]> Boxes(Mark m)
        {
            if (!m.Quarter)
            {
                switch (m.Side)
                {
                    case 0: yield return new[] { L, T, R, CY }; break;
                    case 1: yield return new[] { CX, T, R, B }; break;
                    case 2: yield return new[] { L, CY, R, B }; break;
                    default: yield return new[] { L, T, CX, B }; break;
                }
                yield break;
            }
            bool west = m.Side == 0 || m.Side == 3, north = m.Side <= 1;
            yield return north ? new[] { L, CY, R, B } : new[] { L, T, R, CY };
            yield return west ? new[] { CX, T, R, B } : new[] { L, T, CX, B };
        }

        private static int[] SafeBox(Mark m)
        {
            if (!m.Quarter)
                switch (m.Side)
                {
                    case 0: return new[] { L, CY + 1, R, B };
                    case 1: return new[] { L, T, CX - 1, B };
                    case 2: return new[] { L, T, R, CY - 1 };
                    default: return new[] { CX + 1, T, R, B };
                }
            bool west = m.Side == 0 || m.Side == 3, north = m.Side <= 1;
            return new[] { west ? L : CX + 1, north ? T : CY + 1, west ? CX - 1 : R, north ? CY - 1 : B };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var m = (Mark)state;
            var thicket = host.Owner as SecludedThicket;
            m.Ms += time.thisTickTimes;
            while (m.Lines * 200 <= m.Ms && m.Lines * 200 < 4600)
            {
                FireLines(host, m, time);
                m.Lines++;
            }
            while (m.Floor < FloorAt.Length && FloorAt[m.Floor] <= m.Ms)
            {
                bool red = m.Floor % 2 == 0 && m.Floor < 5;
                if (thicket != null) foreach (var b in Boxes(m)) thicket.MarkFloor(b[0], b[1], b[2], b[3], red);
                m.Floor++;
            }
            while (m.Gold < GoldAt.Length && GoldAt[m.Gold] <= m.Ms)
            {
                FireGold(host, m, time);
                m.Gold++;
            }
        }

        private static void FireLines(Entity host, Mark m, RealmTime time)
        {
            var c = new Position { X = CX + 0.5f, Y = CY + 0.5f };
            if (!m.Quarter) ThicketFire.From(host, 1, c, m.Side == 0 || m.Side == 2 ? 180 : 270, time, 2, 180);
            else
            {
                bool west = m.Side == 0 || m.Side == 3, north = m.Side <= 1;
                ThicketFire.From(host, 1, c, north ? 270 : 90, time);
                ThicketFire.From(host, 1, c, west ? 180 : 0, time);
            }
        }

        private static void FireGold(Entity host, Mark m, RealmTime time)
        {
            if (!m.Quarter)
            {
                if (m.Side == 0 || m.Side == 2)
                    for (int x = L; x <= R; x++) ThicketFire.From(host, 2, new Position { X = x + 0.5f, Y = CY + 0.5f }, m.Side == 0 ? 270 : 90, time);
                else
                    for (int y = T; y <= B; y++) ThicketFire.From(host, 2, new Position { X = CX + 0.5f, Y = y + 0.5f }, m.Side == 1 ? 0 : 180, time);
                return;
            }
            bool west = m.Side == 0 || m.Side == 3, north = m.Side <= 1;
            for (int y = T; y <= B; y++) ThicketFire.From(host, 2, new Position { X = CX + 0.5f, Y = y + 0.5f }, west ? 0 : 180, time);
            for (int x = L; x <= R; x++) ThicketFire.From(host, 2, new Position { X = x + 0.5f, Y = CY + 0.5f }, north ? 90 : 270, time);
        }
    }

    internal class DoradoSummon : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var thicket = host.Owner as SecludedThicket;
            if (thicket == null) return;
            string tribe = thicket.NextTribe();
            if (tribe == null) return;
            var at = new Position { X = SecludedThicket.DoradoX, Y = SecludedThicket.DoradoY + 2 };
            ThicketThrow.Sprite(host, tribe + " Mask", at, 1600);
            host.Owner.Timers.Add(new WorldTimer(1600, (w, t) =>
            {
                if (w.Players == null || thicket.DoradoDead) return;
                thicket.TribesmanSpawned();
                XolotlRoom.Add(w, tribe + " Tribesman", at.X, at.Y);
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ThicketThrow : Behavior
    {
        private readonly string child, sprite;
        private readonly int flightMs, firstMs;
        private Cooldown coolDown;

        public ThicketThrow(string child, string sprite, int flightMs, Cooldown coolDown, int firstMs = 0)
        {
            this.child = child;
            this.sprite = sprite;
            this.flightMs = flightMs;
            this.coolDown = coolDown.Normalize();
            this.firstMs = firstMs;
        }

        internal static void Sprite(Entity host, string sprite, Position at, int flightMs)
        {
            ushort type;
            if (!host.Manager.GameData.IdToObjectType.TryGetValue(sprite, out type)) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                Color = new ARGB(type),
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f
            }, null);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var p = host.GetNearestEntity(20, null);
                if (p != null)
                {
                    var at = new Position { X = p.X, Y = p.Y };
                    Sprite(host, sprite, at, flightMs);
                    string name = child;
                    host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) => { if (w.Players != null) XolotlRoom.Add(w, name, at.X, at.Y); }));
                }
                cool += coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class ThicketSpawnEvery : Behavior
    {
        private readonly string child;
        private readonly int everyMs, firstMs;

        public ThicketSpawnEvery(string child, int everyMs, int firstMs = 0)
        {
            this.child = child;
            this.everyMs = everyMs;
            this.firstMs = firstMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                XolotlRoom.Add(host.Owner, child, host.X, host.Y);
                cool += everyMs;
            }
            state = cool;
        }
    }

    internal class ThicketSizes : Behavior
    {
        private readonly int[] sizes;
        private readonly int stepMs;

        public ThicketSizes(int stepMs, params int[] sizes)
        {
            this.sizes = sizes;
            this.stepMs = stepMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            host.Size = sizes[0];
            host.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state + time.thisTickTimes;
            int step = Math.Min(sizes.Length - 1, ms / stepMs);
            if (host.Size != sizes[step])
            {
                host.Size = sizes[step];
                host.UpdateCount++;
            }
            state = ms;
        }
    }

    internal class ThicketBreathingOrbit : Behavior
    {
        private readonly string centre;
        private readonly double rMin, rMax, tilesPerSecond, maxTurn;
        private readonly int periodMs;
        private readonly bool reverse;

        public ThicketBreathingOrbit(string centre, double rMin, double rMax, int periodMs, double tilesPerSecond, double maxDegPerSecond, bool reverse)
        {
            this.centre = centre;
            this.rMin = rMin;
            this.rMax = rMax;
            this.periodMs = periodMs;
            this.tilesPerSecond = tilesPerSecond;
            maxTurn = maxDegPerSecond * Math.PI / 180;
            this.reverse = reverse;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state + time.thisTickTimes;
            state = ms;
            var c = ThicketStates.Find(host.Owner, centre);
            if (c == null) return;
            double r = rMin + (rMax - rMin) * (0.5 + 0.5 * Math.Cos(2 * Math.PI * ms / periodMs));
            double a = Math.Atan2(host.Y - c.Y, host.X - c.X);
            double turn = Math.Min(maxTurn, tilesPerSecond / Math.Max(r, 0.5)) * time.thisTickTimes / 1000.0;
            a += reverse ? -turn : turn;
            host.ValidateAndMove(c.X + (float)(r * Math.Cos(a)), c.Y + (float)(r * Math.Sin(a)));
            host.UpdateCount++;
        }
    }

    internal class ThicketHealthScale : Behavior
    {
        internal const int EveryMs = 3000;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int cool = (state as int? ?? 0) - time.thisTickTimes;
            if (cool <= 0)
            {
                HeroicHealthScale.Scale(enemy, HeroicHealthScale.DungeonBossShare, Math.Max(1, host.Owner.Players.Count));
                cool += EveryMs;
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
