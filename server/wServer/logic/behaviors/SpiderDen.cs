using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class SpiderEggHatch : Behavior
    {
        private static readonly Dictionary<string, Tuple<string, int, int, string>> Kinds = new Dictionary<string, Tuple<string, int, int, string>>
        {
            { "", Tuple.Create("Green Den Spider Hatchling", 2, 7, "Spider Broken Sac Green") },
            { "SetAlt1", Tuple.Create("Black Den Spider", 1, 2, "Spider Broken Sac Black") },
            { "SetAlt2", Tuple.Create("Black Spotted Den Spider", 1, 1, "Spider Broken Sac Spotted") },
            { "SetAlt3", Tuple.Create("Brown Den Spider", 1, 2, "Spider Broken Sac Brown") },
            { "SetAlt4", Tuple.Create("Red Spotted Den Spider", 1, 2, "Spider Broken Sac Red") }
        };

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                Entity host = e.Host;
                World world = host.Owner;
                if (world == null) return;
                Tuple<string, int, int, string> kind;
                if (!Kinds.TryGetValue(host.PresentationStyle ?? "", out kind)) kind = Kinds[""];
                int count = Random.Next(kind.Item2, kind.Item3 + 1);
                for (int i = 0; i < count; i++)
                {
                    Entity spider = Entity.Resolve(host.Manager, kind.Item1);
                    spider.Move(host.X, host.Y);
                    world.EnterWorld(spider);
                }
                Entity sac = Entity.Resolve(host.Manager, kind.Item4);
                sac.Size = host.Size;
                sac.Move(host.X, host.Y);
                world.EnterWorld(sac);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class WebbedChestLid : Behavior
    {
        private const int EyesMs = 2000, Spiders = 3;
        private static readonly string[] Kinds = { "Black Den Spider", "Black Spotted Den Spider", "Brown Den Spider", "Red Spotted Den Spider" };
        private static readonly string[] Eyes = { "SetAlt6", "SetAlt7", "SetAlt8" };

        private sealed class LidState
        {
            public bool Rolled;
            public long EyesAt = -1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new LidState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (LidState)state;
            var chest = host as Enemy;
            World world = host.Owner;
            if (chest == null || world == null || chest.MaxHP <= 0) return;
            double share = (double)chest.HP / chest.MaxHP;
            if (share <= 0.5 && !s.Rolled)
            {
                s.Rolled = true;
                if (Random.Next(2) == 0) s.EyesAt = time.tickTimes;
            }
            if (s.EyesAt < 0)
            {
                Show(host, share <= 0.5 ? "SetAlt3" : share < 0.6 ? "SetAlt2" : share < 0.85 ? "SetAlt1" : "", time);
                return;
            }
            long shown = time.tickTimes - s.EyesAt;
            if (shown < EyesMs)
            {
                Show(host, Eyes[(int)(shown * Eyes.Length / EyesMs)], time);
                return;
            }
            for (int i = 0; i < Spiders; i++)
            {
                Entity spider = Entity.Resolve(host.Manager, Kinds[Random.Next(Kinds.Length)]);
                spider.Move(host.X, host.Y);
                world.EnterWorld(spider);
            }
            chest.Death(time);
        }

        private static void Show(Entity host, string style, RealmTime time)
        {
            if ((host.PresentationStyle ?? "") != style) host.SetPresentationStyle(style, time);
        }
    }

    internal class SpinWeb : Behavior
    {
        internal static readonly double[][] Spokes =
        {
            new[] { 11, 240.0 }, new[] { 11, 0.0 }, new[] { 11, 120.0 }, new[] { 11, 300.0 }, new[] { 11, 60.0 }, new[] { 11, 180.0 },
            new[] { 6.5, 240.0 }, new[] { 6.5, 0.0 }, new[] { 6.5, 120.0 }
        };

        internal static Position Spot(Entity host, int spoke)
        {
            Position c = host is Enemy ? (host as Enemy).SpawnPoint : new Position { X = host.X, Y = host.Y };
            double a = Spokes[spoke][1] * Math.PI / 180;
            return new Position { X = c.X + (float)(Spokes[spoke][0] * Math.Cos(a)), Y = c.Y + (float)(Spokes[spoke][0] * Math.Sin(a)) };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            if (world == null) return;
            var spots = new Position[Spokes.Length];
            for (int i = 0; i < Spokes.Length; i++)
            {
                spots[i] = Spot(host, i);
                world.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(0xffffffff),
                    TargetId = host.Id,
                    PosA = spots[i],
                    PosB = new Position { X = host.X, Y = host.Y },
                    Duration = 1.6f
                }, null);
            }
            Entity queen = host;
            world.Timers.Add(new WorldTimer(1410, (w, t) =>
            {
                if (queen.Owner != w) return;
                for (int i = 0; i < Spokes.Length; i++)
                {
                    Entity spoke = Entity.Resolve(w.Manager, "Arachna Web Spoke " + (i + 1));
                    spoke.Move(spots[i].X, spots[i].Y);
                    w.EnterWorld(spoke);
                }
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class CircleWeb : Behavior
    {
        private static readonly double[][] Layers = { new[] { 13, 5.3 }, new[] { 8, 4.5 }, new[] { 2.5, 3.8 } };

        private sealed class CircleState
        {
            public int Layer, Left;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new CircleState { Layer = 0, Left = 6000 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (CircleState)state;
            s.Left -= time.thisTickTimes;
            if (s.Left <= 0)
            {
                s.Layer = (s.Layer + 1 + Random.Next(2)) % Layers.Length;
                s.Left += 6000;
            }
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || !(host is Enemy)) return;
            Position c = (host as Enemy).SpawnPoint;
            double radius = Layers[s.Layer][0], step = Layers[s.Layer][1] * time.thisTickTimes / 1000.0;
            double r = Math.Sqrt((host.X - c.X) * (host.X - c.X) + (host.Y - c.Y) * (host.Y - c.Y));
            double x, y;
            if (Math.Abs(r - radius) > step)
            {
                double a = r < 0.01 ? Random.NextDouble() * 2 * Math.PI : Math.Atan2(host.Y - c.Y, host.X - c.X);
                double nr = r + Math.Sign(radius - r) * step;
                x = c.X + nr * Math.Cos(a);
                y = c.Y + nr * Math.Sin(a);
            }
            else
            {
                double a = Math.Atan2(host.Y - c.Y, host.X - c.X) + step / radius;
                x = c.X + radius * Math.Cos(a);
                y = c.Y + radius * Math.Sin(a);
            }
            host.ValidateAndMove((float)x, (float)y);
            host.UpdateCount++;
        }
    }

    internal class RunSpokes : Behavior
    {
        private sealed class RunState
        {
            public Entity Spoke;
            public bool Circling;
            public int Cool, Volleys;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new RunState();
        }

        private static Entity Pick(Entity host, Entity last)
        {
            List<Entity> spokes = host.Owner.Enemies.Values
                .Where(e => e != last && e.ObjectDesc.ObjectId.StartsWith("Arachna Web Spoke") && e.Dist(host) < 40).Cast<Entity>().ToList();
            return spokes.Count == 0 ? null : spokes[Random.Next(spokes.Count)];
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (RunState)state;
            if (host.Owner == null) return;
            if (s.Spoke == null || s.Spoke.Owner == null)
            {
                s.Spoke = Pick(host, s.Spoke);
                s.Circling = false;
                s.Cool = 0;
                if (s.Spoke == null) return;
            }
            float dt = time.thisTickTimes / 1000f;
            double dx = s.Spoke.X - host.X, dy = s.Spoke.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            s.Cool -= time.thisTickTimes;
            if (!s.Circling)
            {
                if (d <= 2.05)
                {
                    s.Circling = true;
                    s.Volleys = 0;
                    s.Cool = 0;
                    return;
                }
                double heading = Math.Atan2(dy, dx), step = Math.Min(5 * dt, d - 2);
                if (!host.HasConditionEffect(ConditionEffects.Paralyzed))
                {
                    host.ValidateAndMove(host.X + (float)(Math.Cos(heading) * step), host.Y + (float)(Math.Sin(heading) * step));
                    host.UpdateCount++;
                }
                if (s.Cool <= 0)
                {
                    ShootVolleys.Fire(host, time, new Position { X = host.X, Y = host.Y }, heading, 2, 1, 0);
                    s.Cool += 200;
                }
                return;
            }
            double a = Math.Atan2(host.Y - s.Spoke.Y, host.X - s.Spoke.X) + 3.4 * dt / 2;
            if (!host.HasConditionEffect(ConditionEffects.Paralyzed))
            {
                host.ValidateAndMove(s.Spoke.X + (float)(2 * Math.Cos(a)), s.Spoke.Y + (float)(2 * Math.Sin(a)));
                host.UpdateCount++;
            }
            if (s.Cool <= 0)
            {
                if (s.Volleys == 6)
                {
                    s.Spoke = Pick(host, s.Spoke);
                    s.Circling = false;
                    s.Cool = 0;
                    return;
                }
                Entity player = host.GetNearestEntity(20, null);
                if (player != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    ShootVolleys.Fire(host, time, p => Math.Atan2(player.Y - p.Y, player.X - p.X), 1, s.Volleys % 2 == 0 ? 1 : 2, 45);
                }
                s.Volleys++;
                s.Cool += 800;
            }
        }
    }

    internal class ThrowEgg : Behavior
    {
        private readonly int coolDown;

        public ThrowEgg(int coolDown)
        {
            this.coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = cool + coolDown;
            World world = host.Owner;
            if (world == null) return;
            Entity player = host.GetNearestEntity(20, null);
            if (player == null) return;
            var at = new Position { X = player.X, Y = player.Y };
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType)16,
                Color = new ARGB(0x00003738),
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = 1.6f
            }, null);
            world.Timers.Add(new WorldTimer(1600, (w, t) =>
            {
                Entity egg = Entity.Resolve(w.Manager, "Spider Egg Sac");
                egg.Move(at.X, at.Y);
                w.EnterWorld(egg);
            }));
        }
    }

    internal class SpokeStar : Behavior
    {
        private readonly double range;

        public SpokeStar(double range)
        {
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 1200 + Random.Next(2800);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = cool + 4000;
            Entity player = host.GetNearestEntity(range, null);
            World world = host.Owner;
            if (player == null || world == null) return;
            ShootVolleys.Fire(host, time, p => Math.Atan2(player.Y - p.Y, player.X - p.X), 1, 1, 0);
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BlastWave,
                Color = new ARGB(0xffffffff),
                TargetId = host.Id,
                PosA = new Position { X = player.X, Y = player.Y },
                PosB = new Position { X = 1.5f, Y = 0 }
            }, null);
            Entity spoke = host;
            world.Timers.Add(new WorldTimer(200, (w, t) => spoke.SetPresentationStyle("SetAlt1", t)));
            world.Timers.Add(new WorldTimer(600, (w, t) => spoke.SetPresentationStyle("", t)));
        }
    }

    internal class WebThreads : Behavior
    {
        private readonly double[] angles;

        public WebThreads(params double[] angles)
        {
            this.angles = angles;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = cool + 200;
            if (host.Owner == null) return;
            foreach (double a in angles)
                ShootVolleys.Fire(host, time, new Position { X = host.X, Y = host.Y }, a * Math.PI / 180, 0, 1, 0);
        }
    }

    internal class SpokeGone : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            if (world == null) return;
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.NovaNoAoe,
                Color = new ARGB(0xffffffff),
                TargetId = host.Id,
                PosA = new Position { X = 1, Y = 0 }
            }, null);
            world.LeaveWorld(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class LeadingShoot : Shoot
    {
        private readonly double leadChance;
        private readonly int leadMs;

        public LeadingShoot(double radius, int count, double shootAngle, int projectileIndex, double leadChance, int leadMs,
            double angleOffset = 0, int coolDownOffset = 0, Cooldown coolDown = new Cooldown())
            : base(radius, count, shootAngle, projectileIndex, angleOffset: angleOffset, coolDownOffset: coolDownOffset, coolDown: coolDown)
        {
            this.leadChance = leadChance;
            this.leadMs = leadMs;
        }

        protected override Position AimAt(Entity host, Entity player)
        {
            Position here = base.AimAt(host, player);
            if (Random.NextDouble() >= leadChance) return here;
            Position? before = player.TryGetHistory(200);
            if (before == null) return here;
            float k = leadMs / 200f;
            return new Position { X = here.X + (here.X - before.Value.X) * k, Y = here.Y + (here.Y - before.Value.Y) * k };
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
