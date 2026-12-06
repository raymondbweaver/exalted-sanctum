using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ OryxInfestedHosts = () => Behav()
            .Init("pD Swords", new State(
                new Shoot(9, projectileIndex: 0, coolDown: 400),
                new Prioritize(new Follow(0.77, 10, 1), new Follow(0.37, 15, 1), new Wander(0.37))))
            .Init("pD Daggers", new State(
                new Shoot(9, projectileIndex: 0, coolDown: 400),
                new Prioritize(new Follow(0.86, 10, 4), new Follow(0.32, 15, 4), new Wander(0.32))))
            .Init("pD Katanas", new State(
                new Shoot(14, projectileIndex: 0, coolDown: 400),
                new Prioritize(new TangentChase(0.95, 10, 4, 0.62, 15), new Wander(0.62))))
            .Init("pD Bows", new State(
                new Shoot(8, 3, 8, projectileIndex: 0, coolDown: 400),
                new Prioritize(new Follow(0.59, 8, 5), new Wander(0.37))))
            .Init("pD Staves", new State(
                new Shoot(18, 2, 0, projectileIndex: 0, coolDown: 200),
                new StayCloseToSpawn(0.37, 2),
                new Wander(0.37)))
            .Init("pD Wands", new State(
                new Shoot(12, projectileIndex: 0, coolDown: 400),
                new Prioritize(new StayBack(0.37, 10), new Follow(0.37, 15, 11), new Wander(0.37))));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
