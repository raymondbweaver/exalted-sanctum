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
                    new Threshold(0.1,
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
                    new State("Normal",
                    new Prioritize(
                        new Follow(2, 7, 4)
                    ),
                    new Spawn("Scarab", 5, 1, coolDown: 5000),
                    new Shoot(14, count: 3, shootAngle: 12, projectileIndex: 0, coolDown: 1300),
                    new PlayerWithinTransition(2, "Explode"),
                        new State("Small",
                            new PlayerWithinTransition(8, "Grow")
                        ),
                        new State("Grow",
                            new ChangeSize(20, 160, 3000)
                        )
                    ),
                    new State("Explode",
                        new Flash(0xFF0000, .1, 10),
                        new Shoot(14, count: 36, shootAngle: 360 / 36, projectileIndex: 1, coolDown: 4000),
                        new TransformOnDeath("Scarab", 5, 7, 1),
                        new Suicide()
                    )
                )
            )
            .Init("Scarab",
                new State(
                    new Prioritize(
                        new Follow(2, 7, 0, land: true)
                    ),
                    new Shoot(1.4, count: 1, projectileIndex: 0, coolDown: 300),
                    new Shoot(1.4, count: 1, projectileIndex: 1, coolDown: 300)
                    )
                    )
            .Init("Canopic Jar 1",
                new State(
                        new TransformOnDeath("Scarab", 1, 1, 1)
                        ),
                    new ItemLoot("Magic Potion", 0.3),
                    new ItemLoot("Health Potion", 0.3)
                )
            .Init("Canopic Jar 2",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 1)
                ),
                new ItemLoot("Magic Potion", 0.3),
                new ItemLoot("Health Potion", 0.3)
            )
            .Init("Canopic Jar 3",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 1)
                ),
                new ItemLoot("Magic Potion", 0.3),
                new ItemLoot("Health Potion", 0.3)
            )
            .Init("Canopic Jar 4",
                new State(
                    new TransformOnDeath("Scarab", 1, 1, 1)
                ),
                new ItemLoot("Magic Potion", 0.3),
                new ItemLoot("Health Potion", 0.3)
            )
            .Init("Inactive Sarcophagus",
                new State(
                    new State("Waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(10, "Idle")
                    ),
                    new State("Idle",
                        new Taunt(0.99, "Those who damage me may find great treasure,{PLAYER}, but the gods will not forget this insult!"),
                        new HpLessTransition(0.99, "Spawning1")
                    ),
                    new State("Spawning1",
                        new TossObject("Canopic Jar 1", 5, angle: 45, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning2")
                    ),
                    new State("Spawning2",
                        new TossObject("Canopic Jar 2", 5, angle: 90, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning3")
                    ),
                    new State("Spawning3",
                        new TossObject("Canopic Jar 3", 5, angle: 135, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning4")
                    ),
                    new State("Spawning4",
                        new TossObject("Canopic Jar 4", 5, angle: 180, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning5")
                    ),
                    new State("Spawning5",
                        new TossObject("Canopic Jar 1", 5, angle: 225, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning6")
                    ),
                    new State("Spawning6",
                        new TossObject("Canopic Jar 2", 5, angle: 270, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning7")
                    ),
                    new State("Spawning7",
                        new TossObject("Canopic Jar 3", 5, angle: 315, coolDown: 5000000),
                        new TimedTransition(1000, "Spawning8")
                    ),
                    new State("Spawning8",
                        new TossObject("Canopic Jar 4", 5, angle: 360, coolDown: 5000000)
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
                    new Shoot(7.2, count: 5, shootAngle: 360 / 5, coolDown: 300)
                        )
                        )
            .Init("Tomb Frost Turret",
                new State(
                    new Shoot(11.2, count: 1, coolDown: 300)
                        )
                        )
            .Init("Center Tomb Fire Turret",
                new State(
                    new Shoot(6.4, count: 3, shootAngle: 360 / 3, coolDown: 300)
                        )
                        )
            .Init("Tomb Fire Turret",
                new State(
                    new Shoot(5, count: 1, coolDown: 300)
                        )
                        )
            .Init("Center Tomb Thunder Turret",
                new State(
                    new Shoot(20, count: 4, shootAngle: 360 / 4, coolDown: 300)
                        )
                        )
            .Init("Tomb Thunder Turret",
                new State(
                    new Shoot(12, count: 2, shootAngle: 360 / 2, coolDown: 300)
                        )
                        )
            .Init("Eagle Sentry",
                new State(
                    new Prioritize(
                        new Follow(0.8, 10, 1),
                        new Wander(0.7)
                        ),
                    new Shoot(6.3, count: 1, projectileIndex: 0, coolDown: 960),
                    new Shoot(6.3, count: 1, projectileIndex: 1, coolDown: 1160),
                    new Shoot(6.3, count: 1, projectileIndex: 2, coolDown: 1360)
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
                    new Shoot(8.4, count: 3, shootAngle: 12, projectileIndex: 0, coolDown: 1000),
                    new Shoot(8.4, count: 3, shootAngle: 12, projectileIndex: 1, coolDown: 1500),
                    new Shoot(12, count: 1, projectileIndex: 2, coolDown: 1700),
                    new Shoot(15, count: 5, fixedAngle: 360 / 5, projectileIndex: 3, coolDown: 2000)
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
                    new Shoot(18, count: 1, projectileIndex: 0, coolDown: 1000),
                    new Shoot(18, count: 1, projectileIndex: 1, coolDown: 1200)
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
                    new State("Normal",
                        new Prioritize(
                            new Follow(0.3, 5, 3),
                            new Wander(0.3)
                        ),
                        new Spawn("Blue Swarm Minions", 8, 1),
                        new Shoot(12, count: 1, projectileIndex: 0, coolDown: 1400),
                        new Shoot(12, count: 1, projectileIndex: 1, coolDown: 1700),
                        new Shoot(18, count: 1, projectileIndex: 2, coolDown: 2000),
                        new Shoot(18, count: 1, projectileIndex: 3, coolDown: 2100),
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
                    new State("Normal",
                    new Prioritize(
                        new Follow(0.3, 5, 3),
                        new Wander(0.3)
                    ),
                    new Spawn("Yellow Swarm Minions", 8, 1),
                    new Shoot(8, count: 1, projectileIndex: 0, coolDown: 1400),
                    new Shoot(8, count: 1, projectileIndex: 1, coolDown: 1700),
                    new Shoot(12, count: 1, projectileIndex: 2, coolDown: 2000),
                    new Shoot(12, count: 1, projectileIndex: 3, coolDown: 2100),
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
                    new Shoot(2.5, count: 1, projectileIndex: 0, coolDown: 1400)
                )
            )
            .Init("Red Swarm Masters",
                new State(
                    new State("Normal",
                    new Prioritize(
                        new Follow(0.3, 5, 3),
                        new Wander(0.3)
                    ),
                    new Spawn("Red Swarm Minions", 8, 1),
                    new Shoot(10, count: 1, projectileIndex: 0, coolDown: 1400),
                    new Shoot(14, count: 1, projectileIndex: 1, coolDown: 1700),
                    new Shoot(10, count: 1, projectileIndex: 2, coolDown: 2000),
                    new Shoot(14, count: 1, projectileIndex: 3, coolDown: 2100),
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
                    new Shoot(2.4, count: 1, projectileIndex: 0, coolDown: 1400)
                )
            )
            .Init("Jackal Lord",
                new State(
                    new State("Normal",
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new Spawn("Jackal Assassin", 1, 1),
                    new Spawn("Jackal Veteran", 1, 1),
                    new Spawn("Jackal Warrior", 1, 1),
                    new Shoot(8, count: 1, coolDown: 1400),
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
                    new Shoot(8, count: 1, coolDown: 1400)
                )
            )
            .Init("Jackal Veteran",
                new State(
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new Shoot(6.4, count: 1, coolDown: 1400)
                )
            )
            .Init("Jackal Warrior",
                new State(
                    new Prioritize(
                        new Follow(0.7, 7, 1),
                        new Wander(0.3)
                    ),
                    new Shoot(4.8, count: 1, coolDown: 1400)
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
                    new Threshold(0.1,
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
                    new TombPriestBurst()
                )
            );
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
