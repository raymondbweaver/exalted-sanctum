using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Kitchen = () => Behav()
            .Init("Evil Hen HP",
                new State(
                    new Wander(0.17)
                    ),
                new ItemLoot("Health Potion", 1)
            )
            .Init("Evil Hen MP",
                new State(
                    new Wander(0.17),
                    new Shoot(3, 2, 9, coolDown: 5000)
                    ),
                new ItemLoot("Magic Potion", 1)
            )
            .Init("Kitchen Guard",
                new State(
                    new Prioritize(
                        new Follow(0.6, range: 6),
                        new Wander(0.4)
                        ),
                    new Shoot(8, coolDown: 1000)
                    )
            )
            .Init("Kitchen Caster",
                new State(
                    new Prioritize(
                        new Follow(0.4, range: 7),
                        new Wander(0.4)
                        ),
                    new ShootTurning(10, lanes: new[] { -0.25, 0.25 }, aimed: true, coolDown: 1230)
                    )
            )
            .Init("Kitchen Archer",
                new State(
                    new Prioritize(
                        new Follow(0.6, range: 4),
                        new Wander(0.4)
                        ),
                    new Shoot(7, coolDown: 1000)
                    )
            )
            .Init("Kitchen Guard Captain",
                new State(
                    new State("Waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(10.5, "Fight")
                        ),
                    new State("Fight",
                        new Taunt("There's the runaway meat! Don't let it get away!"),
                        new Prioritize(
                            new Follow(0.23, range: 2),
                            new Wander(0.23)
                            ),
                        new Shoot(11, 2, 9, coolDown: 2260),
                        new HpLessTransition(0.75, "Crush")
                        ),
                    new State("Crush",
                        new Taunt("Argh, you scoundrel! I'll crush you myself!"),
                        new Flash(0xff000000, 2, 99),
                        new Prioritize(
                            new Follow(0.23, range: 2),
                            new Wander(0.23)
                            ),
                        new Shoot(11, 4, 90, coolDown: 2260),
                        new Shoot(11, coolDown: 2260)
                        ),
                    new TavernDieAtOne(),
                    new OnDeath(new KitchenCaptainLoot())
                    )
            )
            .Init("Butcher",
                new State(
                    new Prioritize(
                        new Follow(0.8, range: 1),
                        new Wander(0.4)
                        ),
                    new Shoot(4, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1)
            )
            .Init("Tutorial Butcher Activate Trigger",
                new State(
                    new State("Armed", new PlayerWithinTransition(2, "Fired")),
                    new State("Fired", new Order(30, "Bonegrind the Butcher", "Wake"), new TimedTransition(400, "Done")),
                    new State("Done")
                    )
            )
            .Init("Bonegrind the Butcher",
                new State(
                    new State("Waiting"),
                    new State("Wake",
                        new Taunt(true, "Ah, fresh meat for the minions!"),
                        new Prioritize(
                            new Follow(0.41, 10, 3),
                            new Wander(0.4)
                            ),
                        new Shoot(8, 3, 40, coolDown: 1420),
                        new TimedTransition(8500, "Cleaver"),
                        new HpLessTransition(0.6, "Guards")
                        ),
                    new State("Cleaver",
                        new Taunt(true, "Catch my cleaver, meat!"),
                        new Prioritize(
                            new Follow(0.41, 10, 3),
                            new Wander(0.4)
                            ),
                        new ShootTurning(8, 4, 90, startAngle: 205, turn: 25, coolDown: 1010),
                        new Shoot(8, projectileIndex: 1, coolDown: 2030),
                        new TimedTransition(5200, "Wake"),
                        new HpLessTransition(0.6, "Guards")
                        ),
                    new State("Guards",
                        new Taunt(true, "Guards, grub is ready!! Come cut the meat yourself! HAHAHAHA!!"),
                        new Flash(0xff0000ff, 0.4, 10),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new KitchenThrows(
                            KitchenThrows.At(0, "Kitchen Caster", 24.5f, 40, true),
                            KitchenThrows.At(0, "Kitchen Archer", 18.5f, 40, true),
                            KitchenThrows.At(0, "Kitchen Guard", 12.5f, 45, false),
                            KitchenThrows.At(0, "Kitchen Guard", 18.5f, 45, false),
                            KitchenThrows.At(2064, "Kitchen Caster", 24.5f, 40, true),
                            KitchenThrows.At(2064, "Kitchen Archer", 18.5f, 40, true),
                            KitchenThrows.At(5129, "Kitchen Guard", 12.5f, 45, false),
                            KitchenThrows.At(5129, "Kitchen Guard", 18.5f, 45, false)
                            ),
                        new Shoot(10, 5, 72, projectileIndex: 1, coolDownOffset: 4050, coolDown: 10000),
                        new TimedTransition(4250, "Rings")
                        ),
                    new State("Rings",
                        new Shoot(10, 5, 72, projectileIndex: 1, coolDownOffset: 400, coolDown: 10000),
                        new TimedTransition(1000, "Cleaver2"),
                        new HpLessTransition(0.4, "Flee")
                        ),
                    new State("Wake2",
                        new Prioritize(
                            new Follow(0.41, 10, 3),
                            new Wander(0.4)
                            ),
                        new Shoot(8, 3, 40, coolDown: 1420),
                        new TimedTransition(8500, "Cleaver2"),
                        new HpLessTransition(0.4, "Flee")
                        ),
                    new State("Cleaver2",
                        new Prioritize(
                            new Follow(0.41, 10, 3),
                            new Wander(0.4)
                            ),
                        new ShootTurning(8, 4, 90, startAngle: 205, turn: 25, coolDown: 1010),
                        new Shoot(8, projectileIndex: 1, coolDown: 2030),
                        new TimedTransition(5200, "Wake2"),
                        new HpLessTransition(0.4, "Flee")
                        ),
                    new State("Flee",
                        new Taunt(true, "The meat ain't supposed to bite back! Waaaaa!!"),
                        new Flash(0xff484848, 0.6, 5000),
                        new StayBack(0.32, 8),
                        new Shoot(10, projectileIndex: 1, coolDown: 4050)
                        ),
                    new OnDeath(new KitchenDone())
                    ),
                new ItemLoot("Health Potion", 1),
                new ItemLoot("Magic Potion", 1),
                new OneTierLoot(1, ItemType.Ring)
            )
            ;
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
