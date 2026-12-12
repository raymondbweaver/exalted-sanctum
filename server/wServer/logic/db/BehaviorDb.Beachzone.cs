using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int PartyGodWindowMs = 25000;

        private _ Beachzone = () => Behav()
            .Init("Masked Party God",
                new State(
                    new DamageWindow(PartyGodWindowMs),
                    new Taunt(new Cooldown(6000, 2000),
                        "Oh no, Mixcoatl is my brother, I prefer partying to fighting.",
                        "Lets have a fun-time in the sun-shine!",
                        "Nothing like relaxin' on the beach.",
                        "Chillin' is the name of the game!",
                        "I hope you're having a good time!",
                        "How do you like my shades?",
                        "EVERYBODY BOOGEY!",
                        "What a beautiful day!",
                        "Whoa there!",
                        "Oh SNAP!",
                        "Ho!")
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Bahama Sunrise", 0.5),
                    new ItemLoot("Blue Paradise", 0.5),
                    new ItemLoot("Pink Passion Breeze", 0.5),
                    new ItemLoot("Lime Jungle Bay", 0.5),
                    new ItemLoot("Beach Party Necromancer Skin", 0.01)
                )
            );
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
