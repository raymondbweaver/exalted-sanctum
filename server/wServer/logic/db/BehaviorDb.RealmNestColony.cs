using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string FloralColony = "EH Hive Bomb", FloralColonyNova = "EH Ev Bomb Boom";

        private static SanctuaryBlast ColonyRedBomb(int coolDown)
        {
            return new SanctuaryBlast(SanctuaryBlast.Where.Scatter, 1, 2, 100, 1500, coolDown, 2, 7, ConditionEffectIndex.ArmorBroken, 4000, 0, 0xFF0000);
        }

        private static SanctuaryBlast ColonyWhiteBomb(int coolDown, int offset)
        {
            return new SanctuaryBlast(SanctuaryBlast.Where.Scatter, 1, 1.5, 90, 1500, coolDown, 2, 7, ConditionEffectIndex.Dazed, 2000, offset, 0xFFFFFF);
        }

        private _ RealmNestColony = () => Behav()
            .Init(FloralColony,
                new State(
                    new SpawnOnDeath(FloralColonyNova, 1),
                    new ColonyGuards(4, 2, atDeath: true),
                    new State("Alive",
                        new EntityNotExistsTransition(FloralSummoner, FloralReach, "Shrink"),
                        new State("Bursts",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new ColonyGuards(4, 2),
                            new HealKind(12, FloralNest, 500, 3000),
                            new Spawn("EH Small Bees", 3, 0, refill: 5000),
                            new ShootTurning(12, 10, 36, 1, turn: 18, coolDown: 2000),
                            ColonyRedBomb(4000),
                            ColonyWhiteBomb(4000, 2000),
                            new HpLessTransition(0.5, "Shell")
                            ),
                        new State("Shell",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ColonyGuards(6, 2),
                            new TimedTransition(2000, "Spirals")
                            ),
                        new State("Spirals",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new HealKind(12, FloralNest, 500, 3000),
                            new ShootTurning(14, 2, 180, 2, turn: 15, coolDown: 400),
                            new ShootTurning(12, 10, 36, 0, turn: 18, coolDown: 2400),
                            ColonyRedBomb(2500)
                            ),
                        new State("Streams",
                            new Flash(0xFF0000, 0.4, 3),
                            new HealKind(12, FloralNest, 500, 3000),
                            new State("Blue",
                                new ShootTurning(12, 4, 90, 3, coolDown: 400),
                                new ShootTurning(12, 10, 36, 4, coolDown: 4000, coolDownOffset: 2000),
                                ColonyWhiteBomb(3000, 0),
                                new HpLessTransition(0.5, "Shell again")
                                ),
                            new State("Shell again",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "Red")
                                ),
                            new State("Red",
                                new ShootTurning(12, 4, 90, 5, coolDown: 400),
                                new ShootTurning(12, 10, 36, 4, coolDown: 4000, coolDownOffset: 2000),
                                ColonyWhiteBomb(3000, 0)
                                )
                            )
                        ),
                    new State("Shrink",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xFF0000, 0.4, 10),
                        new ChangeSize(-5, 10),
                        new Decay(3000)
                        )
                    )
            )
            .Init(FloralColonyNova,
                new State(
                    new Shoot(30, 16, 22.5, 0, fixedAngle: 0, coolDown: 999999),
                    new Shoot(30, 16, 22.5, 1, fixedAngle: 7.5, coolDown: 999999),
                    new Shoot(30, 16, 22.5, 2, fixedAngle: 15, coolDown: 999999),
                    new Decay(1000)
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
