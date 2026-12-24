using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {

        private abstract class HeroesShooter : Behavior
        {
            protected static void Fire(Entity host, RealmTime time, int id, int count, double spreadDeg, double centre)
            {
                if (host.Owner == null) return;
                ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
                if (desc == null) return;
                int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
                double gap = count == 1 ? 0 : spreadDeg * Math.PI / 180, first = centre - gap * (count - 1) / 2;
                DazedVolley.Send(host, desc, dmg, time, new Position { X = host.X, Y = host.Y }, first, gap, count);
            }
        }

        private class HeroesBurst : HeroesShooter, IShootsProjectiles
        {
            private readonly int[] ids;
            private readonly int count, volleys, gapMs, period, offset;
            private readonly double spread, turn, range;
            private readonly double[] groups;
            private readonly double? fixedDeg;
            private readonly bool aimed;

            private sealed class BurstState
            {
                public int Cool, Gap, Left;
                public double Angle;
            }

            public HeroesBurst(int[] ids, int count, double spread, int volleys = 1, int gapMs = 200, double turn = 0, int period = 1000,
                int offset = 0, double range = 20, double[] groups = null, double? fixedDeg = null, bool aimed = false)
            {
                this.ids = ids;
                this.count = count;
                this.spread = spread;
                this.volleys = volleys;
                this.gapMs = gapMs;
                this.turn = turn * Math.PI / 180;
                this.period = period;
                this.offset = offset;
                this.range = range;
                this.groups = groups ?? new[] { 0.0 };
                this.fixedDeg = fixedDeg;
                this.aimed = aimed;
            }

            public IEnumerable<int> ProjectileIds { get { return ids; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new BurstState { Cool = offset };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as BurstState;
                if (s == null || host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
                if (s.Left == 0)
                {
                    s.Cool -= time.thisTickTimes;
                    if (s.Cool > 0) return;
                    Entity player = host.GetNearestEntity(range, null);
                    if (player == null)
                    {
                        s.Cool = 0;
                        return;
                    }
                    s.Angle = fixedDeg != null ? fixedDeg.Value * Math.PI / 180
                        : aimed ? Math.Atan2(player.Y - host.Y, player.X - host.X) : Random.NextDouble() * 2 * Math.PI;
                    s.Left = volleys == 0 ? int.MaxValue : volleys;
                    s.Gap = 0;
                    s.Cool += period;
                }
                s.Gap -= time.thisTickTimes;
                if (s.Gap > 0) return;
                foreach (double g in groups)
                    foreach (int id in ids)
                        Fire(host, time, id, count, spread, s.Angle + g * Math.PI / 180);
                s.Angle += turn;
                if (s.Left != int.MaxValue) s.Left--;
                s.Gap += gapMs;
            }
        }

        private class HeroesLaser : HeroesShooter, IShootsProjectiles
        {
            private readonly double range;
            private readonly int warnId, hurtId, period;
            private readonly ushort target;

            private sealed class LaserState
            {
                public int Cool, Since = -1;
                public double Angle;
            }

            public HeroesLaser(double range, int warnId, int hurtId, int period, string target)
            {
                this.range = range;
                this.warnId = warnId;
                this.hurtId = hurtId;
                this.period = period;
                this.target = InitGameData.IdToObjectType[target];
            }

            public IEnumerable<int> ProjectileIds { get { yield return warnId; yield return hurtId; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new LaserState();
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as LaserState;
                if (s == null || host.Owner == null) return;
                if (s.Since >= 0)
                {
                    int was = s.Since;
                    s.Since += time.thisTickTimes;
                    if (was < 400 && s.Since >= 400) Fire(host, time, hurtId, 1, 0, s.Angle);
                    if (was < 600 && s.Since >= 600)
                    {
                        Fire(host, time, hurtId, 1, 0, s.Angle);
                        s.Since = -1;
                    }
                }
                s.Cool -= time.thisTickTimes;
                if (s.Cool > 0) return;
                Entity player = host.GetNearestEntity(range, null);
                if (player == null || host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    s.Cool = 0;
                    return;
                }
                s.Angle = Math.Atan2(player.Y - host.Y, player.X - host.X);
                Fire(host, time, warnId, 1, 0, s.Angle);
                Entity mark = Entity.Resolve(host.Manager, target);
                mark.Move((float) (host.X + 4 * Math.Cos(s.Angle)), (float) (host.Y + 4 * Math.Sin(s.Angle)));
                host.Owner.EnterWorld(mark);
                s.Since = 0;
                s.Cool += period;
            }
        }

        private static void HeroesLob(Entity host, Position at, int flightMs, uint color, float radius, int damage,
            ConditionEffectIndex effect, int effectMs)
        {
            World w = host.Owner;
            if (w == null) return;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | color),
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f
            }, null);
            Entity thrower = host;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) => RuinsPulse.Blast(world, thrower, at, radius, damage, effect, effectMs)));
        }

        private class HeroesBombs : Behavior
        {
            private readonly int count, flightMs, period, damage, effectMs;
            private readonly double minR, maxR, firstR, sight;
            private readonly bool ring;
            private readonly float radius;
            private readonly ConditionEffectIndex effect;

            private sealed class BombState { public int Cool; public bool Thrown; }

            public HeroesBombs(int count, double minR, double maxR, bool ring, int flightMs, int period, double radius, int damage,
                ConditionEffectIndex effect, int effectMs, double sight = 20, double firstR = -1)
            {
                this.count = count;
                this.minR = minR;
                this.maxR = maxR;
                this.ring = ring;
                this.flightMs = flightMs;
                this.period = period;
                this.radius = (float) radius;
                this.damage = damage;
                this.effect = effect;
                this.effectMs = effectMs;
                this.sight = sight;
                this.firstR = firstR;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new BombState();
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as BombState;
                if (s == null || host.Owner == null) return;
                s.Cool -= time.thisTickTimes;
                if (s.Cool > 0) return;
                if (host.GetNearestEntity(sight, null) == null)
                {
                    s.Cool = 0;
                    return;
                }
                for (int i = 0; i < count; i++)
                {
                    double a = ring ? i * 2 * Math.PI / count : Random.NextDouble() * 2 * Math.PI;
                    double r = ring ? (!s.Thrown && firstR > 0 ? firstR : maxR) : minR + Random.NextDouble() * (maxR - minR);
                    var at = new Position { X = host.X + (float) (r * Math.Cos(a)), Y = host.Y + (float) (r * Math.Sin(a)) };
                    HeroesLob(host, at, flightMs, 0xff0000, radius, damage, effect, effectMs);
                }
                s.Thrown = true;
                s.Cool += period;
            }
        }

        private class HeroesRootThrow : Behavior
        {
            private readonly double range;
            private readonly int period;
            private readonly ushort big, small;

            public HeroesRootThrow(double range, int period)
            {
                this.range = range;
                this.period = period;
                big = InitGameData.IdToObjectType["Elder Ent Ancient Explosion 1"];
                small = InitGameData.IdToObjectType["Elder Ent Ancient Explosion 2"];
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = 0;
            }

            private static void Place(World world, ushort kind, Position at)
            {
                Entity e = Entity.Resolve(world.Manager, kind);
                e.Move(at.X, at.Y);
                world.EnterWorld(e);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int cool = (int) state - time.thisTickTimes;
                if (cool > 0)
                {
                    state = cool;
                    return;
                }
                Entity player = host.GetNearestEntity(range, null);
                World w = host.Owner;
                if (player == null || w == null)
                {
                    state = 0;
                    return;
                }
                var at = new Position { X = player.X, Y = player.Y };
                w.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(0xffffc600),
                    TargetId = host.Id,
                    PosA = at,
                    PosB = new Position { X = host.X, Y = host.Y },
                    Duration = 1.2f
                }, null);
                Entity thrower = host;
                ushort bigKind = big, smallKind = small;
                w.Timers.Add(new WorldTimer(1200, (world, t) => Place(world, bigKind, at)));
                w.Timers.Add(new WorldTimer(2000, (world, t) =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        double a = i * Math.PI / 3;
                        Place(world, smallKind, new Position { X = at.X + (float) (1.7 * Math.Cos(a)), Y = at.Y + (float) (1.7 * Math.Sin(a)) });
                    }
                }));
                w.Timers.Add(new WorldTimer(2200, (world, t) => RuinsPulse.Blast(world, thrower, at, 1, 80, ConditionEffectIndex.Bleeding, 3000)));
                w.Timers.Add(new WorldTimer(2600, (world, t) =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        double a = i * Math.PI / 3;
                        RuinsPulse.Blast(world, thrower, new Position { X = at.X + (float) (1.7 * Math.Cos(a)), Y = at.Y + (float) (1.7 * Math.Sin(a)) },
                            1, 40, ConditionEffectIndex.Bleeding, 3000);
                    }
                }));
                state = cool + period;
            }
        }

        private class HeroesPlace : Behavior
        {
            private readonly ushort[] kinds;
            private readonly double r;
            private readonly double[] angles;

            public HeroesPlace(string[] kinds, double r, params double[] angles)
            {
                this.kinds = new ushort[kinds.Length];
                for (int i = 0; i < kinds.Length; i++) this.kinds[i] = InitGameData.IdToObjectType[kinds[i]];
                this.r = r;
                this.angles = angles;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                if (host.Owner == null) return;
                for (int i = 0; i < angles.Length; i++)
                {
                    double a = angles[i] * Math.PI / 180;
                    Entity e = Entity.Resolve(host.Manager, kinds[Math.Min(i, kinds.Length - 1)]);
                    e.Move((float) (host.X + r * Math.Cos(a)), (float) (host.Y + r * Math.Sin(a)));
                    host.Owner.EnterWorld(e);
                }
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
            }
        }

        private class HeroesRefill : Behavior
        {
            private readonly ushort kind;
            private readonly int count, period, max;
            private readonly double radius;

            private sealed class RefillState { public int Cool, Made; }

            public HeroesRefill(string kind, int count, double radius, int period, int max)
            {
                this.kind = InitGameData.IdToObjectType[kind];
                this.count = count;
                this.radius = radius;
                this.period = period;
                this.max = max;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = host.StateStorage.ContainsKey("HeroesRefill") ? host.StateStorage["HeroesRefill"] : new RefillState { Cool = period };
                host.StateStorage["HeroesRefill"] = state;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as RefillState;
                if (s == null || host.Owner == null || s.Made >= max) return;
                s.Cool -= time.thisTickTimes;
                if (s.Cool > 0) return;
                s.Cool += period;
                int live = 0;
                foreach (Entity e in host.GetNearestEntities(radius, kind)) live++;
                if (live >= count) return;
                Entity c = Entity.Resolve(host.Manager, kind);
                c.Move(host.X, host.Y);
                host.Owner.EnterWorld(c);
                s.Made++;
            }
        }

        private static State HeroesProtocol(string name, string line, params IStateChildren[] attacks)
        {
            var parts = new List<IStateChildren>
            {
                new Taunt(line),
                new Order(15, "Artificial Sprite Satellite", "Sat " + name),
                new HpLessOnceTransition(0.5, "Protocol pick 2")
            };
            parts.AddRange(attacks);
            parts.Add(new State(name + " shield",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new TimedTransition(1000, name + " open")
                ));
            parts.Add(new State(name + " open"));
            return new State(name, parts.ToArray());
        }

        private static State HeroesSatellitePart(string name, double speed, double radius, IStateChildren attack)
        {
            return new State("Sat " + name,
                new Prioritize(new Orbit(speed, radius, 20, "Artificial Sprite God", 0, 0, reverse: true), new Wander(0.2)),
                attack,
                new EntityNotExistsTransition("Artificial Sprite God", 30, "Sat gone")
                );
        }

        private static State HeroesBlossomPattern(string name, params IStateChildren[] attacks)
        {
            var parts = new List<IStateChildren>(attacks)
            {
                new TimedTransition(10050, "Blossom pick"),
                new HpLessTransition(0.2, "Withering"),
                new State(name + " shield",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2000, name + " open")
                    ),
                new State(name + " open")
            };
            return new State(name, parts.ToArray());
        }

        private static ShootTurning CelestialBolts(int id, double branch)
        {
            return new ShootTurning(18, 5, 10, id, startAngle: branch, turn: 20, coolDown: 1200);
        }

        private static State HeroesBloom()
        {
            return new State(
                new TimedEffect(ConditionEffectIndex.Invincible, 2000),
                new Prioritize(new Orbit(0.77, 10, 25, "Alluring Blossom", 0, 0, reverse: true), new Wander(0.2)),
                new Shoot(25, 1, 0, 0, fixedAngle: 90, coolDown: 400),
                new EntityNotExistsTransition("Alluring Blossom", 40, "Bloom gone"),
                new State("Bloom",
                    new Heal(0, "Self", coolDown: 999999),
                    new ShootToward("Alluring Blossom", 25, 1, coolDown: new Cooldown(1300, 300)),
                    new ShootToward("Alluring Blossom", 25, 2, coolDown: new Cooldown(1300, 300)),
                    new HpLessTransition(2.0 / 7000, "Wilted")
                    ),
                new State("Wilted",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(20060, "Bloom")
                    ),
                new State("Bloom gone", new Suicide())
                );
        }

        private class GrizzlyZaps : HeroesShooter, IShootsProjectiles
        {
            private readonly int[] ids;
            private readonly double[] offsets;
            private readonly double range;
            private readonly int period, offset;

            public GrizzlyZaps(int[] ids, double[] offsets, double range, int period, int offset = 0)
            {
                this.ids = ids;
                this.offsets = offsets;
                this.range = range;
                this.period = period;
                this.offset = offset;
            }

            public IEnumerable<int> ProjectileIds { get { return ids; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = offset;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int cool = (int) state - time.thisTickTimes;
                if (cool <= 0 && host.Owner != null)
                {
                    Entity player = host.GetNearestEntity(range, null);
                    if (player == null || host.HasConditionEffect(ConditionEffects.Stunned)) cool = 0;
                    else
                    {
                        double aim = Math.Atan2(player.Y - host.Y, player.X - host.X);
                        for (int i = 0; i < ids.Length; i++)
                        {
                            ProjectileDesc desc = host.ObjectDesc.ProjectileById(ids[i]);
                            if (desc == null) continue;
                            double a = aim + offsets[i] * Math.PI / 180;
                            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
                            for (int line = -1; line <= 1; line++)
                                DazedVolley.Send(host, desc, dmg, time, new Position
                                {
                                    X = host.X + (float) (0.35 * line * -Math.Sin(a)), Y = host.Y + (float) (0.35 * line * Math.Cos(a))
                                }, a, 0, 1);
                        }
                        cool += period;
                    }
                }
                state = cool;
            }
        }

        private class GrizzlyBoulders : Behavior
        {
            private readonly int flightMs, effectMs;
            private readonly float radius;
            private readonly ConditionEffectIndex effect;

            public GrizzlyBoulders(int flightMs, double radius, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0)
            {
                this.flightMs = flightMs;
                this.radius = (float) radius;
                this.effect = effect;
                this.effectMs = effectMs;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = 0;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int cool = (int) state - time.thisTickTimes;
                World w = host.Owner;
                if (cool <= 0 && w != null)
                {
                    cool += 1400;
                    var far = new List<Entity>();
                    foreach (Entity p in host.GetNearestEntities(16, null))
                        if (p.Dist(host) >= 8) far.Add(p);
                    if (far.Count > 0 && !host.HasConditionEffect(ConditionEffects.Stunned))
                    {
                        Entity target = far[Random.Next(far.Count)];
                        var at = new Position { X = target.X, Y = target.Y };
                        w.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Throw, Color = new ARGB(0xff005e3d), TargetId = host.Id,
                            PosA = at, PosB = new Position { X = host.X, Y = host.Y }, Duration = flightMs / 1000f
                        }, null);
                        Entity thrower = host;
                        int ms = effectMs;
                        ConditionEffectIndex eff = effect;
                        float r = radius;
                        w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
                        {
                            world.BroadcastPacket(new AOEPacket
                            {
                                Position = at, Radius = r, Damage = 80, Effects = eff, EffectDuration = ms / 1000f,
                                OriginType = thrower.ObjectType, ArmorPierce = true
                            }, null);
                            world.FoesAOE(at, r, p =>
                            {
                                p.Damage(80, thrower, true);
                                if (ms > 0) (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = eff, DurationMS = ms });
                            });
                        }));
                    }
                }
                state = cool;
            }
        }

        private _ RealmHeroesMega2Bosses = () => Behav()
            .Init("Maiden of the Sea",
                new State(
                    new State("Ashore",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(8, "Song")
                        ),
                    new State("Song",
                        new Taunt("Ahem, Do Re Mi..."),
                        new Shoot(10.5, 1, 0, 1, coolDown: 800),
                        new Shoot(10.5, 2, 10, 1, coolDown: 500),
                        new ShootTurning(11, 2, 180, 2, startAngle: 292, turn: 22, coolDown: 800),
                        new ShootTurning(11, 2, 7, 2, startAngle: 29.5, turn: 22, coolDown: 800, coolDownOffset: 400),
                        new ShootTurning(11, 2, 7, 2, startAngle: 209.5, turn: 22, coolDown: 800, coolDownOffset: 400),
                        new HpLessTransition(0.85, "Manatee"),
                        new State("Song shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2200, "Song open")
                            ),
                        new State("Song open")
                        ),
                    new State("Manatee",
                        new Taunt("Wow! Are you a new species of manatee?", "What a unique sea animal you are!"),
                        new Prioritize(new Follow(0.32, 10, 3), new Swirl(0.23, 0.64, targeted: false)),
                        new Shoot(12, 2, 15, 0, coolDown: 600),
                        new Shoot(12, 2, 15, 0, angleOffset: 180, coolDown: 600),
                        new Shoot(12, 2, 15, 0, coolDown: 1400),
                        new Shoot(12, 2, 15, 0, angleOffset: 180, coolDown: 1400),
                        new Shoot(12, 3, 15, 0, coolDown: 1000),
                        new Shoot(12, 3, 15, 0, angleOffset: 180, coolDown: 1000),
                        new Shoot(12, 1, 0, 0, coolDown: 2000),
                        new Shoot(12, 1, 0, 0, angleOffset: 180, coolDown: 2000),
                        new Shoot(12, 1, 0, 0, coolDown: 2000, coolDownOffset: 400),
                        new Shoot(12, 1, 0, 0, angleOffset: 180, coolDown: 2000, coolDownOffset: 400),
                        new HpLessTransition(0.5, "Dive"),
                        new State("Manatee shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Manatee open")
                            ),
                        new State("Manatee open")
                        ),
                    new State("Dive",
                        new SetStyle("Dive"),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Follow(0.64, 10, 0.5),
                        new Shoot(10, 1, 0, 3, angleOffset: 180, coolDown: 200),
                        new TimedTransition(3000, "Surfaced")
                        ),
                    new State("Surfaced",
                        new SetStyle("Surfaced"),
                        new HeroesBurst(new[] { 1 }, 9, 40, period: 1000),
                        new Shoot(12, 5, 7, 0, coolDown: 1000, coolDownOffset: 800),
                        new HpLessTransition(0.25, "Drying"),
                        new TimedTransition(3200, "Dive")
                        ),
                    new State("Drying",
                        new Taunt("I'm drying out... I must return to the sea at once."),
                        new ConditionalEffect(ConditionEffectIndex.Weak, true),
                        new StayBack(0.14, 20),
                        new Shoot(12, 5, 7, 0, coolDown: 1600, coolDownOffset: 800),
                        new TimedTransition(15000, "Returned"),
                        new State("Drying shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Drying open")
                            ),
                        new State("Drying open")
                        ),
                    new State("Returned", new Suicide())
                    )
            )

            .Init("Organ Harvester",
                new State(
                    new SpawnOnDeath("Puppet Encore Portal", 0.5),
                    new State("Waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(8, "Harvest")
                        ),
                    new State("Harvest",
                        new Taunt("A fresh batch of organs has arrived!", "Come to donate your organs?", "Fresh meat ripe for the taking!"),
                        new ShootTurning(15, 5, 72, 8, startAngle: 0, turn: 17, coolDown: 400),
                        new Shoot(8, 2, 21, 7, coolDown: 800),
                        new HpLessTransition(0.65, "Snatch"),
                        new State("Harvest shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Harvest open")
                            ),
                        new State("Harvest open")
                        ),
                    new State("Snatch",
                        new Taunt("I'll snatch that heart right out of your body!", "I'll snatch those intestines right out of your body!",
                            "I'll snatch that liver right out of your body!"),
                        new Prioritize(new Follow(0.14, 12, 2), new Wander(0.1)),
                        new ShootTurning(9, 6, 60, 9, randomEach: true, coolDown: 400),
                        new HeroesBurst(new[] { 0, 1, 2, 3, 4, 5 }, 1, 0, period: 1200, range: 9, aimed: true),
                        new HpLessTransition(0.22, "Spoiling"),
                        new State("Snatch shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Snatch open")
                            ),
                        new State("Snatch open")
                        ),
                    new State("Spoiling",
                        new Taunt("No! The meat is already spoiling..."),
                        new ChangeSize(3, 180),
                        new Prioritize(new Follow(0.41, 12, 2), new Wander(0.1)),
                        new Shoot(10, 3, 21, 7, coolDown: 800),
                        new Shoot(10, 3, 21, 7, angleOffset: 120, coolDown: 800),
                        new Shoot(10, 3, 21, 7, angleOffset: 240, coolDown: 800),
                        new Shoot(10, 2, 21, 7, coolDown: 800, coolDownOffset: 400),
                        new Shoot(10, 2, 21, 7, angleOffset: 120, coolDown: 800, coolDownOffset: 400),
                        new Shoot(10, 2, 21, 7, angleOffset: 240, coolDown: 800, coolDownOffset: 400),
                        new HeroesBurst(new[] { 0, 1, 2, 3, 4, 5 }, 1, 0, period: 1410, range: 20),
                        new State("Spoiling shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Spoiling open")
                            ),
                        new State("Spoiling open")
                        )
                    )
            )

            .Init("Artificial Sprite God",
                new State(
                    new SpawnOnDeath("Mad Lab Portal", 0.83),
                    new State("Alive",
                        OneHp(18500),
                        new State("Dormant",
                            new HeroesCompany("Artificial Sprite Child", 3, 1, 3),
                            new DamageTakenTransition(0.0001, "Calibrating")
                            ),
                        new State("Awake",
                            new HeroesRefill("Artificial Sprite Child", 3, 10, 2000, 3),
                            new State("Calibrating",
                                new Taunt("Calibrating protocols..."),
                                new HeroesCompany("Artificial Sprite Satellite", 2, 0.5, 0.5),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new Heal(0, "Self", coolDown: 2000),
                                new PickUnusedTransition(2000, "Sprite God protocol", "Laser", "Beam", "Star")
                                ),
                            new State("Protocol pick 2",
                                new PickUnusedTransition(0, "Sprite God protocol", "Laser", "Beam", "Star")
                                ),
                            HeroesProtocol("Laser", "Protocol: Laser.",
                                new HeroesLaser(10, 0, 1, 1410, "Artificial Sprite God Target")),
                            HeroesProtocol("Star", "Protocol: Star.",
                                new HeroesBurst(new[] { 3 }, 4, 90, volleys: 0, gapMs: 400, turn: 19, offset: 200, range: 15)),
                            HeroesProtocol("Beam", "Protocol: Beam.",
                                new Shoot(12, 4, 15, 2, fixedAngle: 322.5, coolDown: 1600, coolDownOffset: 400),
                                new Shoot(12, 4, 15, 2, fixedAngle: 202.5, coolDown: 1600, coolDownOffset: 400),
                                new Shoot(12, 4, 15, 2, fixedAngle: 82.5, coolDown: 1600, coolDownOffset: 400),
                                new Shoot(12, 4, 15, 2, fixedAngle: 22.5, coolDown: 1600, coolDownOffset: 1200),
                                new Shoot(12, 4, 15, 2, fixedAngle: 262.5, coolDown: 1600, coolDownOffset: 1200),
                                new Shoot(12, 4, 15, 2, fixedAngle: 142.5, coolDown: 1600, coolDownOffset: 1200))
                            )
                        ),
                    new State("Dying",
                        new Taunt("Protocol: Death."),
                        new Order(15, "Artificial Sprite Satellite", "Sat death"),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new HeroesBurst(new[] { 2 }, 9, 40, offset: 1400, period: 999999, range: 30, fixedDeg: 0),
                        new State("Fading", new TimedTransition(1600, "Dead")),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init("Artificial Sprite Satellite",
                new State(
                    new State("Sat wait",
                        new EntityNotExistsTransition("Artificial Sprite God", 30, "Sat gone")
                        ),
                    HeroesSatellitePart("Laser", 0.41, 1.8, new ShootToward("Artificial Sprite God", 12, 0, coolDown: 200, coolDownOffset: 1200)),
                    HeroesSatellitePart("Star", 0.96, 8.8,
                        new HeroesBurst(new[] { 1 }, 4, 90, volleys: 0, gapMs: 600, offset: 1200, range: 20)),
                    HeroesSatellitePart("Beam", 0.55, 6.0, new Shoot(20, 1, 0, 2, fixedAngle: 90, coolDown: 400, coolDownOffset: 1200)),
                    new State("Sat death",
                        new Flash(0xFF0800, 0.2, 3),
                        new HeroesBurst(new[] { 0 }, 9, 40, offset: 600, period: 999999, range: 30, fixedDeg: 0),
                        new TimedTransition(800, "Sat gone")
                        ),
                    new State("Sat gone", new Suicide())
                    )
            )
            .Init("Artificial Sprite Child",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.11, 3, true), new Wander(0.11))
                    )
            )
            .Init("Artificial Sprite God Target",
                new State(new Decay(1000))
            )

            .Init("Elder Ent Ancient",
                new State(
                    new TransformOnDeath("Elder Ent Ancient Inactive"),
                    new State("Slumber",
                        new SetStyle("Sleeping"),
                        new DamageTakenTransition(0.0001, "Ent wake")
                        ),
                    new State("Ent wake",
                        new Taunt("Who awakens me from my deep slumber?"),
                        new SetStyle("Awake"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Heal(0, "Self", coolDown: 2000),
                        new TimedTransition(2200, "Acorns")
                        ),
                    new State("Acorns",
                        new ShootTurning(12, 3, 120, 0, startAngle: 179.3, turn: 37, coolDown: 200),
                        new HeroesRootThrow(9, 1000),
                        new HpLessTransition(0.7, "Saplings"),
                        new State("Acorns shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1000, "Acorns open")
                            ),
                        new State("Acorns open")
                        ),
                    new State("Saplings",
                        new Taunt("You short lives are but a speck of dust in the grander scheme."),
                        new HeroesPlace(new[] { "Elder Ent" }, 4.75, 270, 150, 30),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Shoot(9, 3, 20, 2, coolDown: 800, coolDownOffset: 600),
                        new HeroesRootThrow(9, 1000),
                        new HpLessTransition(0.35, "Hatchets"),
                        new State("Saplings shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1000, "Saplings open")
                            ),
                        new State("Saplings open")
                        ),
                    new State("Hatchets",
                        new Taunt("Countless have come before you, their hatchets remained buried in my trunk."),
                        new ChangeSize(4, 230),
                        new Shoot(9, 5, 22.5, 2, coolDown: 800, coolDownOffset: 600),
                        new Shoot(9, 5, 22.5, 2, angleOffset: 180, coolDown: 800, coolDownOffset: 600),
                        new HeroesBurst(new[] { 1 }, 2, 0, period: 2410, range: 15),
                        new State("Hatchets shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1000, "Hatchets open")
                            ),
                        new State("Hatchets open")
                        )
                    )
            )
            .Init("Elder Ent Ancient Inactive",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("Weary",
                        new Taunt("I have grown weary of your attempts. Leave, before I regain my strength."),
                        new TimedTransition(1000, "Resting")
                        ),
                    new State("Resting",
                        new NoPlayerWithinTransition(20, "Alone")
                        ),
                    new State("Alone",
                        new PlayerWithinTransition(20, "Resting"),
                        new TimedTransition(180000, "Regrown")
                        ),
                    new State("Regrown", new Transform("Elder Ent Ancient"))
                    )
            )
            .Init("Elder Ent",
                new State(
                    new TimedEffect(ConditionEffectIndex.Invulnerable, 2000),
                    new ChangeSize(4, 110),
                    new ShootTurning(15, 10, 36, 0, randomEach: true, coolDown: 1400, coolDownOffset: 1200)
                    )
            )
            .Init("Elder Ent Ancient Explosion 1",
                new State(
                    new ChangeSize(8, 100),
                    new Decay(1200)
                    )
            )
            .Init("Elder Ent Ancient Explosion 2",
                new State(
                    new ChangeSize(50, 60),
                    new Decay(800)
                    )
            )

            .Init("Alluring Blossom",
                new State(
                    new State("Dormant bloom",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(7, "Blooming")
                        ),
                    new State("Blooming",
                        new HeroesPlace(new[] { "Alluring Blossom Minion Pink", "Alluring Blossom Minion Purple", "Alluring Blossom Minion Blue",
                            "Alluring Blossom Minion Red" }, 5, 30, 125, 210, 300),
                        new TimedTransition(1240, "Blossom pick")
                        ),
                    new State("Blossom pick",
                        new RandomTransition(0, "Petals A", "Berries B", "Bombs C", "Bolts D")
                        ),
                    HeroesBlossomPattern("Petals A",
                        new HeroesBurst(new[] { 3 }, 12, 30, volleys: 4, gapMs: 200, turn: 15, period: 2400),
                        new HeroesBurst(new[] { 1 }, 3, 25, period: 2400, offset: 1600, groups: new[] { 0.0, 120, 240 })),
                    HeroesBlossomPattern("Berries B",
                        new HeroesBurst(new[] { 0 }, 5, 72, volleys: 0, gapMs: 400, turn: 5),
                        new HeroesBurst(new[] { 1 }, 3, 25, period: 800, groups: new[] { 0.0, 120, 240 })),
                    HeroesBlossomPattern("Bombs C",
                        new HeroesBurst(new[] { 2 }, 10, 36, volleys: 0, gapMs: 400, turn: 7),
                        new HeroesBombs(6, 4, 13, false, 2000, 1000, 1.5, 80, ConditionEffectIndex.Exposed, 4000)),
                    HeroesBlossomPattern("Bolts D",
                        new HeroesBurst(new[] { 4, 5, 6 }, 4, 90, period: 800),
                        new HeroesBombs(6, 10, 10, true, 1600, 3000, 1.5, 80, ConditionEffectIndex.Exposed, 4000, firstR: 6.5)),
                    new State("Withering",
                        new HeroesBurst(new[] { 0 }, 4, 90, volleys: 0, gapMs: 400, turn: -9),
                        new HeroesBurst(new[] { 4, 5, 6 }, 5, 72, period: 1000),
                        new State("Withering shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(5000, "Withering open")
                            ),
                        new State("Withering open")
                        )
                    )
            )
            .Init("Alluring Blossom Minion Pink", HeroesBloom())
            .Init("Alluring Blossom Minion Purple", HeroesBloom())
            .Init("Alluring Blossom Minion Blue", HeroesBloom())
            .Init("Alluring Blossom Minion Red", HeroesBloom())

            .Init("Hornet's Nest",
                new State(
                    new State("Between",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new RandomTransition(800, "Spiral", "Gaps", "Stingers")
                        ),
                    new State("Spiral",
                        new ShootTurning(15, 4, 90, 0, turn: 15, coolDown: 800),
                        new TimedTransition(6400, "Between")
                        ),
                    new State("Gaps",
                        new ShootTurning(15, 5, 30, 0, startAngle: 0, turn: -12, coolDown: 1200),
                        new ShootTurning(15, 5, 30, 0, startAngle: 180, turn: -12, coolDown: 1200),
                        new TimedTransition(6000, "Between")
                        ),
                    new State("Stingers",
                        new ShootTurning(15, 5, 12, 1, startAngle: 90, coolDown: 2400),
                        new ShootTurning(15, 5, 12, 1, startAngle: -90, coolDown: 2400),
                        new ShootTurning(15, 5, 12, 1, startAngle: 0, coolDown: 2400, coolDownOffset: 1200),
                        new ShootTurning(15, 5, 12, 1, startAngle: 180, coolDown: 2400, coolDownOffset: 1200),
                        new TimedTransition(7200, "Between")
                        )
                    )
            )
            .Init("Angry Hornet",
                new State(
                    new State("Circle",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Prioritize(new Orbit(0.45, 4, 20, "Hornet's Nest", 0, 0, reverse: true), new Wander(0.2)),
                        new Shoot(7, 1, projectileIndex: 0, coolDown: 1200),
                        new Shoot(7, 1, projectileIndex: 1, coolDown: 1200),
                        new Shoot(7, 1, projectileIndex: 2, coolDown: 1200),
                        new HpLessTransition(0.3, "Roused"),
                        new EntityNotExistsTransition("Hornet's Nest", 25, "Roused")
                        ),
                    new State("Roused",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1000, "Chase")
                        ),
                    new State("Chase",
                        new Prioritize(new Follow(0.9, 15, 1), new Wander(0.3)),
                        new Shoot(6, 3, 15, 2, coolDown: 400)
                        )
                    )
            )
            .Init("Celestial Sprite",
                new State(
                    new State("Dormant",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new AnyHitTransition("Twirls")
                        ),
                    new State("Twirls",
                        new Prioritize(new StayCloseToSpawn(0.4, 10), new Follow(0.2, 15, 2)),
                        new ShootTurning(18, 5, 72, 0, turn: 24, coolDown: 1200),
                        new ShootTurning(18, 5, 72, 1, turn: 24, coolDown: 1200),
                        new ShootTurning(18, 5, 72, 2, turn: 24, coolDown: 1200),
                        new TimedTransition(6000, "Bolts")
                        ),
                    new State("Bolts",
                        CelestialBolts(3, 0), CelestialBolts(3, 120), CelestialBolts(3, 240),
                        CelestialBolts(4, 0), CelestialBolts(4, 120), CelestialBolts(4, 240),
                        new State("Still", new RandomTransition(1500, "Still 2", "Round")),
                        new State("Round", new Prioritize(new StayCloseToSpawn(0.4, 10), new Orbit(0.4, 5, 15, reverse: true)), new TimedTransition(3000, "Still 2")),
                        new State("Still 2"),
                        new TimedTransition(6000, "Twirls")
                        )
                    )
            )

            .Init("Monstrous Grizzly",
                new State(
                    new SpawnOnDeath("Ice Citadel Portal", PortalHero),
                    new State("Sleeping",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(10, "Spreads")
                        ),
                    new State("Awake",
                        new HpLessTransition(0.22, "Rage"),
                        new State("Spreads",
                            new Prioritize(new StayCloseToSpawn(0.6, 22, true), new Follow(0.6, 15, 1)),
                            new Shoot(12, 3, 23, 2, coolDown: 1200),
                            new Shoot(12, 4, 23, 2, coolDown: 1200, coolDownOffset: 600),
                            new GrizzlyZaps(new[] { 0, 1 }, new[] { -70.0, 70.0 }, 9, 600, 1000),
                            new GrizzlyBoulders(1000, 3.5),
                            new TimedTransition(8040, "Boomerangs"),
                            new State("Spreads armored",
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new TimedTransition(4020, "Spreads open")
                                ),
                            new State("Spreads open")
                            ),
                        new State("Boomerangs",
                            new Prioritize(new StayCloseToSpawn(0.9, 22, true), new Follow(0.9, 15, 1)),
                            new HeroesBurst(new[] { 3 }, 4, 90, period: 1200, range: 12),
                            new HeroesBurst(new[] { 2 }, 6, 60, period: 1200, offset: 600, range: 12),
                            new TimedTransition(8040, "Slashes"),
                            new State("Boomerangs armored",
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new TimedTransition(4020, "Boomerangs open")
                                ),
                            new State("Boomerangs open")
                            ),
                        new State("Slashes",
                            new Prioritize(new StayCloseToSpawn(0.45, 22, true), new Follow(0.45, 15, 1)),
                            new Shoot(12, 8, 35, 2, angleOffset: 180, coolDown: 800),
                            new Shoot(12, 9, 35, 2, angleOffset: 180, coolDown: 800, coolDownOffset: 400),
                            new GrizzlyZaps(new[] { 1 }, new[] { 35.0 }, 9, 800),
                            new GrizzlyZaps(new[] { 0 }, new[] { -35.0 }, 9, 800, 400),
                            new GrizzlyBoulders(800, 3.0, ConditionEffectIndex.Dazed, 2500),
                            new TimedTransition(8040, "Spreads"),
                            new State("Slashes armored",
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new TimedTransition(4020, "Slashes open")
                                ),
                            new State("Slashes open")
                            )
                        ),
                    new State("Rage",
                        new Flash(0xFF0000, 0.6, 999999),
                        new Prioritize(new StayCloseToSpawn(0.41, 22, true), new Follow(0.41, 15, 1)),
                        new HeroesBurst(new[] { 3 }, 6, 60, volleys: 10, gapMs: 400, turn: 25, period: 4000, range: 12),
                        new HeroesBurst(new[] { 2 }, 3, 12, period: 800, offset: 200, range: 12, groups: new[] { 0.0, 90, 180, 270 }, aimed: true),
                        new GrizzlyZaps(new[] { 0, 1 }, new[] { -35.0, 35.0 }, 9, 600),
                        new GrizzlyBoulders(800, 3.0, ConditionEffectIndex.Dazed, 2500),
                        new State("Rage shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3000, "Rage open")
                            ),
                        new State("Rage open")
                        )
                    ),
                new Threshold(0.0001,
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.002),
                    new ItemLoot("Potion of Mana", 0.1),
                    new ItemLoot("Potion of Defense", 0.05),
                    new ItemLoot("Potion of Wisdom", 0.05),
                    new ItemLoot("Runes of Knowledge", 0.0005))
            );
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
