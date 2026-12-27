using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State KswRoom(double wake, IStateChildren movement, params IStateChildren[] attacks)
        {
            var fight = new IStateChildren[attacks.Length + 2];
            fight[0] = movement;
            attacks.CopyTo(fight, 1);
            fight[fight.Length - 1] = new NoPlayerWithinTransition(wake + 6, "idle");
            return new State(
                new KswRoomHealth(),
                new State("idle", new PlayerWithinTransition(wake, "fight")),
                new State("fight", fight));
        }

        private static State KswFighter(double speed, double keep, double move, double wake, double wander, params IStateChildren[] attacks)
        {
            return KswRoom(wake, new Prioritize(new Follow(EncoreSpeed(speed), move, keep), new Wander(EncoreSpeed(wander))), attacks);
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
                    new OneOfLoot(0.5, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed", "Greater Potion of Dexterity",
                        "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                    new OneOfLoot(0.25, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed", "Greater Potion of Dexterity",
                        "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                    new OneOfLoot(0.125, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed", "Greater Potion of Dexterity",
                        "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                    new ItemLoot("3ArcherSTShard x15", 0.05),
                    new ItemLoot("Kogbold Maid Pet Stone", 0.002),
                    new ItemLoot("Blueprint_239", 0.005),
                    new ItemLoot("Blueprint_240", 0.005),
                    new ItemLoot("Blueprint_241", 0.005),
                    new ItemLoot("Blueprint_242", 0.005),
                    new ItemLoot("Blueprint_243", 0.005),
                    new ItemLoot("Blueprint_244", 0.005),
                    new ItemLoot("Blueprint_245", 0.005),
                    new ItemLoot("Kogbold Enhancement Core", 0.05),
                    new ItemLoot("Kogbold Cower Shield", 0.01),
                    new ItemLoot("Laser Pointer", 0.01),
                    new ItemLoot("Brain Cube", 0.01),
                    new ItemLoot("Chain Dagger", 0.01),
                    new ItemLoot("Scepter of Rust", 0.01),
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
                    new ItemLoot("3WizardSTShard x15", 0.05),
                    new ItemLoot("Steam Pipe", 0.01),
                    new ItemLoot("Blueprint_252", 0.005))
            };
        }

        private static ILootDef[] LargeLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.01,
                    new ItemLoot("Greater Health Potion", 0.05),
                    new ItemLoot("Greater Magic Potion", 0.05),
                    new ItemLoot("Overclocking Amulet", 0.002))
            };
        }

        private _ Kogbold = () => Behav()
            .AddLoot("Aerial Warship", new PortalDrop("Kogbold Steamworks Portal", 1, "Advanced Kogbold Steamworks Portal"))
            .AddLoot("New Train Encounter", new PortalDrop("Kogbold Steamworks Portal", 1, "Advanced Kogbold Steamworks Portal"))
            .Init("KSW Automatic Steam Turret", new State(new KswTurret(8000, 3000, true)))
            .Init("KSW Automatic Steam Turret Offset", new State(new KswTurret(8000, 3000, true)))
            .Init("KSW Automatic Fire Turret", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 1", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 2", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 3", new State(new KswTurret(4000, 1000)))
            .Init("KSW Automatic Fire Turret Offset 4", new State(new KswTurret(4000, 1000)))
            .Init("KSW Laser Turret", new State(new KswRoomHealth(), new KswTurret(4200, 1200)))
            .Init("KSW Automatic Boomerang Turret", new State(new KswBoomerangTurret()))
            .Init("KSW Crusher", new State(new KswCrusher()))
            .Init("KSW Crusher Offset", new State(new KswCrusher()))
            .Init("KSW Crusher Offset 2", new State(new KswCrusher()))
            .Init("KSW Crusher Offset 3", new State(new KswCrusher()))
            .Init("Small Kogbold 5", new State(
                new KswRoomHealth(),
                new ConditionalEffect(ConditionEffectIndex.Armored, perm: true),
                new SpawnOnDeath("KSW Drone Explo", 1),
                new State("wander", new Wander(EncoreSpeed(2.5)), new PlayerWithinTransition(2.0, "dash")),
                new State("dash", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new Follow(EncoreSpeed(9.0), 6, 0.3),
                    new TimedTransition(500, "boom")),
                new State("boom", new Suicide())))
            .Init("KSW Drone Explo", new State(new KswBurst(1, 12, 30), new Decay(400)))
            .Init("Small Kogbold 4", KswFighter(3.5, 6.4, 12, 30, 2.0, new KswSupervisor(30)))
            .Init("KSW Battlesmith", KswFighter(4.5, 2.9, 10, 12, 1.5, new KswBattlesmith()), LargeLoot())
            .Init("KSW Overseer", KswRoom(14, new Prioritize(new Follow(EncoreSpeed(7.0), 6, 4.0), new Follow(EncoreSpeed(4.4), 14, 4.0), new Wander(EncoreSpeed(2.5))),
                new Shoot(8.4, 6, 9, 0, coolDown: 1400)), LargeLoot())
            .Init("Small Kogbold 1", KswFighter(6.0, 7.0, 22, 24, 1.5,
                new EncoreVolleys(new[]
                {
                    new EncoreVolley(0, 0, 5, 15, -30), new EncoreVolley(0, 0, 5, 15, 150),
                    new EncoreVolley(1600, 1, 5, 15, 60), new EncoreVolley(0, 1, 5, 15, 240)
                }, loopMs: 1600)))
            .Init("KSW Stemwalker", KswRoom(12, new KswStemwalkerLunge(), new KswStemwalkerLunge.Unless(new Prioritize(new Follow(EncoreSpeed(3.0), 10, 9.0), new Wander(EncoreSpeed(3.0)))),
                new KswStemwalkerBurst()), LargeLoot())
            .Init("Small Kogbold 3", KswFighter(7.0, 6.3, 18, 30, 2.0,
                new EncoreVolleys(new[]
                {
                    new EncoreVolley(0, 0, 2, 45, null, -90), new EncoreVolley(0, 0, 2, 45, null), new EncoreVolley(0, 0, 2, 45, null, 90)
                }, loopMs: 2000),
                new KswAoeSpot(2, 80, 200, 30, ConditionEffectIndex.Quiet, 5000)))
            .Init("Small Kogbold 2", KswFighter(6.0, 5.1, 18, 26, 2.5, new KswWelder(26)))
            .Init("KSW Worker", KswFighter(7.0, 4.6, 10, 12, 2.0, new KswWorker()), LargeLoot())
            .Init("KSW Steam Serpent Head", new State(new KswSerpentChain(), new KswSerpentHead(),
                new State("idle", new Wander(EncoreSpeed(1.0)), new PlayerWithinTransition(20, "fight")),
                new State("fight", new Prioritize(new Follow(EncoreSpeed(5.0), 20, 4.5), new Wander(EncoreSpeed(2.5))),
                    new NoPlayerWithinTransition(26, "idle"))), LargeLoot())
            .Init("KSW Steam Serpent Body 1", new State(new KswRoomHealth(), new KswSerpentSegment(false, 1400)))
            .Init("KSW Steam Serpent Tail", new State(new KswRoomHealth(), new KswSerpentSegment(true, 1200)))
            .Init("KSW Kogbold Flying Machine", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare), new KswMachine()), MachineLoot())
            .Init("KSW Mini Flame", new State(new Shoot(1.5, 1, null, 0, coolDown: 200), new Decay(5200)))
            .Init("KSW Mini Missile", new State(new KswMiniMissile()))
            .Init("KSW Factory Control Core", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)), CoreLoot())
            .Init("KSW Shield Generator", new State(new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
