using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State ChambersScaled(State fight)
        {
            return new State(new ChambersHealthScale(), fight);
        }

        private static ILootDef[] ChambersColonyLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.3),
                new ItemLoot("Magic Potion", 0.3),
                new Threshold(0.01,
                    new ItemLoot("Potion of Attack", 0.3),
                    new ItemLoot("AssassinST3", 0.01))
            };
        }

        private static ILootDef[] ChambersTreasure(ILootDef own)
        {
            return new ILootDef[]
            {
                own,
                new ItemLoot("Wine Cellar Incantation", 0.05),
                new ItemLoot("Blueprint_129", 0.01),
                new ItemLoot("Blueprint_109", 0.01),
                new ItemLoot("Maw of Malignance Blueprint", 0.01),
                new ItemLoot("pD Spell", 0.01),
                new ItemLoot("pD Scepter", 0.01),
                new ItemLoot("pD Tome", 0.01),
                new ItemLoot("Maw of Malignance", 0.01),
                new ItemLoot("AssassinST2", 0.004),
                new TierLoot(10, ItemType.Weapon, 0.1),
                new TierLoot(11, ItemType.Weapon, 0.06),
                new TierLoot(10, ItemType.Armor, 0.1),
                new TierLoot(11, ItemType.Armor, 0.06),
                new TierLoot(5, ItemType.Ability, 0.05),
                new TierLoot(5, ItemType.Ring, 0.05)
            };
        }

        private _ ParasiteChambers = () => Behav()
            .Init("pD Barrel", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new RollingBarrel(speed: 7.5f, range: 7.5f, respawnMs: 2400, readyMs: 1800, flashMs: 1400, boom: "pD Barrel Explosion",
                    boomMs: 800, breaksPlayers: true, lateBlast: true)))

            .Init("pD Boss",
                new State(new NightmareColonyFight()),
                new MarkLoot("Mark of Parasitic Horrors", 0.01),
                new GuaranteedLoot(2, 0.01, 0, new ItemLoot("Potion of Mana", 1)),
                new Threshold(0.001, ChambersTreasure(new ItemLoot("AssassinST0", 0.004))))
            .Init("pD Boss Support", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true)))

            .Init("pD Blob Colony", ChambersScaled(Colony(second => new IStateChildren[]
            {
                new Grenade(3, 150, 8, coolDown: second ? 1400 : 2000, flightMs: 1600)
            },
                new ColonyPairs(5000, 4, 6, 15, "pD Blob", "pD Blob Guardian"),
                new ColonyLights())),
                ChambersColonyLoot())
            .Init("pD Pterasite Colony", ChambersScaled(Colony(second => new IStateChildren[0],
                new Spawn("pD Pterasite", 2, 1, 999999),
                new ColonyLights())),
                ChambersColonyLoot())
            .Init("pD Swarm Colony", ChambersScaled(Colony(second => new IStateChildren[]
            {
                new Shoot(20, projectileIndex: 1, fixedAngle: 0, coolDown: 1000),
                new Shoot(20, projectileIndex: 3, fixedAngle: 0, coolDown: 1000, coolDownOffset: 200),
                new Shoot(20, projectileIndex: 4, fixedAngle: 90, coolDown: 2000, coolDownOffset: 200),
                new Shoot(20, 4, 3, projectileIndex: 2, coolDown: 1400, coolDownOffset: 200)
            },
                new ColonyLights())),
                ChambersColonyLoot())
            .Init("pD Blob Scout", new State(
                new Shoot(15, 3, 45, projectileIndex: 0, coolDown: 2200),
                new Prioritize(new Follow(0.68, 15, 2), new Wander(0.4))))

            .Init("pD Maw", ChambersScaled(Host(0.37,
                new Shoot(20, 2, 0, projectileIndex: 0, coolDown: 800),
                new Shoot(20, 2, 0, projectileIndex: 1, coolDown: 800),
                new Shoot(3, 3, 20, projectileIndex: 2, coolDown: 800))))
            .Init("pD Tongue", ChambersScaled(Host(0.62,
                new State("Spread",
                    new Shoot(20, 7, 30, projectileIndex: 0, coolDown: 1200),
                    new Shoot(20, 6, 30, projectileIndex: 0, coolDown: 1200, coolDownOffset: 600),
                    new TimedTransition(3000, "Aimed")),
                new State("Aimed",
                    new Shoot(20, 2, 40, projectileIndex: 0, coolDown: 800),
                    new Shoot(20, projectileIndex: 0, coolDown: 800, coolDownOffset: 400),
                    new TimedTransition(3200, "Spread")))))
            .Init("pD Walker", ChambersScaled(Walker(0.59, new Shoot(20, projectileIndex: 0, coolDown: 400))))

            .Init("pD Blood Slurp", new State(
                new Shoot(10, 3, 9, projectileIndex: 0, coolDown: 1600),
                new Shoot(10, 6, 60, projectileIndex: 1, fixedAngle: 330, coolDown: 1600),
                new Shoot(10, 6, 60, projectileIndex: 1, fixedAngle: 0, coolDown: 1600, coolDownOffset: 400),
                new StayCloseToSpawn(0.1, 2),
                new Wander(0.1)),
                new ItemLoot("Health Potion", 0.3),
                new ItemLoot("Magic Potion", 0.3))
            .Init("pD Infested Chest", new State(),
                new ItemLoot("Potion of Mana", 1),
                new Threshold(0.001, ChambersTreasure(new ItemLoot("AssassinST1", 0.004))))
            .Init("Uninfected Chest", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true)),
                new ItemLoot("Infected Key", 1))

            .Init("pD Obstacle", new State(new ObstacleFuse()))
            .Init("pD Obstacle Explosion", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new RingOnce(0, 12, 30, 0, 15),
                new Decay(400)));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
