using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Mega2ACentipede = "Skeletal Centipede";
        private static readonly string[] Mega2ASegments = { "Skeletal Centipede Segment A", "Skeletal Centipede Segment B", "Skeletal Centipede Segment C" };
        private const double Mega2AWake = 27;
        private const double Mega2AReach = 25;

        private class Mega2AHeading
        {
            public float X, Y;
            public double Angle;
            public bool Seen;

            public void Update(Entity host)
            {
                if (Seen)
                {
                    float dx = host.X - X, dy = host.Y - Y;
                    if (dx * dx + dy * dy > 0.0004f) Angle = Math.Atan2(dy, dx);
                }
                X = host.X;
                Y = host.Y;
                Seen = true;
            }
        }

        private class Mega2AShotState
        {
            public Mega2AHeading Heading = new Mega2AHeading();
            public int Cool;
        }

        private class Mega2AAhead : Behavior, IShootsProjectiles
        {
            private readonly int projectile, count, coolDown, offset;
            private readonly double gap;

            public Mega2AAhead(int projectile, int count, double gap, int coolDown, int offset = 0)
            {
                this.projectile = projectile;
                this.count = count;
                this.gap = gap;
                this.coolDown = coolDown;
                this.offset = offset;
            }

            public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                var s = state as Mega2AShotState ?? new Mega2AShotState();
                s.Cool = offset + time.thisTickTimes;
                state = s;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = (Mega2AShotState) state;
                s.Heading.Update(host);
                s.Cool -= time.thisTickTimes;
                if (s.Cool > 0) return;
                s.Cool += coolDown;
                if (host.GetNearestEntity(Mega2AReach, null) == null) return;
                double a = s.Heading.Angle;
                ShootVolleys.Fire(host, time, p => a, projectile, count, gap);
            }
        }

        private class Mega2AFlank : Behavior, IShootsProjectiles
        {
            public IEnumerable<int> ProjectileIds { get { for (int i = 0; i < 4; i++) yield return i; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                var s = state as Mega2AShotState ?? new Mega2AShotState();
                s.Cool = time.thisTickTimes;
                state = s;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = (Mega2AShotState) state;
                s.Heading.Update(host);
                s.Cool -= time.thisTickTimes;
                if (s.Cool > 0) return;
                s.Cool += 600;
                if (host.GetNearestEntity(Mega2AReach, null) == null) return;
                double a = s.Heading.Angle;
                ShootVolleys.Fire(host, time, p => a, Random.Next(4), 2, 180);
            }
        }

        private class Mega2AWheels : Behavior, IShootsProjectiles
        {
            public IEnumerable<int> ProjectileIds { get { yield return 0; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = time.thisTickTimes;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int cool = (int) state - time.thisTickTimes;
                if (cool <= 0)
                {
                    cool += 400;
                    if (host.GetNearestEntity(Mega2AReach, null) != null)
                    {
                        double a = Random.NextDouble() * 2 * Math.PI;
                        ShootVolleys.Fire(host, time, p => a, 0, 6, 60, aimed: false);
                    }
                }
                state = cool;
            }
        }

        private class Mega2ALunge : Behavior
        {
            private class Dash
            {
                public int Ms;
                public double Angle;
            }

            private static double Covered(double t)
            {
                t = Math.Min(t, 1.8);
                return 3.04 * t * t + 0.61 * t;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new Dash { Ms = 2000 };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var d = (Dash) state;
                if (d.Ms >= 2000)
                {
                    d.Ms = 0;
                    var enemy = host as Enemy;
                    Entity player = host.GetNearestEntity(20, null);
                    bool far = enemy != null && Math.Sqrt((host.X - enemy.SpawnPoint.X) * (host.X - enemy.SpawnPoint.X) +
                                                          (host.Y - enemy.SpawnPoint.Y) * (host.Y - enemy.SpawnPoint.Y)) > 25;
                    if (player != null && !far) d.Angle = Math.Atan2(player.Y - host.Y, player.X - host.X);
                    else if (enemy != null) d.Angle = Math.Atan2(enemy.SpawnPoint.Y - host.Y, enemy.SpawnPoint.X - host.X);
                }
                double before = Covered(d.Ms / 1000.0);
                d.Ms += time.thisTickTimes;
                double step = Covered(d.Ms / 1000.0) - before;
                if (step <= 0) return;
                host.ValidateAndMove(host.X + (float) (Math.Cos(d.Angle) * step), host.Y + (float) (Math.Sin(d.Angle) * step));
                host.UpdateCount++;
            }
        }

        private class Mega2AZigzag : Behavior
        {
            private class Leg
            {
                public int Ms;
                public int Side = 1;
                public double Angle;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new Leg { Ms = 1800 };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var l = (Leg) state;
                if (l.Ms >= 1800)
                {
                    l.Ms = 0;
                    l.Side = -l.Side;
                    var enemy = host as Enemy;
                    Entity player = host.GetNearestEntity(20, null);
                    double course = 0;
                    bool far = enemy != null && Math.Sqrt((host.X - enemy.SpawnPoint.X) * (host.X - enemy.SpawnPoint.X) +
                                                          (host.Y - enemy.SpawnPoint.Y) * (host.Y - enemy.SpawnPoint.Y)) > 14;
                    if (player != null && !far) course = Math.Atan2(player.Y - host.Y, player.X - host.X);
                    else if (enemy != null) course = Math.Atan2(enemy.SpawnPoint.Y - host.Y, enemy.SpawnPoint.X - host.X);
                    l.Angle = course + l.Side * Math.PI / 4;
                }
                l.Ms += time.thisTickTimes;
                float step = 3.5f * time.thisTickTimes / 1000f;
                host.ValidateAndMove(host.X + (float) Math.Cos(l.Angle) * step, host.Y + (float) Math.Sin(l.Angle) * step);
                host.UpdateCount++;
            }
        }

        private class Mega2ACircle : Behavior
        {
            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var enemy = host as Enemy;
                if (enemy == null) return;
                float dx, dy;
                BehaviorMath.OrbitStep(host.X, host.Y, enemy.SpawnPoint.X, enemy.SpawnPoint.Y, 15, 6.5f, time.thisTickTimes, true,
                    Random.NextDouble() * 2 - 1, Random.NextDouble() * 2 - 1, out dx, out dy);
                host.ValidateAndMove(host.X + dx, host.Y + dy);
                host.UpdateCount++;
            }
        }

        private class Mega2AGuard : Behavior
        {
            private static readonly ConditionEffectIndex[] Effects =
                { ConditionEffectIndex.Invulnerable, ConditionEffectIndex.Armored, ConditionEffectIndex.ArmorBroken };

            private readonly ushort[] kinds;

            public Mega2AGuard(params string[] kinds)
            {
                this.kinds = new ushort[kinds.Length];
                for (int i = 0; i < kinds.Length; i++)
                    this.kinds[i] = InitGameData.IdToObjectType[kinds[i]];
            }

            private static void Set(Entity host, ConditionEffectIndex? on)
            {
                foreach (ConditionEffectIndex e in Effects)
                    host.ApplyConditionEffect(new ConditionEffect { Effect = e, DurationMS = e == on ? -1 : 0 });
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = -1;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int up = 0, found = 0;
                foreach (ushort kind in kinds)
                    foreach (Entity e in host.GetNearestEntities(40, kind))
                    {
                        found++;
                        if (!e.HasConditionEffect(ConditionEffects.Invincible)) up++;
                    }
                if (found == 0) up = 3;
                if (up == (int) state) return;
                state = up;
                Set(host, up >= 3 ? ConditionEffectIndex.Invulnerable : up == 2 ? ConditionEffectIndex.Armored :
                    up == 1 ? (ConditionEffectIndex?) null : ConditionEffectIndex.ArmorBroken);
            }

            protected override void OnStateExit(Entity host, RealmTime time, ref object state)
            {
                Set(host, null);
            }
        }

        private class Mega2ATrail : Behavior
        {
            private readonly ushort[] kinds;

            public Mega2ATrail()
            {
                var names = new[] { Mega2ACentipede, "Skeletal Centipede Regular Segment", "Skeletal Centipede Segment A",
                    "Skeletal Centipede Segment B", "Skeletal Centipede Segment C", "Skeletal Centipede Tail" };
                kinds = new ushort[names.Length];
                for (int i = 0; i < names.Length; i++)
                    kinds[i] = InitGameData.IdToObjectType[names[i]];
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var leader = state as Entity;
                if (leader == null)
                {
                    foreach (ushort kind in kinds)
                        foreach (Entity e in host.GetNearestEntities(3, kind))
                            if (e.Id < host.Id && (leader == null || e.Id > leader.Id)) leader = e;
                    if (leader == null) return;
                    state = leader;
                }
                if (leader.Owner == null) return;
                float dx = leader.X - host.X, dy = leader.Y - host.Y;
                float d = (float) Math.Sqrt(dx * dx + dy * dy);
                if (d <= 2f) return;
                float step = Math.Min(d - 2f, 3f * time.thisTickTimes / 200f);
                host.ValidateAndMove(host.X + dx / d * step, host.Y + dy / d * step);
                host.UpdateCount++;
            }
        }

        private class Mega2AHpOnce : Transition
        {
            private static readonly object Key = new object();
            private readonly double share;

            public Mega2AHpOnce(double share, string targetState)
                : base(targetState)
            {
                this.share = share;
            }

            protected override bool TickCore(Entity host, RealmTime time, ref object state)
            {
                var e = host as Enemy;
                if (e == null || host.StateStorage.ContainsKey(Key) || e.HP >= e.MaxHP * share) return false;
                host.StateStorage[Key] = true;
                return true;
            }
        }

        private static State Mega2APiece(int leaveMs, Behavior leavingFire, params IStateChildren[] body)
        {
            var parts = new List<IStateChildren> { new Mega2ATrail(), new EntityNotExistsTransition(Mega2ACentipede, 60, "Leaving") };
            parts.AddRange(body);
            var leaving = new List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Invincible) };
            if (leavingFire != null) leaving.Add(leavingFire);
            leaving.Add(new State("Leaving soon", new TimedTransition(leaveMs, "Removed")));
            leaving.Add(new State("Removed", new Suicide()));
            return new State(
                new State("Body", parts.ToArray()),
                new State("Leaving", leaving.ToArray())
                );
        }

        private static State Mega2ASegment(int leaveMs)
        {
            return Mega2APiece(leaveMs, new Mega2AFlank(),
                new State("Segment coiled", new PlayerWithinTransition(Mega2AWake, "Segment up")),
                new State("Segment up",
                    new Mega2AFlank(),
                    new HpLessTransition(2.0 / 12000, "Segment disabled")
                    ),
                new State("Segment disabled",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new TimedTransition(25000, "Segment whole")
                    ),
                new State("Segment whole",
                    new HpRaise(1.0),
                    new TimedTransition(4000, "Segment up")
                    )
                );
        }

        private _ RealmEncountersMega2A = () => Behav()
            .Init(Mega2ACentipede,
                new State(
                    new State("Alive",
                        OneHp(135000),
                        new Mega2AGuard(Mega2ASegments),
                        new State("Coiled",
                            new SpawnAt("Skeletal Centipede Regular Segment", 0, 0),
                            new SpawnAt("Skeletal Centipede Segment A", 0, 0),
                            new SpawnAt("Skeletal Centipede Regular Segment", 0, 0),
                            new SpawnAt("Skeletal Centipede Segment B", 0, 0),
                            new SpawnAt("Skeletal Centipede Regular Segment", 0, 0),
                            new SpawnAt("Skeletal Centipede Segment C", 0, 0),
                            new SpawnAt("Skeletal Centipede Regular Segment", 0, 0),
                            new SpawnAt("Skeletal Centipede Tail", 0, 0),
                            new PlayerWithinTransition(Mega2AWake, "Waking")
                            ),
                        new State("Waking",
                            new SpawnAt("Skeletal Centipede Anchor", 0, 0),
                            new TimedTransition(3000, "Opening")
                            ),
                        new State("Opening",
                            new Mega2ACircle(),
                            new Mega2AAhead(0, 9, 25, 1000, 600),
                            new TimedTransition(3200, "Opening halt")
                            ),
                        new State("Opening halt", new TimedTransition(5200, "Lunge")),
                        new State("Lunge",
                            new Mega2ALunge(),
                            new Mega2AAhead(0, 5, 30, 1000, 200),
                            new TimedTransition(20000, "Missiles")
                            ),
                        new State("Missiles",
                            new Mega2AZigzag(),
                            new Shoot(30, 8, 45, 1, fixedAngle: 0, coolDown: 2400, coolDownOffset: 1200),
                            new Shoot(30, 8, 45, 1, fixedAngle: 0, coolDown: 4800, coolDownOffset: 1600),
                            new TimedTransition(20000, "Chase")
                            ),
                        new State("Chase",
                            new Follow(0.5, 20, 1),
                            new Shoot(Mega2AReach, 1, projectileIndex: 2, coolDown: 2000),
                            new Shoot(Mega2AReach, 2, 12, 2, coolDown: 2000, coolDownOffset: 400),
                            new Shoot(Mega2AReach, 2, 24, 2, coolDown: 2000, coolDownOffset: 800),
                            new Shoot(Mega2AReach, 2, 12, 2, coolDown: 2000, coolDownOffset: 1200),
                            new Shoot(Mega2AReach, 1, projectileIndex: 2, coolDown: 2000, coolDownOffset: 1600),
                            new TimedTransition(20000, "Circle")
                            ),
                        new State("Circle",
                            new Mega2ACircle(),
                            new Mega2AAhead(0, 9, 25, 1000, 600),
                            new TimedTransition(5000, "Circle halt")
                            ),
                        new State("Circle halt", new TimedTransition(5200, "Circle on")),
                        new State("Circle on",
                            new Mega2ACircle(),
                            new Mega2AAhead(0, 9, 25, 1000, 600),
                            new TimedTransition(20000, "Lunge")
                            )
                        ),
                    new State("Dying",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Fading", new TimedTransition(1800, "Last ring")),
                        new State("Last ring",
                            new Shoot(30, 9, 40, 0, fixedAngle: 160, coolDown: 999999),
                            new TimedTransition(200, "Dead")
                            ),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init("Skeletal Centipede Segment A", Mega2ASegment(400))
            .Init("Skeletal Centipede Segment B", Mega2ASegment(800))
            .Init("Skeletal Centipede Segment C", Mega2ASegment(1200))
            .Init("Skeletal Centipede Regular Segment", Mega2APiece(400, null))
            .Init("Skeletal Centipede Tail",
                Mega2APiece(1600, new Mega2AWheels(),
                    new State("Tail coiled", new PlayerWithinTransition(Mega2AWake, "Tail rolling")),
                    new State("Tail rolling", new Mega2AWheels())
                    )
            )
            .Init("Skeletal Centipede Anchor", LegionAnchor(Mega2ACentipede))
            ;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
