using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double BossShare = 0.5, MinionShare = 0.25;

        private static State OryxChoose(string sfx)
        {
            return new State("Choose" + sfx,
                new Order(40, "Henchman of Oryx", "Suicide"),
                new Shoot(99, count: 12, shootAngle: 30, projectileIndex: 0, fixedAngle: 0, coolDown: 100000),
                new RandomTransition(900, "Suns" + sfx, "Chase" + sfx, "Dance" + sfx, "Missile" + sfx)
                );
        }

        private static State OryxSuns(string sfx)
        {
            return new State("Suns" + sfx,
                new Taunt("Ignorant fools! I wield the power of exploding suns!"),
                new ReturnToSpawn(true, 0.6),
                new CircleSpot(0.65, 88, 1500),
                new SplitCross("O2 Bullet Split", 15, 4, 0, 20, 603, 1000),
                new TimedTransition(12000, "Rest" + sfx)
                );
        }

        private static State OryxChase(string sfx)
        {
            return new State("Chase" + sfx,
                new Prioritize(
                    new Follow(.45, acquireRange: 25, range: 1),
                    new Wander(.3)
                    ),
                new Shoot(15, count: 3, shootAngle: 12, projectileIndex: 2, coolDown: 800),
                new Shoot(99, count: 8, shootAngle: 45, projectileIndex: 6, coolDown: 2600),
                new TossObject("Monstrosity Scarab", range: 4, coolDown: 6000),
                new TimedTransition(10000, "Rest" + sfx)
                );
        }

        private static State OryxDance(string sfx)
        {
            return new State("Dance" + sfx,
                new Swirl(.7, 5, 25, targeted: true),
                new Shoot(99, count: 5, shootAngle: 72, projectileIndex: 3, coolDown: 1500),
                new Shoot(30, count: 3, shootAngle: 10, projectileIndex: 1, coolDown: 1200),
                new State("DanceShield" + sfx,
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3500, "DanceOpen" + sfx)
                    ),
                new State("DanceOpen" + sfx,
                    new TimedTransition(8000, "Rest" + sfx)
                    )
                );
        }

        private static State OryxMissile(string sfx)
        {
            return new State("Missile" + sfx,
                new StayCloseToSpawn(.4, 3),
                new Shoot(99, count: 2, shootAngle: 8, projectileIndex: 4, predictive: .5, coolDown: 500),
                new Shoot(99, count: 6, shootAngle: 60, projectileIndex: 0, coolDown: 2200),
                new Shoot(99, count: 2, shootAngle: 10, projectileIndex: 5, coolDown: 1800),
                new State("MissileShield" + sfx,
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3000, "MissileOpen" + sfx)
                    ),
                new State("MissileOpen" + sfx,
                    new TimedTransition(8000, "Rest" + sfx)
                    )
                );
        }

        private static State OryxRest(string sfx)
        {
            return new State("Rest" + sfx,
                new Prioritize(
                    new StayCloseToSpawn(.3, 5),
                    new Wander(.25)
                    ),
                new Shoot(30, count: 3, shootAngle: 14, projectileIndex: 1, coolDown: 2000),
                new Shoot(30, count: 3, shootAngle: 14, projectileIndex: 4, coolDown: 2400, coolDownOffset: 700),
                new Shoot(20, count: 3, shootAngle: 10, projectileIndex: 2, coolDown: 3000),
                new TimedTransition(6000, "Choose" + sfx)
                );
        }

        private _ Oryx = () => Behav()
            .Init("O2 Bullet Split", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new State("Fire", new Shoot(30, 6, 60, projectileIndex: 0, angleOffset: 30, defaultAngle: 0, coolDown: 999999), new TimedTransition(200, "Gone")),
                new State("Gone", new Suicide())))
            .Init("Oryx the Mad God 2",
                new State(
                new HeroicHealthScale(BossShare),
                new Taunt(cooldown: 8000, text: "Pathetic Mortals! I have {HP} hitpoints!", probability: .4),

                new State("Phase1",
                    new Prioritize(
                        new StayCloseToSpawn(.3, 5),
                        new Wander(.25)
                        ),
                    new Shoot(30, count: 3, shootAngle: 14, projectileIndex: 1, coolDown: 2400),
                    new Shoot(30, count: 3, shootAngle: 14, projectileIndex: 4, coolDown: 3000, coolDownOffset: 900),
                    new Shoot(20, count: 3, shootAngle: 10, projectileIndex: 2, coolDown: 3500),
                    new Shoot(99, count: 8, shootAngle: 45, projectileIndex: 0, coolDown: 4500),
                    new Spawn("Henchman of Oryx", maxChildren: 6, initialSpawn: .5, coolDown: 4000),
                    new HpLessTransition(.8, "Choose1")
                    ),

                new State("Mid1",
                    new HpLessTransition(.5, "Choose2"),
                    OryxChoose("1"), OryxSuns("1"), OryxChase("1"), OryxDance("1"), OryxMissile("1"), OryxRest("1")
                    ),

                new State("Mid2",
                    new HpLessTransition(.2, "Enough"),
                    OryxChoose("2"), OryxSuns("2"), OryxChase("2"), OryxDance("2"), OryxMissile("2"), OryxRest("2")
                    ),

                new State("Enough",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Taunt("That's ENOUGH!"),
                    new Shoot(99, count: 24, projectileIndex: 0, fixedAngle: 0, coolDown: 100000),
                    new Order(40, "Henchman of Oryx", "Suicide"),
                    new TimedTransition(2500, "Final")
                    ),
                new State("Final",
                    new Prioritize(
                        new Follow(.4, acquireRange: 25, range: 1.5),
                        new Wander(.4)
                        ),
                    new Shoot(25, count: 3, shootAngle: 12, projectileIndex: 1, coolDown: 1000),
                    new Shoot(25, count: 5, shootAngle: 14, projectileIndex: 2, coolDown: 1400),
                    new Shoot(99, count: 10, shootAngle: 36, projectileIndex: 0, coolDown: 2200),
                    new Shoot(99, count: 12, shootAngle: 30, projectileIndex: 5, coolDown: 4000, coolDownOffset: 1500),
                    new Shoot(99, count: 12, shootAngle: 30, projectileIndex: 13, coolDown: 9000, coolDownOffset: 3000),
                    new Shoot(99, count: 12, shootAngle: 30, projectileIndex: 14, coolDown: 9000, coolDownOffset: 7500),
                    new TossObject("Monstrosity Scarab", range: 6, coolDown: 3000, randomToss: true)
                    )
                ),
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.07),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.07),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(11, ItemType.Armor, 0.07),
                    new TierLoot(12, ItemType.Armor, 0.06),
                    new TierLoot(5, ItemType.Ring, 0.06)
                    )
            )
            .Init("Henchman of Oryx",
                new State(
                    new Prioritize(
                        new Orbit(.15, 3, target: "Oryx the Mad God 2", radiusVariance: 2),
                        new Wander(.15)
                        ),
                    new Shoot(15, count: 3, shootAngle: 12, projectileIndex: 1, coolDown: 1800),
                    new Shoot(12, projectileIndex: 0, predictive: .5, coolDown: 4500, coolDownOffset: 1500),
                    new State("Pick",
                        new RandomTransition(10, "MixA", "MixB", "MixC")
                        ),
                    new State("MixA",
                        new Spawn("Vintner of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000),
                        new Spawn("Aberrant of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000),
                        new Spawn("Monstrosity of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000)
                        ),
                    new State("MixB",
                        new Spawn("Vintner of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000),
                        new Spawn("Abomination of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000),
                        new Spawn("Bile of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000)
                        ),
                    new State("MixC",
                        new Spawn("Aberrant of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000),
                        new Spawn("Abomination of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000),
                        new Spawn("Monstrosity of Oryx", maxChildren: 1, initialSpawn: 1, coolDown: 5000)
                        ),
                    new State("Suicide",
                        new Decay(0)
                        )
                    )
                )
            .Init("Monstrosity of Oryx",
                new State(
                    new State("Wait", new PlayerWithinTransition(15, "Attack")),
                    new State("Attack",
                        new TimedTransition(10000, "Wait"),
                    new Prioritize(
                        new Orbit(.1, 6, target: "Oryx the Mad God 2", radiusVariance: 3),
                        new Follow(.1, acquireRange: 15),
                        new Wander(.2)
                        ),
                     new TossObject("Monstrosity Scarab", coolDown: 2500, range: 1, angle: 0, coolDownOffset: 1000)
                     )
                     ))
            .Init("Monstrosity Scarab",
                new State(
                    new State("Attack",
                    new State("Charge",
                        new Prioritize(
                            new Charge(range: 25, coolDown: 1000),
                            new Wander(.3)
                            ),
                        new PlayerWithinTransition(1, "Boom")
                        ),
                    new State("Boom",
                        new Shoot(1, count: 12, shootAngle: 30, fixedAngle: 0),
                        new Decay(0)
                       )
                       )
                       )
                       )
            .Init("Vintner of Oryx",
                new State(
                    new State("Attack",
                        new Prioritize(
                            new Protect(1, "Oryx the Mad God 2", protectionRange: 4, reprotectRange: 3),
                            new Charge(speed: 1, range: 15, coolDown: 2000),
                            new Protect(1, "Henchman of Oryx"),
                            new StayBack(1, 15),
                            new Wander(1)
                        ),
                        new Shoot(10, coolDown: 250)
                        )
                        ))
         .Init("Aberrant of Oryx",
            new State(
                new Prioritize(
                    new Protect(.2, "Oryx the Mad God 2"),
                    new Wander(.7)
                    ),
                new State("Wait", new PlayerWithinTransition(15, "Attack")),
                new State("Attack",
                new TimedTransition(10000, "Wait"),
                new State("Randomize",
                    new RandomTransition(100, "Toss1", "Toss2", "Toss3", "Toss4", "Toss5", "Toss6", "Toss7", "Toss8")
                   ),
                new State("Toss1",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 0),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss2",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 45),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss3",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 90),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss4",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 135),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss5",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 180),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss6",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 225),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss7",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 270),
                    new TimedTransition(4900, "Randomize")
                    ),
                new State("Toss8",
                    new TossObject("Aberrant Blaster", coolDown: 40000, range: 5, angle: 315),
                    new TimedTransition(4900, "Randomize")
                    ))
             ))
        .Init("Aberrant Blaster",
            new State(
                new State("Wait",
                    new PlayerWithinTransition(3, "Boom")
                    ),
                new State("Boom",
                    new Shoot(10, count: 5, shootAngle: 7),
                    new Decay(0)
                         )
                    )
             )
        .Init("Bile of Oryx",
            new State(
                new Prioritize(
                    new Protect(.4, "Oryx the Mad God 2", protectionRange: 5, reprotectRange: 4),
                    new Wander(.5)
                    )
                )
             )
        .Init("Abomination of Oryx",
            new State(
                new State("Shoot",
                    new Shoot(1, 3, shootAngle: 5, projectileIndex: 0),
                    new Shoot(1, 5, shootAngle: 5, projectileIndex: 1),
                    new Shoot(1, 7, shootAngle: 5, projectileIndex: 2),
                    new Shoot(1, 5, shootAngle: 5, projectileIndex: 3),
                    new Shoot(1, 3, shootAngle: 5, projectileIndex: 4),
                    new TimedTransition(1000, "Wait")
                    ),
                new State("Wait",
                    new PlayerWithinTransition(2, "Shoot")),
                new Prioritize(
                    new Charge(3, 10, 3000),
                    new Wander(.5))
                    )
              )
            .Init("TestChicken 2",
                new State(
                    new HpLessTransition(0.2, "Death"),
                    new Prioritize(
                        new StayCloseToSpawn(0.6, 5),
                        new Wander(0.6)
                    ), 
                    new State("Idle",
                        new ChangeSize(20, 100),
                        new TimedTransition(600, "Start")
                    ),
                    new State("Start",
                        new Taunt("CLUCK!"),
                        new State("Shoot",
                            new EntityNotExistsTransition("TestChicken Small", 10, "Spawn Minions"),
                            new Shoot(10, 2)
                        ),
                        new State("Spawn Minions",
                            new Spawn("TestChicken Small", 5, 1),
                            new TimedTransition(0, "Shoot")
                        )
                    ),
                    new State("Death",
                              new Taunt("CLLLUUUCCCKKK!"),
                              new ConditionalEffect(ConditionEffectIndex.Invincible),
                              new TimedTransition(1500, "Die")
                             ),
                   new State("Die",
                        new Shoot(100, 10, projectileIndex: 6),
                        new Suicide()
                    )
                ),
                  new Threshold(0.0001,
                    new ItemLoot("Anatis Staff", 0.01),
                    new ItemLoot("Chicken Leg of Doom", 0.01),
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Potion of Defense", 0.1),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("Potion of Attack", 0.5),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.175),
                    new TierLoot(10, ItemType.Weapon, 0.125),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.2),
                    new TierLoot(9, ItemType.Armor, 0.175),
                    new TierLoot(10, ItemType.Armor, 0.15),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.05)
            )
        	     )
            .Init("TestChicken Small",
                new State(
                    new Prioritize(
                        new Protect(0.6, "TestChicken 2"),
                        new Wander(0.6)
                    ),
                    new State("Default",
                        new Shoot(10, 8, projectileIndex: 2, coolDown: 1000)
                    ),
                    new State("Despawn",
                        new Suicide()
                    )
                )
            );

        private static State GuardianSpin(bool left, string sfx)
        {
            return new State("Spin" + sfx,
                new MoveTo(left ? 126f : 129f, 39.5f, 1.2, isMapPosition: true),
                new ShootTurning(99, 2, 180, projectileIndex: 0, startAngle: left ? 0 : 180, turn: left ? 12 : -12, coolDown: 200)
                );
        }

        private static State GuardianSweep(bool left, string sfx)
        {
            double face = left ? 0 : 180;
            return new State("Sweep" + sfx,
                new State("SweepGo" + sfx,
                    new MoveTo(left ? 114.5f : 140.5f, 39.5f, 1.5, isMapPosition: true),
                    new TimedTransition(2500, "SweepFire" + sfx)
                    ),
                new State("SweepFire" + sfx,
                    new ShootTurning(99, 1, projectileIndex: 0, startAngle: face - 60, turn: 2, coolDown: 100),
                    new ShootTurning(99, 1, projectileIndex: 0, startAngle: face + 60, turn: -2, coolDown: 100)
                    )
                );
        }

        private static State GuardianBackToBack(bool left, string sfx)
        {
            double away = left ? 180 : 0;
            return new State("BackToBack" + sfx,
                new MoveTo(left ? 127f : 128f, 39.5f, 1.5, isMapPosition: true),
                new Shoot(99, 5, 12, projectileIndex: 1, fixedAngle: away, coolDown: 900),
                new Grenade(3, 50, 5, fixedAngle: left ? 120 : 60, coolDown: 1500),
                new Grenade(3, 50, 5, fixedAngle: left ? 240 : 300, coolDown: 1500),
                new Grenade(3, 50, 7, fixedAngle: away, coolDown: 1500)
                );
        }

        private static State GuardianCircle(bool left, string sfx)
        {
            return new State("Circle" + sfx,
                new Orbit(0.6, 5, 30, "Oryx Guardian TaskMaster", reverse: !left),
                new Shoot(99, 2, 8, projectileIndex: 0, fixedAngle: 0, coolDown: 600),
                new Shoot(99, 2, 8, projectileIndex: 0, fixedAngle: 90, coolDown: 600),
                new Shoot(99, 2, 8, projectileIndex: 0, fixedAngle: 180, coolDown: 600),
                new Shoot(99, 2, 8, projectileIndex: 0, fixedAngle: 270, coolDown: 600)
                );
        }

        private static State GuardianChase(string sfx)
        {
            return new State("Chase" + sfx,
                new Follow(1.0, 25, 2),
                new Shoot(12, 7, 26, projectileIndex: 1, coolDown: 1000),
                new Shoot(12, 8, 22, projectileIndex: 1, coolDown: 1000, coolDownOffset: 200)
                );
        }

        private static State GuardianRest(string sfx)
        {
            return new State("Rest" + sfx,
                new StayCloseToSpawn(0.4, 14),
                new Wander(0.3),
                new Shoot(99, 10, 36, projectileIndex: 2, fixedAngle: 180, coolDown: 2000)
                );
        }

        private static State GuardianLead(bool left, string pre)
        {
            string other = pre + (left ? "Oryx Stone Guardian Right" : "Oryx Stone Guardian Left");
            return new State("Lead",
                new State("Choose",
                    new RandomTransition(100, "SpinLead", "SweepLead", "BackToBackLead", "CircleLead", "ChaseLead")
                    ),
                Ordered(GuardianSpin(left, ""), other, "Spin", 7000),
                Ordered(GuardianSweep(left, ""), other, "Sweep", 7000),
                Ordered(GuardianBackToBack(left, ""), other, "BackToBack", 7000),
                Ordered(GuardianCircle(left, ""), other, "Circle", 7000),
                Ordered(GuardianChase(""), other, "Chase", 6000),
                new State("Rest",
                    new Order(60, other, "Rest"),
                    GuardianRest("x"),
                    new TimedTransition(3000, "Choose")
                    )
                );
        }

        private static State Ordered(State phase, string other, string name, int ms)
        {
            return new State(phase.Name + "Lead",
                new Order(60, other, name),
                phase,
                new TimedTransition(ms, "Rest")
                );
        }

        private static State GuardianFollow(bool left)
        {
            return new State("Follow",
                GuardianRest(""),
                GuardianSpin(left, ""), GuardianSweep(left, ""), GuardianBackToBack(left, ""), GuardianCircle(left, ""), GuardianChase("")
                );
        }

        private static State GuardianAlone(bool left, string pre)
        {
            return new State("Alone",
                new State("Mend",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffffffff, 0.3, 6),
                    new Heal(0, "Self", 999999),
                    new TimedTransition(1500, "Sword")
                    ),
                new State("AloneChoose",
                    new RandomTransition(100, "Sword", "Spin2", "Sweep2", "BackToBack2", "Circle2", "Chase2")
                    ),
                new State("AlonePhase",
                    GuardianSpin(left, "2"), GuardianSweep(left, "2"), GuardianBackToBack(left, "2"), GuardianCircle(left, "2"), GuardianChase("2"),
                    new TimedTransition(7000, "Rest2x")
                    ),
                new State("Rest2x",
                    GuardianRest("2"),
                    new TimedTransition(3000, "AloneChoose")
                    ),
                new State("Sword",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new State("SwordGo",
                        new ReturnToSpawn(true, 1.5),
                        new TimedTransition(2500, "SwordThrow")
                        ),
                    new State("SwordThrow",
                        new TossObject(pre + "Oryx Guardian Sword", 13, 90, 999999, picture: "Ancient Stone Sword"),
                        new TimedTransition(2500, "SwordHold")
                        ),
                    new State("SwordHold",
                        new EntityNotExistsTransition(pre + "Oryx Guardian Sword", 30, "SwordBack")
                        )
                    ),
                new State("SwordBack",
                    new Grenade(3, 50, 0, fixedAngle: 0, coolDown: 999999),
                    new TimedTransition(1200, "Rest2x")
                    )
                );
        }

        private static State StoneGuardian(bool left, string pre = "")
        {
            string other = pre + (left ? "Oryx Stone Guardian Right" : "Oryx Stone Guardian Left");
            return new State(
                new HeroicHealthScale(BossShare),
                new State("Statue",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(12, "Waking")
                    ),
                new State("Waking",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffffffff, 0.5, 8),
                    new TimedTransition(4000, left ? "Choose" : "Rest")
                    ),
                new State("Fight",
                    new EntityNotExistsTransition(other, 80, "Mend"),
                    left ? GuardianLead(true, pre) : GuardianFollow(false)
                    ),
                GuardianAlone(left, pre)
                );
        }

        private static State GuardianSword()
        {
            return new State(
                new ShootTurning(99, 5, 72, projectileIndex: 0, turn: 36, coolDown: 600),
                new OnDeath(new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 0))
                );
        }

        private _ OryxCastle = () => Behav()
            .Init("Oryx Stone Guardian Left", StoneGuardian(true))
            .Init("Oryx Stone Guardian Right", StoneGuardian(false))
            .Init("Oryx Guardian TaskMaster",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                    )
            )
            .Init("Oryx Guardian Sword", GuardianSword())
            .Init("Oryx Armor Spawner",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new State("Keep",
                        new Reproduce("Oryx Suit of Armor", 1.5, 1, 2000),
                        new EntitiesNotExistsTransition(60, "Done", "Oryx Stone Guardian Left", "Oryx Stone Guardian Right")
                        ),
                    new State("Done")
                    )
            )
            .Init("Suit of Armor", new State())
            .Init("Oryx Suit of Armor",
                new State(
                    new Shoot(99, 8, projectileIndex: 1, fixedAngle: 0, coolDown: 999999),
                    new State("Still",
                        new PlayerWithinTransition(6, "Awake"),
                        new HpLessTransition(0.9999, "Awake")
                        ),
                    new State("Awake",
                        new SetAltTexture(1),
                        new Prioritize(
                            new Charge(1.4, 8, 5000),
                            new Follow(0.35, 10, 2)
                            ),
                        new Shoot(8, 2, 12, projectileIndex: 0, coolDown: 1000),
                        new HpLessTransition(0.2, "Mend")
                        ),
                    new State("Mend",
                        new SetAltTexture(1),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(99, 10, projectileIndex: 0, fixedAngle: 0, coolDown: 800),
                        new Heal(0, "Self", 999999),
                        new TimedTransition(3000, "Awake")
                        )
                    )
            )
            .Init("Oryx Brute",
                new State(
                    new State("Idle",
                        new PlayerWithinTransition(10, "Stand")
                        ),
                    new State("Stand",
                        new SetAltTexture(0),
                        new Shoot(99, 8, projectileIndex: 2, fixedAngle: 0, coolDown: 1500),
                        new Shoot(99, 4, 90, projectileIndex: 1, fixedAngle: 45, coolDown: 300),
                        new TimedTransition(3000, "Rush")
                        ),
                    new State("Rush",
                        new SetAltTexture(1),
                        new Charge(1.6, 10, 100),
                        new Shoot(4, 3, 25, projectileIndex: 0, coolDown: 200),
                        new TimedTransition(1500, "StandCall")
                        ),
                    new State("StandCall",
                        new SetAltTexture(0),
                        new Spawn("Oryx Eye Warrior", 3, 1, 999999),
                        new Shoot(99, 8, projectileIndex: 2, fixedAngle: 0, coolDown: 1500),
                        new Shoot(99, 4, 90, projectileIndex: 1, fixedAngle: 45, coolDown: 300),
                        new TimedTransition(3000, "Rush2")
                        ),
                    new State("Rush2",
                        new SetAltTexture(1),
                        new Charge(1.6, 10, 100),
                        new Shoot(4, 3, 25, projectileIndex: 0, coolDown: 200),
                        new TimedTransition(1500, "Stand")
                        )
                    )
            )
            .Init("Oryx Eye Warrior",
                new State(
                    new State("Wait", new PlayerWithinTransition(12, "Lunge")),
                    new State("Lunge",
                        new Charge(1.8, 10, 100),
                        new TimedTransition(700, "Strike")
                        ),
                    new State("Strike",
                        new Shoot(99, 8, 45, projectileIndex: 0, coolDown: 999999),
                        new Follow(0.6, 12, 1),
                        new Shoot(8, projectileIndex: 1, coolDown: 150),
                        new TimedTransition(1200, "Lunge")
                        )
                    )
            )
            .Init("Oryx Knight",
                new State(
                    new State("Still",
                        new PlayerWithinTransition(8, "Swipe"),
                        new HpLessTransition(0.9999, "Swipe")
                        ),
                    new State("Swipe",
                        new Prioritize(new Charge(1.4, 8, 4000), new Follow(0.25, 12, 1)),
                        new Shoot(8, 3, 12, projectileIndex: 0, coolDown: 900),
                        new RandomTransition(4000, "Swipe", "Blades")
                        ),
                    new State("Blades",
                        new Prioritize(new Charge(1.4, 8, 4000), new Follow(0.25, 12, 1)),
                        new Shoot(8, 4, 10, projectileIndex: 3, coolDown: 900),
                        new TimedTransition(4000, "Pets")
                        ),
                    new State("Pets",
                        new Spawn("Oryx Pet", 3, 0.67, 999999),
                        new Shoot(99, 6, 60, projectileIndex: 1, fixedAngle: 0, coolDown: 800),
                        new Shoot(99, 4, 90, projectileIndex: 2, fixedAngle: 0, coolDown: 1000),
                        new Shoot(99, 4, 90, projectileIndex: 2, fixedAngle: 45, coolDown: 1000, coolDownOffset: 500),
                        new TimedTransition(4000, "Swipe")
                        )
                    )
            )
            .Init("Oryx Pet",
                new State(
                    new Prioritize(new Follow(0.9, 12, 0.5), new Wander(0.3)),
                    new Shoot(99, projectileIndex: 0, fixedAngle: 0, coolDown: 250)
                    )
            )
            .Init("Oryx Insect Commander",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.2, 6), new Wander(0.2)),
                    new Reproduce("Oryx Insect Minion", 8, 8, 1500),
                    new Grenade(3, 80, 7, coolDown: 2500),
                    new Shoot(7, projectileIndex: 0, coolDown: 1500),
                    new State("Calm", new HpLessTransition(0.9999, "Hit")),
                    new State("Hit", new Order(15, "Oryx Insect Minion", "Angry"))
                    )
            )
            .Init("Oryx Insect Minion",
                new State(
                    new State("WithCommander",
                    new EntityNotExistsTransition("Oryx Insect Commander", 20, "Lost"),
                    new State("Guard",
                        new Prioritize(new Orbit(0.8, 2.5, 10, "Oryx Insect Commander", radiusVariance: 1), new Wander(0.4)),
                        new Shoot(99, 6, projectileIndex: 0, coolDown: 1800, coolDownOffset: 400)
                        ),
                    new State("Angry",
                        new SetAltTexture(1),
                        new Prioritize(new Follow(1.0, 12, 1), new Wander(0.4)),
                        new Shoot(99, 6, projectileIndex: 0, coolDown: 1800),
                        new Shoot(99, 8, projectileIndex: 1, coolDown: 900, coolDownOffset: 300)
                        )
                        ),
                    new State("Lost",
                        new Wander(0.5),
                        new Shoot(99, 6, projectileIndex: 0, coolDown: 1800)
                        )
                    )
            )
            .Init("Oryx's Living Floor",
                new State(
                    new TossObject("Quiet Bomb", 7, coolDown: 2500),
                    new Shoot(4, 8, projectileIndex: 0, coolDown: 1000)
                    )
            )
            .Init("Oryx's Living Floor Fire Down",
                new State(
                    new TossObject("Quiet Bomb", 7, coolDown: 2500),
                    new Shoot(4, 8, projectileIndex: 0, coolDown: 1000)
                    )
            )
            .Init("Quiet Bomb",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new State("Fuse", new TimedTransition(1500, "Pop")),
                    new State("Pop",
                        new Shoot(99, 8, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                        new Decay(100)
                        )
                    )
            );

        private static readonly string[] OryxDespawnTaunts =
        {
            "These minions will only get in my way!", "Bah! I need no minions to destroy you!", "I will finish you off myself!",
            "Leave me my minions…I wish to crush them PERSONALLY!"
        };

        private static int Oid(int exaltId) { return exaltId; }

        private static State Oryx1Phase(string name, int ms, string next, params IStateChildren[] children)
        {
            var all = new System.Collections.Generic.List<IStateChildren>(children) { new TimedTransition(ms, next) };
            return new State(name, all.ToArray());
        }

        private static IStateChildren[] OryxRing()
        {
            var list = new System.Collections.Generic.List<IStateChildren>();
            for (int a = 0; a < 360; a += 45) list.Add(new TossObject("Ring Element", 9, a, 999999));
            list.Add(new Spawn("Anti-Spectator", 4, 1, 999999));
            list.Add(new TossObject("Minion of Oryx", 12, 0, 999999));
            list.Add(new TossObject("Minion of Oryx", 12, 180, 999999));
            return list.ToArray();
        }

        private _ OryxChamber = () => Behav()
            .Init("Oryx the Mad God 1",
                new State(
                    new HeroicHealthScale(BossShare),
                    new Taunt(cooldown: 15000, text: "Fools! I still have {HP} hitpoints!"),
                    new OnDeath(
                        new Taunt(true, "You have defeated my simulacrum, but I remain safe in my wine cellar!"),
                        new Order(99, "Minion of Oryx", "Explode"),
                        new Order(99, "Assassin of Oryx", "Explode")
                        ),
                    new State("Phases",
                    new HpLessTransition(0.1, "Rage"),
                    new State("Waiting",
                        new Shoot(20, 5, 12, projectileIndex: 3, coolDown: 1200),
                        new Shoot(20, projectileIndex: 4, coolDown: 1600, coolDownOffset: 600),
                        new HpLessTransition(0.9999, "Minions1")
                        ),
                    Oryx1Phase("Minions1", 8000, "Despawn",
                        new Taunt("Go forth minions! Crush these weaklings!!!"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Spawn("Minion of Oryx", 6, 0.5, 1000),
                        new Shoot(20, 4, 10, projectileIndex: 4, coolDown: 1000)
                        ),
                    Oryx1Phase("Minions2", 10000, "Despawn",
                        new Taunt("My minions will make short work of you!"),
                        new Spawn("Minion of Oryx", 5, 0.4, 1200),
                        new Spawn("Assassin of Oryx", 3, 0.34, 2000),
                        new Shoot(99, 8, 45, projectileIndex: 2, fixedAngle: 0, coolDown: 1500),
                        new Shoot(20, 4, 10, projectileIndex: 4, coolDown: 1200, coolDownOffset: 500)
                        ),
                    Oryx1Phase("Despawn", 2000, "Choose",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(OryxDespawnTaunts),
                        new Order(99, "Minion of Oryx", "Despawn"),
                        new Order(99, "Assassin of Oryx", "Despawn")
                        ),
                    new State("Choose",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(false, 0.8),
                        new RandomTransition(2000, "Minions2", "Artifacts", "Dance1", "Dance2", "Universe", "Daze", "Gaze", "Chase")
                        ),
                    Oryx1Phase("Artifacts", 12000, "Choose",
                        new Taunt("My Artifacts will protect me!"),
                        new Spawn("Outer Guardian Element", 3, 1, 999999),
                        new TossObject("Guardian Element 1", 2, 0, 999999),
                        new TossObject("Guardian Element 2", 2, 90, 999999),
                        new TossObject("Guardian Element 3", 2, 180, 999999),
                        new TossObject("Guardian Element 4", 2, 270, 999999),
                        new Shoot(99, 12, projectileIndex: 7, fixedAngle: 0, coolDown: 1500),
                        new Shoot(30, 3, 15, projectileIndex: 9, coolDown: 2400),
                        new Shoot(30, 3, 10, projectileIndex: 8, coolDown: 2400, coolDownOffset: 1200),
                        new Shoot(99, 8, projectileIndex: 0, fixedAngle: 22.5, coolDown: 1800, coolDownOffset: 900)
                        ),
                    Oryx1Phase("Dance1", 14000, "Choose",
                        new Taunt("BE SILENT!!!"),
                        new State("Dance1Ring", OryxRing()),
                        new Grenade(4, 220, 6, fixedAngle: 90, coolDown: 2500),
                        new Grenade(4, 220, 6, fixedAngle: 210, coolDown: 2500),
                        new Grenade(4, 220, 6, fixedAngle: 330, coolDown: 2500),
                        new Shoot(99, 16, projectileIndex: Oid(13), fixedAngle: 0, coolDown: 4000),
                        new Shoot(99, 16, projectileIndex: Oid(14), fixedAngle: 11.25, coolDown: 4000, coolDownOffset: 2000)
                        ),
                    Oryx1Phase("Dance2", 14000, "Choose",
                        new Taunt("Time for more dancing! Hahahaha!"),
                        new State("Dance2Ring", OryxRing()),
                        new Grenade(4, 220, 6, fixedAngle: 90, coolDown: 2500),
                        new Grenade(4, 220, 6, fixedAngle: 210, coolDown: 2500),
                        new Grenade(4, 220, 6, fixedAngle: 330, coolDown: 2500),
                        new Shoot(99, 16, projectileIndex: Oid(13), fixedAngle: 0, coolDown: 4000),
                        new Shoot(99, 16, projectileIndex: Oid(14), fixedAngle: 11.25, coolDown: 4000, coolDownOffset: 2000),
                        new ShootTurning(99, 6, projectileIndex: Oid(12), turn: 17, coolDown: 250)
                        ),
                    new State("Universe",
                        new Taunt(new[] { "I am the master of this existence!", "I control your fate!", "The universe bends to my will alone!!!" }),
                        new Spawn("White Planet", 4, 1, 999999),
                        new Spawn("White Moon", 4, 1, 999999),
                        new State("UniverseStars",
                            new Shoot(99, 16, projectileIndex: Oid(13), fixedAngle: 0, coolDown: 999999),
                            new Shoot(99, 5, 72, projectileIndex: Oid(16), fixedAngle: 0, coolDown: 1600, coolDownOffset: 400),
                            new Shoot(99, 12, projectileIndex: 5, fixedAngle: 15, coolDown: 2000, coolDownOffset: 1200),
                            new TimedTransition(6000, "UniverseSpiral")
                            ),
                        new State("UniverseSpiral",
                            new Order(20, "White Planet", "Close"),
                            new ShootTurning(99, 4, projectileIndex: 6, turn: 11, coolDown: 150),
                            new TimedTransition(5000, "UniverseBack")
                            ),
                        new State("UniverseBack",
                            new Taunt(new[] { "Speak no more, fools!", "You have spoken your last!", "You have uttered your last pathetic whimper!", "SILENCE!" }),
                            new Order(20, "White Planet", "Far"),
                            new Shoot(99, 16, projectileIndex: Oid(13), fixedAngle: 0, coolDown: 999999),
                            new Shoot(99, 5, 72, projectileIndex: Oid(16), fixedAngle: 36, coolDown: 1600),
                            new TimedTransition(4000, "UniverseEnd")
                            ),
                        new State("UniverseEnd",
                            new Order(30, "White Planet", "Gone"),
                            new Order(30, "White Moon", "Gone"),
                            new TimedTransition(300, "Choose")
                            )
                        ),
                    new State("Daze",
                        new Taunt("Tremble before my cosmic might!"),
                        Oryx1Phase("DazeFire", 12000, "DazeEnd",
                            new Spawn("Black Planet", 4, 1, 999999),
                            new Shoot(99, 3, 120, projectileIndex: Oid(15), fixedAngle: 0, coolDown: 2000),
                            new Shoot(99, 3, 120, projectileIndex: Oid(19), coolDown: 1500, coolDownOffset: 500),
                            new Shoot(99, 12, projectileIndex: Oid(19), fixedAngle: 0, coolDown: 3500, coolDownOffset: 2000)
                            ),
                        new State("DazeEnd",
                            new Order(30, "Black Planet", "Gone"),
                            new Order(40, "Black Moon", "Gone"),
                            new TimedTransition(300, "Choose")
                            )
                        ),
                    Oryx1Phase("Gaze", 10000, "Choose",
                        new Taunt(new[] { "Insufferable fools! If I see you, I will kill you!", "All who looks upon my face shall die." }),
                        new Shoot(30, 2, 10, projectileIndex: 1, coolDown: 1000),
                        new ShootTurning(99, 3, projectileIndex: 5, scatter: true, coolDown: 400)
                        ),
                    new State("Chase",
                        new Taunt(new[] { "You WILL fear me!!!", "FOOLS! Flee while you can!", "Yes, run for your worthless lives!", "You shall never see the light of the day!" }),
                        new State("ChaseGrid",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TossObject("Chase Element", 8, 0, 999999),
                            new TossObject("Chase Element", 8, 90, 999999),
                            new TossObject("Chase Element", 8, 180, 999999),
                            new TossObject("Chase Element", 8, 270, 999999),
                            new TossObject("Chase Element", 16, 45, 999999),
                            new TossObject("Chase Element", 16, 135, 999999),
                            new TossObject("Chase Element", 16, 225, 999999),
                            new TossObject("Chase Element", 16, 315, 999999),
                            new TimedTransition(2000, "ChaseRun")
                            ),
                        Oryx1Phase("ChaseRun", 10000, "Choose",
                            new Follow(0.9, 30, 1),
                            new Shoot(20, 5, 12, projectileIndex: Oid(18), coolDown: 1200),
                            new Shoot(20, 3, 10, projectileIndex: Oid(17), coolDown: 1600, coolDownOffset: 600)
                            )
                        )
                        ),
                    new State("Rage",
                        new Taunt(new[] { "ENOUGH!!!", "I HAVE HAD ENOUGH OF YOU!!!", "DIE!!!", "THIS SHALL BE YOUR GRAVE!!!" }),
                        new ChangeSize(10, 150),
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new Spawn("Minion of Oryx", 6, 0.5, 2000),
                        new Spawn("Assassin of Oryx", 4, 0.5, 3000),
                        new Follow(0.7, 30, 1),
                        new Shoot(20, 2, 10, projectileIndex: 1, coolDown: 1200),
                        new Shoot(20, 5, 12, projectileIndex: Oid(18), coolDown: 1500, coolDownOffset: 600),
                        new Shoot(99, 4, 90, projectileIndex: Oid(17), fixedAngle: 45, coolDown: 2000, coolDownOffset: 1000)
                        )
                    )
            )
            .Init("Minion of Oryx",
                new State(
                    new State("Fight",
                        new Prioritize(new Follow(0.35, 15, 3), new Wander(0.3)),
                        new Shoot(10, 3, 12, projectileIndex: 0, coolDown: 1200),
                        new Shoot(10, projectileIndex: 1, coolDown: 1600, coolDownOffset: 600)
                        ),
                    new State("Despawn", new Decay(0)),
                    new State("Explode",
                        new State("Freeze", new TimedTransition(600, "Boom")),
                        new State("Boom", new Shoot(99, 10, projectileIndex: 0, fixedAngle: 0, coolDown: 999999), new Decay(100))
                        )
                    ),
                new ItemLoot("Health Potion", 0.03)
            )
            .Init("Assassin of Oryx",
                new State(
                    new State("Fight",
                        new Prioritize(new Swirl(1.0, 3, 20, true), new Follow(1.0, 20, 2)),
                        new Shoot(8, 3, 15, projectileIndex: 0, coolDown: 1200),
                        new Shoot(99, 8, projectileIndex: 1, coolDown: 2000, coolDownOffset: 800)
                        ),
                    new State("Despawn", new Decay(0)),
                    new State("Explode",
                        new State("Freeze", new TimedTransition(600, "Boom")),
                        new State("Boom", new Shoot(99, 10, projectileIndex: 1, fixedAngle: 0, coolDown: 999999), new Decay(100))
                        )
                    )
            )
            .Init("Ring Element",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Shoot(99, 12, projectileIndex: 0, fixedAngle: 0, coolDown: 700),
                    new State("Stand", new TimedTransition(12000, "Go")),
                    new State("Go", new Decay(0))
                    )
            )
            .Init("Anti-Spectator",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Orbit(1.2, 11, 30, "Oryx the Mad God 1", radiusVariance: 1),
                    new Shoot(99, 6, projectileIndex: 0, fixedAngle: 0, coolDown: 1000),
                    new State("Stand", new TimedTransition(12000, "Go")),
                    new State("Go", new Decay(0))
                    )
            )
            .Init("Outer Guardian Element",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Orbit(1.4, 7, 30, "Oryx the Mad God 1"),
                    new Shoot(12, 3, 10, projectileIndex: 0, coolDown: 1000),
                    new State("Stand", new TimedTransition(11000, "Go")),
                    new State("Go", new Shoot(99, 8, projectileIndex: 0, fixedAngle: 0, coolDown: 999999), new Decay(100))
                    )
            )
            .Init("Guardian Element 1", GuardianElement())
            .Init("Guardian Element 2", GuardianElement())
            .Init("Guardian Element 3", GuardianElement())
            .Init("Guardian Element 4", GuardianElement())
            .Init("White Planet",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Shoot(99, 8, projectileIndex: 0, fixedAngle: 0, coolDown: 1500),
                    new State("Far", new Orbit(0.6, 5, 30, "Oryx the Mad God 1")),
                    new State("Close", new Orbit(0.9, 2, 30, "Oryx the Mad God 1")),
                    new State("Gone", new Shoot(99, 8, projectileIndex: 1, fixedAngle: 0, coolDown: 999999), new Decay(100))
                    )
            )
            .Init("White Moon",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Orbit(0.4, 10, 30, "Oryx the Mad God 1"),
                    new Shoot(99, 8, projectileIndex: 0, fixedAngle: 0, coolDown: 1800),
                    new State("Stay"),
                    new State("Gone", new Shoot(99, 8, projectileIndex: 1, fixedAngle: 0, coolDown: 999999), new Decay(100))
                    )
            )
            .Init("Black Planet",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Orbit(0.3, 6, 30, "Oryx the Mad God 1"),
                    new Spawn("Black Moon", 1, 1, 999999),
                    new Shoot(99, 10, projectileIndex: 0, fixedAngle: 0, coolDown: 1500),
                    new State("Stay"),
                    new State("Gone", new Shoot(99, 8, projectileIndex: 1, fixedAngle: 0, coolDown: 999999), new Decay(100))
                    )
            )
            .Init("Black Moon",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Orbit(1.0, 1.5, 10, "Black Planet"),
                    new Shoot(12, 3, 10, projectileIndex: 0, coolDown: 1600),
                    new State("Stay"),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("Chase Element",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Shoot(99, 4, 90, projectileIndex: 2, fixedAngle: 0, coolDown: 300),
                    new State("Stand", new TimedTransition(12000, "Go")),
                    new State("Go", new Decay(0))
                    )
            );

        private static State GuardianElement()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                new Orbit(1.0, 2.5, 30, "Oryx the Mad God 1"),
                new Shoot(10, 3, 12, projectileIndex: 1, coolDown: 900),
                new State("Stand", new TimedTransition(11000, "Go")),
                new State("Go", new Shoot(99, 8, projectileIndex: 1, fixedAngle: 0, coolDown: 999999), new Decay(100))
                );
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
