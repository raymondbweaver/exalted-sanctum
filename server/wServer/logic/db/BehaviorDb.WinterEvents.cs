using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ WinterEvents = () => Behav()
            .Init("FR Boss",
                new State(
                    new PermafrostPortal(),
                    new State("Rise",
                        new Taunt(true, "No! You too will embrace the realm of eternal ice!") { BubbleTime = 3 },
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "Rings")
                        ),
                    new State("Rings",
                        new StayCloseToSpawn(0.2, 3),
                        new Wander(0.2),
                        new Shoot(20, 12, 30, 8, coolDown: 1600),
                        new HpLessTransition(0.8, "Pause 2")
                        ),
                    new State("Pause 2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Ice, sorrow, darkness!"),
                        new TimedTransition(1500, "Beams")
                        ),
                    new State("Beams",
                        new Shoot(18, 6, 60, 1, coolDown: 700),
                        new Shoot(18, 6, 60, 2, coolDown: 700),
                        new Shoot(18, 6, 60, 3, coolDown: 700),
                        new HpLessTransition(0.6, "Pause 3")
                        ),
                    new State("Pause 3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("The lands will be painted white!"),
                        new TimedTransition(1500, "Constructs")
                        ),
                    new State("Constructs",
                        new StayCloseToSpawn(0.2, 3),
                        new Wander(0.2),
                        new Shoot(20, 12, 30, 8, coolDown: 800),
                        new Spawn("FR God", 4, 0.5, new Cooldown(6000, 0)),
                        new HpLessTransition(0.4, "Pause 4")
                        ),
                    new State("Pause 4",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("With the winter's might!"),
                        new ReturnToSpawn(speed: 0.6),
                        new TimedTransition(2000, "Stars")
                        ),
                    new State("Stars",
                        new ReturnToSpawn(speed: 0.6),
                        new Shoot(20, 8, 45, 7, fixedAngle: 0, coolDown: 2400),
                        new Shoot(20, 5, 72, 4, coolDown: 500),
                        new Shoot(20, 5, 72, 5, angleOffset: 36, coolDown: 700, coolDownOffset: 250),
                        new Shoot(20, 3, 120, 6, coolDown: 1100, coolDownOffset: 500),
                        new HpLessTransition(0.2, "Pause 5")
                        ),
                    new State("Pause 5",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Enough!"),
                        new TimedTransition(1500, "Rage")
                        ),
                    new State("Rage",
                        new Flash(0xff0000, 0.5, 9999),
                        new ConditionalEffect(ConditionEffectIndex.Armored, perm: true),
                        new Follow(0.45, 20, 1),
                        new Shoot(15, 5, 10, 8, coolDown: 500),
                        new Shoot(15, 3, 20, 2, coolDown: 900, coolDownOffset: 300),
                        new Shoot(15, 4, 90, 7, fixedAngle: 45, coolDown: 2000, coolDownOffset: 1000)
                        )
                    )
            )
            .Init("FR God",
                new State(
                    new State("Circle",
                        new Orbit(0.4, 4, 20, "FR Boss"),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 2000),
                        new TimedTransition(20000, "Roam")
                        ),
                    new State("Roam",
                        new Prioritize(new Follow(0.3, 10, 4), new Wander(0.25)),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 1500)
                        )
                    )
            )
            .AddLoot("FR Boss",
                new Threshold(0.0001,
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(12, ItemType.Armor, 0.055),
                    new TierLoot(6, ItemType.Ring, 0.03),
                    new ItemLoot("Potion of Life", 0.1),
                    new ItemLoot("Potion of Mana", 0.1),
                    new OneOfLoot(0.1, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"),
                    new ItemLoot("Staff of Iceblast", 0.0005),
                    new ItemLoot("Eternal Snowflake Wand", 0.0005),
                    new ItemLoot("Tome of Frigid Protection", 0.0005)))
            ;
    }
}

namespace wServer.logic.behaviors
{
    internal class PermafrostPortal : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => Drop(e.Host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }

        private static void Drop(Entity host)
        {
            if (host.Owner == null) return;
            var portal = Entity.Resolve(host.Manager, "Ice Tomb Portal") as Portal;
            if (portal == null) return;
            portal.Move(host.X, host.Y);
            SpawnOnDeath.OpenDropped(portal);
            host.Owner.EnterWorld(portal);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
