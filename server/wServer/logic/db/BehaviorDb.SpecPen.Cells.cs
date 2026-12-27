using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State SpCellPrisoner(double sight, params IStateChildren[] fight)
        {
            return new State(
                new State("start", new CellDoor(true, "caged"), new CellDoor(false, "free")),
                new State("caged",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    SpCellPacing(),
                    new CellDoor(false, "free")),
                new State("free", fight.Concat(new IStateChildren[] { new DoorSwitchNear(sight, "shoved") }).ToArray()),
                CourtShoved("free"));
        }

        private static IStateChildren SpCellPacing()
        {
            return new Prioritize(new StayCloseToSpawn(EncoreSpeed(1), 1), new Wander(EncoreSpeed(1)));
        }

        private _ SpecPenCells = () => Behav()
            .Init("SpecPen Cell Switch", new State(new CellSwitch()))
            .Init("SpecPen CellBranch Tutorial Object", new State(new CellTutorial(), SpCellPacing()))
            .Init("SpecPen Shackled Soul", new State(new CellSoul(),
                new State("start", new CellDoor(true, "caged"), new CellDoor(false, "free")),
                new State("caged", new CellDoor(false, "free")),
                new State("free", SpCellPacing())))
            .Init("SpecPen Shackled Shanker", SpCellPrisoner(7.5,
                new Prioritize(new Follow(EncoreSpeed(4.6), 7, 1), new Wander(EncoreSpeed(1))),
                new Shoot(7.5, 3, 25, projectileIndex: 0, coolDown: 1200),
                new Shoot(5.5, projectileIndex: 1, coolDown: 1000)))
            .Init("SpecPen Shackled Siphoner", SpCellPrisoner(9,
                new Prioritize(new Follow(EncoreSpeed(2.5), 7, 1), new Wander(EncoreSpeed(1))),
                new Shoot(9, projectileIndex: 0, angleOffset: -90, coolDown: 400),
                new Shoot(9, projectileIndex: 1, angleOffset: -90, coolDown: 400)))
            .Init("SpecPen Shackled Slugger", SpCellPrisoner(8.5,
                new Prioritize(new StayCloseToSpawn(EncoreSpeed(2.5), 3), new Wander(EncoreSpeed(2.5))),
                new CellStrayShoot(8.5, 0, 105, 1000),
                new DeadwaterBlast(2.5, 100, new Cooldown(3000, 1400), 8.2, 1650, 0x83B130, ConditionEffectIndex.Slowed, 1200, 10, true)))
            .Init("SpecPen Spectral Rat", new State(
                new Prioritize(new Follow(EncoreSpeed(7), 9, 0.5), new Wander(EncoreSpeed(1))),
                new Shoot(9, 2, 140, projectileIndex: 0, coolDown: 400)));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
