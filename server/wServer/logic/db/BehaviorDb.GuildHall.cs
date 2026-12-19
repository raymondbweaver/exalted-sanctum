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
                        new ChatTransition(20, "heard", "pots", "potions"),
                        new ChatTransition(20, "sesame", "open sesame")
                        ),
                    new State("sesame",
                        new TimedTransition(800, "sesame said")
                        ),
                    new State("sesame said",
                        new Speak("Well, that didn't do anything. Try again!", 2),
                        new TimedTransition(0, "listen")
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
            )
            .Init("G Door Opener",
                new State(
                    new State("shut",
                        new ChatTransition(30, "open", "open sesame")
                        ),
                    new State("open",
                        new PlaySound(0),
                        new OpenSecretWall(0, 13, "Wood Panel Wall")
                        )
                    )
            );
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
