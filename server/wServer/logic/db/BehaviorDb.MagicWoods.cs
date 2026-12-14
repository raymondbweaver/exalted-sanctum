using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double T(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private const uint MwYellow = 0xfff962;
        private const int Wake = 12;

        private static ILootDef[] LesserFairyLoot()
        {
            return new ILootDef[] { new ItemLoot("Health Potion", 0.05), new ItemLoot("Magic Potion", 0.05) };
        }

        private static ILootDef[] StandardFairyLoot()
        {
            return new ILootDef[] { new ItemLoot("Fairy Dust", 0.1) };
        }

        private static ILootDef[] GreaterFairyLoot()
        {
            return new ILootDef[]
            {
                new TierLoot(5, ItemType.Weapon, 0.04),
                new TierLoot(6, ItemType.Weapon, 0.02),
                new TierLoot(4, ItemType.Armor, 0.04),
                new TierLoot(5, ItemType.Armor, 0.02),
                new ItemLoot("2HuntressST2", 0.005),
                new ItemLoot("2HuntressST3", 0.005)
            };
        }

        private static State Chaser(double speed, double range, params IStateChildren[] attacks)
        {
            var children = new IStateChildren[attacks.Length + 1];
            children[0] = new Prioritize(new Follow(T(speed), acquireRange: Wake, range: range), new Wander(T(speed) / 2));
            attacks.CopyTo(children, 1);
            return new State(children);
        }

        private static State Keeper(double speed, double distance, params IStateChildren[] attacks)
        {
            var children = new IStateChildren[attacks.Length + 1];
            children[0] = new Prioritize(new StayBack(T(speed), distance), new StayCloseToSpawn(T(speed) / 2, 3));
            attacks.CopyTo(children, 1);
            return new State(children);
        }

        private static State Circler(double speed, params IStateChildren[] attacks)
        {
            var children = new IStateChildren[attacks.Length + 1];
            children[0] = new Prioritize(new StayCloseToSpawn(T(speed), 2), new Wander(T(speed)));
            attacks.CopyTo(children, 1);
            return new State(children);
        }

        private static State Dasher(double radius, int damage, int period)
        {
            return new State(
                new Prioritize(new Charge(T(15), Wake, period), new Wander(T(2.83))),
                new PulseAoe(radius, damage, period)
                );
        }

        private static State Popper(double speed, double near, int count, int flashes)
        {
            return new State(
                new State("chase",
                    new Prioritize(new Follow(T(speed), acquireRange: Wake, range: 0), new Wander(T(speed) / 2)),
                    new PlayerWithinTransition(near, flashes > 0 ? "flash" : "pop")
                    ),
                new State("flash",
                    new Flash(0xff4800, 0.2, flashes),
                    new TimedTransition(200 * flashes, "pop")
                    ),
                new State("pop",
                    new Shoot(10, count: count, shootAngle: 360.0 / count, projectileIndex: 0, coolDown: 10000),
                    new Timed(100, new Suicide())
                    )
                );
        }

        private static State Boomeranger(double speed, int ring, int ringGap, bool movesInRings)
        {
            return new State(
                new State("chase",
                    new Prioritize(new Orbit(T(speed), 3, Wake), new Follow(T(speed), acquireRange: Wake, range: 3)),
                    new Shoot(Wake, projectileIndex: 0, coolDown: 803),
                    new TimedTransition(3000, "rings")
                    ),
                new State("rings",
                    movesInRings ? (IStateChildren) new Prioritize(new Orbit(T(speed), 3, Wake), new Wander(T(speed) / 2)) : new StayCloseToSpawn(0.1, 30),
                    new Shoot(32, count: ring, shootAngle: ringGap, projectileIndex: 1, coolDown: 1002),
                    new TimedTransition(8000, "chase")
                    )
                );
        }

        private _ MagicWoods = () => Behav()
            .Init("MW Fountain Spirit",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("hidden",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(16, "greeting")
                        ),
                    new State("greeting",
                        new Taunt("Ah, so you are the guest I have felt the presence of! Strike my flowing waters and I shall richly reward you!"),
                        new DamageTakenTransition(0.00001, "fountain")
                        ),
                    new State("awake",
                        new MwFountainSpawns(new Cooldown(5000, 1000), 3, 12),
                    new State("fountain",
                        new Taunt("In an eternity with US!"),
                        new MwStarLob(10, 4.5, 85, 1600, 2000, 30),
                        new State("shut",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(1000, "armored")
                            ),
                        new State("armored",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new HpLessTransition(0.875, "emerge")
                            )
                        ),
                    new State("fight",
                        new State("emerge",
                            new Flash(0x88d4fe, 0.2, 20),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new MwClearTiles(4, MwFountainPieces()),
                            new MwGrow(60, 10, 200, 150),
                            new MwHeal(1000, 600),
                            new TimedTransition(3800, "emerge rest")
                            ),
                        new State("emerge rest",
                            new Flash(0x88d4fe, 0.2, 20),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(4100, "choose")
                            ),
                        new State("choose",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new RandomTransition(0, "rings", "darting", "blasts", "chase", "mystical")
                            ),
                        new State("rings",
                            new ShootTurning(30, 8, 45, 2, turn: 11.25, coolDown: 400),
                            new Shoot(20, projectileIndex: 3, predictive: 1, coolDown: 1000),
                            new TimedTransition(10000, "rest")
                            ),
                        new State("darting",
                            new Prioritize(new Orbit(T(5), 4, 20), new Follow(T(5), acquireRange: 20, range: 4)),
                            new Shoot(20, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 1408),
                            new TimedTransition(10000, "rest")
                            ),
                        new State("blasts",
                            new Shoot(20, count: 4, shootAngle: 20, projectileIndex: 7, coolDown: 1210),
                            new ShootTurning(30, 9, 40, 8, startAngle: 200, turn: 20, coolDown: 2828),
                            new TimedTransition(10000, "rest")
                            ),
                        new State("chase",
                            new Prioritize(new Follow(T(6), acquireRange: 20, range: 1), new Wander(T(3))),
                            new Shoot(20, count: 5, shootAngle: 12, projectileIndex: 1, coolDown: 1000),
                            new TimedTransition(10000, "rest")
                            ),
                        new State("mystical",
                            new Shoot(30, count: 3, shootAngle: 120, projectileIndex: 4, coolDown: 600),
                            new Shoot(30, count: 3, shootAngle: 120, projectileIndex: 5, coolDown: 600, coolDownOffset: 200),
                            new Shoot(30, count: 3, shootAngle: 120, projectileIndex: 6, coolDown: 600, coolDownOffset: 400),
                            new Shoot(4, count: 3, shootAngle: 10, projectileIndex: 9, coolDown: 800),
                            new TimedTransition(10000, "rest")
                            ),
                        new State("rest",
                            new Flash(0x88d4fe, 0.2, 20),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ReturnToSpawn(speed: T(5)),
                            new TimedTransition(4000, "choose")
                            )
                        )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Potion of Dexterity", 0.5),
                    new ItemLoot("Fairy Dust", 0.5),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Spirit Staff", 0.01),
                    new ItemLoot("Enchantment Orb", 0.01),
                    new ItemLoot("Woodland Robe", 0.01),
                    new ItemLoot("Fairy Ring", 0.01),
                    new ItemLoot("Shield of Flowing Clarity", 0.002),
                    new ItemLoot("2HuntressST0", 0.005),
                    new ItemLoot("2HuntressST1", 0.005),
                    new ItemLoot("Fountain Child Pet Stone", 0.002),
                    new TierLoot(5, ItemType.Weapon, 0.2),
                    new TierLoot(6, ItemType.Weapon, 0.15),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(2, ItemType.Ability, 0.15),
                    new TierLoot(3, ItemType.Ability, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Armor, 0.2),
                    new TierLoot(5, ItemType.Armor, 0.15),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(2, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ring, 0.08),
                    new TierLoot(4, ItemType.Ring, 0.04)
                    )
            )

            .Init("MW Gharr", Chaser(5.0, 1, new Shoot(12, projectileIndex: 0, coolDown: 400)), LesserFairyLoot())
            .Init("MW Iatho", Dasher(1, 50, 2810), LesserFairyLoot())
            .Init("MW Ril", Boomeranger(3.54, 6, 60, false), LesserFairyLoot())
            .Init("MW Zhiar", Keeper(7.5, 5, new MwConeShoot(12, 2, 20, 0, new Cooldown(1100, 300))), LesserFairyLoot())
            .Init("MW Orothi", Popper(5.0, 2.5, 6, 0), LesserFairyLoot())
            .Init("MW Uoro", new State(new Wander(T(10)), new Shoot(10, count: 3, shootAngle: 25, projectileIndex: 0, coolDown: 5200)), LesserFairyLoot())
            .Init("MW Drac", new State(new Wander(T(3.5)), new Shoot(8, count: 5, shootAngle: 72, projectileIndex: 0, coolDown: 3500)), LesserFairyLoot())
            .Init("MW Seus", Chaser(4.0, 2,
                new Shoot(10, projectileIndex: 0, coolDown: 1200),
                new Shoot(2.5, projectileIndex: 1, coolDown: 1200)), LesserFairyLoot())
            .Init("MW Serl", new State(
                new Prioritize(new Swirl(T(7), 4, Wake), new Wander(T(4))),
                new Shoot(12, projectileIndex: 0, coolDown: 802)), LesserFairyLoot())
            .Init("MW Sek", new State(
                new State("still", new PlayerWithinTransition(Wake, "chase")),
                new State("chase",
                    new Follow(T(7), acquireRange: 30, range: 0),
                    new Shoot(1.5, projectileIndex: 0, coolDown: 200))), LesserFairyLoot())
            .Init("MW Lorz", new State(
                new Prioritize(new Follow(T(6.5), acquireRange: Wake, range: 3), new Wander(T(3))),
                new State("one", new Shoot(8, projectileIndex: 0, coolDown: 10000), new TimedTransition(801, "two")),
                new State("two", new Shoot(8, count: 2, shootAngle: 40, projectileIndex: 0, coolDown: 10000), new TimedTransition(801, "one"))
                ), LesserFairyLoot())
            .Init("MW Tal", Circler(3.5, new MwLob(2, 45, 1600, 10, MwYellow, new Cooldown(700, 150))), LesserFairyLoot())
            .Init("MW Radph", new State(
                new Prioritize(new Orbit(T(5.4), 1.5, 10, "MW Vorv"), new Wander(T(2))),
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new MwHeal(40, 3000, 8, "MW Vorv", "MW Eango")), LesserFairyLoot())
            .Init("MW Issz", new State(
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new State("guard",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new Orbit(T(3.55), 2.5, 12, "MW Utanu"),
                    new EntityNotExistsTransition("MW Utanu", 12, "free")
                    ),
                new State("free",
                    new Prioritize(
                        new Orbit(T(3.55), 2, 6, "MW Deyst"),
                        new Follow(T(3.55), acquireRange: Wake, range: 0),
                        new Wander(T(2))))), LesserFairyLoot())
            .Init("MW Lauk", Chaser(5.5, 2, new Shoot(6, count: 3, shootAngle: 10, projectileIndex: 0, predictive: 1, coolDown: 1000)), LesserFairyLoot())

            .Init("MW Tiar", Chaser(3.5, 1, new Shoot(11, projectileIndex: 0, coolDown: 1003)), StandardFairyLoot())
            .Init("MW SayIt", Dasher(3, 70, 3410), StandardFairyLoot())
            .Init("MW Laen", Boomeranger(7.5, 5, 72, false), StandardFairyLoot())
            .Init("MW Rilr", Keeper(2.5, 5.5, new MwConeShoot(11, 3, 20, 0, new Cooldown(1500, 300))), StandardFairyLoot())
            .Init("MW Risrr", Popper(6.0, 2.5, 8, 2), StandardFairyLoot())
            .Init("MW Ehoni", new State(new Wander(T(6.5)), new Shoot(11, count: 5, shootAngle: 25, projectileIndex: 0, coolDown: 5218)), StandardFairyLoot())
            .Init("MW Odaru", new State(new Wander(T(3.5)), new Shoot(9, count: 7, shootAngle: 51, projectileIndex: 0, coolDown: new Cooldown(3500, 300))), StandardFairyLoot())
            .Init("MW Yimi", new State(
                new Prioritize(new Follow(T(2.07), acquireRange: Wake, range: 6), new StayCloseToSpawn(T(1), 3)),
                new Shoot(11, count: 2, shootAngle: 9, projectileIndex: 0, coolDown: 804)), StandardFairyLoot())
            .Init("MW Scheev", new State(
                new State("charge",
                    new Prioritize(new Follow(T(6.5), acquireRange: Wake, range: 1), new Wander(T(3))),
                    new Shoot(9, projectileIndex: 0, coolDown: 802),
                    new TimedTransition(4000, "armored")),
                new State("armored",
                    new Flash(0x0adec5, 0.3, 10),
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new StayCloseToSpawn(T(3), 2),
                    new TimedTransition(3000, "charge"))), StandardFairyLoot())
            .Init("MW Iawa", Chaser(4.0, 0, new Shoot(2, count: 6, shootAngle: 60, projectileIndex: 0, coolDown: 1664)), StandardFairyLoot())
            .Init("MW Eati", Chaser(6.4, 1,
                new Shoot(7, count: 2, shootAngle: 11, projectileIndex: 0, coolDown: 1807),
                new Shoot(7, count: 2, shootAngle: 11, projectileIndex: 1, coolDown: 1807)), StandardFairyLoot())
            .Init("MW Vorck", Circler(2.5, new MwLob(4, 75, 1600, 10, MwYellow, 4417)), StandardFairyLoot())
            .Init("MW Eango", new State(
                new Prioritize(new Orbit(T(2.7), 2.5, 10, "MW Vorv"), new Wander(T(1.5))),
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new MwHeal(50, 5000, 8, "MW Vorv")), StandardFairyLoot())
            .Init("MW Deyst", new State(
                new Shoot(1.5, projectileIndex: 0, coolDown: 200),
                new State("guard",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new Orbit(T(3.9), 4, 12, "MW Utanu"),
                    new EntityNotExistsTransition("MW Utanu", 12, "free")),
                new State("free",
                    new Prioritize(new Follow(T(3.9), acquireRange: Wake, range: 0), new Wander(T(2))))), StandardFairyLoot())
            .Init("MW Yangu", new State(
                new StayCloseToSpawn(T(2.83), 2),
                new Shoot(8, count: 2, shootAngle: 10, projectileIndex: 0, predictive: 1, coolDown: 1500),
                new TransformOnDeath("MW Lauk", 2, 3)), StandardFairyLoot())

            .Init("MW Itani", Chaser(2.0, 1, new Shoot(12, projectileIndex: 0, coolDown: 1609)), GreaterFairyLoot())
            .Init("MW Eendi", Dasher(5, 80, 4008), GreaterFairyLoot())
            .Init("MW Oeti", Boomeranger(5.0, 4, 90, true), GreaterFairyLoot())
            .Init("MW Queq", Keeper(2.5, 6.5, new MwConeShoot(11, 4, 20, 0, new Cooldown(2100, 500))), GreaterFairyLoot())
            .Init("MW Rayr", Popper(7.0, 2.5, 8, 4), GreaterFairyLoot())
            .Init("MW Darq", new State(new Wander(T(3.5)), new Shoot(8, count: 7, shootAngle: 25, projectileIndex: 0, coolDown: 5218)), GreaterFairyLoot())
            .Init("MW Idrae", Chaser(1.5, 5, new Shoot(8, count: 9, shootAngle: 40, projectileIndex: 0, coolDown: 3844)), GreaterFairyLoot())
            .Init("MW Oshyu", new State(
                new Prioritize(new Orbit(T(5), 3, Wake), new Follow(T(5), acquireRange: Wake, range: 3)),
                new Shoot(16, count: 5, shootAngle: 72, projectileIndex: 0, coolDown: 601)), GreaterFairyLoot())
            .Init("MW Iri", Circler(1.5, new MwLob(6, 105, 1600, 10, MwYellow, 5000)), GreaterFairyLoot())
            .Init("MW Vorv", new State(
                new State("still", new PlayerWithinTransition(Wake, "charge")),
                new State("charge",
                    new Prioritize(new Follow(T(6.5), acquireRange: 20, range: 1), new Wander(T(2))),
                    new Shoot(8, projectileIndex: 1, coolDown: 201),
                    new Shoot(8, count: 2, shootAngle: 15, projectileIndex: 0, coolDown: 401))), GreaterFairyLoot())
            .Init("MW Utanu", new State(
                new Prioritize(new StayBack(T(1.5), 5), new StayCloseToSpawn(T(0.7), 3)),
                new MwConeShoot(5, 5, 8, 0, 1500)), GreaterFairyLoot())
            .Init("MW Urake", new State(
                new StayCloseToSpawn(T(1.41), 2),
                new Shoot(8, projectileIndex: 0, predictive: 1, coolDown: 2000),
                new TransformOnDeath("MW Yangu", 3, 4)), GreaterFairyLoot())
            .Init("MW Oalei", new State(
                new State("fight",
                    new Prioritize(new Follow(T(5), acquireRange: Wake, range: 3), new Wander(T(2))),
                    new Shoot(10, projectileIndex: 0, coolDown: 1002),
                    new HpLessTransition(0.5, "split")),
                new State("split",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Spawn("MW Yimi", 2, 1, 100000),
                    new Spawn("MW Seus", 2, 1, 100000),
                    new TimedTransition(4000, "late")),
                new State("late",
                    new Prioritize(new Follow(T(5), acquireRange: Wake, range: 3), new Wander(T(2))),
                    new Shoot(10, projectileIndex: 0, coolDown: 1002))), GreaterFairyLoot())
            .Init("MW Eashy", new State(
                new BackAndForth(T(4), 4),
                new Shoot(9, projectileIndex: 0, coolDown: 1029),
                new Spawn("MW Sek", 6, 0.5, 6000)), GreaterFairyLoot());

        private static string[] MwFountainPieces()
        {
            return MwClearTiles.Named("MW Big Fountain Top", "MW Fountain Inner", "AN BFoRpl");
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
