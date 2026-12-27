using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private struct Mega2BBones
        {
            public readonly double Centre, Gap, Along, Across;
            public readonly int Count;

            public Mega2BBones(double centre, int count, double gap, double along = 0, double across = 0)
            {
                Centre = centre;
                Count = count;
                Gap = gap;
                Along = along;
                Across = across;
            }
        }

        private class Mega2BWellBones : Behavior, IShootsProjectiles
        {
            private readonly int projectile;
            private readonly double radius;
            private readonly Cooldown coolDown;
            private readonly Mega2BBones[][] layouts;

            private class BonesState
            {
                public int Cool;
                public int Last = -1;
            }

            public Mega2BWellBones(int projectile, double radius, Cooldown coolDown, params Mega2BBones[][] layouts)
            {
                this.projectile = projectile;
                this.radius = radius;
                this.coolDown = coolDown.Normalize();
                this.layouts = layouts;
            }

            public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new BonesState { Cool = Cooldown.OnEntry(0, time) };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as BonesState;
                if (s == null || host.Owner == null || !Cooldown.Elapse(ref s.Cool, time)) return;
                if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(radius, null) == null)
                {
                    s.Cool = LogicTicker.ExaltTickMs;
                    return;
                }
                int pick;
                if (s.Last < 0 || layouts.Length == 1) pick = Random.Next(layouts.Length);
                else
                {
                    pick = Random.Next(layouts.Length - 1);
                    if (pick >= s.Last) pick++;
                }
                s.Last = pick;
                foreach (Mega2BBones b in layouts[pick])
                {
                    double a = b.Centre * Math.PI / 180;
                    var at = new Position
                    {
                        X = host.X + (float) (b.Along * Math.Cos(a) - b.Across * Math.Sin(a)),
                        Y = host.Y + (float) (b.Along * Math.Sin(a) + b.Across * Math.Cos(a))
                    };
                    ShootVolleys.Fire(host, time, at, a, projectile, b.Count, b.Gap);
                }
                s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            }
        }

        private static Mega2BBones[][] Mega2BWellV()
        {
            var o = new Mega2BBones[3][];
            for (int v = 0; v < 3; v++)
            {
                var shots = new List<Mega2BBones>();
                for (int k = 0; k < 4; k++)
                {
                    double a = 30 * v + 90 * k;
                    shots.Add(new Mega2BBones(a, 1, 0));
                    foreach (int side in new[] { -1, 1 })
                    {
                        shots.Add(new Mega2BBones(a, 1, 0, -0.8, 0.85 * side));
                        shots.Add(new Mega2BBones(a, 1, 0, -1.6, 1.7 * side));
                    }
                }
                o[v] = shots.ToArray();
            }
            return o;
        }

        private static Mega2BBones[][] Mega2BWellCircle()
        {
            return new[]
            {
                new[] { new Mega2BBones(240, 15, 10), new Mega2BBones(60, 15, 10) },
                new[] { new Mega2BBones(180, 15, 10), new Mega2BBones(0, 15, 10) },
                new[] { new Mega2BBones(120, 15, 10), new Mega2BBones(300, 15, 10) }
            };
        }

        private static Mega2BBones[][] Mega2BWellHalves()
        {
            return new[]
            {
                new[] { new Mega2BBones(130, 9, 10), new Mega2BBones(230, 9, 10) },
                new[] { new Mega2BBones(50, 9, 10), new Mega2BBones(310, 9, 10) },
                new[] { new Mega2BBones(220, 9, 10), new Mega2BBones(320, 9, 10) },
                new[] { new Mega2BBones(40, 9, 9), new Mega2BBones(140, 9, 10) }
            };
        }

        private static IStateChildren Mega2BWellGhosts(int ms, int variance)
        {
            return new ShootTurning(30, 1, projectileIndex: 0, scatter: true, coolDown: new Cooldown(ms, variance));
        }

        private static State Mega2BWellPhase(string name, string next, double below, int vMs, int circleMs, int halfMs,
            params IStateChildren[] children)
        {
            var parts = new List<IStateChildren>(children);
            if (next != null) parts.Add(new HpLessTransition(below, next));
            parts.Add(new State(name + " wait", new RandomTransition(1600, name + " V", name + " circle", name + " halves")));
            parts.Add(new State(name + " V",
                new Mega2BWellBones(1, 30, vMs, Mega2BWellV()),
                new RandomTransition(12000, name + " circle", name + " halves")
                ));
            parts.Add(new State(name + " circle",
                new Mega2BWellBones(1, 30, circleMs, Mega2BWellCircle()),
                new RandomTransition(12000, name + " V", name + " halves")
                ));
            parts.Add(new State(name + " halves",
                new Mega2BWellBones(1, 30, halfMs, Mega2BWellHalves()),
                new RandomTransition(12000, name + " V", name + " circle")
                ));
            return new State(name, parts.ToArray());
        }

        private static IStateChildren Mega2BSoulMarks(int ms, int first)
        {
            return new ShootTurning(30, 1, projectileIndex: 0, startAngle: 90, coolDownOffset: first, coolDown: ms);
        }

        private static State Mega2BPumpkinHalf(string name, string next, double below, params IStateChildren[] entry)
        {
            var parts = new List<IStateChildren>(entry);
            if (next != null) parts.Add(new HpLessTransition(below, next));
            parts.Add(new State(name + " pick",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new RandomTransition(0, name + " flames", name + " spirals", name + " bombs")
                ));
            parts.Add(Mega2BPumpkinAttack(name + " flames", name + " spirals", name + " bombs",
                new Shoot(12, 4, 24, 4, coolDown: 800),
                new Shoot(12, 5, 24, 5, coolDown: 800)
                ));
            parts.Add(Mega2BPumpkinAttack(name + " spirals", name + " flames", name + " bombs",
                new ShootTurning(12, 2, 180, 2, startAngle: 218, turn: 38, coolDown: 600),
                new ShootTurning(12, 2, 180, 3, startAngle: 237, turn: 38, coolDown: 600),
                new Shoot(13, 1, projectileIndex: 0, coolDown: 200)
                ));
            parts.Add(Mega2BPumpkinAttack(name + " bombs", name + " flames", name + " spirals",
                new Shoot(12, 12, 30, 1, angleOffset: 15, coolDownOffset: 400, coolDown: 1600),
                new Shoot(12, 12, 30, 1, coolDownOffset: 1200, coolDown: 1600),
                new Mega2BPumpkinBombRings(1800)
                ));
            return new State(name, parts.ToArray());
        }

        private static State Mega2BPumpkinAttack(string name, string other1, string other2, params IStateChildren[] shots)
        {
            var parts = new List<IStateChildren>
            {
                new State(name + " guard",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2000, name + " open")
                    ),
                new State(name + " open"),
                new RandomTransition(15000, other1, other2)
            };
            parts.AddRange(shots);
            return new State(name, parts.ToArray());
        }

        private class Mega2BSpawnAround : Behavior
        {
            private readonly ushort child;
            private readonly int count;
            private readonly double minR, maxR;

            public Mega2BSpawnAround(string child, int count, double minR, double maxR)
            {
                this.child = BehaviorDb.InitGameData.IdToObjectType[child];
                this.count = count;
                this.minR = minR;
                this.maxR = maxR;
            }

            protected override void OnStateEntry(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                if (host.Owner == null) return;
                for (int i = 0; i < count; i++)
                {
                    double a = Random.NextDouble() * Math.PI * 2, r = minR + Random.NextDouble() * (maxR - minR);
                    wServer.realm.Entity e = wServer.realm.Entity.Resolve(host.Manager, child);
                    e.Move(host.X + (float)(r * Math.Cos(a)), host.Y + (float)(r * Math.Sin(a)));
                    host.Owner.EnterWorld(e);
                }
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
            }
        }

        private class Mega2BPumpkinBombRings : Behavior
        {
            private static readonly double[] Radii = { 3.5, 7, 10.5 };
            private static readonly Tuple<int, bool> Look = Tuple.Create(0xFF0000, false);
            private readonly Cooldown coolDown;

            private class RingState { public int Cool; public int Last = -1; }

            public Mega2BPumpkinBombRings(Cooldown coolDown)
            {
                this.coolDown = coolDown.Normalize();
            }

            protected override void OnStateEntry(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                state = new RingState();
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                var s = state as RingState;
                if (s == null) return;
                s.Cool -= time.thisTickTimes;
                if (s.Cool > 0) return;
                s.Cool += coolDown.Next(Random);
                int pick = s.Last < 0 ? Random.Next(Radii.Length) : (s.Last + 1 + Random.Next(Radii.Length - 1)) % Radii.Length;
                double r = Radii[pick];
                if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(r + 10, null) == null) return;
                s.Last = pick;
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    var at = new Position { X = host.X + (float)(r * Math.Cos(a)), Y = host.Y + (float)(r * Math.Sin(a)) };
                    host.Owner.BroadcastPacket(new wServer.networking.svrPackets.ShowEffectPacket
                    {
                        EffectType = EffectType.Throw,
                        Color = new ARGB(0xffff0000),
                        TargetId = host.Id,
                        PosA = at,
                        PosB = new Position { X = host.X, Y = host.Y },
                        Duration = 1.6f
                    }, null);
                    host.Owner.Timers.Add(new WorldTimer(1600, (w, t) =>
                    {
                        if (w == null || w.Players == null) return;
                        SanctuaryBlast.Burst(w, at, 1.75f, 90, ConditionEffectIndex.Bleeding, 3000, host, 0, Look);
                    }));
                }
            }
        }

        private static IStateChildren[] Mega2BTowerBlue(bool rage)
        {
            int period = rage ? 1610 : 3220;
            return new IStateChildren[]
            {
                new Mega2BStepShot(0, -90, period),
                new Mega2BStepShot(1, -45, period),
                new Mega2BStepShot(2, -90, period, period / 2),
                new Mega2BStepShot(3, -45, period, period / 2)
            };
        }

        private class Mega2BStepHeading : Behavior
        {
            private class Step { public float X, Y; public double Heading; }

            private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<wServer.realm.Entity, Step> steps =
                new System.Runtime.CompilerServices.ConditionalWeakTable<wServer.realm.Entity, Step>();

            public static double Get(wServer.realm.Entity host)
            {
                Step s;
                return steps.TryGetValue(host, out s) ? s.Heading : 0;
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                Step s = steps.GetValue(host, h => new Step { X = h.X, Y = h.Y });
                float dx = host.X - s.X, dy = host.Y - s.Y;
                if (dx * dx + dy * dy <= 1e-4f) return;
                s.Heading = Math.Atan2(dy, dx);
                s.X = host.X;
                s.Y = host.Y;
            }
        }

        private class Mega2BStepShot : Behavior, IShootsProjectiles
        {
            private readonly int projectile, coolDownOffset;
            private readonly double offset;
            private readonly Cooldown coolDown;

            public Mega2BStepShot(int projectile, double offsetDeg, Cooldown coolDown, int coolDownOffset = 0)
            {
                this.projectile = projectile;
                offset = offsetDeg * Math.PI / 180;
                this.coolDown = coolDown.Normalize();
                this.coolDownOffset = coolDownOffset;
            }

            public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

            protected override void OnStateEntry(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                state = Cooldown.OnEntry(coolDownOffset, time);
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                int cool = (int)state;
                if (Cooldown.Elapse(ref cool, time) && host.Owner != null && !host.HasConditionEffect(ConditionEffects.Stunned)
                    && host.GetNearestEntity(15, null) != null)
                {
                    double centre = Mega2BStepHeading.Get(host) + offset + 1.5 * Math.PI / 2;
                    ShootVolleys.Fire(host, time, p => centre, projectile, 4, 90);
                    cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
                }
                state = cool;
            }
        }

        private static IStateChildren[] Mega2BTowerYellow(bool rage)
        {
            var c = new List<IStateChildren>();
            if (!rage)
            {
                foreach (int at in new[] { 0, 400, 800 })
                    c.Add(new Shoot(15, 1, projectileIndex: 4, coolDown: 1000, coolDownOffset: at));
                c.Add(new Shoot(15, 1, projectileIndex: 5, coolDown: 1000, coolDownOffset: 800));
            }
            else
            {
                foreach (int at in new[] { 0, 200, 400, 600, 800 })
                    c.Add(new Shoot(15, 1, projectileIndex: 4, coolDown: 1210, coolDownOffset: at));
                c.Add(new Shoot(15, 1, projectileIndex: 5, coolDown: 1210, coolDownOffset: 800));
                c.Add(new Shoot(15, 1, projectileIndex: 5, coolDown: 1210, coolDownOffset: 1210));
            }
            return c.ToArray();
        }

        private static IStateChildren Mega2BTowerRed(double offset, bool rage)
        {
            return new ShootFromSquare(15, 2, 45, 6, offset, 800, rage);
        }

        private static IStateChildren Mega2BTowerGreen(bool rage)
        {
            return new PlaceOnPlayer("Tower Pattern", 15, rage ? 1410 : 1000);
        }

        private static IStateChildren[] Mega2BTowerAll(params IStateChildren[][] parts)
        {
            var c = new List<IStateChildren>();
            foreach (IStateChildren[] p in parts) c.AddRange(p);
            return c.ToArray();
        }

        private static State Mega2BTowerColour(string name, uint colour, string[] all, IStateChildren[] shots)
        {
            var others = new List<string>();
            foreach (string a in all) if (a != name) others.Add(a);
            var c = new List<IStateChildren> { new Flash(colour, 0.4, 6), new RandomTransition(2210, others.ToArray()) };
            c.AddRange(shots);
            return new State(name, c.ToArray());
        }

        private static State Mega2BTowerAttacks(bool rage)
        {
            string p = rage ? "Rage " : "Calm ";
            string[] all = { p + "Blue", p + "Red", p + "Green", p + "Yellow" };
            var c = new List<IStateChildren> { new State(p + "Pick", new RandomTransition(0, all)) };
            if (rage) c.Add(new Order(25, "Tower Pattern", "Fast"));
            c.Add(Mega2BTowerColour(all[0], 0x5B78CF, all, Mega2BTowerBlue(rage)));
            c.Add(Mega2BTowerColour(all[1], 0xE32F22, all, new[] { Mega2BTowerRed(180, rage) }));
            c.Add(Mega2BTowerColour(all[2], 0x3CC243, all, new[] { Mega2BTowerGreen(rage) }));
            c.Add(Mega2BTowerColour(all[3], 0xFFA647, all, Mega2BTowerYellow(rage)));
            return new State(rage ? "Tower Rage" : "Tower Calm", c.ToArray());
        }

        private static State Mega2BTowerWhole()
        {
            return new State("Tower Whole",
                new SetStyle("Tower"),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new ChargeAxis(1.13, 15, 1000, 11),
                new EntityExistsTransition("Tower Obstacle Large", 1.5, "Tower Fall Large"),
                new EntityExistsTransition("Tower Obstacle Small", 1, "Tower Fall Small"),
                new State("Tower Again", new TimedTransition(0, "Tower Choose")),
                new State("Tower First wait", new TimedTransition(5000 - TowerFirstCharge.TotalMs - 400, "Tower Choose")),
                new State("Tower Choose",
                    new HpLessTransition(0.5, "Tower Rage"),
                    new TimedTransition(0, "Tower Calm")
                    ),
                Mega2BTowerAttacks(false),
                Mega2BTowerAttacks(true)
                );
        }

        private static State Mega2BTowerAsleep()
        {
            return new State("Tower Asleep",
                new SetStyle("Tower"),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new State("Tower Beat",
                    new PlayerOnBeatTransition(5000, 70, "Tower First charge")
                    ),
                new State("Tower First charge",
                    new TowerFirstCharge(),
                    new TimedTransition(TowerFirstCharge.TotalMs, "Tower First wait")
                    )
                );
        }

        private static State Mega2BTowerFall(string name, bool large)
        {
            var c = new List<IStateChildren>();
            if (large)
            {
                c.Add(new TossAlongHeading("Tower Bottom", 3));
                c.Add(new TossAlongHeading("Tower Top", 3, 180));
            }
            else
            {
                c.Add(new TossAlongHeading("Tower Red Cube", 1.5));
                c.Add(new TossAlongHeading("Tower Green Cube", 4.5));
                c.Add(new TossAlongHeading("Tower Yellow Cube", 3, 180));
                c.Add(new TossAlongHeading("Tower Blue Cube", 6, 180));
            }
            c.Add(new TimedTransition(1800, "Tower Fight"));
            return new State(name, c.ToArray());
        }

        private static readonly string[] Mega2BTowerPieces =
            { "Tower Top", "Tower Bottom", "Tower Red Cube", "Tower Yellow Cube", "Tower Green Cube", "Tower Blue Cube" };

        private static State Mega2BTowerToppled()
        {
            var rage = new List<IStateChildren> { new Order(25, "Tower Pattern", "Fast") };
            foreach (string piece in Mega2BTowerPieces) rage.Add(new Order(25, piece, "Piece Rage"));
            var c = new List<IStateChildren>
            {
                new SetStyle("Hide"),
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new ReturnToSpawn(false, 1.5),
                new TimedTransition(13900, "Tower Regroup"),
                new State("Tower Fight", new HpLessTransition(0.5, "Tower Fight Rage")),
                new State("Tower Fight Rage", rage.ToArray())
            };
            c.Add(Mega2BTowerFall("Tower Fall Large", true));
            c.Add(Mega2BTowerFall("Tower Fall Small", false));
            return new State("Tower Toppled", c.ToArray());
        }

        private static State Mega2BTowerRegroup()
        {
            var c = new List<IStateChildren>
            {
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new ReturnToSpawn(false, 1.5),
                new Mega2BTowerGathered(Mega2BTowerPieces, 40, 4000, "Tower Whole")
            };
            foreach (string piece in Mega2BTowerPieces) c.Add(new Order(40, piece, "Merge"));
            return new State("Tower Regroup", c.ToArray());
        }

        private class Mega2BTowerGathered : Transition
        {
            private readonly ushort[] pieces;
            private readonly double dist;
            private readonly int capMs;

            public Mega2BTowerGathered(string[] pieces, double dist, int capMs, string targetState) : base(targetState)
            {
                this.pieces = new ushort[pieces.Length];
                for (int i = 0; i < pieces.Length; i++) this.pieces[i] = BehaviorDb.InitGameData.IdToObjectType[pieces[i]];
                this.dist = dist;
                this.capMs = capMs;
            }

            protected internal override void OnStateEntry(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                state = null;
            }

            protected override bool TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                int left = state == null ? capMs : (int)state - time.thisTickTimes;
                state = left;
                if (host.Owner == null) return false;
                var found = new List<wServer.realm.entities.Enemy>();
                bool away = false;
                foreach (ushort type in pieces)
                    foreach (wServer.realm.Entity e in host.GetNearestEntities(dist, type))
                    {
                        var piece = e as wServer.realm.entities.Enemy;
                        if (piece == null) continue;
                        found.Add(piece);
                        if (piece.Dist(host) > 0.5) away = true;
                    }
                if (away && left > 0) return false;
                foreach (wServer.realm.entities.Enemy piece in found) piece.Death(time);
                state = null;
                return true;
            }
        }

        private class Mega2BFlyInto : Behavior
        {
            private readonly ushort target;
            private readonly double dist, tps;

            public Mega2BFlyInto(string target, double dist, double tps)
            {
                this.target = BehaviorDb.InitGameData.IdToObjectType[target];
                this.dist = dist;
                this.tps = tps;
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                wServer.realm.Entity to = host.GetNearestEntity(dist, target);
                if (to == null) return;
                double dx = to.X - host.X, dy = to.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = tps * time.thisTickTimes / 1000.0;
                if (d < 1e-3) return;
                if (d <= step) host.Move(to.X, to.Y);
                else host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
                host.UpdateCount++;
            }
        }

        private static IStateChildren Mega2BTowerPieceMove(bool circles)
        {
            if (circles) return new CircleHome(5, 3.9, true);
            return new Prioritize(new StayCloseToSpawn(0.23, 2, true), new Wander(0.23));
        }

        private static State Mega2BTowerPiece(bool circles, IStateChildren[] normal, IStateChildren[] rage)
        {
            var calm = new List<IStateChildren> { Mega2BTowerPieceMove(circles) };
            calm.AddRange(normal);
            var up = new List<IStateChildren> { Mega2BTowerPieceMove(circles), new Flash(0xFF0000, 0.2, 10), new ChangeSize(15, 150) };
            up.AddRange(rage);
            return new State(
                new Mega2BStepHeading(),
                new State("Piece Alive",
                    new ShareHealth("Towering Perfection", 40),
                    new EntityNotExistsTransition("Towering Perfection", 40, "Piece Gone"),
                    new State("Piece Normal", calm.ToArray()),
                    new State("Piece Rage", up.ToArray()),
                    new State("Merge",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Mega2BFlyInto("Towering Perfection", 40, 7.5),
                        new TimedTransition(5000, "Piece Gone")
                        )
                    ),
                new State("Piece Gone", new Suicide())
                );
        }

        private static readonly string[] Mega2BPlagueTaunts =
        {
            "I hold the cure to the disease called life.",
            "Insane? Who might you be referring to?",
            "Your prescription for today is a healthy dose of pain!",
            "My potions are too strong for you, traveller."
        };

        private static double[][] Mega2BPlagueRing(double r, int count, double startDeg)
        {
            var spots = new double[count][];
            for (int i = 0; i < count; i++)
            {
                double a = (startDeg + 360.0 * i / count) * Math.PI / 180;
                spots[i] = new[] { r * Math.Cos(a), r * Math.Sin(a) };
            }
            return spots;
        }

        private static double[][] Mega2BPlagueAt(double r, params double[] degs)
        {
            var spots = new double[degs.Length][];
            for (int i = 0; i < degs.Length; i++)
                spots[i] = new[] { r * Math.Cos(degs[i] * Math.PI / 180), r * Math.Sin(degs[i] * Math.PI / 180) };
            return spots;
        }

        private static double[][] Mega2BPlagueJoin(params double[][][] parts)
        {
            var all = new List<double[]>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        private static IStateChildren[] Mega2BPlagueGuard()
        {
            return new IStateChildren[]
            {
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                new ConditionalEffect(ConditionEffectIndex.ParalyzedImmune)
            };
        }

        private static State Mega2BPlagueCycle(string key, string cure, double[][] spots, params IStateChildren[] attack)
        {
            var home = new List<IStateChildren>(Mega2BPlagueGuard())
            {
                new Taunt(Mega2BPlagueTaunts),
                new ReturnToSpawn(speed: 1.24),
                new Order(25, "The Plague Doctor Cure A", "Cure gone"),
                new Order(25, "The Plague Doctor Cure B", "Cure gone"),
                new Order(25, "The Plague Doctor Cure C", "Cure gone"),
                new TimedTransition(2800, "Plague " + key + " throw")
            };
            var throwing = new List<IStateChildren>(Mega2BPlagueGuard())
            {
                new ReturnToSpawn(speed: 1.24),
                new ThrowAt(cure, spots, 1000, 0xFFC600),
                new TimedTransition(200, "Plague " + key + " guard")
            };
            var fight = new List<IStateChildren>(attack)
            {
                new State("Plague " + key + " guard",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(1800, "Plague " + key + " open")
                    ),
                new State("Plague " + key + " open",
                    new TimedTransition(15200, "Plague next")
                    )
            };
            return new State("Plague " + key,
                new State("Plague " + key + " home", home.ToArray()),
                new State("Plague " + key + " throw", throwing.ToArray()),
                new State("Plague " + key + " attack", fight.ToArray())
                );
        }

        private static State Mega2BPlagueIdle()
        {
            var guard = new List<IStateChildren>(Mega2BPlagueGuard())
            {
                new PlayerWithinTransition(20, "Plague pick"),
                new TimedTransition(5000, "Plague idle shield")
            };
            return new State("Plague idle",
                new State("Plague idle guard", guard.ToArray()),
                new State("Plague idle shield",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(20, "Plague pick"),
                    new TimedTransition(2000, "Plague idle wait")
                    ),
                new State("Plague idle wait",
                    new PlayerWithinTransition(20, "Plague pick"),
                    new RandomTransition(2700, "Plague idle C", "Plague idle B", "Plague idle A")
                    ),
                Mega2BPlagueIdleWave("Plague idle C",
                    DarkRing("The Plague Doctor Cure C", 6.5, 6, 0), DarkRing("The Plague Doctor Cure C", 16, 12, 0)),
                Mega2BPlagueIdleWave("Plague idle B",
                    DarkRing("The Plague Doctor Cure B", 10, 4, 0), DarkRing("The Plague Doctor Cure B", 20, 4, 45)),
                Mega2BPlagueIdleWave("Plague idle A",
                    DarkRing("The Plague Doctor Cure A", 11.5, 3, 30))
                );
        }

        private static State Mega2BPlagueIdleWave(string name, params IEnumerable<IStateChildren>[] parts)
        {
            var children = new List<IStateChildren>();
            foreach (var part in parts) children.AddRange(part);
            children.Add(new PlayerWithinTransition(20, "Plague pick"));
            children.Add(new TimedTransition(15800, "Plague idle guard"));
            return new State(name, children.ToArray());
        }

        private static State Mega2BPlagueCure(string effect, ShootTurning shots)
        {
            return new State(
                new State("Cure alive",
                    new SpawnAt(effect, 0, 0),
                    new Spawn(effect, 14, 0, coolDown: 1000),
                    new TimedTransition(15000, "Cure gone"),
                    new State("Cure waking",
                        new ConditionalEffect(ConditionEffectIndex.Stunned),
                        new TimedTransition(800, "Cure brewing")
                        ),
                    new State("Cure brewing",
                        shots,
                        new HpLessTransition(2.0 / 4000, "Cure disabled")
                        ),
                    new State("Cure disabled",
                        new ConditionalEffect(ConditionEffectIndex.Stunned),
                        new ConditionalEffect(ConditionEffectIndex.Invincible)
                        )
                    ),
                new State("Cure gone", new Suicide())
                );
        }

        private static State Mega2BPlagueAura(double radius, ConditionEffectIndex effect)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new State("Aura burst",
                    new SelfBlast(radius, 0, 2000, 0, effect, 1100, drawn: false),
                    new TimedTransition(1200, "Aura gone")
                    ),
                new State("Aura gone", new Suicide())
                );
        }

        private class Mega2BPlagueLeechCross : Behavior
        {
            private readonly ushort child;
            private readonly double startDeg, turnDeg;
            private readonly Cooldown coolDown;
            private readonly int coolDownOffset;

            private class CrossState { public int Cool; public double Deg; }

            public Mega2BPlagueLeechCross(string child, double startDeg, double turnDeg, Cooldown coolDown, int coolDownOffset = 0)
            {
                this.child = BehaviorDb.InitGameData.IdToObjectType[child];
                this.startDeg = startDeg;
                this.turnDeg = turnDeg;
                this.coolDown = coolDown.Normalize();
                this.coolDownOffset = coolDownOffset;
            }

            protected override void OnStateEntry(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                state = new CrossState { Cool = Cooldown.OnEntry(coolDownOffset, time), Deg = startDeg };
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                var s = state as CrossState;
                if (s == null || host.Owner == null || !Cooldown.Elapse(ref s.Cool, time)) return;
                s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
                for (int i = 0; i < 4; i++)
                {
                    var e = wServer.realm.Entity.Resolve(host.Manager, child);
                    ArtifactBurst.Heading.Add(e, s.Deg + 90 * i);
                    e.Move(host.X, host.Y);
                    host.Owner.EnterWorld(e);
                }
                s.Deg += turnDeg;
            }
        }

        private class Mega2BPlagueHeadingShot : Behavior, IShootsProjectiles
        {
            private readonly int projectile, count, coolDownOffset;
            private readonly double gap;
            private readonly Cooldown coolDown;

            private class HeadingState { public int Cool; public float X, Y; public double Heading = double.NaN; }

            public Mega2BPlagueHeadingShot(int projectile, int count, double gap, Cooldown coolDown, int coolDownOffset = 0)
            {
                this.projectile = projectile;
                this.count = count;
                this.gap = gap;
                this.coolDown = coolDown.Normalize();
                this.coolDownOffset = coolDownOffset;
            }

            public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

            protected override void OnStateEntry(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                state = new HeadingState { Cool = Cooldown.OnEntry(coolDownOffset, time), X = host.X, Y = host.Y };
            }

            protected override void TickCore(wServer.realm.Entity host, wServer.realm.RealmTime time, ref object state)
            {
                var s = state as HeadingState;
                if (s == null || host.Owner == null) return;
                float dx = host.X - s.X, dy = host.Y - s.Y;
                if (dx * dx + dy * dy > 1e-4f) s.Heading = Math.Atan2(dy, dx);
                s.X = host.X;
                s.Y = host.Y;
                if (!Cooldown.Elapse(ref s.Cool, time)) return;
                s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
                if (double.IsNaN(s.Heading)) return;
                double h = s.Heading;
                ShootVolleys.Fire(host, time, p => h, projectile, count, gap);
                ShootVolleys.Fire(host, time, p => h + Math.PI, projectile, count, gap);
            }
        }

        private static State Mega2BSigmaCrosses(string name, params IStateChildren[] inner)
        {
            var children = new List<IStateChildren>
            {
                new Shoot(20, 4, 7, 1, angleOffset: 40, coolDown: 800, coolDownOffset: 400),
                new Shoot(20, 4, 7, 1, angleOffset: -40, coolDown: 800, coolDownOffset: 400),
                new Shoot(20, 4, 7, 1, angleOffset: 140, coolDown: 800, coolDownOffset: 400),
                new Shoot(20, 4, 7, 1, angleOffset: -140, coolDown: 800, coolDownOffset: 400),
                new TimedTransition(2900, "Sigma ph4 burst")
            };
            children.AddRange(inner);
            return new State(name, children.ToArray());
        }

        private static State Mega2BSigmaDying()
        {
            return new State("Sigma dying",
                new Taunt("Awwoooo!"),
                new State("Sigma howl", new TimedTransition(200, "Sigma death ring")),
                new State("Sigma death ring",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Shoot(20, 9, 40, 1, fixedAngle: 0, coolDown: 999999, coolDownOffset: 800),
                    new TimedTransition(1000, "Sigma dead")
                    ),
                new State("Sigma dead", new ConditionalEffect(ConditionEffectIndex.Invincible), new Suicide())
                );
        }

        private _ RealmEncountersMega2B = () => Behav()

            .Rework("Well of Souls",
                new State(
                    new SpawnOnDeath("Davy Jones' Locker Portal", 1),
                    new State("Alive", ChurchJoin(
                        OneHp(80000),
                        new TimedEffect(ConditionEffectIndex.Invulnerable, 8300),
                        new SpawnAt("Well of Souls Skeleton", 3.34, -2.20),
                        new SpawnAt("Well of Souls Skeleton", -7.94, 0.95),
                        new SpawnAt("Well of Souls Skeleton", -7.57, -2.58),
                        new SpawnAt("Well of Souls Skeleton", -7.96, -8.98),
                        new SpawnAt("Well of Souls Skeleton", 5.89, -10.45),
                        new State("Still", new PlayerWithinTransition(15, "Above 75")),
                        Mega2BWellPhase("Above 75", "Above 50", 0.75, 1400, 1600, 2000,
                            new SpawnAt("Well of Souls Soul", 12.23, 0),
                            Mega2BWellGhosts(400, 200)),
                        Mega2BWellPhase("Above 50", "Above 25", 0.5, 1400, 1600, 2000,
                            new TimedEffect(ConditionEffectIndex.Invulnerable, 3000),
                            new SpawnAt("Well of Souls Soul", 9.99, 2.88),
                            Mega2BWellGhosts(400, 200), Mega2BWellGhosts(600, 200)),
                        Mega2BWellPhase("Above 25", "Last quarter", 0.25, 1200, 1600, 1800,
                            new TimedEffect(ConditionEffectIndex.Invulnerable, 3000),
                            new SpawnAt("Well of Souls Soul", 0, 0),
                            new SpawnAt("Well of Souls Soul", -6.34, -9.37),
                            Mega2BWellGhosts(400, 200), Mega2BWellGhosts(600, 200), Mega2BWellGhosts(750, 250)),
                        Mega2BWellPhase("Last quarter", null, 0, 1200, 1600, 1800,
                            new TimedEffect(ConditionEffectIndex.Invulnerable, 5000),
                            new Order(20, "Well of Souls Skeleton", "Rise"),
                            Mega2BWellGhosts(400, 200), Mega2BWellGhosts(600, 200), Mega2BWellGhosts(750, 250))
                        )),
                    new State("Dying",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Burst",
                            new Shoot(30, 9, 40, 1, fixedAngle: 160, coolDownOffset: 800, coolDown: 999999),
                            new TimedTransition(1000, "Dead")
                            ),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Rework("Well of Souls Soul",
                new State(
                    new ChangeSize(59, 70),
                    new State("Here",
                        new EntityNotExistsTransition("Well of Souls", 30, "Gone"),
                        new State("Choosing",
                            new EntityExistsTransition("Well of Souls", 2, "Near"),
                            new EntityExistsTransition("Well of Souls", 10.8, "Middle"),
                            new EntityExistsTransition("Well of Souls", 11.8, "Outer"),
                            new TimedTransition(0, "Far")
                            ),
                        new State("Far", new Orbit(0.832, 12.23, 20, "Well of Souls", 0, 0), Mega2BSoulMarks(400, 1600)),
                        new State("Middle", new Orbit(0.703, 10.51, 20, "Well of Souls", 0, 0), Mega2BSoulMarks(400, 1600)),
                        new State("Near", new Orbit(0.359, 4.44, 20, "Well of Souls", 0, 0), Mega2BSoulMarks(600, 1800)),
                        new State("Outer", new Orbit(0.759, 13.25, 20, "Well of Souls", 0, 0), Mega2BSoulMarks(400, 1600))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Rework("Well of Souls Skeleton",
                new State(
                    new State("Here",
                        new EntityNotExistsTransition("Well of Souls", 30, "Fading"),
                        new State("Pile", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                        new State("Rise",
                            new SetStyle("Active"),
                            new TimedEffect(ConditionEffectIndex.Invincible, 1000),
                            new Shoot(7, 3, 11, 0, coolDownOffset: 1400, coolDown: 1600),
                            new State("Rising",
                                new EntityExistsTransition("Well of Souls", 5, "Inner"),
                                new EntityExistsTransition("Well of Souls", 10, "Middle"),
                                new TimedTransition(0, "Outer")
                                ),
                            new State("Inner", new Orbit(0.2, 2.7, 20, "Well of Souls", 0, 0, true)),
                            new State("Middle", new Orbit(0.354, 6.6, 20, "Well of Souls", 0.06, 0.8, true)),
                            new State("Outer", new Orbit(0.479, 10, 20, "Well of Souls", 0, 0))
                            )
                        ),
                    new State("Fading", new TimedTransition(2200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Rework("Possessed Pumpkin",
                new State(
                    new State("Asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Mega2BSpawnAround("Possessed Small Pumpkin", 6, 2.6, 5.4),
                        new PlayerWithinTransition(7, "Waking")
                        ),
                    new State("Waking",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(2000, "Alive")
                        ),
                    new State("Alive", ChurchJoin(
                        OneHp(65000),
                        Mega2BPumpkinHalf("Patch", "Harvest wake", 0.5),
                        new State("Harvest wake",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Harvest")
                            ),
                        Mega2BPumpkinHalf("Harvest", null, 0, new Order(20, "Possessed Small Pumpkin", "Stirred"))
                        )),
                    new State("Dying",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Dying burst", new TimedTransition(1000, "Dying ring")),
                        new State("Dying ring",
                            new Shoot(20, 9, 40, 2, fixedAngle: 0, coolDown: 999999),
                            new TimedTransition(0, "Dying gone")
                            ),
                        new State("Dying gone", new Suicide())
                        )
                    )
            )
            .Rework("Possessed Small Pumpkin",
                new State(
                    new State("Here",
                        new EntityNotExistsTransition("Possessed Pumpkin", 30, "Orphaned"),
                        new State("Dormant", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                        new State("Stirred",
                            new State("Stirring",
                                new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new PlayerWithinTransition(6, "Awake")
                                ),
                            new State("Awake",
                                new State("Hunting",
                                    new Follow(0.32, acquireRange: 6, range: 1),
                                    new Shoot(6, 3, 19, 0, coolDown: 200),
                                    new State("Hunt min", new TimedTransition(2000, "Hunt check")),
                                    new State("Hunt check", new NoPlayerWithinTransition(6, "Hiding"))
                                    ),
                                new State("Hiding",
                                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                                    new State("Hide min", new TimedTransition(2000, "Hide check")),
                                    new State("Hide check", new PlayerWithinTransition(5, "Hunting"))
                                    )
                                )
                            )
                        ),
                    new State("Orphaned", new TimedTransition(1000, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )

            .Rework("Towering Perfection",
                new State(
                    new Mega2BStepHeading(),
                    new State("Tower Blocks",
                        new SpawnAt("Tower Obstacle Large", -8, 5),
                        new SpawnAt("Tower Obstacle Large", -4, 8),
                        new SpawnAt("Tower Obstacle Large", -9, -4),
                        new SpawnAt("Tower Obstacle Large", 4, 6),
                        new SpawnAt("Tower Obstacle Large", -3, -7),
                        new SpawnAt("Tower Obstacle Large", 3, -3),
                        new SpawnAt("Tower Obstacle Large", 10, 4),
                        new SpawnAt("Tower Obstacle Large", 6, -6),
                        new SpawnAt("Tower Obstacle Small", -4, 2),
                        new SpawnAt("Tower Obstacle Small", -5, -5),
                        new SpawnAt("Tower Obstacle Small", 5, 3),
                        new SpawnAt("Tower Obstacle Small", 9, -4),
                        new TimedTransition(0, "Tower Asleep")
                        ),
                    Mega2BTowerAsleep(),
                    Mega2BTowerWhole(),
                    Mega2BTowerToppled(),
                    Mega2BTowerRegroup()
                    )
            )
            .Rework("Tower Pattern",
                new State(
                    new State("Mark",
                        new State("Mark Arrows",
                            new ShootRingInward(30, 4, 0, 8.49, 225, coolDown: 200),
                            new TimedTransition(800, "Mark Burst")
                            ),
                        new State("Mark Burst",
                            new ShootRingInward(30, 4, 0, 8.49, 225, coolDown: 10000),
                            new ShootRingInward(30, 4, 3, 8.49, 225, coolDown: 10000),
                            new TimedTransition(400, "Mark Spent")
                            ),
                        new State("Mark Spent", new Suicide())
                        ),
                    new State("Fast",
                        new State("Fast Arrows",
                            new ShootRingInward(30, 4, 0, 8.49, 225, coolDown: 200),
                            new ShootRingInward(30, 4, 0, 6, 0, coolDown: 200),
                            new TimedTransition(800, "Fast Burst")
                            ),
                        new State("Fast Burst",
                            new ShootRingInward(30, 4, 0, 8.49, 225, coolDown: 10000),
                            new ShootRingInward(30, 4, 0, 6, 0, coolDown: 10000),
                            new ShootRingInward(30, 4, 3, 8.49, 225, coolDown: 10000),
                            new ShootRingInward(30, 4, 1, 6, 0, coolDown: 10000),
                            new TimedTransition(400, "Fast Spent")
                            ),
                        new State("Fast Spent", new Suicide())
                        )
                    )
            )
            .Rework("Tower Top",
                Mega2BTowerPiece(false,
                    Mega2BTowerAll(Mega2BTowerBlue(false), new[] { Mega2BTowerGreen(false) }),
                    Mega2BTowerAll(Mega2BTowerBlue(true), new[] { Mega2BTowerGreen(true) }))
            )
            .Rework("Tower Bottom",
                Mega2BTowerPiece(true,
                    Mega2BTowerAll(Mega2BTowerYellow(false), new[] { Mega2BTowerRed(157.5, false) }),
                    Mega2BTowerAll(Mega2BTowerYellow(true), new[] { Mega2BTowerRed(157.5, true) }))
            )
            .Rework("Tower Blue Cube",
                Mega2BTowerPiece(false, Mega2BTowerBlue(false), Mega2BTowerBlue(true))
            )
            .Rework("Tower Green Cube",
                Mega2BTowerPiece(false, new[] { Mega2BTowerGreen(false) }, new[] { Mega2BTowerGreen(true) })
            )
            .Rework("Tower Yellow Cube",
                Mega2BTowerPiece(false, Mega2BTowerYellow(false), Mega2BTowerYellow(true))
            )
            .Rework("Tower Red Cube",
                Mega2BTowerPiece(true, new[] { Mega2BTowerRed(157.5, false) }, new[] { Mega2BTowerRed(157.5, true) })
            )

            .Rework("The Plague Doctor",
                new State(
                    new State("Plague alive",
                        OneHp(65000),
                        Mega2BPlagueIdle(),
                        new State("Plague awake",
                            new HpLessTransition(0.2, "Plague last home"),
                            new State("Plague pick",
                                new RandomTransition(0, "Plague C home", "Plague B home", "Plague A home")
                                ),
                            new State("Plague next",
                                new PlayerWithinTransition(20, "Plague pick"),
                                new TimedTransition(0, "Plague idle guard")
                                ),
                            Mega2BPlagueCycle("C", "The Plague Doctor Cure C",
                                Mega2BPlagueJoin(Mega2BPlagueRing(6.5, 6, 0), Mega2BPlagueRing(16, 12, 0)),
                                new CircleHome(3.77, 11, reverse: true),
                                new ShootTurning(20, 4, 90, 1, randomEach: true, coolDown: 800, coolDownOffset: 200),
                                new ShootTurning(20, 5, 72, 1, randomEach: true, coolDown: 800, coolDownOffset: 600),
                                new Mega2BPlagueHeadingShot(0, 4, 15, 1200, 1200)
                                ),
                            Mega2BPlagueCycle("B", "The Plague Doctor Cure B",
                                Mega2BPlagueJoin(Mega2BPlagueRing(10, 4, 0), Mega2BPlagueRing(20, 4, 45)),
                                new Prioritize(new StayCloseToSpawn(0.46, 7, true), new Follow(0.46, 20, 2)),
                                new ShootTurning(20, 1, projectileIndex: 1, randomEach: true, coolDown: 200, coolDownOffset: 200),
                                new ShootTurning(20, 2, 120, 1, randomEach: true, coolDown: 400, coolDownOffset: 200),
                                new Shoot(7, 3, 18, 0, coolDown: 1400, coolDownOffset: 200),
                                new Shoot(7, 3, 18, 0, angleOffset: 180, coolDown: 1400, coolDownOffset: 200)
                                ),
                            Mega2BPlagueCycle("A", "The Plague Doctor Cure A",
                                Mega2BPlagueRing(11.5, 3, 30),
                                new ShootTurning(20, 9, 40, 1, startAngle: 225, turn: -17, coolDown: 600, coolDownOffset: 200),
                                new Mega2BPlagueLeechCross("The Plague Doctor Leech", 45, 17, 1000, 200)
                                )
                            ),
                        new State("Plague last",
                            new State("Plague last home",
                                new Taunt(Mega2BPlagueTaunts),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                                new ConditionalEffect(ConditionEffectIndex.ParalyzedImmune),
                                new ReturnToSpawn(speed: 1.24),
                                new Order(25, "The Plague Doctor Cure A", "Cure gone"),
                                new Order(25, "The Plague Doctor Cure B", "Cure gone"),
                                new Order(25, "The Plague Doctor Cure C", "Cure gone"),
                                new TimedTransition(2800, "Plague last throw")
                                ),
                            new State("Plague last attack",
                                new ShootTurning(20, 5, 72, 2, startAngle: 277, turn: 9, coolDown: 200, jitter: 3),
                                new ShootTurning(20, 5, 72, 2, randomEach: true, coolDown: 400, coolDownOffset: 200),
                                new State("Plague last throw",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                                    new ConditionalEffect(ConditionEffectIndex.ParalyzedImmune),
                                    new ThrowAt("The Plague Doctor Cure A", Mega2BPlagueAt(11.5, 0, 180), 1000, 0xFFC600),
                                    new ThrowAt("The Plague Doctor Cure B",
                                        Mega2BPlagueJoin(Mega2BPlagueAt(11.5, 90, 270), Mega2BPlagueAt(20, 50, 130, 230, 310)), 2000, 0xFFC600),
                                    new TimedTransition(200, "Plague last guard")
                                    ),
                                new State("Plague last guard",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(2800, "Plague last open")
                                    ),
                                new State("Plague last open",
                                    new TimedTransition(14100, "Plague last home")
                                    )
                                )
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Rework("The Plague Doctor Cure A",
                Mega2BPlagueCure("The Plague Doctor Cure A Effect",
                    new ShootTurning(20, 10, 36, 0, startAngle: 0, turn: 18, coolDown: 1200, coolDownOffset: 400)))
            .Rework("The Plague Doctor Cure B",
                Mega2BPlagueCure("The Plague Doctor Cure B Effect",
                    new ShootTurning(20, 6, 60, 0, startAngle: 0, turn: 30, coolDown: 1200, coolDownOffset: 400)))
            .Rework("The Plague Doctor Cure C",
                Mega2BPlagueCure("The Plague Doctor Cure C Effect",
                    new ShootTurning(20, 4, 90, 0, startAngle: 324, turn: 9, coolDown: 600)))
            .Rework("The Plague Doctor Cure A Effect", Mega2BPlagueAura(8, ConditionEffectIndex.Unstable))
            .Rework("The Plague Doctor Cure B Effect", Mega2BPlagueAura(6, ConditionEffectIndex.Silenced))
            .Rework("The Plague Doctor Cure C Effect", Mega2BPlagueAura(4, ConditionEffectIndex.Unstable))
            .Rework("The Plague Doctor Leech",
                new State(
                    new State("Leech fly",
                        new FlyOut(3.76, 20, 0),
                        new SelfBlast(1.4, 80, 400, 0, ConditionEffectIndex.Bleeding, 2000, color: 0xFF0000)
                        )
                    )
            )
            .Rework("Sigma Werewolf",
                new State(
                    new State("Sigma asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(8, "Sigma waking")
                        ),
                    new State("Sigma waking",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Taunt("Grrr..."),
                        new RandomTransition(1200, "Sigma ph1", "Sigma ph1", "Sigma ph1", "Sigma ph2", "Sigma ph3", "Sigma ph4")
                        ),
                    new State("Sigma alive",
                        new HpLessTransition(0.01, "Sigma dying"),
                        new State("Sigma ph1",
                            new ConditionalEffect(ConditionEffectIndex.Speedy),
                            new Prioritize(new StayCloseToSpawn(0.82, 25, true), new Follow(0.82, 20, 3), new Wander(0.3)),
                            new Shoot(15, 15, 24, 2, fixedAngle: 0, coolDown: 1400, coolDownOffset: 200),
                            new Shoot(12, 15, 24, 1, fixedAngle: 12, coolDown: 1400, coolDownOffset: 600),
                            new State("Sigma ph1 shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "Sigma ph1 open")
                                ),
                            new State("Sigma ph1 open",
                                new RandomTransition(18000, "Sigma ph2", "Sigma ph3", "Sigma ph4")
                                )
                            ),
                        new State("Sigma ph2",
                            new Shoot(20, 7, 16, 3, coolDown: 1000, coolDownOffset: 200),
                            new ShootTurning(20, 10, 36, 1, randomEach: true, coolDown: 1400, coolDownOffset: 800),
                            new State("Sigma ph2 shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "Sigma ph2 hold")
                                ),
                            new State("Sigma ph2 hold",
                                new TimedTransition(2400, "Sigma ph2 open")
                                ),
                            new State("Sigma ph2 open",
                                new Prioritize(new StayCloseToSpawn(0.63, 25, true), new Follow(0.63, 20, 8, skip: 0.38), new Wander(0.3)),
                                new RandomTransition(15600, "Sigma ph1", "Sigma ph3", "Sigma ph4")
                                )
                            ),
                        new State("Sigma ph3",
                            new Prioritize(new StayCloseToSpawn(0.86, 25, true), new Follow(0.86, 20, 3), new Wander(0.3)),
                            new ShootTurning(20, 4, 6, 0, startAngle: 27, turn: -60, coolDown: 600),
                            new ShootTurning(20, 4, 6, 0, startAngle: 207, turn: -60, coolDown: 600),
                            new ShootTurning(20, 3, 13, 2, startAngle: 60, turn: 60, coolDown: 400, coolDownOffset: 200),
                            new ShootTurning(20, 3, 13, 2, startAngle: 240, turn: 60, coolDown: 400, coolDownOffset: 200),
                            new State("Sigma ph3 shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "Sigma ph3 open")
                                ),
                            new State("Sigma ph3 open",
                                new RandomTransition(18000, "Sigma ph1", "Sigma ph2", "Sigma ph4")
                                )
                            ),
                        new State("Sigma ph4",
                            new Prioritize(new StayCloseToSpawn(0.63, 25, true), new Follow(0.63, 20, 3), new Wander(0.3)),
                            new RandomTransition(20000, "Sigma ph1", "Sigma ph2", "Sigma ph3"),
                            Mega2BSigmaCrosses("Sigma ph4 first round",
                                new State("Sigma ph4 shield",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(2000, "Sigma ph4 open")
                                    ),
                                new State("Sigma ph4 open")
                                ),
                            Mega2BSigmaCrosses("Sigma ph4 crosses"),
                            new State("Sigma ph4 burst",
                                new ShootSwing(20, 7, 10, 0, offset: 30, swing: -60, opposite: true, coolDown: 400, coolDownOffset: 100),
                                new ShootSwing(20, 4, 7, 1, offset: 90, opposite: true, coolDown: 400, coolDownOffset: 100),
                                new TimedTransition(1700, "Sigma ph4 crosses")
                                )
                            )
                        ),
                    Mega2BSigmaDying()
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
