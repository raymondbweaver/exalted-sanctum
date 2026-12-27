using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] GauntletJoin(params object[] parts)
        {
            var o = new List<IStateChildren>();
            foreach (object p in parts)
            {
                var one = p as IStateChildren;
                if (one != null) o.Add(one);
                else o.AddRange((IEnumerable<IStateChildren>) p);
            }
            return o.ToArray();
        }

        private static IEnumerable<IStateChildren> GauntletRing(string child, double radius, int count, double startDeg)
        {
            for (int i = 0; i < count; i++)
            {
                double a = (startDeg + 360.0 * i / count) * Math.PI / 180;
                yield return new SpawnAt(child, radius * Math.Cos(a), radius * Math.Sin(a));
            }
        }

        private const string GauntletController = "New GC Encounter Gauntlet Controller", GauntletBoss = "New GC Enc Boss",
            GauntletDrill = "GC Encounter Drill", GauntletCrystal = "GC Encounter Crystal", GauntletMorel = "GC Death Morel";
        private const int GauntletEruptMs = 1500;
        private const double GauntletRingTiles = 6;

        private static readonly string[] GauntletMushrooms =
        {
            "GC Mushroom Slammer Melee E", "GC Mushroom Slammer Mage E", "GC Mushroom Slammer Leader E",
            "GC Mushroom Circler Melee E", "GC Mushroom Circler Mage E", "GC Mushroom Circler Leader E",
            "GC Mushroom Passive Melee E", "GC Mushroom Passive Mage E", "GC Mushroom Passive Leader E",
            "GC Mushroom Coward Melee E", "GC Mushroom Coward Mage E", "GC Mushroom Coward Leader E",
            "GC Mushroom Charger Melee E", "GC Mushroom Charger Mage E", "GC Mushroom Charger Leader E",
            "GC Mushroom Spiral Melee E", "GC Mushroom Spiral Mage E", "GC Mushroom Spiral Leader E"
        };

        private class GauntletWave : Behavior
        {
            private static readonly string[] Families = { "Slammer", "Circler", "Passive", "Coward", "Charger", "Spiral" };
            private static readonly string[] Roles = { "Melee", "Mage", "Leader" };
            private static readonly int[][] Counts = { new[] { 3, 0, 0 }, new[] { 0, 3, 0 }, new[] { 2, 2, 0 }, new[] { 1, 1, 1 } };

            private readonly int wave;

            public GauntletWave(int wave)
            {
                this.wave = wave;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                int a = Random.Next(Families.Length), b = (a + 1 + Random.Next(Families.Length - 1)) % Families.Length;
                var kinds = new List<string>();
                foreach (int f in new[] { a, b })
                    for (int r = 0; r < Roles.Length; r++)
                        for (int n = 0; n < Counts[wave - 1][r]; n++)
                            kinds.Add("GC Mushroom " + Families[f] + " " + Roles[r] + " E");
                var maker = host as Enemy;
                World world = host.Owner;
                double start = Random.NextDouble() * 2 * Math.PI;
                for (int i = 0; i < kinds.Count; i++)
                {
                    double ang = start + 2 * Math.PI * i / kinds.Count;
                    float x = host.X + (float) (GauntletRingTiles * Math.Cos(ang)), y = host.Y + (float) (GauntletRingTiles * Math.Sin(ang));
                    if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height || !world.IsPassable((int) x, (int) y))
                    {
                        x = host.X;
                        y = host.Y;
                    }
                    Place(world, "GC Encounter Enemy Generator Wave " + wave, x, y, maker);
                    string kind = kinds[i];
                    world.Timers.Add(new WorldTimer(GauntletEruptMs, (w, t) => Place(w, kind, x, y, maker)));
                }
            }

            private static void Place(World world, string kind, float x, float y, Enemy maker)
            {
                if (world == null) return;
                Entity e = Entity.Resolve(world.Manager, kind);
                e.Move(x, y);
                var child = e as Enemy;
                if (child != null && maker != null)
                {
                    child.Terrain = maker.Terrain;
                    child.Home = new Position { X = x, Y = y };
                }
                world.EnterWorld(e);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
            }
        }

        private class GauntletBlast : Behavior
        {
            private readonly float radius;
            private readonly int damage, flightMs, coolDownOffset;
            private readonly bool self;
            private readonly double side, range;
            private readonly Cooldown coolDown;

            public GauntletBlast(double radius, int damage, bool self, double side = 0, double range = 8, int flightMs = 1000,
                Cooldown coolDown = new Cooldown(), int coolDownOffset = 0)
            {
                this.radius = (float) radius;
                this.damage = damage;
                this.self = self;
                this.side = side;
                this.range = range;
                this.flightMs = flightMs;
                this.coolDown = coolDown.Normalize();
                this.coolDownOffset = coolDownOffset;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = Cooldown.OnEntry(coolDownOffset, time);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var cool = (int) state;
                if (Cooldown.Elapse(ref cool, time))
                {
                    if (!host.HasConditionEffect(ConditionEffects.Stunned)) Fire(host);
                    cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
                }
                state = cool;
            }

            private void Fire(Entity host)
            {
                if (self)
                {
                    Blast(host.Owner, host, new Position { X = host.X, Y = host.Y });
                    return;
                }
                Entity player = host.GetNearestEntity(range, null);
                if (player == null) return;
                float dx = player.X - host.X, dy = player.Y - host.Y;
                float d = Math.Max(0.01f, (float) Math.Sqrt(dx * dx + dy * dy));
                var at = new Position { X = player.X - dy / d * (float) side, Y = player.Y + dx / d * (float) side };
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(0xffff0000),
                    TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y },
                    PosA = at,
                    Duration = flightMs / 1000f
                }, null);
                host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) => Blast(w, host, at)));
            }

            private void Blast(World w, Entity host, Position at)
            {
                if (w == null) return;
                var look = SanctuaryBlast.LookOf(w, host.ObjectType);
                w.BroadcastPacket(new AOEPacket
                {
                    Position = at,
                    Radius = radius,
                    Damage = (ushort) damage,
                    OriginType = host.ObjectType,
                    Color = look.Item1,
                    ArmorPierce = look.Item2
                }, null);
                w.FoesAOE(at, radius, p => p.Damage(damage, host as Character, look.Item2));
            }
        }

        private class GauntletTrail : Behavior
        {
            private readonly float gap;
            private readonly ushort[] kinds;

            public GauntletTrail(double gap, params string[] kinds)
            {
                this.gap = (float) gap;
                this.kinds = new ushort[kinds.Length];
                for (int i = 0; i < kinds.Length; i++)
                    this.kinds[i] = InitGameData.IdToObjectType[kinds[i]];
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var leader = state as Entity;
                if (leader == null || leader.Owner == null)
                {
                    leader = null;
                    foreach (ushort kind in kinds)
                        foreach (Entity e in host.GetNearestEntities(8, kind))
                            if (e.Id < host.Id && (leader == null || e.Id > leader.Id)) leader = e;
                    state = leader;
                    if (leader == null) return;
                }
                float dx = leader.X - host.X, dy = leader.Y - host.Y;
                float d = (float) Math.Sqrt(dx * dx + dy * dy);
                if (d <= gap) return;
                float step = Math.Min(d - gap, 3f * time.thisTickTimes / 200f);
                host.ValidateAndMove(host.X + dx / d * step, host.Y + dy / d * step);
                host.UpdateCount++;
            }
        }

        private static Prioritize GauntletMove(params CycleBehavior[] moves)
        {
            var l = new List<CycleBehavior> { new StayCloseToSpawn(0.6, 10, true) };
            l.AddRange(moves);
            return new Prioritize(l.ToArray());
        }

        private static State GauntletShift(params IStateChildren[] more)
        {
            return new State("Shift", GauntletJoin(new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1500, "Rage"), more));
        }

        private static State GauntletWaveState(int wave, string next)
        {
            string name = "Wave " + wave;
            return new State(name,
                new Order(10, GauntletDrill, "Drill " + wave),
                new State(name + " erupting", new GauntletWave(wave), new TimedTransition(GauntletEruptMs + 1000, name + " fight")),
                new State(name + " fight", new EntitiesNotExistsTransition(40, next, GauntletMushrooms))
                );
        }

        private static State GauntletDrillStage(int stage)
        {
            string name = "Drill " + stage;
            return new State(name,
                new State(name + " a", new SetStyle("SetAlt" + (2 * stage - 1)), new TimedTransition(300, name + " b")),
                new State(name + " b", new SetStyle("SetAlt" + 2 * stage), new TimedTransition(300, name + " a"))
                );
        }

        private static State GauntletWormHead(string colour, int segments, IStateChildren[] early, IStateChildren[] late)
        {
            string body = "GC " + colour + " Worm Body E", tail = "GC " + colour + " Worm Tail E";
            var coil = new List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Invulnerable) };
            for (int i = 0; i < segments - 1; i++) coil.Add(new SpawnAt(body, 0, 0));
            coil.Add(new SpawnAt(tail, 0, 0));
            coil.Add(new TimedTransition(800, "Body"));
            var chase = new Prioritize(new StayCloseToSpawn(0.6, 12, true), new Follow(0.4, 14, 1), new Wander(0.2));
            return new State(
                new State("Coiled", coil.ToArray()),
                new State("Body", GauntletJoin(new ConditionalEffect(ConditionEffectIndex.Invulnerable), chase,
                    new EntitiesNotExistsTransition(30, "Shed", body, tail), early)),
                new State("Shed", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "Exposed")),
                new State("Exposed", GauntletJoin(new ConditionalEffect(ConditionEffectIndex.Armored),
                    new Prioritize(new StayCloseToSpawn(0.6, 12, true), new Follow(0.5, 14, 1), new Wander(0.2)), late))
                );
        }

        private static State GauntletWormSegment(string colour, params IStateChildren[] shots)
        {
            string head = "GC " + colour + " Worm E";
            return new State(
                new State("Alive", GauntletJoin(new GauntletTrail(1.0, head, "GC " + colour + " Worm Body E"),
                    new EntityNotExistsTransition(head, 40, "Gone"), shots)),
                new State("Gone", new Decay(0))
                );
        }

        private static IEnumerable<IStateChildren> GauntletFlower()
        {
            for (int id = 3; id <= 7; id++)
                yield return new ShootTurning(20, 8, 45, id, turn: 22.5, coolDown: 2400);
            yield return new ShootTurning(20, 12, 30, 0, startAngle: 15, turn: 15, coolDown: 3000, coolDownOffset: 1200);
            yield return new ShootTurning(20, 12, 30, 2, startAngle: 15, turn: 15, coolDown: 3000, coolDownOffset: 1200);
        }

        private static Shoot GauntletRed()
        {
            return new Shoot(20, 3, 12, 1, coolDown: 600);
        }

        private _ RealmEncountersGauntlet = () => Behav()
            .Init(GauntletController,
                new State(
                    new State("Asleep",
                        new SpawnAt(GauntletDrill, 1.5, 0),
                        new SpawnAt(GauntletCrystal, 3.5, 0),
                        new PlayerWithinTransition(10, "Wave 1")
                        ),
                    GauntletWaveState(1, "Wave 2"),
                    GauntletWaveState(2, "Wave 3"),
                    GauntletWaveState(3, "Wave 4"),
                    GauntletWaveState(4, "Boss"),
                    new State("Boss",
                        new Order(10, GauntletDrill, "Drill 5"),
                        new State("Emerging",
                            new Order(10, GauntletCrystal, "Gone"),
                            new SpawnAt(GauntletBoss, 3.5, 0),
                            new TimedTransition(2000, "Fighting")
                            ),
                        new State("Fighting", new EntityNotExistsTransition(GauntletBoss, 40, "Done"))
                        ),
                    new State("Done",
                        new State("Thanks", new Taunt("Thank you kindly for your protection!"), new TimedTransition(2000, "Reward")),
                        new State("Reward",
                            new Taunt("As a reward, I'll lend you my drill. It needs power to function, but there should be plenty of Energy Crystals in the cave."),
                            new TimedTransition(1000, "Left")),
                        new State("Left", new Suicide())
                        )
                    )
            )
            .Init(GauntletDrill,
                new State(
                    new State("Working",
                        new State("Idle", new SetStyle("SetAlt1")),
                        GauntletDrillStage(1), GauntletDrillStage(2), GauntletDrillStage(3), GauntletDrillStage(4), GauntletDrillStage(5),
                        new EntityNotExistsTransition(GauntletController, 20, "Gone")
                        ),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init(GauntletCrystal,
                new State(
                    new State("Standing", new EntityNotExistsTransition(GauntletController, 20, "Gone")),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("GC Encounter Enemy Generator Wave 1", new State(new Decay(GauntletEruptMs)))
            .Init("GC Encounter Enemy Generator Wave 2", new State(new Decay(GauntletEruptMs)))
            .Init("GC Encounter Enemy Generator Wave 3", new State(new Decay(GauntletEruptMs)))
            .Init("GC Encounter Enemy Generator Wave 4", new State(new Decay(GauntletEruptMs)))

            .Init(GauntletBoss,
                new State(
                    new SpawnOnDeath("GC Gigantic Cave Portal", 1),
                    new State("Rising",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(20, 140),
                        new TimedTransition(1200, "Worm")
                        ),
                    new State("Worm",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(20, 140),
                        new State("Pick", new RandomTransition(0, "Glowworm", "Leech", "Maggot")),
                        new State("Glowworm", new SpawnAt("GC Blue Worm E", 0, 3), new TimedTransition(1200, "Worm out")),
                        new State("Leech", new SpawnAt("GC Red Worm E", 0, 3), new TimedTransition(1200, "Worm out")),
                        new State("Maggot", new SpawnAt("GC Yellow Worm E", 0, 3), new TimedTransition(1200, "Worm out")),
                        new State("Worm out", new EntitiesNotExistsTransition(40, "Flower", "GC Blue Worm E", "GC Red Worm E", "GC Yellow Worm E"))
                        ),
                    new State("Fight", GauntletJoin(GauntletFlower(),
                        new State("Flower", new HpLessTransition(0.7, "Armored")),
                        new State("Armored",
                            new ConditionalEffect(ConditionEffectIndex.Armored, true),
                            GauntletRed(),
                            new HpLessTransition(0.2, "Morels")
                            ))
                        ),
                    new State("Morels",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        GauntletRed(),
                        new State("Morels rising",
                            new SpawnAt(GauntletMorel, 7, 0),
                            new SpawnAt(GauntletMorel, -7, 0),
                            new TimedTransition(1000, "Morels up")
                            ),
                        new State("Morels up", new EntityNotExistsTransition(GauntletMorel, 40, "Final"))
                        ),
                    new State("Final", GauntletJoin(GauntletFlower(), GauntletRed(),
                        new State("Final quiet", new TimedTransition(15000, "Final morels")),
                        new State("Final morels",
                            new SpawnAt(GauntletMorel, -5, 5),
                            new SpawnAt(GauntletMorel, -5, -5),
                            new SpawnAt(GauntletMorel, 7, 0),
                            new TimedTransition(1000, "Final hold")
                            ),
                        new State("Final hold", new EntityNotExistsTransition(GauntletMorel, 40, "Final quiet")))
                        )
                    )
            )
            .Init(GauntletMorel,
                new State(
                    new State("Alive",
                        new State("Up5", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt5"), new TimedTransition(300, "Up4")),
                        new State("Up4", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt4"), new TimedTransition(300, "Up3")),
                        new State("Up3", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt3"), new TimedTransition(300, "Up2")),
                        new State("Up2", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt2"), new TimedTransition(300, "Up1")),
                        new State("Up1", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt1"), new TimedTransition(300, "Rings")),
                        new State("Rings",
                            new Shoot(25, 16, 22.5, 0, fixedAngle: 0, coolDown: 1200),
                            new Shoot(30, 16, 22.5, 1, fixedAngle: 11.25, coolDown: 1200, coolDownOffset: 600)
                            ),
                        new EntityNotExistsTransition(GauntletBoss, 40, "Gone")
                        ),
                    new State("Gone", new Decay(0))
                    )
            )

            .Init("GC Blue Worm E", GauntletWormHead("Blue", 6,
                new IStateChildren[] { new Shoot(10, 5, 15, 0, coolDown: 1500) },
                new IStateChildren[] { new Shoot(10, 12, 30, 1, coolDown: 700) }))
            .Init("GC Red Worm E", GauntletWormHead("Red", 8,
                new IStateChildren[] { new Shoot(10, 1, 0, 0, coolDown: 800) },
                new IStateChildren[] { new Shoot(10, 1, 0, 1, coolDown: 300) }))
            .Init("GC Yellow Worm E", GauntletWormHead("Yellow", 4,
                new IStateChildren[] { new Shoot(10, 3, 12, 0, coolDown: 1200) },
                new IStateChildren[] { new Shoot(10, 3, 15, 1, coolDown: 800) }))
            .Init("GC Blue Worm Body E", GauntletWormSegment("Blue", new Shoot(8, 2, 180, 0, angleOffset: 90, coolDown: 1500)))
            .Init("GC Blue Worm Tail E", GauntletWormSegment("Blue", new Shoot(8, 2, 180, 0, angleOffset: 90, coolDown: 1500)))
            .Init("GC Red Worm Body E", GauntletWormSegment("Red", new Shoot(8, 1, 0, 0, coolDown: 1500)))
            .Init("GC Red Worm Tail E", GauntletWormSegment("Red", new Shoot(8, 1, 0, 0, coolDown: 1500)))
            .Init("GC Yellow Worm Body E", GauntletWormSegment("Yellow", new Shoot(8, 2, 180, 0, angleOffset: 90, coolDown: 1500)))
            .Init("GC Yellow Worm Tail E", GauntletWormSegment("Yellow", new Shoot(8, 2, 180, 0, angleOffset: 90, coolDown: 1500)))

            .Init("GC Mushroom Slammer Melee E",
                new State(
                    GauntletMove(new Follow(0.2, 10, 1), new Wander(0.1)),
                    new GauntletBlast(2.5, 100, true, coolDown: 2800),
                    new GauntletBlast(2.5, 100, true, coolDown: 2800, coolDownOffset: 400),
                    new GauntletBlast(2.5, 100, true, coolDown: 2800, coolDownOffset: 800)
                    )
            )
            .Init("GC Mushroom Slammer Mage E",
                new State(
                    GauntletMove(new Follow(0.35, 10, 4), new Wander(0.1)),
                    new GauntletBlast(2, 90, false, 0, 10, coolDown: 1500),
                    new GauntletBlast(2, 90, false, 2.5, 10, coolDown: 1500, coolDownOffset: 500),
                    new GauntletBlast(2, 90, false, -2.5, 10, coolDown: 1500, coolDownOffset: 1000)
                    )
            )
            .Init("GC Mushroom Slammer Leader E",
                new State(
                    new State("Calm",
                        GauntletMove(new Follow(0.2, 10, 2), new Wander(0.1)),
                        new ShootTurning(10, 8, 45, 1, turn: 10, coolDown: 1200),
                        new ShootTurning(10, 8, 45, 2, startAngle: 15, turn: 10, coolDown: 1200, coolDownOffset: 400),
                        new ShootTurning(10, 8, 45, 3, startAngle: 30, turn: 10, coolDown: 1200, coolDownOffset: 800),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    GauntletShift(),
                    new State("Rage",
                        GauntletMove(new Follow(0.7, 12, 1), new Wander(0.2)),
                        new State("Shotguns", new Shoot(10, 3, 15, 0, coolDown: 500, coolDownOffset: 1), new TimedTransition(1500, "Blasts")),
                        new State("Blasts",
                            new GauntletBlast(2, 120, true, coolDown: 9999),
                            new GauntletBlast(3, 120, true, coolDown: 9999, coolDownOffset: 400),
                            new GauntletBlast(4, 120, true, coolDown: 9999, coolDownOffset: 800),
                            new TimedTransition(1200, "Shotguns")
                            )
                        )
                    )
            )
            .Init("GC Mushroom Circler Melee E",
                new State(
                    new State("Spears",
                        GauntletMove(new StayBack(0.4, 5), new Follow(0.4, 10, 6)),
                        new Shoot(9, 3, 8, 0, coolDown: 800),
                        new TimedTransition(4000, "Circle")
                        ),
                    new State("Circle",
                        GauntletMove(new Swirl(1, 3, 10)),
                        new Shoot(8, 2, 10, 2, coolDown: 1000),
                        new TimedTransition(4000, "Spears")
                        )
                    )
            )
            .Init("GC Mushroom Circler Mage E",
                new State(
                    new State("Keep",
                        GauntletMove(new StayBack(0.4, 5), new Follow(0.5, 14, 8)),
                        new Shoot(12, 5, 12, 0, coolDown: 1200),
                        new TimedTransition(4000, "Ring")
                        ),
                    new State("Ring",
                        GauntletMove(new Swirl(0.2, 1.5, 10, false)),
                        new Shoot(12, 5, 72, 0, coolDown: 800),
                        new TimedTransition(4000, "Keep")
                        )
                    )
            )
            .Init("GC Mushroom Circler Leader E",
                new State(
                    new State("Calm",
                        GauntletMove(new Follow(0.35, 10, 3), new Wander(0.1)),
                        new Shoot(12, 3, 20, 1, coolDown: 3000, coolDownOffset: 1500),
                        new State("Swing left", new Shoot(12, 5, 15, 0, angleOffset: 10, coolDown: 500, coolDownOffset: 1), new TimedTransition(1000, "Swing right")),
                        new State("Swing right", new Shoot(12, 5, 15, 0, angleOffset: -10, coolDown: 500, coolDownOffset: 1), new TimedTransition(1000, "Swing left")),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    GauntletShift(),
                    new State("Rage",
                        new State("Chase",
                            GauntletMove(new Follow(0.7, 12, 1), new Wander(0.2)),
                            new Shoot(12, 3, 20, 1, coolDown: 1000),
                            new TimedTransition(3000, "Detonate")
                            ),
                        new State("Detonate",
                            new GauntletBlast(3, 120, true, coolDown: 9999),
                            new GauntletBlast(3, 120, true, coolDown: 9999, coolDownOffset: 300),
                            new GauntletBlast(3, 120, true, coolDown: 9999, coolDownOffset: 600),
                            new TimedTransition(1200, "Chase")
                            )
                        )
                    )
            )
            .Init("GC Mushroom Passive Melee E",
                new State(
                    GauntletMove(new Follow(0.25, 10, 2), new Wander(0.1)),
                    new Shoot(10, 3, 15, 0, angleOffset: 0, coolDown: 2000, coolDownOffset: 1),
                    new Shoot(10, 3, 15, 0, angleOffset: 90, coolDown: 2000, coolDownOffset: 500),
                    new Shoot(10, 3, 15, 0, angleOffset: 180, coolDown: 2000, coolDownOffset: 1000),
                    new Shoot(10, 3, 15, 0, angleOffset: 270, coolDown: 2000, coolDownOffset: 1500)
                    )
            )
            .Init("GC Mushroom Passive Mage E",
                new State(
                    GauntletMove(new Wander(0.15)),
                    new ShootVolleys(10, new[]
                    {
                        V(0, 1, 0, 25), V(1, 1, 0, 25), V(2, 1, 0, 25), V(3, 1, 0, 25), V(4, 1, 0, 25),
                        V(0, 1, 0, -25), V(1, 1, 0, -25), V(2, 1, 0, -25), V(3, 1, 0, -25), V(4, 1, 0, -25)
                    }, 1600)
                    )
            )
            .Init("GC Mushroom Passive Leader E",
                new State(
                    new State("Calm",
                        new ShootTurning(12, 3, 120, 0, turn: 12, coolDown: 300),
                        new Shoot(12, 3, 15, 1, coolDown: 3000),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    GauntletShift(),
                    new State("Rage",
                        new ShootTurning(12, 3, 120, 0, turn: 12, coolDown: 150),
                        new Shoot(12, 3, 15, 1, coolDown: 1500)
                        )
                    )
            )
            .Init("GC Mushroom Coward Melee E",
                new State(
                    new State("Approach", GauntletMove(new Follow(0.3, 10, 3), new Wander(0.1)), new TimedTransition(2500, "Burst")),
                    new State("Burst",
                        new Shoot(8, 6, 10, 0, coolDown: 9999, coolDownOffset: 100),
                        new Shoot(8, 6, 10, 1, coolDown: 9999, coolDownOffset: 350),
                        new Shoot(8, 6, 10, 2, coolDown: 9999, coolDownOffset: 600),
                        new TimedTransition(900, "Flee")
                        ),
                    new State("Flee", GauntletMove(new StayBack(0.6, 8)), new TimedTransition(2000, "Approach"))
                    )
            )
            .Init("GC Mushroom Coward Mage E",
                new State(
                    GauntletMove(new StayBack(0.25, 7), new Wander(0.1)),
                    new Shoot(14, 1, 0, 0, coolDown: 2000, coolDownOffset: 1),
                    new Shoot(14, 4, 15, 1, coolDown: 2000, coolDownOffset: 1000)
                    )
            )
            .Init("GC Mushroom Coward Leader E",
                new State(
                    new State("Calm",
                        GauntletMove(new StayBack(0.4, 7), new Wander(0.1)),
                        new State("Ring 8", new ShootTurning(14, 8, 45, 0, coolDown: 1000), new TimedTransition(1000, "Ring 12")),
                        new State("Ring 12", new ShootTurning(14, 12, 30, 0, coolDown: 1000), new TimedTransition(1000, "Ring 16")),
                        new State("Ring 16", new ShootTurning(14, 16, 22.5, 0, coolDown: 1000), new TimedTransition(1000, "Ring 12 again")),
                        new State("Ring 12 again", new ShootTurning(14, 12, 30, 0, coolDown: 1000), new TimedTransition(1000, "Ring 8")),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    GauntletShift(
                        new ShootTurning(14, 4, 90, 1, turn: 15, coolDown: 200),
                        new ShootTurning(14, 4, 90, 2, startAngle: 45, turn: 15, coolDown: 200, coolDownOffset: 100)
                        ),
                    new State("Rage",
                        GauntletMove(new StayBack(0.4, 7), new Wander(0.1)),
                        new ShootVolleys(14, new[] { V(3, 3, 20), V(4, 3, 20), V(5, 3, 20) }, 1600),
                        new ShootVolleys(14, new[] { V(3, 3, 20, 50), V(4, 3, 20, 50), V(5, 3, 20, 50), V(3, 3, 20, -50), V(4, 3, 20, -50), V(5, 3, 20, -50) }, 1600, 800)
                        )
                    )
            )
            .Init("GC Mushroom Charger Melee E",
                new State(
                    new State("Chase",
                        GauntletMove(new Follow(0.7, 12, 1), new Wander(0.2)),
                        new ShootVolleys(10, new[] { V(0, 5, 20), V(1, 5, 20), V(2, 5, 20) }, 1000),
                        new TimedTransition(4000, "Pause")
                        ),
                    new State("Pause", GauntletMove(new Wander(0.2)), new TimedTransition(2000, "Chase"))
                    )
            )
            .Init("GC Mushroom Charger Mage E",
                new State(
                    new State("Charge", GauntletMove(new Charge(1.2, 10, coolDown: 9999), new Wander(0.1)), new TimedTransition(1200, "Flash")),
                    new State("Flash", new Flash(0xffff0000, 0.2, 3), new TimedTransition(600, "Line")),
                    new State("Line", new Shoot(10, 1, 0, 0, coolDown: 150, coolDownOffset: 1), new TimedTransition(400, "Charge"))
                    )
            )
            .Init("GC Mushroom Charger Leader E",
                new State(
                    new State("Calm",
                        new State("Lunge", GauntletMove(new Charge(1.4, 10, coolDown: 9999), new Wander(0.1)), new TimedTransition(1000, "Flash")),
                        new State("Flash", new Flash(0xffff0000, 0.25, 4), new TimedTransition(1000, "Fire")),
                        new State("Fire",
                            new ShootVolleys(12, new[] { V(0, 3, 6, 25), V(0, 3, 6, -25), V(1, 3, 15) }, 9999, 1),
                            new TimedTransition(600, "Lunge")
                            ),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    GauntletShift(),
                    new State("Rage",
                        new State("Lunge fast", GauntletMove(new Charge(1.8, 10, coolDown: 9999), new Wander(0.1)), new TimedTransition(700, "Flash fast")),
                        new State("Flash fast", new Flash(0xffff0000, 0.1, 4), new TimedTransition(400, "Ring")),
                        new State("Ring",
                            new Shoot(12, 20, 18, 2, fixedAngle: 0, coolDown: 9999),
                            new ShootVolleys(12, new[] { V(0, 3, 6, 25), V(0, 3, 6, -25), V(1, 3, 15) }, 9999, 1),
                            new TimedTransition(500, "Lunge fast")
                            )
                        )
                    )
            )
            .Init("GC Mushroom Spiral Melee E",
                new State(
                    GauntletMove(new Follow(0.5, 10, 1), new Wander(0.1)),
                    new State("Chase", new TimedTransition(2000, "Spiral")),
                    new State("Spiral", new ShootTurning(10, 2, 180, 0, turn: 20, coolDown: 100), new TimedTransition(1500, "Chase"))
                    )
            )
            .Init("GC Mushroom Spiral Mage E",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.3, 2, true), new Wander(0.15)),
                    new ShootTurning(10, 3, 120, 1, turn: 12, coolDown: 300),
                    new ShootTurning(10, 3, 120, 0, startAngle: 60, turn: -24, coolDown: 900)
                    )
            )
            .Init("GC Mushroom Spiral Leader E",
                new State(
                    new ShootTurning(12, 4, 90, 1, turn: 17, coolDown: 250),
                    new State("Calm", new HpLessTransition(0.5, "Shift")),
                    new State("Shift",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ShootTurning(12, 3, 120, 3, turn: 15, coolDown: 200),
                        new ShootTurning(12, 3, 120, 4, startAngle: 40, turn: 15, coolDown: 200),
                        new ShootTurning(12, 3, 120, 5, startAngle: 80, turn: 15, coolDown: 200),
                        new TimedTransition(3000, "Rage")
                        ),
                    new State("Rage",
                        new ShootTurning(12, 3, 120, 3, turn: 15, coolDown: 600),
                        new ShootTurning(12, 3, 120, 4, startAngle: 40, turn: 15, coolDown: 600, coolDownOffset: 200),
                        new ShootTurning(12, 3, 120, 5, startAngle: 80, turn: 15, coolDown: 600, coolDownOffset: 400)
                        )
                    )
            )

            .Init("New Hermit God",
                new State(
                    new SpawnOnDeath("Ocean Trench Portal", 1),
                    new LayGroundOnDeath("New Hermit God died", 0),
                    new LayGroundOnDeath("New Hermit God drained 1", 10000),
                    new LayGroundOnDeath("New Hermit God drained 2", 12000),
                    new LayGroundOnDeath("New Hermit God drained 3", 14000),
                    new LayGroundOnDeath("New Hermit God drained 4", 16000),
                    new State("Placed", GauntletJoin(
                        new SpawnAt("New Hermit God Tentacle Spawner", 5.5, 3),
                        new SpawnAt("New Hermit God Tentacle Spawner", 5.5, -3),
                        new SpawnAt("New Hermit God Tentacle Spawner", -5.5, 3),
                        new SpawnAt("New Hermit God Tentacle Spawner", -5.5, -3),
                        new SpawnAt("New Hermit God Tentacle Spawner", 2.5, 5),
                        new SpawnAt("New Hermit God Tentacle Spawner", 2.5, -5),
                        new SpawnAt("New Hermit God Tentacle Spawner", -2.5, 5),
                        new SpawnAt("New Hermit God Tentacle Spawner", -2.5, -5),
                        new TimedTransition(5250, "Sinking"))
                        ),
                    new State("Sinking",
                        new SetAltTexture(2),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(15310, "Hidden")
                        ),
                    new State("Hidden",
                        new SetAltTexture(3),
                        new ChangeSize(-200, 0),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Reproduce("New Hermit Minion", 20, 10, coolDown: 1500, spawnRadius: 16),
                        new State("Tentacles coming", new TimedTransition(1000, "Tentacles up")),
                        new State("Tentacles up", new EntityNotExistsTransition("New Hermit God Tentacle", 30, "Rise"))
                        ),
                    new State("Rise",
                        new SetAltTexture(2),
                        new ChangeSize(65, 140),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1810, "Surfaced")
                        ),
                    new State("Surfaced", GauntletJoin(
                        new SetAltTexture(0),
                        GauntletRing("New Hermit Minion", 11.5, 8, 0),
                        new Shoot(16, 3, 10, 0, coolDown: 200),
                        new TimedTransition(12000, "Octo"))
                        ),
                    new State("Octo",
                        new Shoot(16, 8, 45, 1, fixedAngle: 0, coolDown: 800),
                        new TimedTransition(1400, "Glare")
                        ),
                    new State("Glare",
                        new SetAltTexture(1),
                        new Shoot(17, 3, 10, 3, coolDown: 500, coolDownOffset: 1),
                        new TimedTransition(2000, "Burst")
                        ),
                    new State("Burst",
                        new Shoot(17, 16, 22.5, 2, fixedAngle: 0, coolDown: 1000),
                        new Shoot(17, 16, 22.5, 2, fixedAngle: 11.25, coolDown: 1000, coolDownOffset: 500),
                        new TimedTransition(2400, "Sink")
                        ),
                    new State("Sink",
                        new SetAltTexture(2),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(20, "New Whirlpool", "Gone"),
                        new Order(20, "New Hermit God Tentacle Spawner", "Spawn"),
                        new TimedTransition(1000, "Hidden")
                        )
                    )
            )
            .Init("New Hermit God Tentacle Spawner",
                new State(
                    new State("Alive",
                        new State("Spawn", new SpawnAt("New Hermit God Tentacle", 0, 0), new TimedTransition(2000, "Idle")),
                        new State("Idle"),
                        new EntityNotExistsTransition("New Hermit God", 40, "Gone")
                        ),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("New Hermit God Tentacle",
                new State(
                    new State("Alive",
                        new Prioritize(new StayCloseToSpawn(0.23, 4), new Wander(0.23)),
                        new EntityNotExistsTransition("New Hermit God", 40, "Burst"),
                        new State("Watching", new PlayerWithinTransition(3, "Pair")),
                        new State("Pair",
                            new Shoot(5, 8, 45, 0, coolDown: 999999),
                            new Shoot(5, 8, 45, 0, coolDown: 999999, coolDownOffset: 400),
                            new TimedTransition(4000, "Watching")
                            )
                        ),
                    new State("Burst", new Shoot(10, 10, 36, 1, fixedAngle: 0, coolDown: 9999), new TimedTransition(200, "Dead")),
                    new State("Dead", new Suicide())
                    )
            )
            .Init("New Whirlpool",
                new State(
                    new State("Alive",
                        new Orbit(0.4, 3.5, 20, "New Hermit God"),
                        new Shoot(10, 6, 60, 0, coolDown: 1500),
                        new EntityNotExistsTransition("New Hermit God", 40, "Gone")
                        ),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("New Hermit Minion",
                new State(
                    new Shoot(9, 3, 12, 0, coolDown: 600),
                    new Shoot(8, 2, 60, 1, coolDown: 3000),
                    new State("Guard",
                        new Prioritize(new Follow(0.46, 6, 1), new Orbit(0.14, 10.5, 20, "New Hermit God")),
                        new EntityNotExistsTransition("New Hermit God", 40, "Alone")
                        ),
                    new State("Alone", new Follow(0.46, 6, 1))
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
