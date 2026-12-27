using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ IceCave = () => Behav()
            .Init("Big Yeti",
                new State(
                    new Prioritize(
                        new Follow(0.3, 15, 2),
                        new Wander(0.2)
                        ),
                    new Spawn("Mini Yeti", maxChildren: 5, initialSpawn: 0.4, coolDown: 3000),
                    new Shoot(32, projectileIndex: 0, coolDown: 2000),
                    new DeadwaterBlast(3, 200, 3000, range: 11, flightMs: 1000, color: 0xffffffff)
                    ),
                new Threshold(0.01,
                    new ItemLoot("2KnightST2", 0.005),
                    new ItemLoot("2KnightST3", 0.005)
                    )
            )
            .Init("Mini Yeti",
                new State(
                    new Prioritize(
                        new Orbit(0.5, 3, 15, "Big Yeti", radiusVariance: 1),
                        new Follow(0.5, 15, 3),
                        new Wander(0.3)
                        ),
                    new Shoot(22, coolDown: 1200)
                    )
            );
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
