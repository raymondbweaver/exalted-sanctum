using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        _ Tomb = () => Behav()
           .Init("Tomb Defender",
              new State(
                    new PassDamageOnDeath("Tomb Boss Anchor"),
                    new TombFight()
                ),
                new GuaranteedLoot(3, 0.1, 0,
                        new ItemLoot("Potion of Life", 1)
                    ),
                    new Threshold(0.01,
                        new TierLoot(10, ItemType.Weapon, 0.06),
                        new TierLoot(11, ItemType.Weapon, 0.06),
                        new TierLoot(12, ItemType.Weapon, 0.06),
                        new TierLoot(5, ItemType.Ability, 0.06),
                        new TierLoot(6, ItemType.Ability, 0.06),
                        new TierLoot(10, ItemType.Armor, 0.06),
                        new TierLoot(11, ItemType.Armor, 0.06),
                        new TierLoot(12, ItemType.Armor, 0.06),
                        new TierLoot(5, ItemType.Ring, 0.06),
                        new TierLoot(6, ItemType.Ring, 0.06),
                        new ItemLoot("Wine Cellar Incantation", 0.01),
                        new ItemLoot("Bes' Artifact Pet Stone", 0.005),
                        new ItemLoot("Tomb Snake Skin Unlocker", 0.005),
                        new ItemLoot("Ascension Ankh x5", 0.005),
                        new ItemLoot("PriestST2", 0.05),
                        new ItemLoot("Ring of the Pyramid", 0.05),
                        new ItemLoot("Tome of Holy Protection", 0.05)
                    )
            )
           .Init("Tomb Boss Anchor",
              new State(
                 new ConditionalEffect(ConditionEffectIndex.Invincible),
                 new SuicideAfterAbsorbing(3)
                 )
              )
           .Init("Pyramid Artifact 1",
              new State(
                 new Prioritize(
                    new Orbit(1, 3, 30, "Tomb Defender")
                 ),
                    new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000)
                 )
                 )
            .Init("Pyramid Artifact 2",
                new State(
                    new State("Normal",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Support")
                        ),
                        new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000),
                        new EntityNotExistsTransition("Tomb Support", 50, "Attacker Exist?")
                    ),
                    new State("Attacker Exist?",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Attacker")
                        ),
                        new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000),
                        new EntityNotExistsTransition("Tomb Attacker", 50, "Suicide")
                    ),
                    new State("Suicide",
                        new Suicide()
                    )
                )
            )
           .Init("Pyramid Artifact 3",
              new State(
                    new State("Normal",
                             new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Attacker")
                         ),
                         new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000),
                        new EntityNotExistsTransition("Tomb Attacker", 50, "Support Exist?")
                    ),
                    new State("Support Exist?",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Support")
                        ),
                        new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000),
                        new EntityNotExistsTransition("Tomb Support", 50, "Suicide")
                    ),
                        new State("Suicide",
                        new Suicide()
                 )
                )
            )
           .Init("Tomb Defender Statue",
              new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable)
                )
                    )
            .Init("Tomb Support Statue",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable)
                )
                    )
            .Init("Tomb Attacker Statue",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable)
                )
                    )
           .Init("Active Sarcophagus",
              new State(
                    new TombSarcophagus()
                ),
               new Threshold(0.0001,
         new ItemLoot("Tincture of Life", 0.2),
                  new ItemLoot("Tincture of Mana", 0.2),
                  new ItemLoot("Tincture of Defense", 0.2),
                 new ItemLoot("Tincture of Dexterity", 0.2),
                 new ItemLoot("Potion of Life", 0.05),
                 new ItemLoot("PriestST0", 0.05),
                 new ItemLoot("PriestST1", 0.05),
                 new ItemLoot("PriestST2", 0.05)
                 )
            )
           .Init("Beam Priestess",
                TombPriest(5, true),
        new Threshold(0.0001,
                new ItemLoot("Magic Potion", 0.2),
            new ItemLoot("Health Potion", 0.2),
                new ItemLoot("PriestST3", 0.005)
                   )
                   )
            .Init("Beam Priest",
                TombPriest(3, false),
        new Threshold(0.0001,
                new ItemLoot("Magic Potion", 0.2),
            new ItemLoot("Health Potion", 0.2),
                new ItemLoot("PriestST3", 0.005)
                   )
                   )
            .Init("Bloated Mummy",
                new State(
                    new TransformOnDeath("Scarab", 3, 4, 1),
                    new State("Normal",
                        new Prioritize(
                            new Follow(2, 7, 4)
                        ),
                        new State("Small",
                            new TombGuard(TombVolley.Ring(0, 6, -90, 60, 4000)),
                            new PlayerWithinTransition(8, "Grow")
                        ),
                        new State("Grow",
                            new ChangeSize(20, 160, 3000),
                            new State("Woken",
                                new TombGuard(
                                    TombVolley.Ring(0, 6, -90, 60, 0), TombVolley.Ring(0, 6, -90, 60, 0, at: 200),
                                    TombVolley.Aim(11, 0, 1, 0, 0), TombVolley.Aim(11, 0, 1, 0, 1200, at: 200),
                                    TombVolley.Aim(11, 1, 6, 34, 0), TombVolley.Aim(11, 1, 6, 34, 0, at: 200)),
                                new TimedTransition(3000, "Second")
                            ),
                            new State("Second",
                                new TombGuard(TombVolley.Ring(0, 6, -90, 60, 0), TombVolley.Aim(11, 0, 1, 0, 1000), TombVolley.Aim(11, 1, 6, 34, 2000)),
                                new TimedTransition(3000, "Third")
                            ),
                            new State("Third",
                                new TombGuard(TombVolley.Ring(0, 6, -90, 60, 0), TombVolley.Aim(11, 0, 1, 0, 600), TombVolley.Aim(11, 1, 6, 34, 0)),
                                new TimedTransition(3000, "Grown")
                            ),
                            new State("Grown",
                                new TombGuard(TombVolley.Ring(0, 6, -90, 60, 0), TombVolley.Aim(11, 0, 1, 0, 400), TombVolley.Aim(11, 1, 8, 34, 1200)),
                                new NoPlayerWithinTransition(12, "Dormant")
                            )
                        )
                    ),
                    new State("Dormant",
                        new PlayerWithinTransition(8, "Explode")
                    ),
                    new State("Explode",
                        new TombMummyBurst()
                    )
                )
            )
            .Init("Scarab",
                new State(
                    new Prioritize(
                        new Follow(2, 7, 0, land: true)
                    ),
                    new TombGuard(TombVolley.Ring(1, 6, -90, 60, 4000), TombVolley.Aim(1.4, 0, 2, 9, 1200), TombVolley.Aim(1.4, 1, 1, 0, 1200))
                    )
                    )
            .Init("Canopic Jar 1",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 0.25)
                ),
                JarPotion()
            )
            .Init("Canopic Jar 2",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 0.25)
                ),
                JarPotion()
            )
            .Init("Canopic Jar 3",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 0.25)
                ),
                JarPotion()
            )
            .Init("Canopic Jar 4",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 0.25)
                ),
                JarPotion()
            )
            .Init("Inactive Sarcophagus",
                new State(
                    new State("Waiting",
                        new AnyHitTransition("Insulted")
                    ),
                    new State("Insulted",
                        new TombSay("Treasure Sarcophagus", "Those who damage me may find great treasure, {PLAYER}, but the gods will not forget this insult!", 10),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "Hurt")
                    ),
                    new State("Hurt",
                        new HpLessTransition(0.95, "Jar 1")
                    ),
                    new State("Jar 1",
                        new TossObject("Canopic Jar 1", 7, angle: 0, coolDown: 5000000),
                        new HpLessTransition(0.875, "Jar 2")
                    ),
                    new State("Jar 2",
                        new TossObject("Canopic Jar 2", 6.5, angle: 45, coolDown: 5000000),
                        new HpLessTransition(0.75, "Jar 3")
                    ),
                    new State("Jar 3",
                        new TossObject("Canopic Jar 3", 6, angle: 90, coolDown: 5000000),
                        new HpLessTransition(0.625, "Jar 4")
                    ),
                    new State("Jar 4",
                        new TossObject("Canopic Jar 4", 5.5, angle: 135, coolDown: 5000000),
                        new HpLessTransition(0.5, "Jar 5")
                    ),
                    new State("Jar 5",
                        new TossObject("Canopic Jar 1", 5, angle: 180, coolDown: 5000000),
                        new HpLessTransition(0.375, "Jar 6")
                    ),
                    new State("Jar 6",
                        new TossObject("Canopic Jar 2", 4.5, angle: 225, coolDown: 5000000),
                        new HpLessTransition(0.25, "Jar 7")
                    ),
                    new State("Jar 7",
                        new TossObject("Canopic Jar 3", 4, angle: 270, coolDown: 5000000),
                        new HpLessTransition(0.125, "Jar 8")
                    ),
                    new State("Jar 8",
                        new TossObject("Canopic Jar 4", 3.5, angle: 315, coolDown: 5000000)
                    )
                    ),
                new Threshold(0.0001,
                new ItemLoot("Potion of Attack", 0.3),
                new ItemLoot("Potion of Speed", 0.3),
                new ItemLoot("Potion of Defense", 0.3),
                new ItemLoot("Greater Potion of Attack", 0.3),
                new ItemLoot("Greater Potion of Speed", 0.3),
                new ItemLoot("Greater Potion of Defense", 0.3),
                new TierLoot(8, ItemType.Armor, .08),
                new TierLoot(9, ItemType.Armor, .08),
                new TierLoot(9, ItemType.Weapon, .08),
                new TierLoot(10, ItemType.Weapon, .06),
                new TierLoot(4, ItemType.Ring, .08),
                new ItemLoot("PriestST0", 0.05),
                new ItemLoot("PriestST1", 0.05),
                new ItemLoot("PriestST2", 0.05)
                        )
            )
            .Init("Center Tomb Frost Turret",
                new State(
                    new TombGuard(TombVolley.Burst(10, 200, (k, at) => TombVolley.Aim(7, 0, 4, 80, 4000, at))
                        .Concat(TombVolley.Burst(10, 200, (k, at) => TombVolley.Aim(7, 0, 1, 0, 4000, at))).ToArray())
                        )
                        )
            .Init("Tomb Frost Turret",
                new State(
                    new TombGuard(TombVolley.Burst(10, 200, (k, at) => TombVolley.Aim(7.3, 0, 1, 0, 4000, at)))
                        )
                        )
            .Init("Center Tomb Fire Turret",
                new State(
                    new TombGuard(TombVolley.Ring(0, 3, -10, 10, 400, near: 10.4), TombVolley.Ring(0, 3, 110, 10, 400, near: 10.4),
                        TombVolley.Ring(0, 3, 230, 10, 400, near: 10.4))
                        )
                        )
            .Init("Tomb Fire Turret",
                new State(
                    new TombGuard(TombVolley.Aim(7.5, 0, 1, 0, 200))
                        )
                        )
            .Init("Center Tomb Thunder Turret",
                new State(
                    new TombGuard(TombVolley.Burst(3, 800, (k, at) => TombVolley.Aim(12.5, 0, 4, 90, 4000, at)))
                        )
                        )
            .Init("Tomb Thunder Turret",
                new State(
                    new TombGuard(TombVolley.Burst(12, 200, (k, at) => TombVolley.Ring(0, 2, -180 + 15 * k, 180, 5000, at)))
                        )
                        )
            .Init("Eagle Sentry",
                new State(
                    new Prioritize(
                        new Follow(0.8, 10, 1),
                        new Wander(0.7)
                        ),
                    new TombGuard(
                        new TombPhase(1, TombVolley.Ring(2, 5, -54, 72, 5000), TombVolley.Aim(9, 0, 3, 20, 3000, at: 3000), TombVolley.Aim(9, 2, 2, 1, 1200)),
                        new TombPhase(0.8, TombVolley.Ring(2, 6, -90, 60, 6000), TombVolley.Aim(9, 0, 3, 20, 3000, at: 3000), TombVolley.Aim(9, 2, 2, 1, 1200)),
                        new TombPhase(0.55, TombVolley.Ring(2, 5, -54, 72, 5000), TombVolley.Aim(9, 0, 3, 20, 3000, at: 3000), TombVolley.Aim(9, 2, 2, 1, 1200)),
                        new TombPhase(0.3, TombVolley.Ring(2, 6, -90, 60, 6000), TombVolley.Aim(9, 0, 3, 20, 3000, at: 3000), TombVolley.Aim(9, 2, 2, 1, 1200)),
                        new TombPhase(0.15, TombVolley.Ring(2, 7, 297, 51, 0), TombVolley.Aim(9, 0, 3, 20, 3000, at: 3000), TombVolley.Aim(9, 2, 2, 1, 1200)))
                        ),
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.2),
                    new ItemLoot("Health Potion", 0.2)
                    )
                        )
            .Init("Lion Archer",
                new State(
                    new Prioritize(
                        new Follow(.8, 14, 8.4),
                        new Wander(0.4)
                    ),
                    new TombGuard(
                        new TombPhase(1, TombVolley.Ring(3, 5, -54, 72, 6000), TombVolley.Aim(9.5, 0, 3, 9, 1000)),
                        new TombPhase(0.8, TombVolley.Ring(3, 5, -54, 72, 6000), TombVolley.Aim(9.5, 0, 3, 9, 1200)),
                        new TombPhase(0.55, TombVolley.Ring(3, 5, -54, 72, 6000), TombVolley.Aim(9.5, 0, 3, 9, 1200)),
                        new TombPhase(0.3, TombVolley.Ring(3, 5, -54, 72, 6000), TombVolley.Aim(9.5, 0, 2, 1, 1200)),
                        new TombPhase(0.15, TombVolley.Ring(3, 6, -90, 60, 6000), TombVolley.Aim(9.5, 0, 3, 9, 1000)))
                        ),
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.2),
                    new ItemLoot("Health Potion", 0.2)
                    )
                        )
            .Init("Jackal Priest",
                new State(
                    new Prioritize(
                        new Follow(.8, 14, 10),
                        new Wander(0.4)
                        ),
                    new TombGuard(
                        new TombPhase(1, TombVolley.Ring(0, 6, -90, 60, 6000), TombVolley.Aim(12, 0, 1, 0, 1200)),
                        new TombPhase(0.8, TombVolley.Ring(0, 6, -90, 60, 6000), TombVolley.Aim(12, 0, 1, 0, 1200)),
                        new TombPhase(0.55, TombVolley.Ring(0, 6, -90, 60, 6000), TombVolley.Aim(12, 0, 1, 0, 1000)),
                        new TombPhase(0.3, TombVolley.Ring(0, 6, -90, 60, 6000), TombVolley.Aim(12, 1, 1, 0, 1200)),
                        new TombPhase(0.15, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(12, 1, 1, 0, 1000)))
                        ),
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.2),
                    new ItemLoot("Health Potion", 0.2)
                    )
                        )
            .Init("Tomb Bomb Trap",
                new State(
                    new State("Armed",
                        new Grenade(4.2, 120, range: TombTraps.BlastOffset, fixedAngle: 0, coolDown: TombTraps.Every, flightMs: TombTraps.Flight)
                        ),
                    new State("Broken",
                        new Transform("Deactivated Tomb Bomb Trap")
                        )
                        )
                        )
            .Init("Tomb Bomb Trap Switch",
                new State(
                    new State("Waiting",
                        new PlayerWithinTransition(TombTraps.OnSwitch, "1", inGrace: true)
                        ),
                    new State("1",
                        new Taunt("1"),
                        new TimedTransition(TombTraps.Count, "2"),
                        new NoPlayerWithinTransition(TombTraps.OnSwitch, "Waiting", inGrace: true)
                    ),
                    new State("2",
                        new Taunt("2"),
                        new TimedTransition(TombTraps.Count, "3"),
                        new NoPlayerWithinTransition(TombTraps.OnSwitch, "Waiting", inGrace: true)
                    ),
                    new State("3",
                        new Taunt("3"),
                        new TimedTransition(TombTraps.Count, "Click"),
                        new NoPlayerWithinTransition(TombTraps.OnSwitch, "Waiting", inGrace: true)
                    ),
                    new State("Click",
                        new Taunt("*click*"),
                        new Order(TombTraps.Room, "Tomb Bomb Trap", "Broken"),
                        new TimedTransition(TombTraps.SwitchTurns, "Off")
                        ),
                    new State("Off",
                        new Transform("Deactivated Tomb Bomb Trap Switch")
                        )
                        )
                        )
            .Init("Deactivated Tomb Bomb Trap",
                new State(
                    )
                    )
            .Init("Blue Swarm Masters",
                new State(
                    new TombGuard(
                        new TombPhase(1, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(10, 0, 8, 45, 1400), TombVolley.Aim(10, 1, 1, 0, 1700)),
                        new TombPhase(0.6, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(10, 0, 8, 45, 1400), TombVolley.Aim(10, 1, 1, 0, 1700)),
                        new TombPhase(0.15, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(10, 2, 4, 25, 2000), TombVolley.Aim(10, 3, 1, 0, 2100))),
                    new State("Normal",
                        new Prioritize(
                            new Follow(0.3, 5, 3),
                            new Wander(0.3)
                        ),
                        new Spawn("Blue Swarm Minions", 8, 1),
                        new EntityNotExistsTransition("Blue Swarm Minions", 10, "Respawn")
                    ),
                    new State("Respawn",
                        new Spawn("Blue Swarm Minions", 1, coolDown: 4000),
                        new TimedTransition(100, "Normal")
                    )
                )
            )
            .Init("Blue Swarm Minions",
                new State(
                    new Prioritize(
                        new Protect(0.6, "Blue Swarm Masters"),
                        new Wander(0.3)
                    ),
                    new Shoot(2.8, count: 1, projectileIndex: 0, coolDown: 1400)
                )
            )
            .Init("Yellow Swarm Masters",
                new State(
                    new TombGuard(
                        new TombPhase(1, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(11, 0, 2, 9, 1200), TombVolley.Aim(11, 1, 1, 0, 600)),
                        new TombPhase(0.6, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(11, 0, 2, 9, 1200), TombVolley.Aim(11, 1, 1, 0, 600)),
                        new TombPhase(0.15, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(11, 2, 4, 25, 1200), TombVolley.Aim(11, 3, 1, 0, 600))),
                    new State("Normal",
                    new Prioritize(
                        new Follow(0.3, 5, 3),
                        new Wander(0.3)
                    ),
                    new Spawn("Yellow Swarm Minions", 8, 1),
                    new EntityNotExistsTransition("Yellow Swarm Minions", 10, "Respawn")
                ),
                new State("Respawn",
                    new Spawn("Yellow Swarm Minions", 1, coolDown: 4000),
                    new TimedTransition(100, "Normal")
                )
            )
            )
            .Init("Yellow Swarm Minions",
                new State(
                    new Prioritize(
                        new Protect(0.6, "Yellow Swarm Masters"),
                        new Wander(0.3)
                    ),
                    new TombGuard(TombVolley.Aim(8.6, 0, 1, 0, 1200))
                )
            )
            .Init("Red Swarm Masters",
                new State(
                    new TombGuard(
                        new TombPhase(1, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(10, 0, 4, 25, 800), TombVolley.Aim(10, 1, 1, 0, 800)),
                        new TombPhase(0.6, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(10, 0, 4, 25, 800), TombVolley.Aim(10, 1, 1, 0, 800)),
                        new TombPhase(0.15, TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(10, 2, 4, 25, 800), TombVolley.Aim(10, 3, 1, 0, 800))),
                    new State("Normal",
                    new Prioritize(
                        new Follow(0.3, 5, 3),
                        new Wander(0.3)
                    ),
                    new Spawn("Red Swarm Minions", 8, 1),
                    new EntityNotExistsTransition("Red Swarm Minions", 10, "Respawn")
                ),
                new State("Respawn",
                    new Spawn("Red Swarm Minions", 1, coolDown: 4000),
                    new TimedTransition(100, "Normal")
                )
            )
            )
            .Init("Red Swarm Minions",
                new State(
                    new Prioritize(
                        new Protect(0.6, "Red Swarm Masters"),
                        new Wander(0.3)
                    ),
                    new TombGuard(TombVolley.Aim(9, 0, 2, 10, 800))
                )
            )
            .Init("Jackal Lord",
                new State(
                    new TombGuard(TombVolley.Ring(0, 6, -90, 60, 4000), TombVolley.Aim(9, 0, 2, 10, 1000)),
                    new State("Normal",
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new Spawn("Jackal Assassin", 1, 1),
                    new Spawn("Jackal Veteran", 1, 1),
                    new Spawn("Jackal Warrior", 1, 1),
                    new EntityNotExistsTransition("Jackal Assassin", 10, "Respawn Ass"),
                    new EntityNotExistsTransition("Jackal Veteran", 10, "Respawn Vet"),
                    new EntityNotExistsTransition("Jackal Warrior", 10, "Respawn Warr")
                ),
                new State("Respawn Ass",
                    new Spawn("Jackal Assassin", 1, coolDown: 4000),
                    new TimedTransition(100, "Normal")
                ),
                new State("Respawn Vet",
                    new Spawn("Jackal Veteran", 1, coolDown: 4000),
                    new TimedTransition(100, "Normal")
                ),
                new State("Respawn Warr",
                    new Spawn("Jackal Warrior", 1, coolDown: 4000),
                    new TimedTransition(100, "Normal")
                )
            )
            )
            .Init("Jackal Assassin",
                new State(
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new TombGuard(TombVolley.Aim(7.8, 0, 2, 9, 800))
                )
            )
            .Init("Jackal Veteran",
                new State(
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new TombGuard(TombVolley.Aim(6, 0, 1, 0, 1000))
                )
            )
            .Init("Jackal Warrior",
                new State(
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new TombGuard(TombVolley.Aim(8, 0, 2, 5, 1000))
                )
            )
            .Init("Tomb Support",
                new State(
                    new PassDamageOnDeath("Tomb Boss Anchor"),
                    new TombFight()
                ),
                new GuaranteedLoot(3, 0.1, 0,
                        new ItemLoot("Potion of Life", 1)
                    ),
                    new Threshold(0.01,
                        new TierLoot(10, ItemType.Weapon, 0.06),
                        new TierLoot(11, ItemType.Weapon, 0.06),
                        new TierLoot(12, ItemType.Weapon, 0.06),
                        new TierLoot(5, ItemType.Ability, 0.06),
                        new TierLoot(6, ItemType.Ability, 0.06),
                        new TierLoot(10, ItemType.Armor, 0.06),
                        new TierLoot(11, ItemType.Armor, 0.06),
                        new TierLoot(12, ItemType.Armor, 0.06),
                        new TierLoot(5, ItemType.Ring, 0.06),
                        new TierLoot(6, ItemType.Ring, 0.06),
                        new ItemLoot("Wine Cellar Incantation", 0.01),
                        new ItemLoot("Nut's Artifact Pet Stone", 0.005),
                        new ItemLoot("Tomb Snake Skin Unlocker", 0.005),
                        new ItemLoot("Ascension Ankh x5", 0.005),
                        new ItemLoot("PriestST1", 0.05),
                        new ItemLoot("Ring of the Sphinx", 0.05),
                        new ItemLoot("Pharaoh's Requiem", 0.05),
                        new ItemLoot("Mini Nut Archer Skin", 0.005)
                )
            )
            .Init("Sphinx Artifact 1",
                new State(
                    new Prioritize(
                        new Orbit(1, 3, 30, "Tomb Support")
                    ),
                    new Shoot(16, count: 1, shootAngle: 12, coolDown: 1500)
                )
            )
            .Init("Sphinx Artifact 2",
                new State(
                    new State("Normal",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Defender")
                        ),
                        new Shoot(16, count: 1, shootAngle: 12, coolDown: 1500),
                        new EntityNotExistsTransition("Tomb Defender", 50, "Attacker Exist?")
                    ),
                    new State("Attacker Exist?",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Attacker")
                        ),
                        new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000),
                        new EntityNotExistsTransition("Tomb Attacker", 50, "Suicide")
                    ),
                    new State("Suicide",
                        new Suicide()
                    )
                )
            )
            .Init("Sphinx Artifact 3",
                new State(
                    new State("Normal",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Attacker")
                        ),
                        new Shoot(16, count: 1, shootAngle: 12, coolDown: 1500),
                        new EntityNotExistsTransition("Tomb Attacker", 50, "Defender Exist?")
                    ),
                    new State("Defender Exist?",
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Defender")
                        ),
                        new Shoot(4, count: 1, shootAngle: 12, coolDown: 1000),
                        new EntityNotExistsTransition("Tomb Defender", 50, "Suicide")
                    ),
                    new State("Suicide",
                        new Suicide()
                    )
                )
            )
            .Init("Tomb Attacker",
                new State(
                    new PassDamageOnDeath("Tomb Boss Anchor"),
                    new TombFight()
                ),
                new GuaranteedLoot(3, 0.00001, 0,
                        new ItemLoot("Potion of Life", 1)
                ),
                new Threshold(0.00001,
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(12, ItemType.Weapon, 0.06),
                    new TierLoot(5, ItemType.Ability, 0.06),
                    new TierLoot(6, ItemType.Ability, 0.06),
                    new TierLoot(10, ItemType.Armor, 0.06),
                    new TierLoot(11, ItemType.Armor, 0.06),
                    new TierLoot(12, ItemType.Armor, 0.06),
                    new TierLoot(5, ItemType.Ring, 0.06),
                    new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Geb's Artifact Pet Stone", 0.005),
                    new ItemLoot("Tomb Snake Skin Unlocker", 0.005),
                    new ItemLoot("Ascension Ankh x5", 0.005),
                    new ItemLoot("PriestST0", 0.05),
                    new ItemLoot("Ring of the Nile", 0.05),
                    new ItemLoot("Mini Geb Skin", 0.005)
            )
            )
                .Init("Nile Artifact 1",
                    new State(
                        new Prioritize(
                            new Orbit(1, 3, 30, "Tomb Attacker")
                        ),
                        new Shoot(12, count: 1, shootAngle: 12, coolDown: 1500)
                    )
                )
                .Init("Nile Artifact 2",
                    new State(
                        new State("Normal",
                            new Prioritize(
                                new Orbit(1, 3, 30, "Tomb Defender")
                            ),
                            new Shoot(12, count: 1, shootAngle: 12, coolDown: 1500),
                            new EntityNotExistsTransition("Tomb Defender", 50, "Support Exist?")
                        ),
                        new State("Support Exist?",
                            new Prioritize(
                                new Orbit(1, 3, 30, "Tomb Support")
                            ),
                            new Shoot(12, count: 1, shootAngle: 12, coolDown: 1000),
                            new EntityNotExistsTransition("Tomb Support", 50, "Suicide")
                        ),
                        new State("Suicide",
                            new Suicide()
                        )
                    )
                )
                .Init("Nile Artifact 3",
                    new State(
                        new State("Normal",
                            new Prioritize(
                                new Orbit(1, 3, 30, "Tomb Support")
                            ),
                            new Shoot(12, count: 1, shootAngle: 12, coolDown: 1500),
                            new EntityNotExistsTransition("Tomb Support", 50, "Defender Exist?")
                        ),
                        new State("Defender Exist?",
                            new Prioritize(
                                new Orbit(1, 3, 30, "Tomb Defender")
                            ),
                            new Shoot(12, count: 1, shootAngle: 12, coolDown: 1000),
                            new EntityNotExistsTransition("Tomb Defender", 50, "Suicide")
                        ),
                        new State("Suicide",
                            new Suicide()
                        )
                    )
                )
            ;

        private static ILootDef JarPotion()
        {
            return new OneOfLoot(1, Enumerable.Repeat("Magic Potion", 7).Concat(new[] { "Health Potion" }).ToArray());
        }

        private static State TombPriest(double orbit, bool priestess)
        {
            return new State(
                priestess
                    ? new TombPriestStages(TombPriests.PriestessName, TombPriests.PriestessYellowUnder, 10, 10,
                        "Interrupt our ceremony and we'll interrupt your life!", 3 / 12.0,
                        "The tomb's power... shall tend to my wounds...", 4 / 14.0)
                    : new TombPriestStages(TombPriests.PriestName, TombPriests.PriestYellowUnder, 0.1, 40,
                        "It flows through us like the great Nile itself!", 2 / 13.0,
                        "The tomb... shall tend to my wounds...", 3 / 12.0),
                new State("Ceremony",
                    new Prioritize(
                        new Orbit(0.6, orbit, TombPriests.HealRange, "Active Sarcophagus")
                    ),
                    new Shoot(12, count: 1, shootAngle: 12, coolDown: 1100, projectileIndex: 0),
                    new Shoot(14, count: 1, shootAngle: 12, coolDown: 2000, projectileIndex: 1),
                    new Heal(TombPriests.HealRange, "Support Beam", coolDown: TombPriests.HealEvery, amount: TombPriests.HealAmount),
                    new HpLessTransition(TombPriests.ExplodeUnder, "Flash"),
                    new EntityNotExistsTransition("Active Sarcophagus", TombPriests.HealRange, "Free")
                ),
                new State("Free",
                    new Prioritize(
                        new Follow(TombPriests.Chase, 15, 0)
                    ),
                    new Shoot(12, count: 1, shootAngle: 12, coolDown: 1100, projectileIndex: 0),
                    new Shoot(14, count: 1, shootAngle: 12, coolDown: 2000, projectileIndex: 1),
                    new HpLessTransition(TombPriests.ExplodeUnder, "Flash")
                ),
                new State("Flash",
                    new Flash(0xFF0000, 0.3, 3),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Shoot(12, count: 6, shootAngle: 60, fixedAngle: 270 + 150, projectileIndex: 0, coolDown: 10000),
                    new Prioritize(
                        new Follow(TombPriests.Chase, 15, 0)
                    ),
                    new TimedTransition(TombPriests.BurstAt, "Burst")
                ),
                new State("Burst",
                    new TombPriestBurst(priestess)
                )
            );
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
