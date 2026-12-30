using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string TemplePortal = "Mountain Temple Portal";

        private static readonly string[] TempleStatPots =
        {
            "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"
        };

        private static Prioritize TempleWalk(double tps, double near, double off = 0)
        {
            return off > 0
                ? new Prioritize(new StayBack(WetTps(tps), off), new Follow(WetTps(tps), 10, near), new StayCloseToSpawn(WetTps(tps), 6), new Wander(WetTps(1.5)))
                : new Prioritize(new Follow(WetTps(tps), 10, near), new StayCloseToSpawn(WetTps(tps), 6), new Wander(WetTps(1.5)));
        }

        private static readonly int[] SpawnCounts = { 1, 1, 2, 2, 8, 3, 2, 2 };

        private static void SpawnVolley(Entity h, RealmTime t, WetCtx c, int half)
        {
            int n = SpawnCounts[(c.K * 2 + half) % SpawnCounts.Length];
            Shots.Fan(h, t, 0, c.Aim, n, n == 1 ? 0 : 30);
        }

        private _ MountainTemple = () => Behav()
            .Init("Daichi the Fallen",
                new State(new DaichiFight()),
                new Threshold(0.001,
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(12, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.08),
                    new TierLoot(6, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.06),
                    new TierLoot(12, ItemType.Armor, 0.03),
                    new TierLoot(5, ItemType.Ring, 0.06),
                    new TierLoot(6, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Greater Potion of Defense", 1),
                    new OneOfLoot(1, TempleStatPots),
                    new OneOfLoot(1, TempleStatPots),
                    new ItemLoot("Potion of Life", 0.2),
                    new ItemLoot("Possessed Lantern Pet Stone", 0.005),
                    new ItemLoot("SamuraiST0", 0.01),
                    new ItemLoot("SamuraiST2", 0.01),
                    new ItemLoot("SamuraiST3", 0.01),
                    new ItemLoot("Wand of the Fallen", 0.005),
                    new ItemLoot("Orb of Aether", 0.005),
                    new ItemLoot("Jade Storm", 0.005),
                    new ItemLoot("Kaiken", 0.005)),
                new MarkLoot("Mark of Daichi", 0.01))
            .Init("Fire Elemental", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("Air Elemental", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("Water Elemental", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("Earth Elemental", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("circlingHorror", new State(new SoulblastRun()))
            .Init("Daichi Outro", new State(new TempleSoul()))
            .Init("Xil Hand", new State(new XilHand()))
            .Init("Corrupted Spearman",
                new State(
                    TempleWalk(6, 0.5),
                    new Shoot(20, 8, 45, 1, fixedAngle: 67.5, coolDown: 1000),
                    new Shoot(2.5, 3, 9, 0, coolDown: 1200)))
            .Init("Corrupted Bowman",
                new State(
                    TempleWalk(5, 4.5, 3),
                    new Shoot(10, 2, 9, 0, coolDown: 1600),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 2400)))
            .Init("Corrupted Caster",
                new State(
                    TempleWalk(5, 2),
                    new Shoot(20, 10, 36, 1, fixedAngle: 72, coolDown: 2000),
                    new Shoot(6.5, 1, projectileIndex: 0, coolDown: 1000)))
            .Init("Corrupted Monk",
                new State(
                    TempleWalk(3.5, 9, 6),
                    new WetScript(11,
                        WAt(1250, (h, t, c) => { Shots.Fan(h, t, 0, c.Aim); Shots.Fan(h, t, 1, c.Aim); }))))
            .Init("Corrupted Spawn",
                new State(
                    TempleWalk(5, 1.5),
                    new WetScript(10,
                        WAt(600, (h, t, c) => SpawnVolley(h, t, c, 0)),
                        WAt(400, (h, t, c) => SpawnVolley(h, t, c, 1)))))
            .Init("Mini Corrupted Armor",
                new State(
                    TempleWalk(3, 1.5),
                    new WetScript(10,
                        WAt(800, (h, t, c) => { if (WetScript.Dice.Next(13) < 4) Shots.Fan(h, t, 1, c.Aim, 3, 30); else Shots.Fan(h, t, 0, c.Aim, 3, 15); }))))
            .Init("Corrupted Armor",
                new State(
                    new WetScript(30, WAt(400, (h, t, c) => Shots.First(h, t, 1, 22.5 * c.K, 8, 45))),
                    new CorruptedArmorBolts()))
            .Init("Lantern Flicker", new State(new CandleFlicker()))
            .Init("MT Troom Chest",
                new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)),
                new Threshold(0.001,
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(12, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.08),
                    new TierLoot(6, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.06),
                    new TierLoot(12, ItemType.Armor, 0.03),
                    new TierLoot(5, ItemType.Ring, 0.06),
                    new TierLoot(6, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new OneOfLoot(1, TempleStatPots),
                    new ItemLoot("Possessed Lantern Pet Stone", 0.005),
                    new ItemLoot("SamuraiST1", 0.01),
                    new ItemLoot("SamuraiST2", 0.01),
                    new ItemLoot("SamuraiST3", 0.01),
                    new ItemLoot("Wand of the Fallen", 0.005),
                    new ItemLoot("Orb of Aether", 0.005),
                    new ItemLoot("Jade Storm", 0.005),
                    new ItemLoot("Kaiken", 0.005)));

        private _ MountainTemplePortalDrops = () => Behav()
            .AddLoot("Skull Knight", new PortalDrop(TemplePortal, 1))
            .AddLoot("Floral Tiger", new PortalDrop(TemplePortal, PortalHero))
            .AddLoot("Tundra Golem", new PortalDrop(TemplePortal, PortalHero));
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
