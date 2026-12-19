using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly Cooldown HallLine = new Cooldown(60000, 30000);

        private _ NexusHall = () => Behav()
            .Init("Nexus Blacksmith",
                new State(
                    new HallChatter(HallLine, 0, 0,
                        "I'm old!",
                        "Got junk, lad? One lad's trash is another lass' treasure. Can make something real special outta it.",
                        "Stay clear of muh hammah while I'm working in yer vault, dear.")
                    )
            )
            .Init("Nexus Enchanter",
                new State(
                    new HallChatter(HallLine, 0, 0,
                        "Did you know that certain weapons can have their true potential awakened through enchantment? Demon Blade and Doom Bow are a good place to start, but there are many more.",
                        "Stumble upon any rare artifacts? I'll help you apply them to get the most out of your gear!")
                    )
            )
            .Init("Nexus Caretaker",
                new State(
                    new HallChatter(HallLine, 0, 0,
                        "Got any of those fancy eggs while adventuring? Bring them to the pet yard to hatch and see what new allies await!",
                        "Heal and Magic Heal are considered the most important pet abilities among you heroes due their sustaining power.",
                        "You don't always have to feed pet food to your pets to help them grow. Gear you find, skins, and even other pet eggs can be fed. It's not just limited to those things either. It's all about the feed power.")
                    )
            )
            .Init("Nexus Guill",
                new State(
                    new HallChatter(HallLine, 0, 0,
                        "You can renounce or create a guild at this lectern. Also, this portal leads to the guild hall of your current guild.",
                        "Finally back in the Nexus after all this time. Of course, this is more like a second job now.")
                    )
            )
            .Init("Nexus Seer",
                new State(
                    new HallChatter(HallLine, 0, 0,
                        "Be sure to enter the quest room to collect your daily login rewards before the end of the month. Wouldn't want to miss out on free rewards.")
                    )
            )
            .Init("Nexus Tinkerer",
                new State(
                    new HallChatter(HallLine, 0, 0,
                        "Visit me in the quest room for your daily quests. I also have some special event quests if you're interested!")
                    )
            )
            .Init("Nexus Tiramisu",
                new State(
                    new HallChatter(HallLine, 10, 30000,
                        "Hello, there! Come here, you look like you need a hug. And maybe better loot...",
                        "I got you a present! Well, I thought about getting you a present. I hope that counts...",
                        "Coomi put a lot of effort for me to look this cute, so please stand here and appreciate it for a moment.",
                        "You made it back! With all your belongings, hopefully. I don't want to fill out another bug report.",
                        "Okay, go get your white bag. I'll be here.",
                        "You can sit with me for a bit and have some tiramisu. We don't have to do anything.",
                        "Please come back in one piece. I'm trying to have a cozy evening.",
                        "If you see the devs, say I'm looking for them. No, don't mention the punching.")
                    )
            );
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
