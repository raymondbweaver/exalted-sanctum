using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ CourtOfOryx = () => Behav()
            .Init("Craig, Intern of the Mad God",
                new State(new Prioritize(new StayCloseToSpawn(0.4, 1), new Wander(0.2))));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
