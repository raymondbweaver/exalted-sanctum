using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double LockerSpeed(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private static ILootDef[] LockerLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1),
                new Threshold(0.01,
                    new ItemLoot("Ghost Pirate Rum", 0.01),
                    new TierLoot(8, ItemType.Weapon, 0.02),
                    new TierLoot(4, ItemType.Ability, 0.02),
                    new TierLoot(8, ItemType.Armor, 0.02),
                    new TierLoot(4, ItemType.Ring, 0.01))
            };
        }

        private static ILootDef[] LockerSmallLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05),
                new Threshold(0.01, new ItemLoot("Ghost Pirate Rum", 0.005))
            };
        }

        private static State Dormant(int size, params IStateChildren[] fight)
        {
            return new State(
                new DormantOnDeath(),
                new State("start",
                    new DormantTransition(size, "dormant"),
                    new TimedTransition(0, "fight")),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new DormantWake(size, "rise")),
                new State("rise",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new TimedTransition(800, "fight")),
                new State("fight", fight));
        }

        private static State DormantSmoke(int size, params IStateChildren[] fight)
        {
            return new State(
                new DormantOnDeath(),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SleeperWake("rise")),
                new State("rise",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SmokeRise(size),
                    new TimedTransition(1200, "fight")),
                new State("fight", fight));
        }

        private _ DavyJones = () => Behav()
            .Init("Davy Jones",
                new State(
                    new DavyFight(),
                    new LockerDeath()),
                new Threshold(0.01,
                    new TierLoot(8, ItemType.Weapon, 0.3),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.3),
                    new TierLoot(8, ItemType.Armor, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new ItemLoot("Ghost Pirate Rum", 0.05),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.1),
                    new TierLoot(10, ItemType.Armor, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("Potion of Attack", 0.3),
                    new ItemLoot("Potion of Mana", 0.1),
                    new ItemLoot("Spirit Pet Stone", 0.002),
                    new ItemLoot("Lil' Davy Pet Stone", 0.002),
                    new ItemLoot("Spirit Dagger", 0.01),
                    new ItemLoot("Ghostly Prism", 0.01),
                    new ItemLoot("Quartermaster Scabbard", 0.01),
                    new ItemLoot("Spectral Cloth Armor", 0.01),
                    new ItemLoot("Captain's Ring", 0.01)
                    )
            )
            .Init("Ghost Lanturn Off",
                new State(
                    new LanternMend(),
                    new TransformOnDeath("Ghost Lanturn On")
                    )
            )
            .Init("Ghost Lanturn On",
                new State(
                    new State("lit", new TimedTransition(23200, "check")),
                    new State("check", new EntityExistsTransition("Ghost Lanturn Off", 30, "dark")),
                    new State("dark", new Transform("Ghost Lanturn Off"))
                    )
            )
            .Init("Ghost Pirate Sr",
                new State(
                    new PirateRise(),
                    new State("wait", new RisenTransition("fight")),
                    new State("fight",
                        new Follow(LockerSpeed(3.1), 12, 1),
                        new Shoot(6, count: 2, shootAngle: 20, projectileIndex: 0, coolDown: 1000),
                        new DavyHpLessTransition(0.5, "fight3")),
                    new State("fight3",
                        new Follow(LockerSpeed(3.1), 12, 1),
                        new Shoot(6, count: 3, shootAngle: 20, projectileIndex: 0, coolDown: 800))
                    )
            )
            .Init("Violent Spirit",
                Dormant(120,
                    new Prioritize(
                        new Charge(LockerSpeed(12), 8, 2000),
                        new Follow(LockerSpeed(2.8), 10, 1)),
                    new Shoot(2.4, count: 3, shootAngle: 5, projectileIndex: 0, coolDown: 400)),
                LockerSmallLoot()
            )
            .Init("Lil' Ghost Pirate",
                DormantSmoke(110,
                    new Follow(LockerSpeed(2.75), 10, 1),
                    new Shoot(2.2, projectileIndex: 0, coolDown: 200)),
                LockerSmallLoot()
            )
            .Init("Ghost of Roger",
                new State(
                    new Wander(LockerSpeed(0.75)),
                    new StayCloseToSpawn(LockerSpeed(0.75), 3),
                    new Reproduce("Lost Soul", 6, 7, coolDown: 1500),
                    new State("blasts",
                        new Shoot(13, projectileIndex: 0, predictive: 1, coolDown: 1400),
                        new Shoot(13, projectileIndex: 0, predictive: 1, coolDown: 1400, coolDownOffset: 200),
                        new Shoot(13, projectileIndex: 0, predictive: 1, coolDown: 1400, coolDownOffset: 400),
                        new ChanceTransition(1400, 1 / 88.0, "fans")),
                    new State("fans",
                        new Shoot(7, count: 5, shootAngle: 10, projectileIndex: 1, coolDown: 400),
                        new TimedTransition(1000, "blasts"))),
                LockerLoot()
            )
            .Init("Lost Soul",
                new State(
                    new State("chase",
                        new Follow(LockerSpeed(3.0), 12, 0),
                        new LostSoulReachTransition(1, 0.59, true, "burst2"),
                        new LostSoulReachTransition(1, 0.59, false, "burst")),
                    new State("burst",
                        new Shoot(3, count: 6, shootAngle: 60, projectileIndex: 0, fixedAngle: 0, coolDown: 10000),
                        new Suicide()),
                    new State("burst2",
                        new Shoot(3, count: 6, shootAngle: 60, projectileIndex: 0, fixedAngle: 0, coolDown: 10000),
                        new Shoot(3, count: 6, shootAngle: 60, projectileIndex: 0, fixedAngle: 0, coolDown: 10000),
                        new Suicide()))
            )
            .Init("School of Ghostfish",
                new State(
                    new Wander(LockerSpeed(2.26)),
                    new StayCloseToSpawn(LockerSpeed(2.26), 5),
                    new Shoot(6.2, count: 6, shootAngle: 60, projectileIndex: 0, coolDown: 1200)),
                LockerLoot()
            )
            .Init("GhostShip Rat",
                new State(
                    new Follow(LockerSpeed(2.8), 10, 1),
                    new Shoot(3, projectileIndex: 0, coolDown: 1200),
                    new Shoot(3, projectileIndex: 0, coolDown: 1200, coolDownOffset: 200)),
                LockerLoot()
            )
            .Init("Zombie Pirate Jr",
                new State(
                    new Follow(LockerSpeed(1.75), 10, 1),
                    new Shoot(7.1, count: 3, shootAngle: 11, projectileIndex: 0, coolDown: 800)),
                LockerLoot()
            )
            .Init("Zombie Pirate Sr",
                new State(
                    new State("idle",
                        new SetStyle("SetAlt1"),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new PlayerWithinTransition(2.3, "attack")),
                    new State("attack",
                        new SetStyle(""),
                        new Follow(LockerSpeed(4.5), 10, 1),
                        new Shoot(4.5, count: 2, shootAngle: 13, projectileIndex: 0, coolDown: 400),
                        new NoPlayerWithinTransition(4.5, "idle"))),
                LockerLoot()
            )
            .Init("Sunken Treasure",
                new State(
                    new State("whole",
                        new FlashRepeat(0x6075A0, 2.0, 1, 2000),
                        new HpLessTransition(0.375, "spill")),
                    new State("spill",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new FlashRepeat(0x6075A0, 2.0, 1, 2000),
                        new Spawn("Lost Soul", 30, 0.04, coolDown: 400))),
                new Threshold(0.01,
                    new ItemLoot("Ghost Pirate Rum", 0.05),
                    new TierLoot(8, ItemType.Weapon, 0.3),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.3),
                    new TierLoot(8, ItemType.Armor, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.04),
                    new TierLoot(5, ItemType.Ability, 0.04),
                    new TierLoot(9, ItemType.Armor, 0.08),
                    new ItemLoot("Potion of Wisdom", 0.4),
                    new ItemLoot("Potion of Attack", 0.25),
                    new ItemLoot("Spirit Pet Stone", 0.002),
                    new ItemLoot("Spirit Dagger", 0.008),
                    new ItemLoot("Ghostly Prism", 0.008),
                    new ItemLoot("Spectral Cloth Armor", 0.008),
                    new ItemLoot("Captain's Ring", 0.008))
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
