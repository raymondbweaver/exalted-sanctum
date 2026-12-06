using wServer.logic.behaviors;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ GuildHall = () => Behav()
            .Init("Guill",
                new State(
                    new State("listen",
                        new ChatTransition(20, "heard", "pots", "potions")
                        ),
                    new State("heard",
                        new TimedTransition(100, "help")
                        ),
                    new State("help",
                        new Speak("Need help with potions?", 2),
                        new TimedTransition(2040, "take")
                        ),
                    new State("take",
                        new Speak("Take this!", 2),
                        new TossGift("Guill Potion Gift", "Guill Potion Bag", 2),
                        new TimedTransition(3050, "last")
                        ),
                    new State("last",
                        new Speak("That should last a while!", 2),
                        new Flash(0x46870F, 0.4, 1),
                        new TimedTransition(0, "listen")
                        )
                    )
            );
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
