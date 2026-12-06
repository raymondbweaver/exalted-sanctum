using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly HashSet<string> CityRatPrey = new HashSet<string>
        {
            "Small City Rat", "Medium City Rat", "Large City Rat", "Special Small City Rat", "Special Medium City Rat", "Special Large City Rat",
            "Golden City Rat", "Giant City Rat", "Mammoth City Rat"
        };

        private static double CityRatAim(Entity host, double range = 20, double fallback = 0)
        {
            var p = host.GetNearestEntity(range, null);
            return p == null ? fallback : Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        private static void CityRatFan(Entity host, RealmTime time, int id, int count, double gap, double centre, bool aimed = false)
        {
            Interregnum.Volley(host, time, id, count, gap, centre - gap * (count - 1) / 2.0, aimed: aimed);
        }

        private static void CityRatFlash(Entity host, uint rgb, float period, float cycles)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = period, Y = cycles }, Color = new ARGB(0xFF000000 | rgb)
            }, null);
        }

        private static void CityRatTelegraph(Entity host, float seconds, float size)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.CircleTelegraph, TargetId = host.Id, PosA = new Position { X = seconds, Y = size }, Color = new ARGB(0xFFFFFFFF)
            }, null);
        }

        private static void CityRatCond(Entity host, ConditionEffectIndex effect, int ms)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        private static bool CityRatStep(Entity host, RealmTime time, float tx, float ty, double tps)
        {
            double step = Interregnum.Speed(host, tps) * time.thisTickTimes / 1000.0;
            if (step <= 0) return false;
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            bool moved = d <= step ? host.ValidateAndMove(tx, ty) : host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            host.UpdateCount++;
            return !moved || d <= step;
        }

        private class CityRatScurry : Behavior
        {
            private readonly double tps, flee;

            private class S { public bool Running; public float Tx, Ty; public int Left, Wanders; }

            public CityRatScurry(double tps, double flee = 0)
            {
                this.tps = tps;
                this.flee = flee;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new S { Left = Random.Next(1000) };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as S;
                if (s == null || host.Owner == null) return;
                if (flee > 0)
                {
                    var p = host.GetNearestEntity(flee, null);
                    if (p != null)
                    {
                        double fx = host.X - p.X, fy = host.Y - p.Y, fd = Math.Sqrt(fx * fx + fy * fy);
                        if (fd < 1e-3) { fx = 1; fy = 0; fd = 1; }
                        s.Running = false;
                        s.Wanders = 0;
                        s.Left = 0;
                        CityRatStep(host, time, (float)(host.X + fx / fd * 3), (float)(host.Y + fy / fd * 3), tps);
                        return;
                    }
                }
                if (s.Running)
                {
                    if (CityRatStep(host, time, s.Tx, s.Ty, tps))
                    {
                        s.Running = false;
                        s.Wanders = 1 + Random.Next(5);
                    }
                    return;
                }
                s.Left -= time.thisTickTimes;
                if (s.Left > 0) return;
                if (s.Wanders > 0)
                {
                    s.Wanders--;
                    s.Left = 200;
                    double a = Random.NextDouble() * 2 * Math.PI, len = tps * 0.2;
                    host.ValidateAndMove((float)(host.X + Math.Cos(a) * len), (float)(host.Y + Math.Sin(a) * len));
                    host.UpdateCount++;
                    return;
                }
                ushort anchor;
                if (!host.Manager.GameData.IdToObjectType.TryGetValue("City Rat Anchor", out anchor)) { s.Left = 1000; return; }
                var next = host.GetNearestEntities(8.9, anchor).Where(e => e.Dist(host) > 1.5).ToList();
                if (next.Count == 0)
                {
                    var any = host.GetNearestEntity(30, anchor);
                    if (any == null) { s.Left = 1000; return; }
                    next.Add(any);
                }
                var to = next[Random.Next(next.Count)];
                s.Tx = to.X;
                s.Ty = to.Y;
                s.Running = true;
            }
        }

        private class CityRatFlicker : Behavior
        {
            private class S { public int Left; public bool Open = true; }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new S();
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as S;
                if (s == null) return;
                s.Left -= time.thisTickTimes;
                if (s.Left > 0) return;
                if (s.Open)
                {
                    int ms = 200 + 200 * (int)Math.Round(-Math.Log(1 - Random.NextDouble()) * 10);
                    CityRatCond(host, ConditionEffectIndex.Invincible, ms);
                    s.Left = ms;
                    s.Open = false;
                }
                else
                {
                    s.Left = 800;
                    s.Open = true;
                }
            }
        }

        private class CityRatPoints : Behavior
        {
            private readonly int points;

            public CityRatPoints(int points)
            {
                this.points = points;
            }

            protected internal override void Resolve(State parent)
            {
                parent.Death += (s, e) => RealmCityRat.Killed(e.Host, points);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state) { }
        }

        private class CityRatWalk : Behavior
        {
            private readonly double tps, range;

            public CityRatWalk(double tps, double range)
            {
                this.tps = tps;
                this.range = range;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var p = host.GetNearestEntity(20, null);
                if (p == null || p.Dist(host) <= range) return;
                CityRatStep(host, time, p.X, p.Y, tps);
            }
        }

        private class CityRatDash : Behavior
        {
            private readonly double tps;
            private readonly int ms;

            public CityRatDash(double tps, int ms)
            {
                this.tps = tps;
                this.ms = ms;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = ms;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int left = (int)state;
                var e = host as Enemy;
                if (left <= 0 || e == null) return;
                state = left - time.thisTickTimes;
                CityRatStep(host, time, e.SpawnPoint.X, e.SpawnPoint.Y, tps);
            }
        }

        private class CityRatMammothHp : Behavior
        {
            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var e = host as Enemy;
                if (e == null || host.Owner == null) return;
                int left = state == null ? 0 : (int)state;
                left -= time.thisTickTimes;
                if (left > 0) { state = left; return; }
                state = 3000;
                int n = host.Owner.Players.Values.Count(p => p.Dist(host) <= 50);
                int max = (int)(e.ObjectDesc.MaxHP * (1 + 0.1 * Math.Max(0, n - 1)));
                if (max == e.MaxHP || e.MaxHP <= 0) return;
                e.HP = (int)Math.Max(1, (long)e.HP * max / e.MaxHP);
                e.MaxHP = max;
                e.UpdateCount++;
            }
        }

        private class CityRatGiant : Behavior, IShootsProjectiles
        {
            private static readonly int[] Ids = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

            private class S
            {
                public int Attack = -1, Variant, Ms, Rest = 1000, Done;
                public Entity Target;
                public float Lx, Ly;
            }

            public IEnumerable<int> ProjectileIds { get { return Ids; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new S { Rest = 1000 + Random.Next(1000) };
                if (host.PresentationStyle == null) host.SetPresentationStyle("Alt" + (1 + Random.Next(3)), time);
            }

            private static double Aim(Entity host, S s)
            {
                var t = s.Target != null && s.Target.Owner == host.Owner ? s.Target : host.GetNearestEntity(15, null);
                return t == null ? 0 : Math.Atan2(t.Y - host.Y, t.X - host.X) * 180 / Math.PI;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as S;
                if (s == null || host.Owner == null) return;
                if (s.Attack < 0)
                {
                    var near = host.GetNearestEntity(15, null);
                    if (near != null && near.Dist(host) > 1) CityRatStep(host, time, near.X, near.Y, 0.9);
                    s.Rest -= time.thisTickTimes;
                    if (s.Rest > 0) return;
                    var target = host.GetNearestEntity(10, null);
                    if (target == null) { s.Rest = 200; return; }
                    s.Target = target;
                    s.Attack = Random.Next(5);
                    s.Variant = Random.Next(2);
                    s.Ms = 0;
                    s.Done = 0;
                    if (Random.Next(4) == 0) Interregnum.Say(host, Random.Next(2) == 0 ? "Squeeak!" : "Sqweek!", 5);
                }
                else s.Ms += time.thisTickTimes;
                Steps(host, time, s);
                Move(host, time, s);
            }

            private static bool Due(S s, int ms, ref int k)
            {
                bool due = s.Done == k && s.Ms >= ms;
                if (due) s.Done++;
                k++;
                return due;
            }

            private static void Steps(Entity host, RealmTime time, S s)
            {
                for (int guard = 0; guard < 20 && s.Attack >= 0; guard++)
                {
                    int before = s.Done, k = 0;
                    for (int b = 0; b < 4; b++)
                        if (Due(s, 200 * b, ref k))
                        {
                            CityRatFan(host, time, 3, 1, 0, Aim(host, s));
                            if (b == 1) CityRatCond(host, ConditionEffectIndex.Invincible, 400);
                        }
                    switch (s.Attack)
                    {
                        case 0:
                            if (Due(s, 600, ref k)) CityRatTelegraph(host, 1.2f, 1.2f);
                            if (Due(s, 800, ref k)) CityRatCond(host, ConditionEffectIndex.Armored, 1600);
                            if (Due(s, 1000, ref k)) CityRatFan(host, time, 3, 1, 0, Aim(host, s));
                            if (Due(s, 1400, ref k))
                            {
                                CityRatFan(host, time, 3, 1, 0, Aim(host, s));
                                var t = s.Target != null && s.Target.Owner == host.Owner ? s.Target : null;
                                s.Lx = t != null ? t.X : host.X;
                                s.Ly = t != null ? t.Y : host.Y;
                                host.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.HitFlash, TargetId = host.Id }, null);
                            }
                            if (Due(s, 1800, ref k))
                            {
                                CityRatFan(host, time, 3, 1, 0, Aim(host, s));
                                SanctuaryBlast.Burst(host.Owner, new Position { X = host.X, Y = host.Y }, 2.4f, 100, ConditionEffectIndex.Slowed, 2000, host);
                            }
                            if (Due(s, 2200, ref k)) CityRatFan(host, time, 3, 1, 0, Aim(host, s));
                            if (Due(s, 2400, ref k)) Finish(s);
                            break;
                        case 1:
                            if (Due(s, 800, ref k)) CityRatCond(host, ConditionEffectIndex.Armored, 2000);
                            for (int f = 0; f < 10; f++)
                                if (Due(s, 800 + 200 * f, ref k)) CityRatFan(host, time, 8, 1, 0, Aim(host, s));
                            if (Due(s, 2800, ref k)) Finish(s);
                            break;
                        case 2:
                            if (Due(s, 800, ref k)) CityRatCond(host, ConditionEffectIndex.Armored, 2000);
                            for (int f = 0; f < 5; f++)
                                if (Due(s, 1000 + 400 * f, ref k)) Interregnum.Volley(host, time, 9, 6, 60, 120, aimed: false);
                            if (Due(s, 2800, ref k)) Finish(s);
                            break;
                        case 3:
                            if (s.Variant == 0)
                            {
                                if (Due(s, 800, ref k))
                                {
                                    double a = Aim(host, s);
                                    CityRatFan(host, time, 0, 1, 0, a);
                                    CityRatFan(host, time, 1, 2, 9, a, aimed: true);
                                    CityRatFan(host, time, 2, 2, 18, a, aimed: true);
                                }
                                if (Due(s, 1000, ref k)) Finish(s);
                            }
                            else
                            {
                                if (Due(s, 1600, ref k)) CityRatFan(host, time, 2, 4, 13, Aim(host, s), aimed: true);
                                if (Due(s, 1800, ref k)) Finish(s);
                            }
                            break;
                        default:
                            if (Due(s, 800, ref k))
                            {
                                double a = Aim(host, s);
                                for (int id = 4; id <= 7; id++) CityRatFan(host, time, id, 1, 0, a);
                            }
                            if (Due(s, 1000, ref k)) Finish(s);
                            break;
                    }
                    if (s.Done == before) break;
                }
            }

            private static void Finish(S s)
            {
                s.Attack = -1;
                s.Target = null;
                s.Rest = 1600 + 200 * Random.Next(5);
            }

            private static void Move(Entity host, RealmTime time, S s)
            {
                if (s.Attack == 0 && s.Ms >= 1400 && s.Ms < 1800) CityRatStep(host, time, s.Lx, s.Ly, 10);
                else if (s.Attack == 1 && s.Ms >= 800)
                {
                    var t = s.Target;
                    if (t != null && t.Owner == host.Owner && t.Dist(host) > 1) CityRatStep(host, time, t.X, t.Y, 0.9);
                }
                else if (s.Attack == 2 && s.Ms >= 1000 && s.Ms < 2800)
                {
                    var t = s.Target;
                    if (t != null && t.Owner == host.Owner) CityRatStep(host, time, t.X, t.Y, 6.25);
                }
            }
        }

        private class CityRatCaptiveThrows : Behavior
        {
            private static readonly string[] Cats =
            {
                "City Cat Captive 1", "City Cat Captive 1", "City Cat Captive 1", "City Cat Captive 2", "City Cat Captive 2", "City Cat Captive 2",
                "City Cat Captive 3", "City Cat Captive 3", "City Cat Captive 4", "City Cat Captive 4", "City Cat Captive 5", "City Cat Captive 5"
            };

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                var world = host.Owner;
                if (world == null) return;
                foreach (var cat in Cats)
                {
                    double a = Random.NextDouble() * 2 * Math.PI, d = 1 + Random.NextDouble() * 5;
                    var at = new Position { X = host.X + (float)(Math.Cos(a) * d), Y = host.Y + (float)(Math.Sin(a) * d) };
                    int flight = 1000 + 200 * Random.Next(3);
                    Interregnum.ThrowObject(host, at, cat, flight);
                    string id = cat;
                    world.Timers.Add(new WorldTimer(flight, (w, t) =>
                    {
                        if (w == null || w.Players == null) return;
                        var e = Entity.Resolve(w.Manager, id);
                        if (e == null) return;
                        e.Move(at.X, at.Y);
                        var enemy = e as Enemy;
                        if (enemy != null) enemy.Terrain = WmapTerrain.None;
                        w.EnterWorld(e);
                    }));
                }
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state) { }
        }

        private class CityRatJitter : Behavior
        {
            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int left = state == null ? 0 : (int)state;
                left -= time.thisTickTimes;
                if (left > 0) { state = left; return; }
                state = 200;
                double a = Random.NextDouble() * 2 * Math.PI;
                host.ValidateAndMove((float)(host.X + Math.Cos(a) * 0.3), (float)(host.Y + Math.Sin(a) * 0.3));
                host.UpdateCount++;
            }
        }

        private class CityRatRunFrom : Behavior
        {
            private readonly string from;
            private readonly double tps;

            public CityRatRunFrom(string from, double tps)
            {
                this.from = from;
                this.tps = tps;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                ushort type;
                if (!host.Manager.GameData.IdToObjectType.TryGetValue(from, out type)) return;
                var o = host.GetNearestEntity(20, type);
                double dx = o == null ? 1 : host.X - o.X, dy = o == null ? 0 : host.Y - o.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 1e-3) { dx = 1; dy = 0; d = 1; }
                CityRatStep(host, time, (float)(host.X + dx / d * 3), (float)(host.Y + dy / d * 3), tps);
            }
        }

        private class CityCatZap : Behavior
        {
            private readonly int damage, paralyzeMs;

            public CityCatZap(int damage, int paralyzeMs)
            {
                this.damage = damage;
                this.paralyzeMs = paralyzeMs;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                if (host.Owner == null) return;
                var prey = host.GetNearestEntity(12, false, e => e.ObjectDesc != null && CityRatPrey.Contains(e.ObjectDesc.ObjectId)) as Enemy;
                if (prey != null && prey.Dist(host) > 5) CityRatStep(host, time, prey.X, prey.Y, 8);
                int left = state == null ? 0 : (int)state;
                left -= time.thisTickTimes;
                if (left > 0) { state = left; return; }
                if (prey == null || prey.Dist(host) > 8) { state = 0; return; }
                state = 600;
                var world = host.Owner;
                var colour = new ARGB(0xFF310839);
                world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Trail, TargetId = prey.Id, PosA = new Position { X = host.X, Y = host.Y }, Color = colour }, null);
                world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.NovaNoAoe, TargetId = prey.Id, PosA = new Position { X = 1 }, Color = colour }, null);
                var owner = (host as Decoy)?.Summoner;
                if (owner == null || owner.Owner != world) return;
                prey.Damage(owner, time, damage, false, (ProjectileDesc)null, null,
                    new[] { new ConditionEffect { Effect = ConditionEffectIndex.Paralyzed, DurationMS = paralyzeMs } }, by: host);
            }
        }

        private class CityRatControl : Behavior
        {
            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                RealmCityRat.Tick(host, time);
            }
        }

        private class CityRatRestock : Behavior
        {
            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var world = host.Owner;
                if (world == null) return;
                var shop = Entity.Resolve(host.Manager, "City Rat Shop");
                if (shop != null)
                {
                    shop.Move(host.X, host.Y);
                    var enemy = shop as Enemy;
                    if (enemy != null) enemy.Terrain = WmapTerrain.None;
                    world.EnterWorld(shop);
                    RealmCityRat.Bought(host, shop);
                }
                world.LeaveWorld(host);
            }
        }

        private static State CityRat(int maxHp, int points, params IStateChildren[] fight)
        {
            var parts = new List<IStateChildren> { OneHp(maxHp) };
            parts.AddRange(fight);
            return new State(
                new CityRatPoints(points),
                new State("Scurrying", parts.ToArray()),
                new State("Dying", new ConditionalEffect(ConditionEffectIndex.Invincible), new Suicide())
                );
        }

        private static State[] CityRatMammothRound(string sfx)
        {
            return new[]
            {
                new State("Opening" + sfx,
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new ConditionalEffect(ConditionEffectIndex.StunImmune),
                    new CityRatWalk(0.64, 1),
                    new IntTimeline(0, new[] { 0, 1 },
                        IntStep.At(600, (h, t) => CityRatFan(h, t, 0, 12, 30, CityRatAim(h), aimed: true)),
                        IntStep.At(800, (h, t) =>
                        {
                            double a = CityRatAim(h);
                            CityRatFan(h, t, 1, 4, 9, a - 22, aimed: true);
                            CityRatFan(h, t, 1, 4, 9, a + 22, aimed: true);
                        }),
                        IntStep.At(1400, (h, t) => CityRatFlash(h, 0xD7011D, 0.6f, 3))),
                    new TimedTransition(1600, "Volleys" + sfx)
                    ),
                new State("Volleys" + sfx,
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new CityRatWalk(0.64, 1),
                    new IntTimeline(0, new[] { 1, 12 },
                        IntStep.Every(1200, 1200, 2, (h, t, n) =>
                        {
                            double a = CityRatAim(h);
                            CityRatFan(h, t, 1, 9, 11, a, aimed: true);
                            CityRatFan(h, t, 12, 5, 17, a + 10, aimed: true);
                        })),
                    new TimedTransition(3000, "Pause" + sfx)
                    ),
                new State("Pause" + sfx, new CityRatWalk(0.64, 1), new TimedTransition(400, "Telegraph" + sfx)),
                new State("Telegraph" + sfx,
                    new CityRatWalk(0.64, 1),
                    new IntTimeline(0, null,
                        IntStep.At(0, (h, t) => CityRatTelegraph(h, 2.8f, 1.5f)),
                        IntStep.At(200, (h, t) => CityRatCond(h, ConditionEffectIndex.Armored, 2600))),
                    new TimedTransition(2800, "Onslaught" + sfx)
                    ),
                new State("Onslaught" + sfx,
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new ConditionalEffect(ConditionEffectIndex.StunImmune),
                    new TimedEffect(ConditionEffectIndex.Invulnerable, 5000),
                    new CityRatWalk(1.5, 1),
                    new IntTimeline(0, new[] { 0, 1, 2, 12 },
                        IntStep.At(3200, (h, t) =>
                        {
                            double a = CityRatAim(h);
                            for (int k = 0; k < 4; k++)
                            {
                                CityRatFan(h, t, 1, 4, 11, a + 90 * k, aimed: true);
                                CityRatFan(h, t, 12, 3, 11, a + 6 + 90 * k, aimed: true);
                            }
                        }),
                        IntStep.Every(3600, 1400, 3, (h, t, n) => CityRatFan(h, t, 0, 12, 30, CityRatAim(h), aimed: true)),
                        IntStep.Every(4000, 400, 8, (h, t, n) => CityRatFan(h, t, 2, 4 + n / 2 + 2 * (n % 2), 9, CityRatAim(h), aimed: true))),
                    new TimedTransition(7000, "Opening" + sfx)
                    )
            };
        }

        private _ RealmEncountersCityRat = () => Behav()

            .Init("Small City Rat",
                CityRat(250, 1, new CityRatScurry(4.0), new CityRatFlicker()),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 0.3),
                    new ItemLoot("Pocket Rat x1", 0.005),
                    new ItemLoot("Cavalry Lance", 0.0005)))
            .Init("Medium City Rat",
                CityRat(500, 2, new CityRatScurry(3.5), new CityRatFlicker(), new Shoot(4, 1, 0, 0, coolDown: 800)),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 0.35),
                    new ItemLoot("Pocket Rat x1", 0.005),
                    new ItemLoot("Cavalry Lance", 0.0005)))
            .Init("Large City Rat",
                CityRat(750, 3, new CityRatScurry(3.0), new CityRatFlicker(), new Shoot(4, 3, 23, 0, coolDown: 800)),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 0.4),
                    new TierLoot(7, ItemType.Weapon, 0.01),
                    new ItemLoot("Pocket Rat x1", 0.01),
                    new ItemLoot("Cavalry Lance", 0.001)))
            .Init("Special Small City Rat",
                CityRat(10000, 20, new CityRatScurry(4.0, 6), new CityRatFlicker()),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 1.0),
                    new ItemLoot("Cheese x1", 0.1),
                    new ItemLoot("Pocket Rat x1", 0.02)))
            .Init("Special Medium City Rat",
                CityRat(10000, 20, new CityRatScurry(3.5, 6), new CityRatFlicker(), new Shoot(4, 1, 0, 0, coolDown: 800)),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 1.0),
                    new ItemLoot("Cheese x1", 0.1),
                    new ItemLoot("Pocket Rat x1", 0.02)))
            .Init("Special Large City Rat",
                CityRat(10000, 20, new CityRatScurry(3.0, 6), new CityRatFlicker(), new Shoot(4, 3, 23, 0, coolDown: 800)),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 1.0),
                    new ItemLoot("Cheese x1", 0.1),
                    new ItemLoot("Pocket Rat x1", 0.02)))
            .Init("Golden City Rat",
                CityRat(10000, 20, new CityRatScurry(4.0, 6), new CityRatFlicker(), new Shoot(4, 1, 0, 0, coolDown: 800)),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 1.0),
                    new ItemLoot("Cheese x1", 0.2),
                    new ItemLoot("Lucky Golden Rat", 0.05)))

            .Init("Giant City Rat",
                new State(
                    new CityRatPoints(25),
                    new ChangeSize(100, 120),
                    new State("Fighting", OneHp(7500), new CityRatGiant()),
                    new State("Dying", new ConditionalEffect(ConditionEffectIndex.Invincible), new Suicide())
                    ),
                new Threshold(0.0001,
                    new ItemLoot("City Rat Coin x1", 1.0),
                    new TierLoot(7, ItemType.Weapon, 0.05),
                    new TierLoot(8, ItemType.Weapon, 0.03),
                    new ItemLoot("Cheese x1", 0.1),
                    new ItemLoot("Pocket Rat x1", 0.03),
                    new ItemLoot("Cavalry Lance", 0.005)))

            .Init("Mammoth City Rat",
                new State(
                    new CityRatMammothHp(),
                    new State("Arriving",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Arriving wait", new SetStyle("Spawn"), new TimedTransition(35300, "Arriving grow")),
                        new State("Arriving grow", new ChangeSize(4, 175), new TimedTransition(5000, "Arriving appear")),
                        new State("Arriving appear", new SetStyle("Appear"), new ChangeSize(4, 175), new TimedTransition(3000, "Guarded"))
                        ),
                    new State("Guarded",
                        new SetStyle(""),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ConditionalEffect(ConditionEffectIndex.StunImmune),
                        new CityRatWalk(0.64, 1),
                        new TimedTransition(3000, "Fight")
                        ),
                    new State("Fight",
                        OneHp(75000),
                        new State("Above half", ChurchJoin(new HpLessTransition(0.5, "Break"), CityRatMammothRound(""))),
                        new State("Break",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new CityRatDash(7.75, 400),
                            new IntTimeline(0, null, IntStep.At(800, (h, t) => CityRatFlash(h, 0xFF0000, 0.133f, 3))),
                            new TimedTransition(1000, "Break open")
                            ),
                        new State("Break open",
                            new IntTimeline(0, null, IntStep.At(1000, (h, t) => CityRatFlash(h, 0xD7011D, 0.3f, 5))),
                            new TimedTransition(1200, "Onslaught 2")
                            ),
                        new State("Below half", ChurchJoin(CityRatMammothRound(" 2")))
                        ),
                    new State("Dying",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new IntTimeline(0, new[] { 1 }, IntStep.At(0, (h, t) => Interregnum.Volley(h, t, 1, 8, 45, 0, aimed: false))),
                        new SpawnAt("Mammoth City Rat Anchor", 0, 0),
                        new State("Mammoth fading", new TimedTransition(200, "Mammoth dead")),
                        new State("Mammoth dead", new Suicide())
                        )
                    ),
                new Threshold(0.001,
                    new ItemLoot("Potion of Attack", 1.0),
                    new ItemLoot("Potion of Defense", 1.0),
                    new ItemLoot("Potion of Speed", 1.0),
                    new ItemLoot("Cheese x2", 0.5),
                    new ItemLoot("Pocket Rat x1", 0.5),
                    new ItemLoot("Giant Pocket Rat", 0.1),
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new ItemLoot("Cavalry Lance", 0.01),
                    new ItemLoot("Mouse Trap", 0.01),
                    new ItemLoot("Piper's Pan Flute", 0.01)))
            .Init("Mammoth City Rat Anchor",
                new State(new CityRatCaptiveThrows(), new Decay(10200)))
            .Init("City Cat Captive 1", CityRatCaptive())
            .Init("City Cat Captive 2", CityRatCaptive())
            .Init("City Cat Captive 3", CityRatCaptive())
            .Init("City Cat Captive 4", CityRatCaptive())
            .Init("City Cat Captive 5", CityRatCaptive())

            .Init("City Cat 1", new State(new CityCatZap(400, 400)))
            .Init("City Cat 2", new State(new CityCatZap(600, 800)))
            .Init("City Cat 3", new State(new CityCatZap(800, 1000)))

            .Init("City Rat Controller", new State(new CityRatControl()))
            .Init("City Rat Counter", new State(new CityRatRestock()))
            .Init("City Rat Counter 2", new State(new CityRatRestock()))
            .Init("City Rat Counter 3", new State(new CityRatRestock()));

        private static State CityRatCaptive()
        {
            return new State(
                new State("Landed", new CityRatJitter(), new TimedTransition(2600, "Running")),
                new State("Running", new CityRatRunFrom("Mammoth City Rat Anchor", 6), new TimedTransition(2600, "Gone")),
                new State("Gone", new Decay(0))
                );
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
