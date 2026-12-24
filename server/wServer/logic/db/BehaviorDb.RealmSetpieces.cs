using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ RealmSetpieces = () => Behav()
            .Init("X Treasure Chest",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 1),
                    new State("Guarded",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Hidden",
                            new SetStyle("Invisible"),
                            new PlayerWithinTransition(1.5, "Crab1")
                            ),
                        new State("Crab1",
                            new InvisiToss("X Treasure Crab", 2.5, 0, coolDown: 100000),
                            new TimedTransition(400, "Watch1")
                            ),
                        new State("Watch1", new EntityNotExistsTransition("X Treasure Crab", 4, "Crab2")),
                        new State("Crab2",
                            new InvisiToss("X Treasure Crab", 2.5, 90, coolDown: 100000, coolDownOffset: 400),
                            new TimedTransition(800, "Watch2")
                            ),
                        new State("Watch2", new EntityNotExistsTransition("X Treasure Crab", 4, "Crab3")),
                        new State("Crab3",
                            new InvisiToss("X Treasure Crab", 2.5, 180, coolDown: 100000, coolDownOffset: 400),
                            new TimedTransition(800, "Watch3")
                            ),
                        new State("Watch3", new EntityNotExistsTransition("X Treasure Crab", 4, "Pause")),
                        new State("Pause", new TimedTransition(400, "Reveal"))
                        ),
                    new State("Reveal",
                        new SetStyle("Visible"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(5, 120),
                        new TimedTransition(3000, "Open")
                        ),
                    new State("Open")
                    ),
                new OneTierLoot(2, ItemType.Weapon),
                new OneTierLoot(1, ItemType.Ability),
                new OneTierLoot(1, ItemType.Armor),
                new OneTierLoot(1, ItemType.Ring),
                new ItemLoot("Health Potion", 1),
                new ItemLoot("Magic Potion", 1)
            )
            .Init("X Treasure Crab",
                new State(
                    new StayCloseToSpawn(0.05, 2),
                    new Shoot(8, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.33)
            )
            .Init("Admiral of Pirates",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 1),
                    new Prioritize(
                        new StayCloseToSpawn(0.3, 6),
                        new Follow(0.56, acquireRange: 9, range: 3),
                        new Wander(0.1)
                        ),
                    new Taunt(0.5, new Cooldown(10000, 2000),
                        "I'd throw you in a cannon and blow ye to smitherines, but I got too much debt to own a cannon!",
                        "My Finely crafted blade is the only thing I've got now! Ye debt collectors won't snatch it from my dead body!",
                        "I'll cut yer sailling budget till yer nothin' but a penny pinching landlubber!",
                        "This blade once cut down the finest of sea dogs, y'hear? I was a legend!",
                        "I'll have ye blown back down the history of miserable landlubbers!",
                        "My lady couldn't survive the wrath of the seas, and neither will you!") { BubbleTime = 6 },
                    new State("Hale",
                        new HpLessTransition(0.5, "Challenged"),
                        new State("Shots",
                            new Shoot(10, coolDown: 1000),
                            new Shoot(10, 2, 15, coolDown: 9000, coolDownOffset: 3500),
                            new TimedTransition(6900, "Bombs")
                            ),
                        new State("Bombs",
                            new Grenade(2, 12, 10, coolDown: 1000, flightMs: 1600),
                            new TimedTransition(4900, "Shots")
                            )
                        ),
                    new State("Challenged",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Flash(0xffff0000, 0.5, 4),
                        new Taunt("Now you've done it! A proper challenge for a pirate like me!") { BubbleTime = 6 },
                        new State("Volleys",
                            new Shoot(10, 2, 15, coolDown: 2000),
                            new Shoot(10, 3, 15, coolDown: 2000, coolDownOffset: 1000),
                            new TimedTransition(5900, "More bombs")
                            ),
                        new State("More bombs",
                            new Grenade(2, 12, 10, coolDown: 1000, flightMs: 1600),
                            new TimedTransition(4900, "Volleys")
                            )
                        )
                    ),
                new TierLoot(1, ItemType.Ability, 0.2),
                new ItemLoot("Health Potion", 0.3),
                new ItemLoot("Magic Potion", 0.3)
            )
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
