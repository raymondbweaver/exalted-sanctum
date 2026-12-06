using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ OryxmaniaCrab = () => Behav()
            .Init("DWD Rad Raver",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new RaverDeath(),
                    new Orbit(EncoreSpeed(7.0), 2.4, 20, speedVariance: 0, radiusVariance: 0),
                    new State("spikes",
                        new RaverSkulls(),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 12, 6, 60, 308.4), new EncoreVolley(400, 12, 6, 60, 176.1) },
                            firstMs: 200, loopMs: 600, loopTurn: 15),
                        new HpLessTransition(0.25, "waves")
                    ),
                    new State("waves",
                        new EncoreVolleys(new[] { new EncoreVolley(0, 10, 10, 36, 28.9) }, loopMs: 400, loopTurn: 14),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 6, 3, 18, null) }, loopMs: 2000),
                        new EncoreVolleys(new[]
                        {
                            new EncoreVolley(0, 2, 1, 0, null), new EncoreVolley(0, 2, 1, 0, null),
                            new EncoreVolley(0, 3, 1, 0, null), new EncoreVolley(0, 3, 1, 0, null),
                            new EncoreVolley(0, 4, 1, 0, null), new EncoreVolley(0, 4, 1, 0, null),
                            new EncoreVolley(0, 5, 1, 0, null), new EncoreVolley(0, 5, 1, 0, null)
                        }, firstMs: 1000, loopMs: 2000)
                    )
                ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Dexterity", 0.3),
                    new ItemLoot("Greater Potion of Speed", 0.3),
                    new ItemLoot("Potion of Life", 0.1),
                    new ItemLoot("2WarriorST0", 0.01),
                    new ItemLoot("2WarriorST1", 0.01),
                    new ItemLoot("Pirate King's Cutlass", 0.005),
                    new ItemLoot("Wavecrest Concertina", 0.005),
                    new ItemLoot("Big Berdtha", 0.005)
                )
            );
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
