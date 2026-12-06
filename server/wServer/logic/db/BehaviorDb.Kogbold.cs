using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State KswFighter(double speed, double keep, params IStateChildren[] attacks)
        {
            var fight = new IStateChildren[attacks.Length + 2];
            fight[0] = new Prioritize(new Follow(EncoreSpeed(speed), 12, keep), new Wander(EncoreSpeed(speed / 3)));
            attacks.CopyTo(fight, 1);
            fight[fight.Length - 1] = new NoPlayerWithinTransition(18, "idle");
            return new State(
                new State("idle", new PlayerWithinTransition(12, "fight")),
                new State("fight", fight));
        }

        private static ILootDef[] CoreLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new ItemLoot("Mark of the Control Core", 1),
                    new ItemLoot("Precision Cog x1", 0.5),
                    new ItemLoot("Schematic x1", 0.1),
                    new OneOfLoot(1, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed", "Greater Potion of Dexterity",
                        "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                    new ItemLoot("Kogbold Enhancement Core", 0.05),
                    new ItemLoot("Kogbold Cower Shield", 0.01),
                    new ItemLoot("Laser Pointer", 0.01),
                    new ItemLoot("Brain Cube", 0.01),
                    new ItemLoot("Chain Dagger", 0.01),
                    new ItemLoot("Scepter of Rust", 0.01),
                    new ItemLoot("Kogbold Steamworks Combo Blueprint", 0.01),
                    new ItemLoot("Kogbold Multitool", 0.005),
                    new ItemLoot("Sword Rune", 0.01),
                    new TierLoot(12, ItemType.Weapon, 0.1),
                    new TierLoot(13, ItemType.Weapon, 0.05),
                    new TierLoot(13, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05))
            };
        }

        private static ILootDef[] MachineLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new OneOfLoot(0.5, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed", "Greater Potion of Dexterity",
                        "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                    new ItemLoot("Steam Pipe", 0.01),
                    new ItemLoot("Overclocking Amulet", 0.01))
            };
        }

        private _ Kogbold = () => Behav()
            .Init("KSW Automatic Steam Turret", new State(new KswTurret(8000, 3000)))
            .Init("KSW Automatic Steam Turret Offset", new State(new KswTurret(8000, 3000)))
            .Init("KSW Automatic Fire Turret", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 1", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 2", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 3", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 4", new State(new KswTurret(4000, 1000)))
            .Init("KSW Laser Turret", new State(new KswTurret(4200, 1200)))
            .Init("KSW Crusher", new State(new KswCrusher()))
            .Init("KSW Crusher Offset", new State(new KswCrusher()))
            .Init("KSW Crusher Offset 2", new State(new KswCrusher()))
            .Init("KSW Crusher Offset 3", new State(new KswCrusher()))
            .Init("Small Kogbold 5", KswFighter(6.76, 7.1, new SpawnOnDeath("KSW Drone Explo", 1)))
            .Init("KSW Drone Explo", new State(new KswBurst(1, 12, 30), new Decay(400)))
            .Init("Small Kogbold 4", KswFighter(3.5, 6.4,
                new EncoreVolleys(new[] { new EncoreVolley(0, 1, 6, 60, 0) }, loopMs: 1000, loopTurn: 30),
                new EncoreVolleys(new[] { new EncoreVolley(0, 0, 2, 20, null), new EncoreVolley(400, 0, 1, 0, null) }, loopMs: 400)))
            .Init("KSW Battlesmith", KswFighter(4.5, 2.9,
                new Shoot(12, 2, 15, 0, coolDown: 600),
                new Shoot(12, 1, null, 1, coolDown: 400)))
            .Init("KSW Overseer", KswFighter(3.5, 4.0, new Shoot(12, 6, 9, 0, coolDown: 1400)))
            .Init("Small Kogbold 1", KswFighter(3.0, 7.0,
                new EncoreVolleys(new[]
                {
                    new EncoreVolley(0, 0, 5, 15, -30), new EncoreVolley(0, 0, 5, 15, 150),
                    new EncoreVolley(1600, 1, 5, 15, 60), new EncoreVolley(0, 1, 5, 15, 240)
                }, loopMs: 1600)))
            .Init("KSW Stemwalker", KswFighter(3.0, 9.0, new KswStemwalkerBurst(),
                new Grenade(2, 120, 9, coolDown: 2000)))
            .Init("Small Kogbold 3", KswFighter(7.0, 6.3,
                new EncoreVolleys(new[]
                {
                    new EncoreVolley(0, 0, 2, 45, null, -90), new EncoreVolley(0, 0, 2, 45, null), new EncoreVolley(0, 0, 2, 45, null, 90)
                }, loopMs: 2000),
                new Grenade(2, 80, 8, coolDown: 2000, effect: ConditionEffectIndex.Quiet, effectMs: 5000)))
            .Init("Small Kogbold 2", KswFighter(3.0, 5.1,
                new Shoot(12, 1, null, 0, coolDown: 2000),
                new Shoot(12, 2, 80, 0, coolDown: 2000)))
            .Init("KSW Worker", KswFighter(2.49, 4.6, new Shoot(12, 1, null, 0, coolDown: 200)))
            .Init("KSW Steam Serpent Head", new State(new KswSerpentChain(),
                new State("idle", new Wander(EncoreSpeed(1.0)), new PlayerWithinTransition(12, "fight")),
                new State("fight", new Prioritize(new Follow(EncoreSpeed(2.5), 12, 3), new Wander(EncoreSpeed(2.5))),
                    new Shoot(12, 5, 50, 1, coolDown: 1200), new NoPlayerWithinTransition(18, "idle"))))
            .Init("KSW Steam Serpent Body 1", new State(new KswSerpentSegment(false, 1400)))
            .Init("KSW Steam Serpent Tail", new State(new KswSerpentSegment(true, 1200)))
            .Init("KSW Kogbold Flying Machine", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare), new KswMachine()), MachineLoot())
            .Init("KSW Mini Flame", new State(new Shoot(1.5, 1, null, 0, coolDown: 200), new Decay(5200)))
            .Init("KSW Factory Control Core", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)), CoreLoot())
            .Init("KSW Shield Generator", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
