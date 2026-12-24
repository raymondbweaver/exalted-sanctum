using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int ArachnaVenom = 0, ArachnaVenomStar = 1, ArachnaSpiderStar = 2;

        private static State ArachnaSpoke(params double[] threads)
        {
            return new State(
                new State("web",
                    new WebThreads(threads),
                    new EntityNotExistsTransition("Arachna the Spider Queen", 50, "gone"),
                    new State("idle"),
                    new State("attack", new SpokeStar(20))
                    ),
                new State("gone", new SpokeGone())
                );
        }

        private static IStateChildren[] SpokesAttack()
        {
            var o = new IStateChildren[9];
            for (int i = 0; i < 9; i++) o[i] = new Order(50, "Arachna Web Spoke " + (i + 1), "attack");
            return o;
        }

        private static State ArachnaCircling(string name, string next, params IStateChildren[] more)
        {
            var parts = new List<IStateChildren>(more) { new CircleWeb(), new Shoot(40, 12, 30, ArachnaVenom, fixedAngle: 270, coolDown: 2000) };
            if (next != null) parts.Add(new HpLessTransition(0.33, next));
            return new State(name, parts.ToArray());
        }

        private static State ArachnaRunning(string name, string next, params IStateChildren[] more)
        {
            var parts = new List<IStateChildren>(more) { new ShotSide(afterMove: true), new RunSpokes() };
            if (next != null) parts.Add(new HpLessTransition(0.33, next));
            return new State(name, parts.ToArray());
        }

        private static ILootDef[] DenSpiderLoot()
        {
            return new ILootDef[]
            {
                new TierLoot(4, ItemType.Weapon, 0.03),
                new TierLoot(3, ItemType.Armor, 0.03),
                new TierLoot(2, ItemType.Ring, 0.03),
                new TierLoot(2, ItemType.Ability, 0.03),
                new ItemLoot("Healing Ichor", 0.04)
            };
        }

        private _ SpiderDen = () => Behav()
            .Init("Arachna the Spider Queen",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("waiting", new PlayerWithinTransition(11, "spin")),
                    new State("spin",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new SpinWeb(),
                        new TimedTransition(3010, "phase 1")
                        ),
                    new State("phase 1",
                        new Prioritize(
                            new StayCloseToSpawn(0.68, 13),
                            new StayBack(0.68, 7),
                            new Wander(0.68)
                            ),
                        new Shoot(40, projectileIndex: ArachnaVenom, coolDown: 1000),
                        new Shoot(40, 12, 30, ArachnaVenom, fixedAngle: 270, coolDownOffset: 200, coolDown: 3800),
                        new Shoot(40, projectileIndex: ArachnaVenomStar, coolDownOffset: 1400, coolDown: 1900),
                        new HpLessTransition(0.75, "pick")
                        ),
                    new State("pick", new RandomTransition(0, "circling", "running")),
                    ArachnaCircling("circling", "last running", new ThrowEgg(6000)),
                    ArachnaRunning("running", "last circling", new ThrowEgg(6000)),
                    ArachnaCircling("last circling", null, SpokesAttack()),
                    ArachnaRunning("last running", null, SpokesAttack())
                    ),
                new Threshold(0.01,
                    new ItemLoot("Healing Ichor", 1),
                    new ItemLoot("Healing Ichor", 0.8),
                    new TierLoot(5, ItemType.Weapon, 0.25),
                    new TierLoot(6, ItemType.Weapon, 0.15),
                    new TierLoot(7, ItemType.Weapon, 0.08),
                    new TierLoot(5, ItemType.Armor, 0.25),
                    new TierLoot(6, ItemType.Armor, 0.15),
                    new TierLoot(3, ItemType.Ability, 0.1),
                    new TierLoot(3, ItemType.Ring, 0.08),
                    new ItemLoot("Poison Fang Dagger", 0.01),
                    new ItemLoot("Spider Shuriken", 0.01),
                    new ItemLoot("Spider's Eye Ring", 0.01),
                    new ItemLoot("Eggshell Spider Pet Stone", 0.001)
                    )
            )
            .Init("Arachna Web Spoke 1", ArachnaSpoke(0, 60, 120))
            .Init("Arachna Web Spoke 2", ArachnaSpoke(120, 180, 240))
            .Init("Arachna Web Spoke 3", ArachnaSpoke(0, 240, 300))
            .Init("Arachna Web Spoke 4", ArachnaSpoke(120))
            .Init("Arachna Web Spoke 5", ArachnaSpoke(240))
            .Init("Arachna Web Spoke 6", ArachnaSpoke(0))
            .Init("Arachna Web Spoke 7", ArachnaSpoke(0, 120))
            .Init("Arachna Web Spoke 8", ArachnaSpoke(120, 240))
            .Init("Arachna Web Spoke 9", ArachnaSpoke(0, 240))
            .Init("Spider Egg Sac", new State(new SpiderEggHatch()))
            .Init("Green Den Spider Hatchling",
                new State(
                    new Prioritize(new Follow(0.37, 10, 5), new Wander(0.3)),
                    new Shoot(10, coolDown: 1005)
                    )
            )
            .Init("Black Den Spider",
                new State(
                    new Prioritize(new Follow(0.87, 12, 2), new Wander(0.4)),
                    new Shoot(8, coolDown: 601)
                    ),
                DenSpiderLoot()
            )
            .Init("Black Spotted Den Spider",
                new State(
                    new Prioritize(new Follow(0.87, 12, 5), new Wander(0.4)),
                    new Shoot(10, coolDown: 600)
                    ),
                DenSpiderLoot()
            )
            .Init("Brown Den Spider",
                new State(
                    new Prioritize(new Follow(0.5, 12, 4), new Wander(0.4)),
                    new Shoot(10, 3, 9, coolDown: 601)
                    ),
                DenSpiderLoot()
            )
            .Init("Red Spotted Den Spider",
                new State(
                    new Prioritize(new Follow(0.37, 12, 6), new Wander(0.3)),
                    new LeadingShoot(10, 6, 60, 0, 0.375, 800, angleOffset: 30, coolDown: 1607),
                    new LeadingShoot(10, 6, 60, 1, 0.375, 800, angleOffset: 30, coolDown: 1206, coolDownOffset: 400),
                    new LeadingShoot(10, 6, 60, 2, 0.375, 800, angleOffset: 30, coolDown: 2410, coolDownOffset: 800)
                    ),
                DenSpiderLoot()
            )
            .Init("Spider Webbed Chest",
                new State(new WebbedChestLid()),
                new Threshold(0.01,
                    new TierLoot(4, ItemType.Weapon, 0.6),
                    new TierLoot(5, ItemType.Weapon, 0.3),
                    new TierLoot(2, ItemType.Ability, 0.3),
                    new TierLoot(3, ItemType.Armor, 0.5),
                    new TierLoot(4, ItemType.Armor, 0.5),
                    new TierLoot(2, ItemType.Ring, 0.3),
                    new TierLoot(3, ItemType.Ring, 0.15),
                    new ItemLoot("Healing Ichor", 1),
                    new ItemLoot("Healing Ichor", 1),
                    new ItemLoot("Healing Ichor", 0.5)
                    )
            );
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
