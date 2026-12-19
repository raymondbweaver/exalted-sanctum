using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ TutorialWorld = () => Behav()
            .Init("West Tutorial Hallway Gun",
                new State(
                    new HallwayRows(180, 4, 5200, true)
                    )
            )
            .Init("East Tutorial Hallway Gun",
                new State(
                    new HallwayRows(0, 1, 1600, false)
                    )
            )
            .Init("Tutorial Straight Aggregate Gun",
                new State(
                    new ShootAwayFrom("Tutorial Aggregate Gun", 4000)
                    )
            )
            .Init("Tutorial Diagonal Aggregate Gun",
                new State(
                    new ShootAwayFrom("Tutorial Aggregate Gun", 4000)
                    )
            )
            .Init("Tutorial Aggregate Gun",
                new State(
                    new Shoot(12, coolDownOffset: 2050, coolDown: 4000)
                    )
            )
            ;
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
