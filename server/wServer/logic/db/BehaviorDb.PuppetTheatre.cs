using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const uint PuppetRed = 0xffff0000, PuppetGold = 0xffffc600, PuppetWhite = 0xffffffff;

        private static ILootDef[] PuppetLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.2),
                new ItemLoot("Magic Potion", 0.2),
                new Threshold(0.01,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.03),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new ItemLoot("2SorcererST3", 0.0005))
            };
        }

        private static IStateChildren PuppetWalk(double tilesPerSecond)
        {
            double s = (tilesPerSecond - 0.74) / 5.55;
            return new Prioritize(
                new Follow(s, 9, 3),
                new Wander(s * 0.5)
                );
        }

        private static IStateChildren PuppetKeepAway(double tilesPerSecond, bool advance = true)
        {
            double s = (tilesPerSecond - 0.74) / 5.55;
            return advance
                ? new Prioritize(new StayBack(s, 3), new Follow(s, 9, 4), new Wander(s * 0.5))
                : new Prioritize(new StayBack(s, 3));
        }

        private static IStateChildren PuppetCircle()
        {
            return new Prioritize(
                new Orbit((3.0 - 0.74) / 5.55, 3, 9),
                new Wander(0.2)
                );
        }

        private static State MasterRound(string prefix, string cut, string cutTo)
        {
            var children = new System.Collections.Generic.List<IStateChildren> { new HpLessTransition(0.55, "clones") };
            if (cut != null) children.Add(new HpLessTransition(cut == "95" ? 0.95 : 0.80, cutTo));
            children.AddRange(new IStateChildren[] {
                new State(prefix + "spiral",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new ShootTurning(30, 4, 90, 3, startAngle: 180, turn: 10, coolDown: 400, unseen: true),
                    new ShootTurning(30, 4, 90, 3, startAngle: 275, turn: -10, coolDown: 400, unseen: true),
                    new MoveTo(0, 5, 0.5, once: true),
                    new TimedTransition(8000, prefix + "chase")
                    ),
                new State(prefix + "chase",
                    new Follow(0.77, 20, 2),
                    new Shoot(15, 1, projectileIndex: 2, coolDown: 450),
                    new TimedTransition(5000, prefix + "trio")
                    ),
                new State(prefix + "trio",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Taunt("Watch them dance, hero, as they drain your life away!"),
                    new PuppetSummon(new[] { "Puppet Wizard 2" }, 9, 0, first: true),
                    new PuppetSummon(new[] { "Puppet Knight 2" }, 9, 0, first: true),
                    new PuppetSummon(new[] { "Puppet Priest 2" }, 9, 0, first: true),
                    new TimedTransition(4000, prefix + "single")
                    ),
                new State(prefix + "single",
                    new ShootTurning(30, 4, 90, 3, startAngle: 180, turn: 10, coolDown: 400, unseen: true),
                    new TimedTransition(8000, prefix + "spiral")
                    ) });
            return new State(prefix, children.ToArray());
        }

        private _ PuppetTheatre = () => Behav()
            .Init("The Puppet Master",
                new State(
                    new TheatreDeath((theatre, host) => theatre.PuppetMasterDied(host)),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(6, "welcome")
                        ),
                    new State("welcome",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Welcome to the Final Act, my friends. My puppets require life essence in order to continue performing..."),
                        new TimedTransition(4030, "essence")
                        ),
                    new State("essence",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xFFFFFF, 0.2, 10),
                        new Taunt("It's not much, but your lives will have to do for now!"),
                        new TimedTransition(2000, "Aspiral")
                        ),
                    MasterRound("A", "95", "Bchase"),
                    MasterRound("B", "80", "Ctrio"),
                    MasterRound("C", null, null),
                    new State("clones",
                        new HpLessTransition(0.25, "final"),
                        new EntitiesNotExistsTransition(30, "final", "False Puppet Master"),
                        new State("vanish",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SetStyle("SetAlt1"),
                            new Taunt("Find me if you can hero, or die trying!"),
                            new PuppetSummon(new[] { "False Puppet Master" }, 5, 200, first: true),
                            new TimedTransition(3000, "guarded")
                            ),
                        new State("disguised",
                            new SetStyle(""),
                            new Wander(0.6),
                            new Shoot(15, 6, 60, 0, fixedAngle: 270, coolDown: 2500),
                            new Shoot(12, 3, 9, 2, coolDown: 2000),
                            new State("guarded",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "armored")
                                ),
                            new State("armored",
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new TimedTransition(3000, "guarded")
                                )
                            )
                        ),
                    new State("final",
                        new HpLessTransition(0.16, "dying"),
                        new ReturnToSpawn(true, 0.7),
                        new Taunt("Lucky guess hero, but I've run out of time to play games with you. It is time that you died!"),
                        new Flash(0xFFFFFF, 0.2, 10),
                        new State("brace",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new PuppetSummon(new[] { "Puppet Wizard 2" }, 9, 0, first: true),
                            new PuppetSummon(new[] { "Puppet Knight 2" }, 9, 0, first: true),
                            new PuppetSummon(new[] { "Puppet Priest" }, 9, 0, first: true),
                            new TimedTransition(3000, "act")
                            ),
                        new State("act",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new MoveTo(0, 1.4f, 0.5, once: true),
                            new ShootTurning(30, 4, 90, 3, startAngle: 180, turn: 10, coolDown: 400, unseen: true),
                            new ShootTurning(30, 4, 90, 3, startAngle: 275, turn: -10, coolDown: 400, unseen: true),
                            new PuppetSummon(new[] { "Puppet Wizard 2" }, 9, 5030),
                            new PuppetSummon(new[] { "Puppet Knight 2" }, 9, 5030),
                            new PuppetSummon(new[] { "Puppet Priest 2" }, 9, 5030)
                            )
                        ),
                    new State("dying",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("NO!!! This cannot be how my story ends!! I WILL HAVE MY ENCORE, HERO!"),
                        new TimedTransition(4000, "curtain")
                        ),
                    new State("curtain",
                        new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                        new TimedTransition(1, "gone")
                        ),
                    new State("gone",
                        new Suicide()
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Mark of the Puppet Master", 1),
                    new ItemLoot("Potion of Attack", 1),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new ItemLoot("Small Jester Argyle Cloth", 0.03),
                    new ItemLoot("Large Jester Argyle Cloth", 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.06),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Blueprint_132", 0.02),
                    new ItemLoot("Blueprint_278", 0.01),
                    new ItemLoot("Puppet Master Skin", 0.004),
                    new ItemLoot("Jester Skin", 0.004),
                    new ItemLoot("Tarot Card Pack", 0.05),
                    new ItemLoot("2SorcererST0", 0.01),
                    new ItemLoot("2SorcererST1", 0.01),
                    new ItemLoot("Marionette Ravager", 0.005),
                    new ItemLoot("Prism of Dancing Swords", 0.005),
                    new ItemLoot("Harlequin Armor", 0.005)
                    )
            )
            .Init("False Puppet Master",
                new State(
                    new State("fooling",
                        new Wander(0.5),
                        new Shoot(15, 6, 60, 0, fixedAngle: 270, coolDown: 3000),
                        new Shoot(12, 3, 9, 2, coolDown: 6000),
                        new HpLessTransition(0.75, "found")
                        ),
                    new State("found",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xFFFFFF, 0.5, 6),
                        new Taunt(0.2, "You may have killed me, but I am only a pretender.", "I hope you're ready for a plot twist!"),
                        new TimedTransition(3000, "ring")
                        ),
                    new State("ring",
                        new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                        new TimedTransition(1, "burst")
                        ),
                    new State("burst", new PuppetBurst())
                    ))
            .Init("Puppet Wizard 2",
                new State(
                    PuppetWalk(5.0),
                    new Shoot(30, 15, 24, 0, fixedAngle: 282, coolDown: 3000)
                    ), new ItemLoot("Health Potion", 0.2), new ItemLoot("Magic Potion", 0.2))
            .Init("Puppet Knight 2",
                new State(
                    PuppetWalk(5.0),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: 1000),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 3600)
                    ), new ItemLoot("Health Potion", 0.2), new ItemLoot("Magic Potion", 0.2), new Threshold(0.01, new TierLoot(7, ItemType.Armor, 0.04)))
            .Init("Puppet Priest", PuppetPriest(), new ItemLoot("Health Potion", 0.2), new ItemLoot("Magic Potion", 0.2))
            .Init("Puppet Priest 2", PuppetPriest(), new ItemLoot("Health Potion", 0.2), new ItemLoot("Magic Potion", 0.2))

            .Init("Oryx Puppet",
                new State(
                    new TheatreDeath((theatre, host) => theatre.OryxPuppetDied(host)),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(6.5, "likeness")
                        ),
                    new State("likeness",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Am I not an uncanny likeness of Oryx himself?"),
                        new TimedTransition(3000, "show")
                        ),
                    new State("show",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("You don't see the similarity? Well then, let me show you!"),
                        new Flash(0xFFFFFF, 0.2, 5),
                        new TimedTransition(3000, "superblasts")
                        ),
                    new State("superblasts",
                        new Shoot(12, 8, 20, 0, coolDown: 1000),
                        new State("open", new TimedTransition(1000, "braced")),
                        new State("braced", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(7000, "minions"))
                        ),
                    new State("minions",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new MoveTo(0, -1, 0.5, once: true),
                        new PuppetSummon(new[] { "Minion Puppet" }, 3, 1010, first: true),
                        new TimedTransition(6050, "grenades")
                        ),
                    new State("grenades",
                        new HpLessTransition(0.40, "held40"),
                        new Wander(0.95),
                        new PuppetThrow(8, 140, PuppetRed, 600),
                        new Shoot(10, 1, projectileIndex: 1, fixedAngle: 24, coolDown: 6400),
                        new Shoot(10, 1, projectileIndex: 1, fixedAngle: 153, coolDownOffset: 1600, coolDown: 6400),
                        new Shoot(10, 1, projectileIndex: 1, fixedAngle: 72, coolDownOffset: 3200, coolDown: 6400),
                        new Shoot(10, 1, projectileIndex: 1, fixedAngle: 215, coolDownOffset: 4800, coolDown: 6400)
                        ),
                    new State("held40",
                        new PuppetHold(0.40),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(true, 1.0),
                        new TimedTransition(1000, "south")
                        ),
                    new State("south",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new MoveTo(0, 7, 1.0, once: true),
                        new TimedTransition(1200, "guardians")
                        ),
                    new State("guardians",
                        new HpLessTransition(0.25, "held25"),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Taunt("I may not have all the power of Oryx, but my artifacts should still be enough to kill the likes of you!"),
                        new TossObject("Mini Guardian Element", 2, 0, coolDown: 999999),
                        new TossObject("Mini Guardian Element", 2, 90, coolDown: 999999),
                        new TossObject("Mini Guardian Element", 2, 180, coolDown: 999999),
                        new TossObject("Mini Guardian Element", 2, 270, coolDown: 999999),
                        OryxPuppetRings(1400)
                        ),
                    new State("held25",
                        new PuppetHold(0.25),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "rings")
                        ),
                    new State("rings",
                        new HpLessTransition(0.16, "nooo"),
                        OryxPuppetRings(0)
                        ),
                    new State("nooo",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Nooooo! This cannot be!"),
                        new TimedTransition(3000, "gone")
                        ),
                    new State("gone", new Suicide())
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Attack", 1),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(8, ItemType.Armor, 0.2),
                    new TierLoot(9, ItemType.Armor, 0.15),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new ItemLoot("Small Jester Argyle Cloth", 0.03),
                    new ItemLoot("Large Jester Argyle Cloth", 0.02),
                    new TierLoot(10, ItemType.Armor, 0.06),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Blueprint_278", 0.01),
                    new ItemLoot("Puppet Master Skin", 0.004),
                    new ItemLoot("Jester Skin", 0.004),
                    new ItemLoot("2SorcererST2", 0.01),
                    new ItemLoot("2SorcererST3", 0.01),
                    new ItemLoot("Marionette Ravager", 0.005),
                    new ItemLoot("Prism of Dancing Swords", 0.005),
                    new ItemLoot("Harlequin Armor", 0.005)
                    )
            )
            .Init("Minion Puppet",
                new State(
                    PuppetWalk(6.9),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 600),
                    new Shoot(8, 3, 9, 1, coolDown: 2200)
                    ), new ItemLoot("Health Potion", 0.2), new ItemLoot("Magic Potion", 0.2))
            .Init("Mini Guardian Element",
                new State(
                    new Orbit(2.2, 2, 10, "Oryx Puppet"),
                    new Shoot(10, 3, 16, 0, coolDown: 1400)
                    ))

            .Init("Archer Puppet",
                new State(
                    PuppetWalk(3.0),
                    new Shoot(9, 3, 14, 0, coolDown: 2000),
                    new Shoot(15, 1, projectileIndex: 1, coolDownOffset: 12000, coolDown: 24000)
                    ), PuppetLoot())
            .Init("Assassin Puppet",
                new State(
                    PuppetWalk(6.0),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 1000),
                    new PuppetThrow(8, 140, PuppetRed, 3600)
                    ), PuppetLoot())
            .Init("Bard Puppet",
                new State(
                    PuppetWalk(3.0),
                    new State("plain",
                        new Shoot(8, 3, 9, 0, coolDown: 1400),
                        new TimedTransition(6000, "buffed")
                        ),
                    new State("buffed",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ConditionalEffect(ConditionEffectIndex.Inspired),
                        new Shoot(12, 3, 9, 1, coolDown: 1400),
                        new Flash(0x2C6B80, 1.4, 4),
                        new TimedTransition(6000, "plain")
                        )
                    ), PuppetLoot())
            .Init("Druid Puppet",
                new State(
                    new State("human",
                        PuppetKeepAway(3.0),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: 800),
                        new HpLessTransition(0.5, "change")
                        ),
                    new State("change",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xFFFFFF, 0.2, 5),
                        new TimedTransition(800, "beast")
                        ),
                    new State("beast",
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new SetStyle("SetAlt1"),
                        PuppetKeepAway(3.0),
                        new Shoot(8, 3, 12, 1, coolDown: 800)
                        )
                    ), PuppetLoot())
            .Init("Healer Puppet",
                new State(
                    PuppetWalk(2.75),
                    new Shoot(9, 1, projectileIndex: 0, coolDown: 1000),
                    new Heal(4.8, "Healers", 4030, 100)
                    ), PuppetLoot())
            .Init("Huntress Puppet",
                new State(
                    PuppetWalk(4.5),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 1300),
                    new PuppetThrow(5, 0, PuppetRed, 1600, ConditionEffectIndex.Slowed, 1500)
                    ), PuppetLoot())
            .Init("Kensei Puppet",
                new State(
                    PuppetKeepAway(4.0),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 1000),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: 2200),
                    new PuppetSelfBlast(3.0, 60, 2200)
                    ), PuppetLoot())
            .Init("Mystic Puppet",
                new State(
                    PuppetKeepAway(2.5, false),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 800),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 1000)
                    ), PuppetLoot())
            .Init("Necromancer Puppet",
                new State(
                    PuppetKeepAway(2.5, false),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 800)
                    ), PuppetLoot())
            .Init("Ninja Puppet",
                new State(
                    PuppetWalk(3.2),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 1400)
                    ), PuppetLoot())
            .Init("Paladin Puppet",
                new State(
                    PuppetWalk(4.0),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 2000),
                    new Heal(0, "Self", 600, 175)
                    ), PuppetLoot())
            .Init("Rogue Puppet",
                new State(
                    new Shoot(9, 1, projectileIndex: 0, coolDown: 1000),
                    new State("waiting",
                        new SetStyle(""),
                        new PlayerWithinTransition(15, "seen")
                        ),
                    new State("seen",
                        new SetStyle(""),
                        new NoPlayerWithinTransition(15, "waiting"),
                        new TimedTransition(3000, "unseen")
                        ),
                    new State("unseen",
                        new SetStyle("SetAlt1"),
                        new Wander(0.7),
                        new TimedTransition(3000, "seen")
                        )
                    ), PuppetLoot())
            .Init("Samurai Puppet",
                new State(
                    PuppetWalk(3.0),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 1000),
                    new PuppetWall(8, 1, 2200)
                    ), PuppetLoot())
            .Init("Sorcerer Puppet",
                new State(
                    PuppetWalk(3.0),
                    new Shoot(9, 1, projectileIndex: 0, coolDown: 800),
                    new TossObject("Puppet Bomb", 4, coolDown: 9000, coolDownOffset: 2000)
                    ), PuppetLoot())
            .Init("Puppet Bomb",
                new State(
                    new Flash(0xE23006, 0.2, 5),
                    new State("lit", new TimedTransition(1600, "blow")),
                    new State("blow",
                        new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                        new PuppetSummon(new[] { "Sorc Bomb Thrower" }, 1, 0, first: true),
                        new TimedTransition(100, "spent")
                        ),
                    new State("spent", new Decay(0))
                    ))
            .Init("Sorc Bomb Thrower",
                new State(
                    new TossObject("Puppet Bomb 2", 4, coolDown: 999999, randomToss: true),
                    new TossObject("Puppet Bomb 2", 3, coolDown: 999999, coolDownOffset: 200, randomToss: true),
                    new Decay(3200)
                    ))
            .Init("Puppet Bomb 2",
                new State(
                    new Flash(0xE23006, 0.2, 5),
                    new State("lit", new TimedTransition(1600, "blow")),
                    new State("blow",
                        new Shoot(30, 10, 36, 1, fixedAngle: 0, coolDown: 10000),
                        new TimedTransition(100, "spent")
                        ),
                    new State("spent", new Decay(0))
                    ))
            .Init("Summoner Puppet",
                new State(
                    PuppetKeepAway(2.1),
                    new Shoot(9, 1, projectileIndex: 0, coolDown: 1600),
                    new Shoot(9, 1, projectileIndex: 1, coolDownOffset: 800, coolDown: 1600),
                    new PuppetSummon(new[] { "Warrior Puppet", "Mystic Puppet", "Huntress Puppet", "Necromancer Puppet", "Ninja Puppet",
                        "Healer Puppet", "Trickster Puppet", "Assassin Puppet", "Rogue Puppet" }, 2, new Cooldown(5500, 2500), first: true)
                    ), PuppetLoot())
            .Init("Trickster Puppet",
                new State(
                    PuppetCircle(),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 800),
                    new State("one",
                        new PuppetSummon(new[] { "Trickster Decoys" }, 1, 0, first: true),
                        new HpLessTransition(0.8, "two")
                        ),
                    new State("two",
                        new PuppetSummon(new[] { "Trickster Decoys" }, 1, 0, first: true)
                        )
                    ), PuppetLoot())
            .Init("Trickster Decoys",
                new State(
                    PuppetCircle(),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 800)
                    ))
            .Init("Warrior Puppet",
                new State(
                    new State("calm",
                        PuppetWalk(3.0),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: 2000),
                        new TimedTransition(4030, "berserk")
                        ),
                    new State("berserk",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Shoot(8, 1, projectileIndex: 1, coolDown: 200),
                        new TimedTransition(4030, "calm")
                        )
                    ), PuppetLoot())
            .Init("Puppet Wizard",
                new State(
                    PuppetWalk(5.0),
                    new ShootTurning(32, 15, 24, 0, startAngle: 282, coolDown: 2000, unseen: true)
                    ), PuppetLoot())
            .Init("Puppet Knight",
                new State(
                    PuppetWalk(5.0),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: 1000),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 3400)
                    ), PuppetLoot());

        private static State PuppetPriest()
        {
            return new State(
                new Orbit(0.6, 3, 15, "The Puppet Master"),
                new Heal(10, "Master", 5030, 75)
                );
        }

        private static State OryxPuppetRings(int offset)
        {
            return new State(
                new Shoot(12, 20, 18, 2, fixedAngle: 0, coolDownOffset: offset, coolDown: 4800),
                new Shoot(12, 18, 20, 2, fixedAngle: 0, coolDownOffset: offset + 1600, coolDown: 4800),
                new Shoot(12, 15, 24, 2, fixedAngle: 0, coolDownOffset: offset + 3200, coolDown: 4800)
                );
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
