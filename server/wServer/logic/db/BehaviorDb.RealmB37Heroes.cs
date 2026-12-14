using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double ElderRange = 28;

        private static State ElderAttack(string name, IStateChildren[] p1, IStateChildren[] p2, IStateChildren[] p3,
            IStateChildren[] p1Only = null)
        {
            var one = new List<IStateChildren>(p1Only ?? new IStateChildren[0]) { new HpLessTransition(0.75, "Elder grow 2") };
            var parts = new List<IStateChildren>(p1)
            {
                new State(name + " gate",
                    new HpLessTransition(0.5, name + " 3"),
                    new HpLessTransition(0.75, name + " 2"),
                    new TimedTransition(0, name + " 1")),
                new State(name + " 1", one.ToArray())
            };
            var two = new List<IStateChildren>(p2) { new HpLessTransition(0.5, "Elder grow 3") };
            two.AddRange(ElderShield(name + " 2"));
            parts.Add(new State(name + " 2", two.ToArray()));
            var three = new List<IStateChildren>(p2);
            three.AddRange(p3);
            three.AddRange(ElderShield(name + " 3"));
            parts.Add(new State(name + " 3", three.ToArray()));
            return new State(name, parts.ToArray());
        }

        private static IStateChildren[] ElderShield(string name)
        {
            return new IStateChildren[]
            {
                new State(name + " shield",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2100, name + " open")),
                new State(name + " open")
            };
        }

        private static HeroesBurst ElderRing(int count, double spread, double centre, int offset)
        {
            return new HeroesBurst(new[] { 6 }, count, spread, period: 2800, offset: offset, range: ElderRange, fixedDeg: centre);
        }

        private static State ElderGrow(string name, int size)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new ChangeSize(10, size),
                new PickUnusedTransition(2000, "Elder Sprite Tree attack", "Fire", "Ice", "Darkness", "Magic", "Nature"));
        }

        private _ RealmB37Heroes = () => Behav()
            .Init("Elder Sprite Tree",
                new State(
                    new State("Elder pick 1",
                        new PickUnusedTransition(0, "Elder Sprite Tree attack", "Fire", "Ice", "Darkness", "Magic", "Nature")),
                    ElderGrow("Elder grow 2", 160),
                    ElderGrow("Elder grow 3", 180),
                    ElderAttack("Fire",
                        new IStateChildren[]
                        {
                            new ShootTurning(ElderRange, 3, 20, 0, startAngle: 30, turn: 30, coolDown: 1000),
                            new ShootTurning(ElderRange, 3, 20, 0, startAngle: 210, turn: 30, coolDown: 1000),
                            new ShootTurning(ElderRange, 3, 20, 1, startAngle: 330, turn: -30, coolDown: 1000),
                            new ShootTurning(ElderRange, 3, 20, 1, startAngle: 150, turn: -30, coolDown: 1000)
                        },
                        new IStateChildren[]
                        {
                            new HeroesBurst(new[] { 8 }, 4, 90, volleys: 5, gapMs: 200, period: 4840, range: ElderRange, fixedDeg: -45),
                            new HeroesBurst(new[] { 8 }, 4, 90, volleys: 5, gapMs: 200, period: 4840, offset: 2420, range: ElderRange, fixedDeg: 0)
                        },
                        new IStateChildren[] { new Shoot(ElderRange, 1, 0, 13, coolDown: 800) }),
                    ElderAttack("Nature",
                        new IStateChildren[]
                        {
                            new Shoot(ElderRange, 7, 20, 3, coolDown: 2000),
                            new Shoot(ElderRange, 7, 20, 4, coolDown: 2000),
                            new Shoot(ElderRange, 7, 20, 5, coolDown: 2000)
                        },
                        new IStateChildren[] { new ShootTurning(ElderRange, 3, 120, 10, startAngle: 20, turn: 20, coolDown: 600) },
                        new IStateChildren[0]),
                    ElderAttack("Darkness",
                        new IStateChildren[]
                        {
                            new ShootTurning(ElderRange, 3, 15, 7, startAngle: 10, turn: 10, coolDown: 400),
                            new ShootTurning(ElderRange, 3, 15, 7, startAngle: 100, turn: 10, coolDown: 400),
                            new ShootTurning(ElderRange, 3, 15, 7, startAngle: 190, turn: 10, coolDown: 400),
                            new ShootTurning(ElderRange, 3, 15, 7, startAngle: 280, turn: 10, coolDown: 400)
                        },
                        new IStateChildren[] { new ShootTurning(ElderRange, 4, 90, 12, startAngle: -10, turn: -10, coolDown: 800) },
                        new IStateChildren[] { new Shoot(ElderRange, 1, 0, 17, coolDown: 600) }),
                    ElderAttack("Ice",
                        new IStateChildren[] { new ShootTurning(ElderRange, 4, 90, 2, startAngle: -30, turn: 15, coolDown: 600) },
                        new IStateChildren[] { new Shoot(8, 4, 90, 9, coolDown: 1200) },
                        new IStateChildren[] { new ShootTurning(ElderRange, 8, 45, 14, startAngle: 89.5, turn: 22.5, coolDown: 1600) }),
                    ElderAttack("Magic",
                        new IStateChildren[0],
                        new IStateChildren[]
                        {
                            ElderRing(10, 36, -18, 0), ElderRing(5, 72, 0, 400), ElderRing(16, 22.5, 18.75, 800), ElderRing(9, 40, 15, 1200),
                            new Shoot(ElderRange, 3, 5, 11, coolDown: 400)
                        },
                        new IStateChildren[0],
                        new IStateChildren[] { ElderRing(10, 36, -18, 0), ElderRing(8, 45, 0, 400), ElderRing(16, 22.5, 18.75, 800), ElderRing(10, 36, -18, 1200) })
                    )
            )
            .Init("SulfW God",
                new State(
                    new State("Dragonfly hunt",
                        new Prioritize(
                            new Follow(1.13, acquireRange: 12, range: 1),
                            new Wander(0.1)
                            ),
                        new Shoot(11, 2, 20, 0, angleOffset: 45, coolDown: 1000),
                        new Shoot(11, 2, 20, 0, angleOffset: -45, coolDown: 1000, coolDownOffset: 200),
                        new Shoot(11, 3, 15, 1, coolDown: 1200),
                        new Shoot(11, 4, 15, 1, coolDown: 1200, coolDownOffset: 400),
                        new HpLessTransition(0.5, "Dragonfly perched")
                        ),
                    new State("Dragonfly perched",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Shoot(11, 2, 180, 1, angleOffset: 45, coolDown: 2480),
                        new Shoot(11, 2, 180, 0, angleOffset: 132, coolDown: 2480),
                        new Shoot(11, 2, 180, 0, angleOffset: 138, coolDown: 2480),
                        new Shoot(11, 2, 180, 1, angleOffset: 90, coolDown: 2480, coolDownOffset: 1240),
                        new Shoot(11, 2, 180, 0, angleOffset: 177, coolDown: 2480, coolDownOffset: 1240),
                        new Shoot(11, 2, 180, 0, angleOffset: 183, coolDown: 2480, coolDownOffset: 1240)
                        )
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
