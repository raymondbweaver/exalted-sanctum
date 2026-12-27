using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {

        private static State HeroesState(string name, IEnumerable<IStateChildren> shared, params IStateChildren[] own)
        {
            var all = new List<IStateChildren>(shared);
            all.AddRange(own);
            return new State(name, all.ToArray());
        }

        private class HeroesThrow : Behavior
        {
            private readonly ushort child, onto;
            private readonly int flightMs;

            public HeroesThrow(string child, string onto, int flightMs)
            {
                this.child = InitGameData.IdToObjectType[child];
                this.onto = InitGameData.IdToObjectType[onto];
                this.flightMs = flightMs;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                World w = host.Owner;
                if (w == null) return;
                Entity mark = host.GetNearestEntity(20, onto);
                var at = mark != null ? new Position { X = mark.X, Y = mark.Y } : new Position { X = host.X, Y = host.Y };
                w.BroadcastPacket(new wServer.networking.svrPackets.ShowEffectPacket
                {
                    EffectType = EffectType.BeachBall,
                    TargetId = host.Id,
                    PosA = at,
                    PosB = new Position { X = host.X, Y = host.Y },
                    Color = new ARGB(child),
                    Duration = flightMs / 1000f
                }, null);
                ushort kind = child;
                w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
                {
                    Entity e = Entity.Resolve(world.Manager, kind);
                    e.Move(at.X, at.Y);
                    world.EnterWorld(e);
                }));
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
            }
        }

        private class HeroesScatter : Behavior
        {
            private readonly ushort child;
            private readonly double minR, maxR;
            private readonly int first, period;

            public HeroesScatter(string child, double minR, double maxR, int first, int period)
            {
                this.child = InitGameData.IdToObjectType[child];
                this.minR = minR;
                this.maxR = maxR;
                this.first = first;
                this.period = period;
            }

            private void Make(Entity host)
            {
                if (host.Owner == null) return;
                double a = Random.NextDouble() * 2 * Math.PI, r = minR + Random.NextDouble() * (maxR - minR);
                Entity e = Entity.Resolve(host.Manager, child);
                e.Move((float) (host.X + r * Math.Cos(a)), (float) (host.Y + r * Math.Sin(a)));
                host.Owner.EnterWorld(e);
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                for (int i = 0; i < first; i++) Make(host);
                state = Cooldown.OnEntry(period, time);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                if (state == null) return;
                int left = (int) state;
                if (Cooldown.Elapse(ref left, time))
                {
                    Make(host);
                    left = Cooldown.Rearm(left, period, time);
                }
                state = left;
            }
        }

        private class HeroesVoice : Behavior
        {
            private readonly string name, text;

            public HeroesVoice(string name, string text)
            {
                this.name = name;
                this.text = text;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                if (host.Owner == null) return;
                var packet = new wServer.networking.svrPackets.TextPacket
                {
                    Name = "#" + name,
                    ObjectId = host.Id,
                    Stars = -1,
                    BubbleTime = 5,
                    Recipient = "",
                    Text = text,
                    CleanText = ""
                };
                foreach (Entity e in host.Owner.PlayersCollision.HitTest(host.X, host.Y, 15))
                {
                    var player = e as wServer.realm.entities.Player;
                    if (player != null && host.Dist(player) < 15)
                        player.Client.SendPacket(packet);
                }
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
            }
        }

        private class HeroesGrenades : Behavior
        {
            private sealed class Clock
            {
                public int Left;
                public bool Turned;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new Clock();
            }

            private static void Lob(Entity host, double r, double deg)
            {
                double a = deg * Math.PI / 180;
                var at = new Position { X = host.X + (float) (r * Math.Cos(a)), Y = host.Y + (float) (r * Math.Sin(a)) };
                MwLob.Throw(host, at, 1000, 2f, 90, 0xff0000);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var c = state as Clock;
                if (c == null) return;
                c.Left -= time.thisTickTimes;
                if (c.Left > 0) return;
                if (host.GetNearestEntity(14, null) == null)
                {
                    c.Left = 0;
                    return;
                }
                for (int i = 0; i < 3; i++)
                {
                    Lob(host, 6, (c.Turned ? 0 : 60) + 120 * i);
                    Lob(host, 8, (c.Turned ? 60 : 0) + 120 * i);
                }
                c.Turned = !c.Turned;
                c.Left += 1800;
            }
        }

        private static IStateChildren[] HeroesDragonStream(bool greed)
        {
            return new IStateChildren[]
            {
                new Shoot(12, 1, 0, 0, coolDown: 600),
                new Shoot(12, 2, 14, 0, coolDown: 800, coolDownOffset: 200),
                new Shoot(12, greed ? 3 : 2, 21, 0, coolDown: new Cooldown(1200, 600), coolDownOffset: 400)
            };
        }

        private static ShootTurning HeroesDragonRing()
        {
            return new ShootTurning(20, 8, 45, 1, startAngle: 17, turn: 17, coolDown: 1000);
        }

        private static State HeroesDragonPhase(string name, bool circle, bool first, string next)
        {
            var parts = new List<IStateChildren>();
            if (first) parts.Add(new SetStyle(""));
            if (circle)
            {
                parts.Add(new Orbit(0.5, 6, 20, "Dragon's Treasure"));
                parts.Add(HeroesDragonRing());
            }
            else
                parts.AddRange(HeroesDragonStream(false));
            if (next != null) parts.Add(new HpLessTransition(0.6, next));
            parts.Add(new State(name + " shield",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new TimedTransition(2000, name + " open")
                ));
            parts.Add(new State(name + " open"));
            return new State(name, parts.ToArray());
        }

        private static IStateChildren[] HeroesSwordWaves()
        {
            return new IStateChildren[]
            {
                new ShootTurning(12, 5, 72, 0, startAngle: 82, turn: 37, coolDown: 600),
                new Shoot(12, 4, 9, 1, coolDown: 1400)
            };
        }

        private static State HeroesSwordPhase(string name, HeroesScatter telegraphs, double below = 0, string next = null)
        {
            var parts = new List<IStateChildren>(HeroesSwordWaves()) { telegraphs };
            if (next != null) parts.Add(new HpLessTransition(below, next));
            parts.Add(new State(name + " shield",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new TimedTransition(3000, name + " open")
                ));
            parts.Add(new State(name + " open"));
            return new State(name, parts.ToArray());
        }

        private static IStateChildren[] HeroesMerchantFlails()
        {
            var parts = new List<IStateChildren>
            {
                new Prioritize(new Orbit(0.41, 4.5, 20, "Illegal Animal Anchor"), new StayCloseToSpawn(0.41, 5, true), new Wander(0.2)),
                new ShootVolleys(6, new[] { V(0), V(1), V(2), V(3) }, 9640)
            };
            for (int p = 0; p < 4; p++)
                parts.Add(new ShootTurning(10, 2, 180, p, startAngle: 97, turn: 30, coolDown: 1200));
            return parts.ToArray();
        }

        private static State HeroesMerchantTour(string name, float dx, float dy, string next)
        {
            var parts = new List<IStateChildren>
            {
                new MoveTo(dx, dy, 0.5, true),
                new EntityNotExistsTransition("Illegal Animal Parrot", 25, "Angry")
            };
            if (next != null) parts.Add(new TimedTransition(3500, next));
            return new State(name, parts.ToArray());
        }

        private static State HeroesBeast(params IStateChildren[] fight)
        {
            var free = new List<IStateChildren>(fight)
            {
                new TimedEffect(ConditionEffectIndex.Invulnerable, 3000),
                new EntityNotExistsTransition("Illegal Animal Merchant", 30, "Gone")
            };
            return new State(
                new State("Caged",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new EntityNotExistsTransition("Illegal Animal Merchant", 30, "Gone")
                    ),
                new State("Free", free.ToArray()),
                new State("Gone", new Suicide())
                );
        }

        private _ RealmSetpiecesHeroes = () => Behav()
            .Init("Slumbering Dragon",
                new State(
                    new State("Asleep",
                        new SetStyle("Sleeping"),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(7, "Waking"),
                        new AnyHitTransition("Waking"),
                        new EntityNotExistsTransition("Dragon's Treasure", 20, "Greed")
                        ),
                    new State("Alive",
                        new HpLessTransition(0.25, "Greed"),
                        new EntityNotExistsTransition("Dragon's Treasure", 20, "Greed"),
                        new State("Waking",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new SetStyle("Awake"),
                            new Taunt("Little heroes, have you come for my treasure?", "Who dares awaken me from my slumber?",
                            "Here to plunder my gold, brave adventurers?"),
                            new RandomTransition(2000, "Stream", "Circle")
                            ),
                        HeroesDragonPhase("Stream", false, true, "Circle 2"),
                        HeroesDragonPhase("Circle", true, true, "Stream 2"),
                        HeroesDragonPhase("Stream 2", false, false, null),
                        HeroesDragonPhase("Circle 2", true, false, null)
                        ),
                    HeroesState("Greed", HeroesDragonStream(true),
                        new SetStyle("Awake"),
                        new Taunt("Your greed shall be your undoing!"),
                        new Prioritize(new Follow(0.55, 15, 2), new Wander(0.2)),
                        HeroesDragonRing(),
                        new State("Greed shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3000, "Greed open")
                            ),
                        new State("Greed open")
                        )
                    )
            )
            .Init("Dragon's Treasure",
                new State(
                    new State("Idle",
                        new PlayerWithinTransition(11, "Coins")
                        ),
                    new State("Coins",
                        new ShootTurning(12, 6, 60, 0, startAngle: 24, turn: 30, coolDown: 1000),
                        new ShootTurning(12, 6, 60, 0, startAngle: 30, turn: 30, coolDown: 1000),
                        new ShootTurning(12, 6, 60, 0, startAngle: 36, turn: 30, coolDown: 1000),
                        new NoPlayerWithinTransition(12, "Idle")
                        )
                    )
            )

            .Init("False Sword in the Stone",
                new State(
                    new SpawnOnDeath("Ancient Ruins Portal", 0.2),
                    new State("Stone",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(7, "Awaken")
                        ),
                    new State("Alive",
                        OneHp(25000),
                        new State("Awaken",
                            new Taunt("Are you worthy enough to unsheath me from this stone?"),
                            new SetStyle("Approach"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1000, "Waves")
                            ),
                        HeroesState("Waves", HeroesSwordWaves(),
                            new SetStyle("Active"),
                            new HpLessTransition(0.75, "Swords")
                            ),
                        HeroesSwordPhase("Swords", new HeroesScatter("False Sword in the Stone Telegraph", 2, 7.2, 1, 800), 0.25, "Storm"),
                        HeroesSwordPhase("Storm", new HeroesScatter("False Sword in the Stone Telegraph", 2, 7.2, 3, 400))
                        ),
                    new State("Dying",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new HeroesVoice("Mysterious Voice", "You still have room to grow."),
                        new SetStyle("Defeat"),
                        new State("Fading", new TimedTransition(1000, "Burst")),
                        new State("Burst",
                            new Shoot(20, 9, 40, 1, fixedAngle: 160, coolDown: 10000),
                            new TimedTransition(200, "Dead")
                            ),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init("False Sword in the Stone Telegraph",
                new State(
                    new State("Spin",
                        new ShootVolleys(15, new[] { V(0) }, 10000),
                        new TimedTransition(800, "Strike")
                        ),
                    new State("Strike",
                        new ShootVolleys(15, new[] { V(1) }, 10000),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Insurgent Rebel Commander",
                new State(
                    new State("Armored",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new State("Idle",
                            new PlayerWithinTransition(20, "Ranks")
                            ),
                        new State("Ranks",
                            new ShootTurning(14, 2, 9, 0, startAngle: 265.5, turn: 45, coolDown: 2000),
                            new Shoot(10, 3, 40, 1, coolDown: 2800),
                            new Shoot(10, 2, 40, 1, coolDown: 2800, coolDownOffset: 1400),
                            new HpLessTransition(0.25, "Barrage"),
                            new EntitiesNotExistsTransition(30, "Barrage", "Insurgent Rebel Sniper", "Insurgent Rebel Mechanic", "Insurgent Rebel Brawler")
                            )
                        ),
                    new State("Barrage",
                        new HeroesGrenades(),
                        new ShootTurning(12, 4, 90, 2, startAngle: 45, turn: 45, coolDown: 800),
                        new Shoot(10, 3, 40, 1, coolDown: 2000),
                        new Shoot(10, 2, 40, 1, coolDown: 2000, coolDownOffset: 1000),
                        new State("Barrage shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3000, "Barrage open")
                            ),
                        new State("Barrage open")
                        )
                    )
            )
            .Init("Insurgent Rebel Mechanic",
                new State(
                    new State("Circle",
                        new Prioritize(new Orbit(0.59, 3.5, 20, "Insurgent Rebel Commander", 0, 0, reverse: true), new Wander(0.2)),
                        new ShootTurning(12, 1, null, 0, startAngle: 90, coolDown: 400),
                        new HpLessTransition(0.3, "Spin"),
                        new EntityNotExistsTransition("Insurgent Rebel Commander", 20, "Ring")
                        ),
                    new State("Spin",
                        new Prioritize(new Orbit(0.59, 3.5, 20, "Insurgent Rebel Commander", 0, 0, reverse: true), new Wander(0.2)),
                        new ShootTurning(8, 5, 72, 1, turn: -26.4, coolDown: 400),
                        new EntityNotExistsTransition("Insurgent Rebel Commander", 20, "Ring")
                        ),
                    new State("Ring",
                        new Prioritize(new StayCloseToSpawn(0.2, 1), new Wander(0.1)),
                        new ShootTurning(25, 9, 45, 1, coolDown: 1200)
                        )
                    )
            )
            .Init("Insurgent Rebel Sniper",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.77, 1, true), new Wander(0.3)),
                    new State("Aim",
                        new Shoot(15, 1, 0, 0, coolDown: 1000),
                        new HpLessTransition(0.3, "Volley")
                        ),
                    new State("Volley",
                        new Shoot(12, 3, 30, 1, coolDown: 600)
                        )
                    )
            )
            .Init("Insurgent Rebel Brawler",
                new State(
                    new Prioritize(new StayCloseToSpawn(1.2, 10, true), new Follow(1.2, 12, 1), new Wander(0.3)),
                    new State("Jab",
                        new Shoot(6, 2, 20, 0, coolDown: 600),
                        new HpLessTransition(0.3, "Hook")
                        ),
                    new State("Hook",
                        new Shoot(6, 3, 25, 0, coolDown: 600)
                        )
                    )
            )

            .Init("Shady Sect Leader",
                new State(
                    new ShootTurning(20, 15, 24, 0, randomEach: true, coolDown: 4000),
                    new State("Gather",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(400, "Worshipping")
                        ),
                    new State("Worshipping",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(15, "Interrupted", "Shady Sect Follower")
                        ),
                    new State("Interrupted",
                        new Taunt("You dare interrupt our worship?"),
                        new Shoot(15, 1, 0, 1, coolDown: 400),
                        new HpLessTransition(0.55, "Protection")
                        ),
                    new State("Protection",
                        new Taunt("Our deep lord shall grant us protection!"),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ConditionalEffect(ConditionEffectIndex.Berserk),
                        new Shoot(15, 3, 20, 1, coolDown: 600),
                        new TimedTransition(7000, "Huff"),
                        new State("Protected",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3000, "Unprotected")
                            ),
                        new State("Unprotected")
                        ),
                    new State("Huff",
                        new Taunt("Huff, huff..."),
                        new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                        new TimedTransition(3000, "Resumed")
                        ),
                    new State("Resumed",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ConditionalEffect(ConditionEffectIndex.Berserk),
                        new Shoot(15, 3, 20, 1, coolDown: 600)
                        )
                    )
            )
            .Init("Shady Sect Spirit",
                new State(
                    new ShootTurning(14, 1, null, 0, startAngle: 90, coolDown: 400),
                    new EntityNotExistsTransition("Shady Sect Leader", 30, "Gone"),
                    new State("Spirit pick", new RandomTransition(0, "Haunt", "Haunt back")),
                    new State("Haunt",
                        new Prioritize(new Orbit(0.74, 5.2, 20, "Shady Sect Leader", 0.22, 1.9), new Wander(0.73))
                        ),
                    new State("Haunt back",
                        new Prioritize(new Orbit(0.74, 5.2, 20, "Shady Sect Leader", 0.22, 1.9, reverse: true), new Wander(0.73))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Shady Sect Follower",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.23, 2, true), new Wander(0.23)),
                    new ShootTurning(12, 10, 36, 0, randomEach: true, coolDown: 2000),
                    new TransformOnDeath("Shady Sect Spirit"),
                    new State("Calm",
                        new HpLessTransition(0.75, "Roused")
                        ),
                    new State("Roused",
                        new Taunt("Leader, we're being raided!", "Leave this sacred space!", "Begone!",
                            "You ruffians will stand no chance against our true master.", "Leave us be!", "We shall ascend from our mortal coils."),
                        new Shoot(12, 3, 12, 1, coolDown: 1200),
                        new State("Roused shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1000, "Roused open")
                            ),
                        new State("Roused open")
                        )
                    )
            )

            .Init("Alpha Werewolf",
                new State(
                    new State("Asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(7, "Guarded")
                        ),
                    new State("Awake",
                        new Taunt("Awoo!", "Awooo!"),
                        new Order(20, "Beta Werewolf", "Hunt"),
                        new Order(20, "Gamma Werewolf", "Hunt"),
                        new State("Fight",
                            new ShotSide(afterMove: true),
                            new ShootTurning(10, 4, 8, 0, startAngle: 71, turn: 30, coolDown: 1200, coolDownOffset: 3000),
                            new ShootTurning(10, 4, 8, 0, startAngle: 161, turn: 30, coolDown: 1200, coolDownOffset: 3000),
                            new ShootTurning(10, 4, 8, 0, startAngle: 251, turn: 30, coolDown: 1200, coolDownOffset: 3000),
                            new ShootTurning(10, 4, 8, 0, startAngle: 341, turn: 30, coolDown: 1200, coolDownOffset: 3000),
                            new ShootVolleys(7, new[] { V(1, 2, 8, 15), V(1, 2, 8, -15) }, 800),
                            new Swirl(0.23, 0.65, targeted: false),
                            new HpLessTransition(0.3, "Bite"),
                            new State("Guarded",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new EntityNotExistsTransition("Beta Werewolf", 20, "Open")
                                ),
                            new State("Open")
                            ),
                        new State("Bite",
                            new ShotSide(afterMove: false),
                            new ShootTurning(10, 4, 8, 0, startAngle: 71, turn: 30, coolDown: 1000),
                            new ShootTurning(10, 4, 8, 0, startAngle: 161, turn: 30, coolDown: 1000),
                            new ShootTurning(10, 4, 8, 0, startAngle: 251, turn: 30, coolDown: 1000),
                            new ShootTurning(10, 4, 8, 0, startAngle: 341, turn: 30, coolDown: 1000),
                            new Prioritize(new Follow(0.68, 12, 1), new Wander(0.23)),
                            new ShootVolleys(8, new[] { V(2, 2), V(3, 2), V(4, 2) }, 1400),
                            new State("Bite shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "Bite open")
                                ),
                            new State("Bite open")
                            )
                        )
                    )
            )
            .Init("Beta Werewolf",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invincible)
                        ),
                    new State("Hunt",
                        new Prioritize(new Follow(0.5, 5, 1), new Orbit(0.335, 4.6, 15, "Alpha Werewolf", radiusVariance: 0.6), new Wander(0.2)),
                        new Shoot(8, 2, 16, 0, coolDown: 800),
                        new TimedEffect(ConditionEffectIndex.Invincible, 2200)
                        )
                    )
            )
            .Init("Gamma Werewolf",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invincible)
                        ),
                    new State("Hunt",
                        new ShootTurning(20, 4, 90, 0, randomEach: true, coolDown: 1400),
                        new TimedEffect(ConditionEffectIndex.Invincible, 800),
                        new State("Round", new RandomTransition(0, "Circle", "Chase", "Stand")),
                        new State("Circle",
                            new Prioritize(new Orbit(0.41, 8, 15, "Alpha Werewolf", radiusVariance: 0.5, reverse: true), new Wander(0.3)),
                            new RandomTransition(8300, "Circle", "Chase", "Stand")
                            ),
                        new State("Chase",
                            new Prioritize(new Follow(0.41, 9.5, 1), new Wander(0.41)),
                            new RandomTransition(8300, "Circle", "Chase", "Stand")
                            ),
                        new State("Stand", new RandomTransition(8300, "Circle", "Chase", "Stand"))
                        )
                    )
            )

            .Init("Illegal Animal Merchant",
                new State(
                    new State("Alive",
                        OneHp(5000),
                        new State("Idle",
                            new DamageTakenTransition(0.0002, "Greet"),
                            new PlayerWithinTransition(8, "Greet")
                            ),
                        new State("Greet",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("Have you come to browse my collection of exotic beauties?"),
                            new TimedTransition(4000, "Birds")
                            ),
                        new State("Birds",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("Take a gander at these charming birds."),
                            new Order(20, "Illegal Animal Cage", "Release"),
                            new State("Release", new TimedTransition(1000, "Tour 1")),
                            HeroesMerchantTour("Tour 1", -3.5f, -4, "Tour 2"),
                            HeroesMerchantTour("Tour 2", 3.5f, -1.5f, "Tour 3"),
                            HeroesMerchantTour("Tour 3", 3, 1.5f, "Tour 4"),
                            HeroesMerchantTour("Tour 4", -6.5f, 0, "Tour 2")
                            ),
                        new State("Angry",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("What do you think you are doing? You'll pay for this!"),
                            new State("Monkey check",
                                new EntityExistsTransition("Illegal Animal Monkey", 20, "Monkey out"),
                                new EntityNotExistsTransition("Illegal Animal Monkey", 20, "Monkey throw")
                                ),
                            new State("Monkey throw",
                                new HeroesThrow("Illegal Animal Monkey", "Illegal Animal Anchor", 2000),
                                new TimedTransition(2200, "Monkey out")
                                ),
                            HeroesState("Monkey out", HeroesMerchantFlails(),
                                new Order(20, "Illegal Animal Monkey", "Free"),
                                new EntityNotExistsTransition("Illegal Animal Monkey", 30, "Prized")
                                )
                            ),
                        new State("Prized",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("Let's see how you fare against my most prized specimen!"),
                            new State("Tiger check",
                                new EntityExistsTransition("Illegal Animal Tiger", 20, "Tiger out"),
                                new EntityNotExistsTransition("Illegal Animal Tiger", 20, "Tiger throw")
                                ),
                            new State("Tiger throw",
                                new HeroesThrow("Illegal Animal Tiger", "Illegal Animal Cage", 2000),
                                new TimedTransition(2200, "Tiger out")
                                ),
                            HeroesState("Tiger out", HeroesMerchantFlails(),
                                new Order(20, "Illegal Animal Tiger", "Free"),
                                new EntityNotExistsTransition("Illegal Animal Tiger", 30, "Give up")
                                )
                            ),
                        new State("Give up",
                            new Taunt("Forget it, you can take all of them..."),
                            new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                            new State("Stunned",
                                new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new TimedTransition(2000, "Flee")
                                ),
                            new State("Flee",
                                new StayBack(0.12, 12),
                                new ShootVolleys(8, new[] { V(0), V(1), V(2), V(3) }, 2010)
                                )
                            )
                        ),
                    Dying(fadeMs: 0)
                    )
            )
            .Init("Illegal Animal Cage",
                new State(
                    new State("Shut",
                        new EntityNotExistsTransition("Illegal Animal Merchant", 20, "Closing")
                        ),
                    new State("Release",
                        new HeroesBrood("Illegal Animal Parrot", 5, 400, total: 8),
                        new EntityNotExistsTransition("Illegal Animal Merchant", 20, "Closing")
                        ),
                    new State("Closing", new TimedTransition(3200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Illegal Animal Parrot",
                new State(
                    new ShootToward("Illegal Animal Cage", 10, 0, coolDown: new Cooldown(2900, 900), away: true),
                    new Shoot(8, 1, 0, 0, coolDown: new Cooldown(4800, 1600)),
                    new EntityNotExistsTransition("Illegal Animal Merchant", 25, "Gone"),
                    new State("Flock",
                        new TimedEffect(ConditionEffectIndex.Invincible, 1000),
                        new RandomTransition(0, "Flock round", "Flock back")
                        ),
                    new State("Flock round",
                        new Prioritize(new Orbit(0.5, 3.9, 10, "Illegal Animal Cage", 0.22, 1.5), new Wander(0.6))
                        ),
                    new State("Flock back",
                        new Prioritize(new Orbit(0.5, 3.9, 10, "Illegal Animal Cage", 0.22, 1.5, reverse: true), new Wander(0.6))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Illegal Animal Monkey",
                HeroesBeast(
                    new Prioritize(new Follow(0.5, 8, 1, 2000, 5000), new Orbit(0.23, 4, 20, "Illegal Animal Anchor"), new Wander(0.23)),
                    new ShootTurning(12, 4, 30, 0, startAngle: 120, turn: 90, coolDown: 1000),
                    new ShootTurning(12, 4, 30, 0, startAngle: 300, turn: 90, coolDown: 1000)
                    )
            )
            .Init("Illegal Animal Tiger",
                HeroesBeast(
                    new State("Claws",
                        new Wander(0.23),
                        new ShootTurning(10, 3, 15, 1, startAngle: 18, turn: 36, coolDown: 1200),
                        new ShootTurning(10, 3, 15, 1, startAngle: 90, turn: 36, coolDown: 1200),
                        new ShootTurning(10, 3, 15, 1, startAngle: 162, turn: 36, coolDown: 1200),
                        new ShootTurning(10, 3, 15, 1, startAngle: 234, turn: 36, coolDown: 1200),
                        new ShootTurning(10, 3, 15, 1, startAngle: 306, turn: 36, coolDown: 1200),
                        new RandomTransition(4800, "Claws", "Pounce", "Arrows")
                        ),
                    new State("Pounce",
                        new Charge(1.6, 8, coolDown: 3000),
                        new ShootVolleys(8, new[] { V(2, 3, 12) }, 10000),
                        new TimedTransition(1600, "Claws")
                        ),
                    new State("Arrows",
                        new Prioritize(new Follow(0.2, 10, 2), new Wander(0.2)),
                        new Shoot(9, 4, 4, 0, coolDown: 1000),
                        new TimedTransition(3000, "Claws")
                        )
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
