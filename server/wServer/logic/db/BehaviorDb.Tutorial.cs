using db;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Tutorial = () => Behav()
            .Init("West Tutorial Gun",
                new State(
                    new Shoot(32, fixedAngle: 180, coolDown: new Cooldown(3000, 1500))
                    )
            )
            .Init("North Tutorial Gun",
                new State(
                    new Shoot(32, fixedAngle: 270, coolDown: new Cooldown(3000, 1000))
                    )
            )
            .Init("East Tutorial Gun",
                new State(
                    new Shoot(32, fixedAngle: 0, coolDown: new Cooldown(3000, 1500))
                    )
            )
            .Init("South Tutorial Gun",
                new State(
                    new Shoot(32, fixedAngle: 90, coolDown: new Cooldown(3000, 1000))
                    )
            )
            .Init("Evil Chicken",
                new State(
                    new Wander(0.3)
                    )
            )
            .Init("Evil Chicken Minion",
                new State(
                    new Prioritize(
                        new Protect(0.3, "Evil Chicken God"),
                        new Wander(0.3)
                        ),
                    new Shoot(10, coolDown: new Cooldown(2500, 900)),
                    new ChickenRemnants(0, 0.25)
                    )
            )
            .Init("Evil Chicken God",
                new State(
                    new State("Asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(8, "Fight")
                        ),
                    new State("Awake",
                        new Prioritize(
                            new Follow(0.4, range: 5),
                            new Wander(0.3)
                            ),
                        new ShootTurning(10, 6, 60, startAngle: -75, turn: 15, coolDownOffset: 1630, coolDown: 1220),
                        new State("Fight",
                            new Shoot(10, coolDown: 100000),
                            new HpLessTransition(0.25, "Hurt")
                            ),
                        new State("Hurt",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xffff0000, 1, 60),
                            new TimedTransition(1000, "Fighting on")
                            ),
                        new State("Fighting on")
                        ),
                    new ChickenRemnants(5, 1)
                    )
            )
            ;
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
