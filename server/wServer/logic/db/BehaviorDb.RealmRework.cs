using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ RealmRework = () => Behav()
            .Rework("Pirate",
                new State(
                    new Prioritize(
                        new Follow(0.633, acquireRange: 10, range: 1, skip: 0.085),
                        new Wander(0.23)
                        ),
                    new Shoot(2.5, coolDown: 2400)
                    )
            )
            .Rework("Snake",
                new State(
                    new Wander(0.59),
                    new Shoot(8, coolDown: 2000),
                    new Reproduce(densityMax: 5)
                    )
            )
            .Rework("Hobbit Archer",
                new State(
                    new Prioritize(
                        new Follow(0.587, acquireRange: 15, range: 5),
                        new Orbit(0.37, 3, acquireRange: 12, target: "Hobbit Mage"),
                        new Wander(0.23)
                        ),
                    new Shoot(12, coolDown: 1000)
                    )
            )
            .Rework("Hobbit Rogue",
                new State(
                    new Prioritize(
                        new Protect(0.37, "Hobbit Mage", acquireRange: 12, protectionRange: 5, reprotectRange: 2),
                        new Follow(0.633, acquireRange: 10, range: 1, skip: 0.10),
                        new Wander(0.23)
                        ),
                    new Shoot(4.8, coolDown: 1000)
                    )
            )
            .Rework("Undead Hobbit Archer",
                new State(
                    new Prioritize(
                        new Follow(0.587, acquireRange: 15, range: 5),
                        new Orbit(0.37, 3, acquireRange: 12, target: "Undead Hobbit Mage"),
                        new Wander(0.23)
                        ),
                    new Shoot(12, coolDown: 1000)
                    )
            )
            .Rework("Undead Hobbit Rogue",
                new State(
                    new Prioritize(
                        new Protect(0.37, "Undead Hobbit Mage", acquireRange: 12, protectionRange: 5, reprotectRange: 2),
                        new Follow(0.633, acquireRange: 10, range: 1),
                        new Wander(0.23)
                        ),
                    new Shoot(4.8, coolDown: 1000)
                    )
            )
            .Rework("Sandsman Archer",
                new State(
                    new Prioritize(
                        new Orbit(0.66, 3, acquireRange: 12, target: "Sandsman King"),
                        new Wander(0.23)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Rework("Elf Mage",
                new State(
                    new Prioritize(
                        new Orbit(0.59, 4, acquireRange: 10),
                        new Follow(0.317, acquireRange: 16.5, range: 11.5),
                        new Wander(0.23)
                        ),
                    new Shoot(9.75, coolDown: 200)
                    )
            )
            .Rework("Mummy",
                new State(
                    new Prioritize(
                        new Protect(0.77, "Lich", acquireRange: 15, protectionRange: 10, reprotectRange: 3),
                        new Follow(0.95, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Rework("Mummy King",
                new State(
                    new Prioritize(
                        new Protect(0.77, "Lich", acquireRange: 15, protectionRange: 10, reprotectRange: 3),
                        new Follow(0.95, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Rework("Mummy Pharaoh",
                new State(
                    new Prioritize(
                        new Protect(0.77, "Lich", acquireRange: 15, protectionRange: 10, reprotectRange: 3),
                        new Follow(0.95, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Rework("Night Elf Archer",
                new State(
                    new StayAbove(0.4, 160),
                    new Prioritize(
                        new Follow(0.542, acquireRange: 10, range: 5),
                        new Wander(0.23)
                        ),
                    new Shoot(12, coolDown: 1400)
                    )
            )
            .Rework("Night Elf King",
                new State(
                    new StayAbove(0.4, 160),
                    new Prioritize(
                        new Follow(1.22, acquireRange: 12, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(8.4, coolDown: 600)
                    )
            )
            .Rework("Night Elf Mage",
                new State(
                    new StayAbove(0.4, 160),
                    new Prioritize(
                        new Follow(0.317, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(12, coolDown: 600)
                    )
            )
            .Rework("Night Elf Veteran",
                new State(
                    new StayAbove(0.4, 160),
                    new Prioritize(
                        new Follow(1.22, acquireRange: 12, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(12, coolDown: 1400)
                    )
            )
            .Rework("Ogre Mage",
                new State(
                    new StayAbove(1.2, 160),
                    new Prioritize(
                        new Follow(0.317, acquireRange: 12, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Rework("Ogre Wizard",
                new State(
                    new StayAbove(1.2, 160),
                    new Prioritize(
                        new Follow(0.317, acquireRange: 12, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(11, coolDown: 400)
                    )
            )
            .Rework("Ogre Warrior",
                new State(
                    new StayAbove(1.2, 160),
                    new Prioritize(
                        new Protect(0.95, "Ogre King", acquireRange: 15, protectionRange: 10, reprotectRange: 3),
                        new Follow(0.95, acquireRange: 12, range: 1),
                        new Wander(0.407)
                        ),
                    new Shoot(6, coolDown: 1000)
                    )
            )
            .Rework("Oasis Creature",
                new State(
                    new Prioritize(
                        new Protect(0.86, "Oasis Giant", acquireRange: 15, protectionRange: 12, reprotectRange: 3),
                        new Follow(0.768, acquireRange: 10, range: 5),
                        new Wander(0.32)
                        ),
                    new Shoot(7, coolDown: 400)
                    )
            )
            .Rework("Oasis Ruler",
                new State(
                    new Prioritize(
                        new Protect(0.86, "Oasis Giant", acquireRange: 15, protectionRange: 10, reprotectRange: 3),
                        new Follow(0.768, acquireRange: 10, range: 9),
                        new Wander(0.32)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Rework("Oasis Soldier",
                new State(
                    new Prioritize(
                        new Protect(0.86, "Oasis Giant", acquireRange: 15, protectionRange: 11, reprotectRange: 3),
                        new Follow(0.768, acquireRange: 10, range: 7),
                        new Wander(0.32)
                        ),
                    new Shoot(12.6, coolDown: 1000)
                    )
            )
            .Rework("Warrior Wasp",
                new State(
                    new Prioritize(
                        new Orbit(0.86, 3, acquireRange: 12, target: "Wasp Queen"),
                        new Wander(0.768)
                        ),
                    new Shoot(9, coolDown: 1000)
                    )
            )
            .Rework("Tawny Warg",
                new State(
                    new Prioritize(
                        new Protect(0.86, "Desert Werewolf", acquireRange: 14, protectionRange: 8, reprotectRange: 5),
                        new Follow(0.86, acquireRange: 9, range: 0.5),
                        new Wander(0.587)
                        ),
                    new Shoot(3.6, coolDown: 1000)
                    )
            )
            .Rework("Demon Warg",
                new State(
                    new Prioritize(
                        new Protect(0.59, "Desert Werewolf", acquireRange: 14, protectionRange: 8, reprotectRange: 5),
                        new Follow(0.86, acquireRange: 9, range: 0.5),
                        new Wander(0.587)
                        ),
                    new Shoot(12, coolDown: 1000)
                    )
            )
            .Rework("Big Green Slime",
                new State(
                    new StayAbove(0.4, 50),
                    new Wander(0.23),
                    new Shoot(8.4, coolDown: 1000),
                    new Reproduce(densityMax: 5, densityRadius: 10),
                    new TransformOnDeath("Little Green Slime"),
                    new TransformOnDeath("Little Green Slime"),
                    new TransformOnDeath("Little Green Slime"),
                    new TransformOnDeath("Little Green Slime")
                    )
            )
            .Rework("Little Green Slime",
                new State(
                    new StayAbove(0.4, 50),
                    new Prioritize(
                        new Protect(0.37, "Big Green Slime", acquireRange: 10, protectionRange: 3, reprotectRange: 1),
                        new Wander(0.23)
                        ),
                    new Shoot(8.4, coolDown: 1000)
                    )
            )
            .Rework("Pink Blob",
                new State(
                    new StayAbove(0.4, 50),
                    new Prioritize(
                        new Follow(0.59, acquireRange: 15, range: 5),
                        new Wander(0.23)
                        ),
                    new Shoot(10, 3, 9, coolDown: 1000),
                    new Reproduce(densityMax: 5, densityRadius: 10)
                    )
            )
            .Rework("Worker Wasp",
                new State(
                    new Prioritize(
                        new Orbit(0.73, 3, acquireRange: 12, target: "Wasp Queen"),
                        new Wander(0.542)
                        ),
                    new Shoot(9, coolDown: 4000)
                    )
            )
            .Rework("Undead Dwarf Warrior",
                new State(
                    new StayAbove(1, 160),
                    new Prioritize(
                        new Follow(0.542, acquireRange: 10, range: 2, skip: 0.103),
                        new Wander(0.23)
                        ),
                    new Shoot(7.2, coolDown: 1000)
                    )
            )
            .Rework("Undead Dwarf King",
                new State(
                    new StayAbove(1, 160),
                    new Prioritize(
                        new Follow(0.77, acquireRange: 10, range: 1),
                        new Wander(0.23)
                        ),
                    new Shoot(6, coolDown: 1000)
                    )
            )
            .Rework("Soulless Dwarf",
                new State(
                    new StayAbove(0.4, 160),
                    new Follow(0.587, acquireRange: 16, range: 4),
                    new Wander(0.23),
                    new Shoot(11.9, coolDown: 1000)
                    )
            )
            .Rework("Flayer Veteran",
                new State(
                    new StayAbove(1, 155),
                    new Prioritize(
                        new Follow(0.95, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(12, predictive: 0.5, coolDown: 1000)
                    )
            )
            .Rework("Flayer",
                new State(
                    new StayAbove(1, 155),
                    new Prioritize(
                        new Follow(0.95, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(13.5, predictive: 0.5, coolDown: 1000)
                    )
            );
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
