using System.Collections.Generic;
using System;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double TdTps(double tilesPerSecond)
        {
            return Math.Max(0, (tilesPerSecond - 0.74) / 5.55);
        }

        private static TdShot TdS(int id, int count = 1, double gap = 0, double turn = 0, double f = 0, double l = 0)
        {
            return new TdShot(id, count, gap, turn, f, l);
        }

        private static TdVolley TdV(int at, params TdShot[] shots)
        {
            return new TdVolley(at, shots);
        }

        private static IStateChildren TdChase(double tilesPerSecond, double keep)
        {
            return new Prioritize(
                new Follow(TdTps(tilesPerSecond), 10, keep),
                new Wander(TdTps(Math.Max(1.2, tilesPerSecond / 2))));
        }

        private static IStateChildren TdIdle(double tilesPerSecond)
        {
            return new Wander(TdTps(Math.Max(0.8, tilesPerSecond)));
        }

        private static ILootDef TdJelly()
        {
            return new ItemLoot("3D Jelly", 0.02);
        }

        private static ILootDef TdRing()
        {
            return new ItemLoot("Ring of Cubed Wisdom", 0.002);
        }

        internal static readonly string[] ThirdDimensionPlain =
        {
            "3D Archer", "3D Artificial", "3D Blaster", "3D Cube God", "3D Cube Sprite", "3D Decoy", "3D Defender", "3D Matriarch", "3D Overseer",
            "3D Paladin", "3D Rogue", "3D Sprite"
        };

        private _ ThirdDimension = () => Behav()

            .Init("3D Blaster 2",
                new State(TdChase(1.8, 5), new TdSalvo(9, 200, new[] { TdV(0, TdS(0)) })),
                TdJelly())
            .Init("3D Defender 2",
                new State(TdChase(2.5, 7), new TdSalvo(10, 1000, new[] { TdV(0, TdS(0)) })),
                TdJelly())
            .Init("3D Paladin 2",
                new State(TdChase(1.2, 5), new TdSalvo(8, 600, new[] { TdV(0, TdS(0)) })),
                TdJelly(), new ItemLoot("Small Hollow Square Cloth", 0.02), new ItemLoot("Large Hollow Square Cloth", 0.01))
            .Init("3D Overseer 2",
                new State(TdChase(2.9, 7), new TdSalvo(10, 1000, new[] { TdV(0, TdS(0)) })),
                TdJelly())
            .Init("3D Rogue 2",
                new State(TdChase(3.7, 3.5),
                    new TdSalvo(8, 4200, new[]
                    {
                        TdV(0, TdS(1), TdS(0, turn: -11, l: 0.75), TdS(0, turn: 11, l: -0.75)),
                        TdV(600, TdS(1), TdS(0, turn: -11, l: 0.75), TdS(0, turn: 11, l: -0.75))
                    }, aimEach: true)),
                TdJelly(), new ItemLoot("Small Pink Cube Cloth", 0.02), new ItemLoot("Large Pink Cube Cloth", 0.01))
            .Init("3D Trickster 2",
                new State(TdChase(3.5, 3.5), new TdSalvo(9, 400, new[] { TdV(0, TdS(0)) }),
                    new Spawn("3D Decoy 2", 2, 0, 3000)),
                TdJelly(), new ItemLoot("Small Cronus Square Cloth", 0.02), new ItemLoot("Large Cronus Square Cloth", 0.01))
            .Init("3D Trickster",
                new State(TdChase(3.5, 3.5), new TdSalvo(9, 400, new[] { TdV(0, TdS(0)) }),
                    new Spawn("3D Decoy", 2, 0, 3000)))
            .SameLootAs("3D Trickster", "3D Trickster 2")
            .Init("3D Decoy 2",
                new State(new Wander(TdTps(4)), new TdSalvo(9, 800, new[] { TdV(0, TdS(0)) }), new TdVanish(3000)))
            .Init("3D Square",
                new State(TdIdle(1.6), new TdSalvo(8, 1600, new[] { TdV(0, TdS(0, 2, 180)), TdV(400, TdS(0, 2, 180)), TdV(800, TdS(0, 2, 180)), TdV(1200, TdS(0, 2, 180)) }, snap: 45)),
                TdJelly(), TdRing())
            .Init("3D Sprite 2",
                new State(TdIdle(1.7), new TdSalvo(8, 6000, new[]
                {
                    TdV(0, TdS(1), TdS(0, 2, 45)), TdV(400, TdS(1), TdS(0, 2, 45)), TdV(800, TdS(1), TdS(0, 2, 45))
                }, aimEach: true)))
            .Init("3D Elemental",
                new State(TdChase(2.9, 4), new TdSalvo(9, 600, new[] { TdV(0, TdS(1, f: 1)), TdV(200, TdS(1, f: 1)), TdV(400, TdS(0, f: 1)) }, aimEach: true)),
                TdRing())
            .Init("3D Cube God 2",
                new State(TdIdle(0.9), new TdSalvo(12, 1200, new[] { TdV(0, TdS(2), TdS(1, 2, 45), TdS(0, 2, 90)) })))
            .Init("3D Cube Sprite 2",
                new State(TdIdle(0.9), new TdSalvo(10, 800, new[] { TdV(0, TdS(0, 2, 180), TdS(1, 2, 180, l: -0.5)) })))
            .Init("3D Puzzle Cube",
                new State(TdIdle(1.0), new TdSalvo(9, 800, new[] { TdV(0, TdS(0)) }), new Spawn("3D Puzzle Mini", 3, 1, 4000)),
                TdRing())
            .Init("3D Puzzle Mini",
                new State(TdChase(3.8, 5), new TdSalvo(9, 800, new[] { TdV(0, TdS(0)) })),
                TdRing())
            .Init("3D Rectangular Prism",
                new State(TdChase(3.5, 4), new TdSalvo(8, 800, new[] { TdV(0, TdS(0), TdS(0, l: -2), TdS(0, l: -4), TdS(0, l: -6)) })),
                TdRing())
            .Init("3D Matriarch 2",
                new State(TdChase(2.8, 8), new TdSalvo(12, 2400, new[]
                {
                    TdV(0, TdS(1)), TdV(400, TdS(1)),
                    TdV(800, TdS(1), TdS(1, l: -1, f: -1), TdS(1, l: 1, f: -1), TdS(1, l: -2, f: -2), TdS(1, l: 2, f: -2)),
                    TdV(1600, TdS(0), TdS(0, l: -2), TdS(0, f: -1, l: -1), TdS(0, f: -2), TdS(0, f: -2, l: -2)),
                    TdV(2000, TdS(2))
                }, aimEach: true)),
                TdJelly(), new ItemLoot("2NecroST2", 0.004), new ItemLoot("2NecroST3", 0.004))
            .Init("3D Brain",
                new State(TdIdle(1.3), new TdSalvo(9, 3400, new[]
                {
                    TdV(0, TdS(0), TdS(1), TdS(0, f: -1), TdS(1, f: -1), TdS(0, l: -1), TdS(1, l: -1), TdS(0, f: -1, l: -1), TdS(1, f: -1, l: -1)),
                    TdV(800, TdS(0), TdS(1), TdS(0, f: -1), TdS(1, f: -1), TdS(0, l: -1), TdS(1, l: -1), TdS(0, f: -1, l: -1), TdS(1, f: -1, l: -1)),
                    TdV(1600, TdS(0), TdS(1), TdS(0, f: -1), TdS(1, f: -1), TdS(0, l: -1), TdS(1, l: -1), TdS(0, f: -1, l: -1), TdS(1, f: -1, l: -1))
                })),
                TdRing())
            .Init("3D Archer 2",
                new State(TdIdle(0.9), new TdSalvo(9, 2200, new[] { TdV(0, TdS(0)), TdV(200, TdS(1)), TdV(400, TdS(1)) }, aimEach: true)))
            .Init("3D Pythagorean",
                new State(TdIdle(1.1), new TdSalvo(8, 5000, new[]
                {
                    TdV(0, TdS(0), TdS(1, turn: -80, f: 0.8, l: 1)), TdV(200, TdS(1), TdS(0, turn: 80, f: 0.8, l: -1)),
                    TdV(400, TdS(0), TdS(1, turn: -80, f: 0.8, l: 1)), TdV(600, TdS(1), TdS(0, turn: 80, f: 0.8, l: -1)),
                    TdV(800, TdS(0), TdS(1, turn: -80, f: 0.8, l: 1)), TdV(1000, TdS(1), TdS(0, turn: 80, f: 0.8, l: -1))
                }, aimEach: true)),
                TdRing())
            .Init("3D Artificial 2",
                new State(TdIdle(0.6), new TdSalvo(8, 4000, new[]
                {
                    TdV(0, TdS(0, 4, 90)), TdV(400, TdS(1, 4, 90)), TdV(600, TdS(1, 4, 90)),
                    TdV(800, TdS(2, 2, 20)), TdV(1000, TdS(3, 2, 20)), TdV(1200, TdS(2, 2, 20)),
                    TdV(1400, TdS(3, 2, 20)), TdV(1600, TdS(2, 2, 20)), TdV(1800, TdS(3, 2, 20))
                }, aimEach: true)))
            .Init("3D Frame",
                new State(TdIdle(3.0), new TdSalvo(10, 2400, new[]
                {
                    TdV(0, TdS(2), TdS(1, 2, 45), TdS(0, 2, 90)), TdV(800, TdS(2), TdS(1, 2, 45), TdS(0, 2, 90)), TdV(1600, TdS(2), TdS(1, 2, 45), TdS(0, 2, 90))
                }, step: -22.5)),
                TdJelly(), TdRing())
            .Init("3D Red Cube",
                new State(TdIdle(2.0), new TdSalvo(9, 800, new[] { TdV(0, TdS(0, 2, 10)) })))
            .Init("3D Purple Cube",
                new State(TdIdle(2.0), new TdSalvo(9, 400, new[] { TdV(0, TdS(0)) })))
            .Init("3D Green Cube",
                new State(TdIdle(2.0), new TdSalvo(9, 1600, new[] { TdV(0, TdS(0, 5, 72)) })))
            .Init("3D Octahedron",
                new State(TdIdle(1.7)),
                TdJelly(), TdRing())
            .Init("3D Built Block",
                new State(TdChase(3.0, 2.5), new TdSalvo(8, 1200, new[]
                {
                    TdV(0, TdS(0, f: 0.25, l: 0.5), TdS(0, f: -0.25, l: 0.5), TdS(0, f: 0.25, l: -0.5), TdS(0, f: -0.25, l: -0.5))
                }), new TdBlockThrows()),
                TdRing())
            .Init("3D Block Tower",
                new State(
                    new TdSalvo(20, 1, new[]
                    {
                        TdV(0, TdS(0)), TdV(200, TdS(0)), TdV(400, TdS(0)), TdV(600, TdS(0)), TdV(800, TdS(0)),
                        TdV(1000, TdS(0)), TdV(1200, TdS(0)), TdV(1400, TdS(0)), TdV(1600, TdS(0)), TdV(1800, TdS(0), TdS(1, 2, 10)),
                        TdV(2200, TdS(1, 2, 10)), TdV(2600, TdS(1, 2, 10)), TdV(3000, TdS(1, 2, 10)), TdV(3400, TdS(1, 2, 10)), TdV(3800, TdS(1, 2, 10)),
                        TdV(4000, TdS(2, 3, 10)), TdV(4600, TdS(2, 3, 10)), TdV(5200, TdS(2, 3, 10)), TdV(5800, TdS(2, 3, 10)), TdV(6400, TdS(2, 3, 10)),
                        TdV(7000, TdS(2, 3, 10), TdS(3, 4, 10)), TdV(7800, TdS(3, 4, 10)), TdV(8600, TdS(3, 4, 10)), TdV(9400, TdS(3, 4, 10)), TdV(10200, TdS(3, 4, 10))
                    }, aimEach: true),
                    new TdStyles(new KeyValuePair<int, string>(2000, "2blocks"), new KeyValuePair<int, string>(4200, "3blocks"), new KeyValuePair<int, string>(7200, "4blocks")),
                    new TdVanish(10400)))
            .Init("3D Cubic Core", new State(new TdCubicCore()), TdRing())
            .Init("3D Dice",
                new State(TdIdle(1.7), new Spawn("3D Dice Mini", 3, 1, 4000)),
                TdRing())
            .Init("3D Dice Mini",
                new State(TdChase(3.9, 5), new TdSalvo(9, 400, new[] { TdV(0, TdS(0)) })),
                TdRing())
            .Init("3D Root",
                new State(new TdRoot()))
            .Init("3D Tree", new State(), TdRing())

            .Init("3D Mimic Spawner", new State(new TdMimicSpawner()))
            .Init("3D Mimic",
                new State(new TdMimicFight(), new TdDeath(TdDeath.Who.Mimic)),
                new Threshold(0.01,
                    new ItemLoot("Potion of Attack", 0.3),
                    new ItemLoot("Potion of Defense", 0.3),
                    new ItemLoot("Potion of Speed", 0.3),
                    new ItemLoot("Potion of Dexterity", 0.3),
                    new ItemLoot("Potion of Vitality", 0.3),
                    new ItemLoot("Potion of Wisdom", 0.3),
                    new ItemLoot("2NecroST2", 0.01),
                    new ItemLoot("2NecroST3", 0.01),
                    new ItemLoot("tD Cloak", 0.01),
                    new ItemLoot("tD Waki", 0.01),
                    new ItemLoot("tD Seal", 0.01),
                    new ItemLoot("The Triangle", 0.01)))
            .Init("3D Shaman Ghost", new State(new TdGhost(TdMimicFight.Form.Shaman)))
            .Init("3D Swarm Ghost", new State(new TdGhost(TdMimicFight.Form.Swarm)))
            .Init("3D King Ghost", new State(new TdGhost(TdMimicFight.Form.King)))
            .Init("3D Queen Ghost", new State(new TdGhost(TdMimicFight.Form.Queen)))
            .Init("3D Sprite Ghost", new State(new TdGhost(TdMimicFight.Form.Sprite)))
            .Init("3D Golem Ghost", new State(new TdGhost(TdMimicFight.Form.Golem)))
            .Init("3D Drake Ghost", new State(new TdGhost(TdMimicFight.Form.Drake)))
            .Init("3D King Pattern Left", new State(new TdPattern(TdPattern.Kind.KingLeft)))
            .Init("3D King Pattern Right", new State(new TdPattern(TdPattern.Kind.KingRight)))
            .Init("3D Queen Pattern", new State(new TdPattern(TdPattern.Kind.Queen)))
            .Init("3D Golem Pattern", new State(new TdPattern(TdPattern.Kind.Golem)))

            .Init("3D Boss Defender",
                new State(new TdDefenderFight(), new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("3D Boss Head",
                new State(
                    new TdShadowHead(),
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new TdDeath(TdDeath.Who.Head)),
                new Threshold(0.01,
                    new ItemLoot("Potion of Vitality", 0.5),
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("2NecroST0", 0.006),
                    new ItemLoot("2NecroST1", 0.006),
                    new ItemLoot("Morning Square", 0.01),
                    new ItemLoot("tD Cloak", 0.01),
                    new ItemLoot("tD Waki", 0.01),
                    new TierLoot(11, ItemType.Weapon, 0.08),
                    new TierLoot(11, ItemType.Armor, 0.08),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05)))
            .Init("3D Boss Segment", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("3D Boss Tail", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("3D Boss Segment Bomb", new State(new TdBomb(150, 250, 2000)))
            .Init("3D Boss Grenade", new State(new TdBomb(100, 150, 600, grenade: true)))

            .Init("3D Tesseract Goddess",
                new State(
                    new TdGoddessFight(),
                    new TdDeath(TdDeath.Who.Goddess),
                    new SpawnOnDeath("Realm Portal", 1.0)),
                new Threshold(0.001,
                    new ItemLoot("Greater Potion of Attack", 0.5),
                    new ItemLoot("Greater Potion of Wisdom", 0.5),
                    new ItemLoot("Potion of Mana", 0.5),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Pet Cube Pet Stone", 0.002),
                    new ItemLoot("2NecroST0", 0.008),
                    new ItemLoot("2NecroST1", 0.008),
                    new ItemLoot("Morning Square", 0.01),
                    new ItemLoot("tD Cloak", 0.01),
                    new ItemLoot("tD Waki", 0.01),
                    new ItemLoot("tD Seal", 0.01),
                    new ItemLoot("The Triangle", 0.01),
                    new TierLoot(12, ItemType.Weapon, 0.08),
                    new TierLoot(12, ItemType.Armor, 0.08),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.05)))
            .Init("3D Decoy Pattern", new State(new TdPattern(TdPattern.Kind.Decoy)))
            .Init("3D Laser Pattern", new State(new TdPattern(TdPattern.Kind.Laser)))
            .Init("3D Cubyte Pattern", new State(new TdPattern(TdPattern.Kind.Cubyte)))
            .Init("3D Inherited Decoy Pattern", new State(new TdPattern(TdPattern.Kind.InheritedDecoy)))
            .Init("3D Cubyte Overseer",
                new State(new TdOverseer(), new HeroicHealthScale(HeroicHealthScale.DungeonBossShare), new TavernDieAtOne()))
            .Init("3D Fragment",
                new State(new TdFragment(), new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("3D Inherited Cubyte", new State(new TdGoddessPiece(TdGoddessPiece.Kind.InheritedCubyte)))
            .Init("3D Inherited Decoy", new State(new TdGoddessPiece(TdGoddessPiece.Kind.InheritedDecoy)))
            .Init("3D Inherited Laser", new State(new TdGoddessPiece(TdGoddessPiece.Kind.InheritedLaser)))
            .Init("3D Rage Decoy", new State(new TdGoddessPiece(TdGoddessPiece.Kind.RageDecoy)))
            .Init("3D Rage Laser", new State(new TdGoddessPiece(TdGoddessPiece.Kind.RageLaser)))
            .Init("3D Inherited Blaster",
                new State(new TdChaser(1.9, 600), new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("3D Rage Blaster", new State(new TdChaser(2.0, 600, 100)))
            .Init("3D Rage Defender", new State(new TdChaser(2.0, 600, 115)))
            .Init("3D Rage Overseer", new State(new TdChaser(2.0, 600, 130)))

            .AddLoot("Tundra Archer", new PortalDrop("The Third Dimension Portal", PortalHeavy))
            .AddLoot("Deep Sea Siren", new PortalDrop("The Third Dimension Portal", PortalHeavy))
            .AddLoot("Astral Rift", new PortalDrop("The Third Dimension Portal", 1))
            .AddLoot("New Cube God", new PortalDrop("The Third Dimension Portal", 1))
            .AddLoot("Cube Deity", new PortalDrop("The Third Dimension Portal", 1))
            .AddLoot("Towering Perfection", new PortalDrop("The Third Dimension Portal", 1));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
