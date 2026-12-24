using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State EntGrows(int step, int shots, double hpUnder, params IStateChildren[] more)
        {
            string name = step == 0 ? "Growing" : "Growing" + step, next = "Growing" + (step + 1);
            var all = new List<IStateChildren>
            {
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new ChangeSize(11, 160 + 20 * step, 200),
                new Shoot(10, shots, 120, step, coolDown: 1000),
                new TimedTransition(1000, next),
                new State(name + " first tick", new TimedTransition(200, name + " under")),
                new State(name + " under", new HpLessTransition(hpUnder, next))
            };
            all.AddRange(more);
            return new State(name, all.ToArray());
        }

        private _ EntAncient = () => Behav()
            .Init("Ent Ancient", new State(new Transform("Actual Ent Ancient")))
            .Init("Actual Ent Ancient",
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.2, 6),
                        new Wander(0.2)
                        ),
                    new State("Asleep",
                        new Spawn("Ent Sapling", 1, 1, 1000000),
                        new HpLessTransition(0.99999, "Struck")
                        ),
                    new State("Awake",
                        new Spawn("Ent Sapling", 4, 0, 8000),
                        new Spawn("Ent", 2, 0, new Cooldown(12000, 2000)),
                        new State("Struck",
                            new Taunt("Uhh. So... sleepy...") { BubbleTime = 10 },
                            new TimedTransition(200, "Mortal")
                            ),
                        new State("Mortal",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("Mmm? Did you say something, mortal?") { BubbleTime = 10 },
                            new TimedTransition(2000, "Growing")
                            ),
                        EntGrows(0, 1, 0.9, new Taunt("With each attack, I only grow stronger.") { BubbleTime = 10 }),
                        EntGrows(1, 3, 0.8),
                        EntGrows(2, 1, 0.7, new Taunt(0.35, "Little mortals, your years are my minutes.") { BubbleTime = 10 },
                            new TossObject("Actual Greater Nature Sprite", 3, 0, 100000)),
                        EntGrows(3, 1, 0.6),
                        EntGrows(4, 3, 0.5, new Taunt(0.35, "No axe can fell me!") { BubbleTime = 10 },
                            new TossObject("Actual Greater Nature Sprite", 3, 120, 100000)),
                        EntGrows(5, 1, 0.45),
                        EntGrows(6, 1, 0.4, new Taunt(0.35, "Yes, YES...") { BubbleTime = 10 },
                            new TossObject("Actual Greater Nature Sprite", 3, 240, 100000)),
                        EntGrows(7, 3, 0.36, new Taunt(0.35, "Cower before me, mortals!") { BubbleTime = 10 }),
                        EntGrows(8, 1, 0.32, new Taunt(0.35, "I am the FOREST!!") { BubbleTime = 10 }),
                        new State("Growing9",
                            new ChangeSize(11, 340, 200),
                            new Taunt("YOU WILL DIE!!!") { BubbleTime = 10 },
                            new Shoot(10, projectileIndex: 9, count: 1, coolDown: 1000),
                            new State("Full-grown",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(6000, "unshielded")
                                ),
                            new State("shielded",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(4000, "unshielded")
                                ),
                            new State("unshielded",
                                new Shoot(10, projectileIndex: 3, count: 3, shootAngle: 120, coolDown: 700),
                                new TimedTransition(4000, "shielded")
                                )
                            )
                        )
                    ),
                new Threshold(0.0001,
                     new TierLoot(2, ItemType.Ring, 0.15),
                     new TierLoot(3, ItemType.Ring, 0.04),
                     new TierLoot(6, ItemType.Weapon, 0.3),
                     new TierLoot(7, ItemType.Weapon, 0.1),
                     new TierLoot(6, ItemType.Armor, 0.3),
                     new TierLoot(1, ItemType.Ability, 0.95),
                     new TierLoot(2, ItemType.Ability, 0.25),
                     new TierLoot(3, ItemType.Ability, 0.05),
                     new ItemLoot("Health Potion", 0.7),
                     new ItemLoot("Magic Potion", 0.7)
                    )
            )
            .Init("Ent",
                new State(
                    new Prioritize(
                        new Protect(0.25, "Actual Ent Ancient", 12, 7, 7),
                        new Follow(0.25, range: 1, acquireRange: 9),
                        new Shoot(10, 5, 72, fixedAngle: 30, coolDown: 1600, coolDownOffset: 800)
                        ),
                    new Shoot(10, predictive: 0.4, coolDown: 600),
                    new Decay(90000)
                    ),
                new Threshold(0.0001,
                new ItemLoot("Tincture of Dexterity", 0.02)
                    )
            )
            .Init("Ent Sapling",
                new State(
                    new Prioritize(
                        new Protect(0.55, "Actual Ent Ancient", 10, 4, 4),
                        new Wander(0.55)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Init("Actual Greater Nature Sprite",
                new State(
                    new Flash(0xff484848, 0.6, 1000),
                    new State("landed", new TimedTransition(200, "heals")),
                    new State("heals",
                        new Heal(15, "Heros", 200),
                        new Shoot(10, 2, 10, coolDown: 1000, coolDownOffset: 800),
                        new Prioritize(
                            new StayCloseToSpawn(1.5, 11),
                            new Orbit(1.5, 4, 7),
                            new Follow(200, 7, 2),
                            new Follow(0.3, 7, 0.2)
                            )
                        ),
                    new Decay(60000)
                    ),
                new Threshold(0.0001,
                new ItemLoot("Magic Potion", 0.25),
                new ItemLoot("Tincture of Life", 0.06),
                new ItemLoot("Quiver of Thunder", 0.002)
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
