using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State TreasureChest()
        {
            return new State(
                new State("wait",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(30, "sealed")
                    ),
                new State("sealed",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffffff, 0.5, 28),
                    new TimedTransition(14000, "open")
                    ),
                new State("open",
                    new HpLessTransition(2.0 / 45000, "gone")
                    ),
                new State("gone",
                    new Suicide()
                    )
                );
        }

        private _ OryxmaniaTreasure = () => Behav()
            .Init("Oryxmania Treasure Chest", TreasureChest())
            .Init("Oryxmania Treasure Chest 2", TreasureChest());
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
