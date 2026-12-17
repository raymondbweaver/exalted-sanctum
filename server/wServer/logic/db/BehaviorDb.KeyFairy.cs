using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State KeyFairy()
        {
            return new State(
                new State("circle",
                    new PlaySound(0),
                    new KeyFairyFlight(true),
                    new TimedTransition(19750, "close")),
                new State("close",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new KeyFairyFlight(false),
                    new TimedTransition(3000, "gone")),
                new State("gone",
                    new Suicide()));
        }

        private _ KeyFairies = () => Behav()
            .Init("Key Fairy Easy", KeyFairy())
            .Init("Key Fairy Mid", KeyFairy())
            .Init("Key Fairy Hard", KeyFairy());
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
