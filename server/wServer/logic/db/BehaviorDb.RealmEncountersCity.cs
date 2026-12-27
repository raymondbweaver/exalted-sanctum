using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] CityAll(IEnumerable<IStateChildren> list, params IStateChildren[] more)
        {
            var o = new List<IStateChildren>(list);
            o.AddRange(more);
            return o.ToArray();
        }

        private const string CityTemple = "New Temple Encounter", CityJade = "New Jade Statue", CityGarnet = "New Garnet Statue";
        private const string CityJadeMinion = "Corrupted Sprite", CityGarnetMinion = "Corrupted Spirit";

        private static Prioritize CityStatueChase()
        {
            return new Prioritize(new StayCloseToSpawn(0.75, 15, true), new Follow(0.75, 14, 1), new Wander(0.75));
        }

        private static IStateChildren[] CityStatueRound(string sfx, bool alone, string minion, string after)
        {
            string rest = "Rest" + sfx, bolts = "Bolts" + sfx, spread = "Spread" + sfx, missiles = "Missiles" + sfx;
            string dash = "Dash" + sfx, grenade = "Grenade" + sfx, trident = "Trident" + sfx, spinners = "Spinners" + sfx;
            string next = after ?? dash, afterDash = after != null ? after + " dash" : rest;
            var picks = new List<string> { bolts, spread, missiles, grenade };
            if (alone) picks.AddRange(new[] { trident, spinners });
            var round = new List<IStateChildren>
            {
                new State(dash,
                    new State(dash + " warn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new FlashRepeat(0x00F3FF, 0.4, 1, 400),
                        new TimedTransition(2600, dash + " go")
                        ),
                    new State(dash + " go",
                        new Prioritize(new StayCloseToSpawn(1.5, 15, true), new Charge(1.5, 15, coolDown: 600)),
                        new Shoot(20, 18, 20, 1, fixedAngle: 80, coolDown: 200),
                        new TimedTransition(700, afterDash)
                        )
                    ),
                new State(rest,
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new FlashRepeat(0xFFFFFF, 0.4, 1, 400),
                    new RandomTransition(1000, picks.ToArray())
                    ),
                new State(bolts,
                    CityStatueChase(),
                    new Shoot(14, 1, projectileIndex: 0, coolDown: 200),
                    new TimedTransition(2000, next)
                    ),
                new State(spread,
                    CityStatueChase(),
                    new Shoot(14, 5, 12, 0, coolDown: 800),
                    new TimedTransition(5000, next)
                    ),
                new State(missiles,
                    alone
                        ? (IStateChildren)new ShootVolleys(14, new[] { V(3, 18, 20, 10), V(3, 18, 20, 17), V(3, 18, 20, 23) }, 999999)
                        : new Shoot(14, 18, 20, 3, angleOffset: 10, coolDown: 999999),
                    new TimedTransition(1000, next)
                    ),
                new State(grenade,
                    new TossObject(minion, 10, coolDown: 999999),
                    new TossObject(minion, 10, coolDown: 999999),
                    new TimedTransition(2000, next)
                    )
            };
            if (alone)
            {
                round.Add(new State(trident,
                    CityStatueChase(),
                    new ShootVolleys(14, new[] { V(4), V(0, 5, 14, 42), V(0, 5, 14, -42) }, 1000),
                    new TimedTransition(5000, next)
                    ));
                round.Add(new State(spinners,
                    new ShootTurning(14, 6, 45, 5, startAngle: -22.5, turn: 45, coolDown: 600),
                    new TimedTransition(4200, next)
                    ));
            }
            return round.ToArray();
        }

        private static State CityStatue(string partner, string minion)
        {
            return new State(
                new State("Held",
                    new EntityNotExistsTransition(CityTemple, 40, "Gone"),
                    new State("Settling", new TimedTransition(1000, "Asleep")),
                    new State("Pair", CityAll(CityStatueRound("", false, minion, "Next"),
                        new State("Asleep", new PlayerWithinTransition(12, "Dash")),
                        new State("Next",
                            new EntityExistsTransition(partner, 40, "Dash"),
                            new EntityNotExistsTransition(partner, 40, "Grow")
                            ),
                        new State("Next dash",
                            new EntityExistsTransition(partner, 40, "Rest"),
                            new EntityNotExistsTransition(partner, 40, "Grow")
                            )
                        )),
                    new State("Alone", CityAll(CityStatueRound(" 2", true, minion, null),
                        new State("Grow",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new FlashRepeat(0xFFFFFF, 0.4, 1, 400),
                            new ChangeSize(10, 120),
                            new TimedTransition(1000, "Spinners 2")
                            )
                        ))
                    ),
                new State("Gone", new Suicide())
                );
        }

        private static State CityCorrupted()
        {
            return new State(
                new State("Hunting",
                    new Prioritize(new Follow(0.55, 12, 1), new Wander(0.2)),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 600),
                    new Shoot(10, 7, 12, 0, coolDown: 4000, coolDownOffset: 2000),
                    new EntitiesNotExistsTransition(40, "Gone", CityJade, CityGarnet)
                    ),
                new State("Gone", new Suicide())
                );
        }

        private const string CityHead = "New LOD Rock Dragon Head", CityBody = "New LOD Rock Dragon Body";
        private const string CityBodyEye = "New LOD Rock Dragon Body Eye", CityTail = "New LOD Rock Dragon Tail";
        private const string CityBomb = "New LOD Rock Dragon Bomb", CityBombEye = "New LOD Rock Dragon Bomb Eye";
        private const string CityBat = "New LOD Rock Dragon Bat";
        private const int CitySegments = 7;
        private static readonly string[] CityPieces = { CityHead, CityBody, CityBodyEye, CityTail };

        private static IEnumerable<IStateChildren> CityDragonPieces(string segment)
        {
            for (int i = 0; i < CitySegments; i++) yield return new SpawnAt(segment, 0, 0);
            yield return new SpawnAt(CityTail, 0, 0);
        }

        private static CityDragonFlight CityFlight(bool roaming = false)
        {
            return new CityDragonFlight(9, roaming ? 9 : 12.5, CitySegments, 3000, 20, new[] { CityBody, CityBodyEye },
                new RamShot(0, 5, 10, 0, 400, 0));
        }

        private static State CitySegment(bool eye)
        {
            var alive = new List<IStateChildren>
            {
                new CityTrail(1.5, 3.5, CityPieces),
                new EntityNotExistsTransition(CityHead, 40, "Gone"),
                new SpawnOnDeath(eye ? CityBombEye : CityBomb, 1),
                new Shoot(20, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 1000)
            };
            if (eye)
            {
                alive.Add(new CityEyeSides(1, 2600, 3400));
                alive.Add(new State("Shut",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3000, "Open")
                    ));
                alive.Add(new State("Open"));
            }
            return new State(
                new State("Alive", alive.ToArray()),
                new State("Gone", new Suicide())
                );
        }

        private static State CityBurst(int count)
        {
            return new State(
                new State("Fuse", new TimedTransition(1200, "Burst")),
                new State("Burst",
                    new Shoot(20, count, 360.0 / count, 0, fixedAngle: 180.0 * (count - 1) / count, coolDown: 999999),
                    new TimedTransition(200, "Spent")
                    ),
                new State("Spent", new Suicide())
                );
        }

        private class CityEyeSides : Behavior, IShootsProjectiles
        {
            private readonly int id, coolDown, offset;
            private readonly ushort[] pieces;

            public CityEyeSides(int id, int coolDown, int offset)
            {
                this.id = id;
                this.coolDown = coolDown;
                this.offset = offset;
                pieces = CityPieces.Select(k => InitGameData.IdToObjectType[k]).ToArray();
            }

            public IEnumerable<int> ProjectileIds { get { yield return id; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = Cooldown.OnEntry(offset, time);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int cool = (int) state;
                if (Cooldown.Elapse(ref cool, time))
                {
                    cool = Cooldown.Rearm(cool, coolDown, time);
                    Entity leader = null;
                    foreach (ushort kind in pieces)
                        foreach (Entity e in host.GetNearestEntities(20, kind))
                            if (e.Id < host.Id && (leader == null || e.Id > leader.Id)) leader = e;
                    ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
                    if (desc != null && host.GetNearestEntity(20, null) != null)
                    {
                        double along = leader == null ? 0 : Math.Atan2(leader.Y - host.Y, leader.X - host.X);
                        SanctuaryShots.Fire(host, desc, along + Math.PI / 2, 2, Math.PI, time);
                    }
                }
                state = cool;
            }
        }

        private class CityTrail : Behavior
        {
            private readonly float gap, headGap;
            private readonly ushort[] kinds;
            private readonly ushort head;

            public CityTrail(double gap, double headGap, params string[] kinds)
            {
                this.gap = (float) gap;
                this.headGap = (float) headGap;
                this.kinds = new ushort[kinds.Length];
                for (int i = 0; i < kinds.Length; i++)
                    this.kinds[i] = InitGameData.IdToObjectType[kinds[i]];
                head = this.kinds[0];
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var leader = state as Entity;
                if (leader == null || leader.Owner == null)
                {
                    leader = null;
                    foreach (ushort kind in kinds)
                        foreach (Entity e in host.GetNearestEntities(20, kind))
                            if (e.Id < host.Id && (leader == null || e.Id > leader.Id)) leader = e;
                    state = leader;
                    if (leader == null) return;
                }
                float dx = leader.X - host.X, dy = leader.Y - host.Y;
                float d = (float) Math.Sqrt(dx * dx + dy * dy);
                float keep = leader.ObjectType == head ? headGap : gap;
                if (d <= keep) return;
                float step = Math.Min(d - keep, 3f * time.thisTickTimes / 200f);
                host.ValidateAndMove(host.X + dx / d * step, host.Y + dy / d * step);
                host.UpdateCount++;
            }
        }

        private class CityDragonFlight : Behavior, IShootsProjectiles
        {
            private readonly double slow, fast;
            private readonly int max, lineMs;
            private readonly float acquire;
            private readonly ushort[] segments;
            private readonly RamShot[] shots;

            private class FlightState { public double Heading; public int Marker, Sense, Line; public int[] Cools; }

            private static readonly double[][] Markers =
            {
                new[] { 0, 0, 7.6 }, new[] { 7, -7, 5.4 }, new[] { -7, 7, 2.5 }, new[] { 7, 7, 2.75 }, new[] { -7, -7, 2.1 }
            };

            public CityDragonFlight(double slow, double fast, int max, int lineMs, double acquire,
                string[] segments, params RamShot[] shots)
            {
                this.slow = slow;
                this.fast = fast;
                this.max = max;
                this.lineMs = lineMs;
                this.acquire = (float) acquire;
                this.segments = new ushort[segments.Length];
                for (int i = 0; i < segments.Length; i++)
                    this.segments[i] = InitGameData.IdToObjectType[segments[i]];
                this.shots = shots;
            }

            public IEnumerable<int> ProjectileIds { get { foreach (RamShot s in shots) yield return s.Id; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                var cools = new int[shots.Length];
                for (int i = 0; i < shots.Length; i++) cools[i] = Cooldown.OnEntry(shots[i].CoolDownOffset, time);
                state = new FlightState { Cools = cools };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as FlightState;
                var enemy = host as Enemy;
                if (s == null || enemy == null || host.Owner == null) return;
                Entity target = host.GetNearestEntity(acquire, null);
                Position home = enemy.SpawnPoint;
                if (s.Line <= 0)
                {
                    s.Marker = Random.Next(Markers.Length);
                    s.Sense = Random.Next(2) == 0 ? 1 : -1;
                    s.Line += lineMs;
                }
                double[] marker = Markers[s.Marker];
                double ox = host.X - home.X - marker[0], oy = host.Y - home.Y - marker[1];
                double off = Math.Sqrt(ox * ox + oy * oy) - marker[2];
                s.Heading = Math.Atan2(oy, ox) + s.Sense * (Math.PI / 2 + Math.PI / 2 * Math.Max(-1, Math.Min(1, off / 4)));
                bool stunned = host.HasConditionEffect(ConditionEffects.Stunned) || host.HasConditionEffect(ConditionEffects.Paralyzed);
                if (!stunned)
                {
                    int left = 0;
                    foreach (ushort kind in segments) left += host.CountEntity(30, kind);
                    double tps = left == 0 && slow.CompareTo(fast) == 0 ? slow : slow + (fast - slow) * Math.Max(0, max - left) / max;
                    float dist = (float) (tps * time.thisTickTimes / 1000.0);
                    float fromX = host.X, fromY = host.Y;
                    host.ValidateAndMove(host.X + (float) (Math.Cos(s.Heading) * dist), host.Y + (float) (Math.Sin(s.Heading) * dist));
                    host.UpdateCount++;
                    if (Math.Abs(host.X - fromX) + Math.Abs(host.Y - fromY) < dist * 0.2) s.Sense = -s.Sense;
                }
                for (int i = 0; i < shots.Length; i++)
                {
                    if (!Cooldown.Elapse(ref s.Cools[i], time)) continue;
                    s.Cools[i] = Cooldown.Rearm(s.Cools[i], shots[i].CoolDown, time);
                    if (stunned || target == null) continue;
                    ProjectileDesc desc = host.ObjectDesc.ProjectileById(shots[i].Id);
                    if (desc != null) SanctuaryShots.Fire(host, desc, s.Heading + shots[i].Rel, shots[i].Count, shots[i].Gap, time);
                }
                s.Line -= time.thisTickTimes;
            }
        }

        private class CityBatCorners : Behavior
        {
            private readonly ushort bat;
            private readonly float corner;
            private readonly int max, period;
            private static readonly int[] Offsets = { 0, 0, 3800, 7600 };

            private class BatState { public int[] Cools; }

            public CityBatCorners(string bat, double corner, int max, int period)
            {
                this.bat = InitGameData.IdToObjectType[bat];
                this.corner = (float) corner;
                this.max = max;
                this.period = period;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                var cools = new int[4];
                for (int i = 0; i < 4; i++) cools[i] = Cooldown.OnEntry(Offsets[i], time);
                state = new BatState { Cools = cools };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as BatState;
                var enemy = host as Enemy;
                if (s == null || enemy == null || host.Owner == null) return;
                for (int c = 0; c < 4; c++)
                {
                    if (!Cooldown.Elapse(ref s.Cools[c], time)) continue;
                    s.Cools[c] = Cooldown.Rearm(s.Cools[c], period, time);
                    if (host.CountEntity(30, bat) >= max) continue;
                    Position home = enemy.SpawnPoint;
                    float x = home.X + (c < 2 ? corner : -corner), y = home.Y + (c == 0 || c == 2 ? -corner : corner);
                    if (x < 0 || y < 0 || x >= host.Owner.Map.Width || y >= host.Owner.Map.Height || !host.Owner.IsPassable((int) x, (int) y))
                        continue;
                    Entity made = Entity.Resolve(host.Manager, bat);
                    made.Move(x, y);
                    var child = made as Enemy;
                    if (child != null) child.Terrain = enemy.Terrain;
                    host.Owner.EnterWorld(made);
                }
            }
        }

        private _ RealmEncountersCity = () => Behav()
            .Init(CityTemple,
                new State(
                    new State("Raise",
                        new SpawnAt(CityJade, -3, 2),
                        new SpawnAt(CityGarnet, 3, 2),
                        new SpawnAt("Encounter Altar", 0, 2),
                        new TimedTransition(1000, "Watch")
                        ),
                    new State("Watch", new EntitiesNotExistsTransition(40, "Open", CityJade, CityGarnet)),
                    new State("Open",
                        new SpawnAt("Mountain Temple Portal", 0, 2),
                        new TimedTransition(1000, "Done")
                        ),
                    new State("Done", new Suicide())
                    )
            )
            .Init("Encounter Altar",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("Settling", new TimedTransition(1000, "Standing")),
                    new State("Standing", new EntitiesNotExistsTransition(40, "Gone", CityJade, CityGarnet)),
                    new State("Gone", new Decay(200))
                    )
            )
            .Init(CityJade, CityStatue(CityGarnet, CityJadeMinion))
            .Init(CityGarnet, CityStatue(CityJade, CityGarnetMinion))
            .Init("Corrupted Spirit", CityCorrupted())
            .Init("Corrupted Sprite", CityCorrupted())

            .Init(CityHead,
                new State(
                    new SpawnOnDeath("Lair of Draconis Portal", 1),
                    new State("Roaming",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        CityFlight(true),
                        new PlayerWithinTransition(20, "Waking")
                        ),
                    new State("Waking", CityAll(CityDragonPieces(CityBody),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        CityFlight(),
                        new TimedTransition(400, "Flight"))
                        ),
                    new State("Fight",
                        new CityBatCorners(CityBat, 7, 8, 20100),
                        new State("Flight",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            CityFlight(),
                            new EntitiesNotExistsTransition(30, "Exposed", CityBody)
                            ),
                        new State("Exposed",
                            new ChangeSize(40, 180),
                            new Prioritize(new StayCloseToSpawn(0.86, 14, true), new Wander(0.86)),
                            new Shoot(16, 6, 60, 3, fixedAngle: 180 + 150, coolDown: 3000, coolDownOffset: 1200),
                            new Shoot(16, 6, 60, 3, fixedAngle: 210 + 150, coolDown: 3000, coolDownOffset: 1600),
                            new Shoot(17, 1, projectileIndex: 2, coolDown: 2000, coolDownOffset: 1200),
                            new HpLessTransition(0.5, "Rebuild")
                            ),
                        new State("Rebuild", CityAll(CityDragonPieces(CityBodyEye),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ChangeSize(-40, 140),
                            new TimedTransition(1400, "Flight 2"))
                            ),
                        new State("Flight 2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            CityFlight(),
                            new EntitiesNotExistsTransition(30, "Exposed 2", CityBodyEye)
                            ),
                        new State("Exposed 2",
                            new ChangeSize(40, 180),
                            new Prioritize(new StayCloseToSpawn(0.86, 14, true), new Wander(0.86)),
                            new Shoot(16, 12, 30, 3, fixedAngle: 180 + 165, coolDown: 2000, coolDownOffset: 1200),
                            new Shoot(16, 12, 30, 3, fixedAngle: 195 + 165, coolDown: 2000, coolDownOffset: 1600),
                            new Shoot(17, 3, 15, 2, coolDown: 1400, coolDownOffset: 1200)
                            )
                        )
                    )
            )
            .Init(CityBody, CitySegment(false))
            .Init(CityBodyEye, CitySegment(true))
            .Init(CityTail,
                new State(
                    new State("Held",
                        new CityTrail(1.5, 3.5, CityPieces),
                        new EntityNotExistsTransition(CityHead, 40, "Gone"),
                        new State("Settling", new TimedTransition(1000, "Following")),
                        new State("Following", new EntitiesNotExistsTransition(30, "Gone", CityBody, CityBodyEye))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(CityBomb, CityBurst(14))
            .Init(CityBombEye, CityBurst(14))
            .Init(CityBat,
                new State(
                    new State("Hunting",
                        new Prioritize(new Follow(0.32, 15, 0), new Wander(0.2)),
                        new ShootVolleys(15, new[] { V(0), V(1), V(2) }, 3000),
                        new Shoot(15, 3, 20, 3, coolDown: 1600),
                        new PlayerWithinTransition(1.5, "Fuse"),
                        new NoPlayerWithinTransition(20, "Leave"),
                        new EntityNotExistsTransition(CityHead, 40, "Leave")
                        ),
                    new State("Fuse",
                        new Flash(0xFF0000, 0.4, 6),
                        new TimedTransition(200, "Primed")
                        ),
                    new State("Primed",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1000, "Burst")
                        ),
                    new State("Burst",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(20, 14, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                        new TimedTransition(200, "Popped")
                        ),
                    new State("Popped", new Suicide()),
                    new State("Leave", new Decay(0))
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
