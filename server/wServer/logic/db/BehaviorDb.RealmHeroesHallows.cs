using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private class FleshSatelliteFirst : Transition
        {
            private readonly ushort kind;

            public FleshSatelliteFirst(string targetState)
                : base(targetState)
            {
                kind = InitGameData.IdToObjectType["Flesh Satellite"];
            }

            protected override bool TickCore(Entity host, RealmTime time, ref object state)
            {
                return !host.GetNearestEntities(20, kind).Any(e => e != host && e.Id < host.Id);
            }
        }

        private _ RealmHeroesHallows = () => Behav()
            .Init("Flesh Golem",
                new State(
                    new SpawnOnDeath("Undead Lair Portal", PortalHero),
                    new State("Shielded",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Asleep",
                            new PlayerWithinTransition(30, "Wake")
                            ),
                        new State("Wake",
                            new Spawn("Flesh Satellite", 2, 1, coolDown: 999999),
                            new TimedTransition(400, "Guarded")
                            ),
                        new State("Guarded",
                            new ShootTurning(30, 4, 90, 0, startAngle: 197.5, turn: -17, coolDown: 400),
                            new EntitiesNotExistsTransition(30, "Bare", "Flesh Satellite")
                            )
                        ),
                    new State("Bare",
                        new ShootTurning(30, 4, 90, 0, startAngle: 197.5, turn: -17, coolDown: 400),
                        new TossObject("Flesh Golem Boulder", 12, coolDown: 2000),
                        new HpLessTransition(0.25, "Rage")
                        ),
                    new State("Rage",
                        new Taunt("GRAHH!"),
                        new ConditionalEffect(ConditionEffectIndex.ArmorBroken, true),
                        new Follow(0.5, 30, 1),
                        new ShootTurning(30, 4, 90, 0, startAngle: 197.5, turn: -17, coolDown: 400),
                        new TossObject("Flesh Golem Boulder", 12, coolDown: 2000),
                        new Shoot(15, 2, 15, 1, coolDown: 1000)
                        )
                    )
            )
            .Init("Flesh Satellite",
                new State(
                    new State("Pick",
                        new FleshSatelliteFirst("Outer"),
                        new TimedTransition(0, "Inner")
                        ),
                    new State("Circle",
                        new ShootTurning(14, 1, null, 1, startAngle: 90, coolDown: 200),
                        new Shoot(16, 4, 90, 0, fixedAngle: 0, coolDown: 800),
                        new EntityNotExistsTransition("Flesh Golem", 30, "Gone"),
                        new State("Outer", new Orbit(0.677, 8, 20, "Flesh Golem", 0, 0, true)),
                        new State("Inner", new Orbit(0.677, 5, 20, "Flesh Golem", 0, 0, true))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Flesh Golem Boulder",
                new State(
                    new State("Burst",
                        new Shoot(10, 8, 45, 0, fixedAngle: 0, coolDown: 999999),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .AddLoot("Flesh Golem",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.002),
                    new ItemLoot("Potion of Vitality", 0.1),
                    new ItemLoot("Potion of Wisdom", 0.1),
                    new ItemLoot("Potion of Dexterity", 0.1),
                    new ItemLoot("NecroST1", 0.01),
                    new ItemLoot("Mace of the Pumpkin Effigy", 0.0005)));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
