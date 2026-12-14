using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double SewerSpeed(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private static ILootDef[] SewerLoot()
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
                    new ItemLoot("2AssassinST2", 0.0005),
                    new ItemLoot("2AssassinST3", 0.0005))
            };
        }

        private _ ToxicSewers = () => Behav()
            .Init("DS Bat",
                new State(
                    new State("charge",
                        new Follow(SewerSpeed(6.3), 10, 1),
                        new Shoot(7, projectileIndex: 0, coolDown: 600),
                        new TimedTransition(1200, "stop")),
                    new State("stop",
                        new Shoot(7, projectileIndex: 0, coolDown: 600),
                        new TimedTransition(1000, "charge"))),
                SewerLoot()
            )
            .Init("DS Rat",
                new State(
                    new Wander(SewerSpeed(2.0)),
                    new StayCloseToSpawn(SewerSpeed(2.0), 6),
                    new Shoot(10, count: 3, shootAngle: 35, projectileIndex: 0, coolDown: 600)),
                SewerLoot()
            )
            .Init("DS Natural Slime God",
                new State(
                    new Prioritize(
                        new Follow(SewerSpeed(5.0), 10, 4.4),
                        new Wander(SewerSpeed(1.0))),
                    new Shoot(11, count: 5, shootAngle: 10, projectileIndex: 0, coolDown: 1000, leadMs: 1100),
                    new Shoot(14, projectileIndex: 1, coolDown: 600, leadMs: 1100)),
                new ItemLoot("Health Potion", 0.2),
                new ItemLoot("Magic Potion", 0.2),
                new Threshold(0.01,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.03),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new ItemLoot("Potion of Defense", 0.1),
                    new ItemLoot("2AssassinST2", 0.0005),
                    new ItemLoot("2AssassinST3", 0.0005))
            )
            .Init("DS Goblin Peon",
                new State(
                    new Prioritize(
                        new StayBack(SewerSpeed(4.2), 4),
                        new Follow(SewerSpeed(4.2), 10, 5),
                        new Wander(SewerSpeed(1.5))),
                    new Shoot(7, count: 2, shootAngle: 15, projectileIndex: 0, coolDown: 400)),
                SewerLoot()
            )
            .Init("DS Goblin Warlock",
                new State(
                    new Prioritize(
                        new Follow(SewerSpeed(2.5), 10, 6),
                        new Wander(SewerSpeed(1.0))),
                    new Shoot(13, count: 3, shootAngle: 20, projectileIndex: 0, coolDown: 600)),
                SewerLoot()
            )
            .Init("DS Goblin Sorcerer",
                new State(
                    new Prioritize(
                        new Follow(SewerSpeed(5.0), 12, 7),
                        new Wander(SewerSpeed(1.5))),
                    new Shoot(14, projectileIndex: 0, coolDown: 600),
                    new Grenade(3, 60, range: 12, coolDown: 2000, flightMs: 1600)),
                SewerLoot()
            )
            .Init("DS Goblin Brute",
                new State(
                    new Prioritize(
                        new Follow(SewerSpeed(4.5), 12, 1),
                        new Wander(SewerSpeed(1.5))),
                    new Shoot(8, count: 2, shootAngle: 15, projectileIndex: 0, coolDown: 1000),
                    new Shoot(8, count: 2, shootAngle: 15, projectileIndex: 1, coolDown: 1000),
                    new Shoot(8, count: 2, shootAngle: 15, projectileIndex: 2, coolDown: 1000)),
                SewerLoot()
            )
            .Init("DS Goblin Knight",
                new State(
                    new State("stand",
                        new Shoot(9, projectileIndex: 0, coolDown: 800),
                        new HpLessTransition(0.6667, "charge")),
                    new State("charge",
                        new Charge(SewerSpeed(6.0), 9, coolDown: 2000),
                        new Shoot(9, projectileIndex: 0, coolDown: 400))),
                SewerLoot()
            )
            .Init("DS Alligator",
                new State(
                    new State("wait",
                        new PlayerWithinTransition(9, "charge")),
                    new State("charge",
                        new Charge(SewerSpeed(9.0), 10),
                        new TimedTransition(1000, "flash")),
                    new State("flash",
                        new Flash(0xFFFF0000, 0.2, 4),
                        new TimedTransition(800, "fire")),
                    new State("fire",
                        new Shoot(13, projectileIndex: 0, coolDown: 400),
                        new TimedTransition(2300, "rest")),
                    new State("rest",
                        new PlayerWithinTransition(2, "flash"),
                        new TimedTransition(3000, "charge"))),
                SewerLoot()
            )
            .Init("DS Brown Slime",
                new State(
                    new Prioritize(
                        new Follow(SewerSpeed(3.0), 10, 3),
                        new Wander(SewerSpeed(1.0))),
                    new Shoot(10, projectileIndex: 0, coolDown: 800),
                    new SewerTrail("DS Brown Slime Trail", 600)),
                SewerLoot()
            )
            .Init("DS Brown Slime Trail",
                new State(
                    new SewerPuddle(0.75, 65, 400, 4000),
                    new Shoot(10, projectileIndex: 0, coolDown: 1410)))
            .Init("DS Yellow Slime",
                new State(
                    new Prioritize(
                        new Follow(SewerSpeed(3.0), 10, 3),
                        new Wander(SewerSpeed(1.0))),
                    new Shoot(10, count: 8, shootAngle: 45, projectileIndex: 0, fixedAngle: 180, coolDown: 1410),
                    new SewerTrail("DS Yellow Slime Trail", 1000)),
                SewerLoot()
            )
            .Init("DS Yellow Slime Trail",
                new State(
                    new SewerPuddle(0.75, 40, 400, 4000, ConditionEffectIndex.Silenced, 3000),
                    new Shoot(10, count: 4, shootAngle: 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1410)))
            .Init("DS Fly",
                new State(
                    new Wander(SewerSpeed(1.5)),
                    new StayCloseToSpawn(SewerSpeed(1.5), 3)))
            .Init("DS Radioactive Fly",
                new State(
                    new Wander(SewerSpeed(1.5)),
                    new StayCloseToSpawn(SewerSpeed(1.5), 3)))
            .Init("DS Sewer Dummy",
                new State())
            .Init("DS Golden Rat",
                new State(
                    new State("roam",
                        new Wander(SewerSpeed(2.0)),
                        new StayCloseToSpawn(SewerSpeed(2.0), 5),
                        new PlayerWithinTransition(8, "seen")),
                    new State("seen",
                        new Taunt(true, "Squeek!"),
                        new TimedTransition(2000, "run")),
                    new State("run",
                        new StayBack(SewerSpeed(7.0), 30),
                        new NoPlayerWithinTransition(18, "gone"),
                        new TimedTransition(13000, "gone")),
                    new State("gone",
                        new Decay(0))),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("2AssassinST2", 0.01),
                    new ItemLoot("2AssassinST3", 0.01),
                    new ItemLoot("Murky Toxin", 0.01))
            )
            .Init("DS Gulpord the Slime God",
                new State(
                    new SewersDeath(),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(7, "wake")),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xFFFF0000, 1, 1),
                        new TimedTransition(1200, "orbit")),
                    new State("phase1",
                        new HpLessTransition(0.4, "split"),
                        new State("orbit",
                            new SewerCircle(3.5, 3.0, 0),
                            new Shoot(20, count: 3, shootAngle: 20, projectileIndex: 0, coolDown: 600, coolDownOffset: 600),
                            new Shoot(20, projectileIndex: 1, angleOffset: 180, coolDown: 200, coolDownOffset: 600),
                            new State("orbit shut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1200, "orbit open")),
                            new State("orbit open",
                                new TimedTransition(6800, "still"))),
                        new State("still",
                            new SewerGoTo(0, 0, 4.8),
                            new ShootTurning(20, 5, 72, 0, startAngle: 224, turn: 8, coolDownOffset: 600, coolDown: 400, unseen: true),
                            new ShootTurning(20, 5, 72, 0, startAngle: 240, turn: 8, coolDownOffset: 600, coolDown: 400, unseen: true),
                            new Shoot(20, count: 16, shootAngle: 22.5, projectileIndex: 2, fixedAngle: 270, coolDown: 3000, coolDownOffset: 600),
                            new State("still shut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1200, "still open")),
                            new State("still open",
                                new TimedTransition(6800, "orbit")))),
                    new State("split",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new SewerGoTo(0, 0, 5),
                        new State("split wait",
                            new TimedTransition(1200, "split shrink")),
                        new State("split shrink",
                            new ChangeSize(-26, 0),
                            new TimedTransition(600, "split clones")),
                        new State("split clones",
                            new ChangeSize(-26, 0),
                            new SewerSpawnHere("DS Gulpord M1", "DS Gulpord M2"),
                            new TimedTransition(1000, "hidden")),
                        new State("hidden",
                            new ChangeSize(-26, 0),
                            new EntitiesNotExistsTransition(40, "return", "DS Gulpord M1", "DS Gulpord M2", "DS Gulpord S1", "DS Gulpord S2",
                                "DS Gulpord S3", "DS Gulpord S4"))),
                    new State("return",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(25, 120),
                        new TimedTransition(1000, "last")),
                    new State("last",
                        new ChangeSize(25, 120),
                        new ConditionalEffect(ConditionEffectIndex.StunImmune),
                        new Follow(SewerSpeed(4.0), 30, 1),
                        new Shoot(20, count: 3, shootAngle: 20, projectileIndex: 0, coolDown: 800, coolDownOffset: 600),
                        new Shoot(20, projectileIndex: 1, angleOffset: 180, coolDown: 200, coolDownOffset: 600),
                        new Shoot(20, count: 16, shootAngle: 22.5, projectileIndex: 2, fixedAngle: 270, coolDown: 3000, coolDownOffset: 600),
                        new State("last shut",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "last open")),
                        new State("last open"))),
                new Threshold(0.01,
                    new ItemLoot("Mark of Gulpord", 1),
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Defense", 1),
                    new TierLoot(7, ItemType.Weapon, 0.2),
                    new TierLoot(8, ItemType.Weapon, 0.15),
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new TierLoot(3, ItemType.Ring, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Blueprint_116", 0.02),
                    new ItemLoot("Slurp Knight Skin", 0.005),
                    new ItemLoot("Turtle Skin Unlocker", 0.005),
                    new ItemLoot("Tarot Card Pack", 0.05),
                    new ItemLoot("2AssassinST0", 0.01),
                    new ItemLoot("2AssassinST1", 0.01),
                    new ItemLoot("Void Blade", 0.005),
                    new ItemLoot("Murky Toxin", 0.005))
            )
            .Init("DS Gulpord M1", GulpordMedium(-11, "DS Gulpord S1", "DS Gulpord S2"))
            .Init("DS Gulpord M2", GulpordMedium(11, "DS Gulpord S3", "DS Gulpord S4"))
            .Init("DS Gulpord S1", GulpordSmall(-11, 0, false, 180))
            .Init("DS Gulpord S2", GulpordSmall(0, -11, true, 90))
            .Init("DS Gulpord S3", GulpordSmall(11, 0, false, 0))
            .Init("DS Gulpord S4", GulpordSmall(0, 11, true, 270))
            .Init("DS Master Rat",
                new State(
                    new State("wait",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(6, "taunt")),
                    new State("taunt",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Taunt("Adventurer of the realms atop, let me test your strength!"),
                        new TimedTransition(2400, "phase1")),
                    new State("phase1",
                        new HpLessTransition(0.70, "phase2"),
                        new SewerCircle(2, 2.0, 0, true),
                        new Shoot(20, projectileIndex: 1, coolDown: 400)),
                    new State("phase2",
                        new HpLessTransition(0.35, "phase3"),
                        new SewerCircle(4, 3.0, float.NaN, true),
                        new Shoot(20, projectileIndex: 1, coolDown: 400),
                        new ShootTurning(20, 4, 90, 0, startAngle: 195, turn: 15, coolDown: 600, unseen: true)),
                    new State("phase3",
                        new HpLessTransition(0.05, "beaten"),
                        new SewerCircle(8, 6.0, float.NaN, true),
                        new Shoot(20, projectileIndex: 1, coolDown: 200),
                        new Shoot(20, projectileIndex: 0, coolDown: 400)),
                    new State("beaten",
                        new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                        new Taunt("Impressive skill, it looks like the Nexus is still in good hands!"),
                        new TimedTransition(2400, "gift")),
                    new State("gift",
                        new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                        new Taunt("Here, take this for your trouble."),
                        new TimedTransition(200, "box")),
                    new State("box",
                        new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                        new SewerBoxOnCentre("DS Master Rat Box"),
                        new TimedTransition(100, "done")),
                    new State("done",
                        new ConditionalEffect(ConditionEffectIndex.Invincible, true)))
            )
            .Init("DS Master Rat Box",
                new State(
                    new State("show",
                        new Flash(0xFF0000FF, 1, 3),
                        new TimedTransition(200, "shut")),
                    new State("shut",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(11, 150),
                        new TimedTransition(3000, "open")),
                    new State("open")),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Power Pizza", 0.1),
                    new TierLoot(8, ItemType.Armor, 0.2),
                    new TierLoot(9, ItemType.Armor, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new ItemLoot("2AssassinST0", 0.02),
                    new ItemLoot("2AssassinST1", 0.02),
                    new ItemLoot("Turtle Skin Unlocker", 0.005),
                    new ItemLoot("Void Blade", 0.01))
            )
            .Init("DS Orange Turtle", SewerTurtle())
            .Init("DS Red Turtle", SewerTurtle())
            .Init("DS Purple Turtle", SewerTurtle())
            .Init("DS Blue Turtle", SewerTurtle());

        private static State SewerTurtle()
        {
            return new State(
                new Wander(SewerSpeed(0.5)),
                new StayCloseToSpawn(SewerSpeed(0.5), 3));
        }

        private static State GulpordMedium(double dx, string smallA, string smallB)
        {
            return new State(
                new State("out",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SetStyle("SetAlt1"),
                    new ChangeSize(-16, 80),
                    new SewerGoTo(dx, 0, 10),
                    new TimedTransition(1000, "show")),
                new State("show",
                    new SetStyle(""),
                    new Flash(0xFFFF0000, 1, 1),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ChangeSize(15, 155),
                    new SewerGoTo(dx, 0, 5),
                    new TimedTransition(1200, "still")),
                new State("fight",
                    new HpLessTransition(0.0002, "split"),
                    new State("still",
                        new SewerGoTo(dx, 0, 5),
                        new ShootTurning(20, 4, 90, 0, startAngle: 190, turn: 10, coolDownOffset: 600, coolDown: 400, unseen: true),
                        new ShootTurning(20, 4, 90, 0, startAngle: 210, turn: 10, coolDownOffset: 600, coolDown: 400, unseen: true),
                        new Shoot(20, count: 12, shootAngle: 30, projectileIndex: 2, fixedAngle: 270, coolDown: 3000, coolDownOffset: 600),
                        new State("still shut",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "still open")),
                        new State("still open",
                            new TimedTransition(6800, "sway"))),
                    new State("sway",
                        new SewerSway(dx, 0, false, 3.64, 2.0, 1000),
                        new Shoot(20, count: 5, shootAngle: 20, projectileIndex: 1, coolDown: 800, coolDownOffset: 600),
                        new Shoot(20, count: 5, shootAngle: 20, projectileIndex: 1, angleOffset: 180, coolDown: 800, coolDownOffset: 600),
                        new State("sway shut",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "sway open")),
                        new State("sway open",
                            new TimedTransition(6800, "still")))),
                new State("split",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new ChangeSize(-16, 40),
                    new State("split wait",
                        new TimedTransition(1200, "split out")),
                    new State("split out",
                        new SewerSpawnHere(smallA, smallB),
                        new TimedTransition(200, "split gone")),
                    new State("split gone",
                        new Decay(0))));
        }

        private static State GulpordSmall(double poolX, double poolY, bool across, double innerDeg)
        {
            double ix = 4 * System.Math.Cos(innerDeg * System.Math.PI / 180), iy = 4 * System.Math.Sin(innerDeg * System.Math.PI / 180);
            return new State(
                new State("out",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SetStyle("SetAlt1"),
                    new ChangeSize(-16, 0),
                    new SewerGoTo(poolX, poolY, 8),
                    new EntitiesNotExistsTransition(40, "ready", "DS Gulpord M1", "DS Gulpord M2")),
                new State("ready",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SetStyle("SetAlt1"),
                    new TimedTransition(1200, "inner sink")),
                new State("cycle",
                    new HpLessTransition(0.0003, "die"),
                    new State("inner",
                        new State("inner sink",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ChangeSize(-41, 0),
                            new TimedTransition(600, "inner hide")),
                        new State("inner hide",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SetStyle("SetAlt1"),
                            new SewerGoTo(ix, iy, 30),
                            new TimedTransition(600, "inner show")),
                        new State("inner show",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new SetStyle(""),
                            new ChangeSize(30, 120),
                            new SewerGoTo(ix, iy, 30),
                            new TimedTransition(600, "inner go")),
                        new State("inner go",
                            new ChangeSize(30, 120),
                            new SewerCircle(4, 4.0, innerDeg),
                            new SewerShootFromCentre(0, 0, 400),
                            new SewerShootFromCentre(0, 24, 400),
                            new SewerShootFromCentre(2, 180, 400),
                            new TimedTransition(6260, "outer sink"))),
                    new State("outer",
                        new State("outer sink",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ChangeSize(-41, 0),
                            new TimedTransition(600, "outer hide")),
                        new State("outer hide",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SetStyle("SetAlt1"),
                            new SewerGoTo(poolX, poolY, 30),
                            new TimedTransition(600, "outer show")),
                        new State("outer show",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new SetStyle(""),
                            new ChangeSize(30, 120),
                            new SewerGoTo(poolX, poolY, 30),
                            new TimedTransition(600, "outer go")),
                        new State("outer go",
                            new ChangeSize(30, 120),
                            new SewerSway(poolX, poolY, across, 3.64, 2.0, 200),
                            new Shoot(20, count: 8, shootAngle: 45, projectileIndex: 1, fixedAngle: 270, coolDown: 800),
                            new TimedTransition(6260, "inner sink")))),
                new State("die",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new ChangeSize(-16, 8),
                    new TimedTransition(1400, "gone")),
                new State("gone",
                    new Decay(0)));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
