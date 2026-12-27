using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const float IgCentreX = 128.5f, IgCentreY = 49.5f;
        private const double IgRun = 1.67, IgWalk = 1.22;
        private const string IgTaskMaster = "Oryx Guardian TaskMaster";

        private static State IgRest(string name, bool home, bool alone = false)
        {
            var ring = new Shoot(99, 10, 36, projectileIndex: 2, fixedAngle: alone ? 0 : 342, coolDown: 2000);
            return home ? new State(name, new StayCloseToSpawn(0.32, 5), new Wander(0.32), ring) : new State(name, new Wander(0.32), ring);
        }

        private static State IgBackToBack(bool left, string sfx)
        {
            return new State("BackToBack" + sfx,
                new MoveTo(left ? 128.3f : 128.8f, left ? IgCentreY : 49.28f, IgRun, isMapPosition: true),
                new State("BackToBackGo" + sfx,
                    new TimedTransition(1800, "BackToBackFire" + sfx)
                    ),
                new State("BackToBackFire" + sfx,
                    new Shoot(99, 7, 26, projectileIndex: 1, fixedAngle: left ? 180 : 0, coolDown: 1000),
                    new Shoot(99, 8, 22, projectileIndex: 1, fixedAngle: left ? 169 : 349, coolDown: 1000, coolDownOffset: 200)
                    )
                );
        }

        private static State IgSweep(bool left, string sfx, bool alone = false)
        {
            var go = new State("SweepGo" + sfx,
                new MoveTo(left ? 121.46f : 135.54f, IgCentreY, IgRun, isMapPosition: true),
                new TimedTransition(alone ? 1700 : 1200, "SweepFire" + sfx)
                );
            var fire = new State("SweepFire" + sfx,
                new ShootTurning(99, 1, projectileIndex: 0, startAngle: left ? 240 : 300, turn: left ? 10 : -10, coolDown: 200),
                new ShootTurning(99, 1, projectileIndex: 0, startAngle: left ? 120 : 60, turn: left ? -10 : 10, coolDown: 200),
                new TimedTransition(2300, "SweepMeet" + sfx)
                );
            var meet = new State("SweepMeet" + sfx,
                new Shoot(99, 1, projectileIndex: 0, fixedAngle: left ? 0 : 180, coolDown: 999999)
                );
            if (!alone)
                return new State("Sweep" + sfx, go, fire, meet);
            return new State("Sweep" + sfx,
                new State("SweepRing" + sfx,
                    new Shoot(99, 10, 36, projectileIndex: 2, fixedAngle: 0, coolDown: 999999),
                    new TimedTransition(300, "SweepGo" + sfx)
                    ),
                go, fire, meet);
        }

        private static State IgSpin(bool left, string sfx)
        {
            return new State("Spin" + sfx,
                new State("SpinGo" + sfx,
                    new MoveTo(IgCentreX, IgCentreY, IgRun, isMapPosition: true),
                    new TimedTransition(800, "SpinOut" + sfx)
                    ),
                new State("SpinOut" + sfx,
                    new MoveTo(left ? 124.5f : 132.5f, IgCentreY, IgRun, isMapPosition: true),
                    new TimedTransition(400, "SpinFire" + sfx)
                    ),
                new State("SpinFire" + sfx,
                    new Orbit(0.23, 4, 30, IgTaskMaster, speedVariance: 0, radiusVariance: 0, reverse: true),
                    new ShootTurning(99, 2, 180, projectileIndex: 0, startAngle: 90, turn: 40, coolDown: 200),
                    new TimedTransition(4900, "SpinDone" + sfx)
                    ),
                new State("SpinDone" + sfx,
                    new Wander(0.32)
                    )
                );
        }

        private static State IgCircle(string sfx)
        {
            return new State("Circle" + sfx,
                new Orbit(0.55, 4, 30, IgTaskMaster, speedVariance: 0, radiusVariance: 0, reverse: true),
                new Shoot(99, 2, 10, projectileIndex: 0, fixedAngle: 355, coolDown: 1000),
                new Shoot(99, 2, 10, projectileIndex: 0, fixedAngle: 85, coolDown: 1000),
                new Shoot(99, 2, 10, projectileIndex: 0, fixedAngle: 175, coolDown: 1000),
                new Shoot(99, 2, 10, projectileIndex: 0, fixedAngle: 265, coolDown: 1000)
                );
        }

        private static State IgChase(string sfx)
        {
            return new State("Chase" + sfx,
                new Follow(IgWalk, 25, 1),
                new Shoot(25, 5, 10, projectileIndex: 0, coolDown: 1000)
                );
        }

        private static State IgBoth(State phase, string other, int ms)
        {
            return new State(phase.Name + "Lead",
                new Order(60, other, phase.Name),
                phase,
                new TimedTransition(ms, "Between")
                );
        }

        private static State IgLead()
        {
            const string other = "Infested Oryx Stone Guardian Right";
            return new State("Lead",
                new State("Rest",
                    new Order(60, other, "Rest"),
                    IgRest("Restx", true),
                    new TimedTransition(3800, "Choose")
                    ),
                new State("Between",
                    new Order(60, other, "Between"),
                    IgRest("Betweenx", false),
                    new TimedTransition(3800, "Choose")
                    ),
                new State("Choose",
                    new RandomTransition(100, "SpinLead", "SweepLead", "BackToBackLead", "CircleLead", "ChaseLead", "ChaseRightLead")
                    ),
                IgBoth(IgSpin(true, ""), other, 6400),
                IgBoth(IgSweep(true, ""), other, 4000),
                IgBoth(IgBackToBack(true, ""), other, 7000),
                IgBoth(IgCircle(""), other, 4400),
                new State("ChaseLead",
                    new Order(60, other, "Between"),
                    IgChase(""),
                    new TimedTransition(3600, "Choose")
                    ),
                new State("ChaseRightLead",
                    new Order(60, other, "Chase"),
                    IgRest("Resty", false),
                    new TimedTransition(3600, "Choose")
                    )
                );
        }

        private static State IgFollow()
        {
            return new State("Follow",
                IgRest("Rest", true),
                IgRest("Between", false),
                IgSpin(false, ""), IgSweep(false, ""), IgBackToBack(false, ""), IgCircle(""), IgChase("")
                );
        }

        private static State IgAlonePhase(State phase, int ms)
        {
            return new State(phase.Name + "Alone",
                phase,
                new TimedTransition(ms, "AloneChoose")
                );
        }

        private static State IgAlone(bool left)
        {
            return new State("Alone",
                new State("Mend",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Flash(0x888888, 1.0, 5),
                    new HealSteps(0, 8, 600, 600, amount: 1600),
                    new TimedTransition(5000, "Sword")
                    ),
                new State("AloneOpen",
                    InfestedPulse(),
                    new State("AloneChoose",
                        new RandomTransition(100, "Sword", "Spin2Alone", "Sweep2Alone", "BackToBack2Alone", "Circle2Alone", "Chase2Alone")
                        ),
                    IgAlonePhase(IgSpin(left, "2"), 6400),
                    IgAlonePhase(IgSweep(left, "2", alone: true), 4800),
                    IgAlonePhase(IgBackToBack(left, "2"), 7000),
                    IgAlonePhase(IgCircle("2"), 4400),
                    IgAlonePhase(IgChase("2"), 3400),
                    new State("Sword",
                        new State("SwordGo",
                            new MoveTo(left ? 125.5f : 131.5f, 39.5f, IgRun, isMapPosition: true),
                            new TimedTransition(800, "SwordTop")
                            ),
                        new State("SwordTop",
                            new MoveTo(left ? 3 : -3, 0, IgWalk),
                            new TimedTransition(400, "SwordThrow")
                            )
                        )
                    ),
                new State("SwordShut",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("SwordThrow",
                        new TossObject("Infested Oryx Guardian Sword", 10, 90, 999999, picture: "Ancient Stone Sword"),
                        new TimedTransition(2500, "SwordHold")
                        ),
                    new State("SwordHold",
                        new EntityNotExistsTransition("Infested Oryx Guardian Sword", 30, "SwordBack")
                        ),
                    new State("SwordBack",
                        new TimedTransition(1800, "AloneChoose")
                        )
                    )
                );
        }

        private static State IgSword()
        {
            return new State(
                new State("SwordFight",
                    new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 36, coolDown: 2000),
                    new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 0, coolDown: 2000, coolDownOffset: 600),
                    new HpLessTransition(0.5, "SwordHome")
                    ),
                new State("SwordHome",
                    new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 157.5, coolDown: 999999),
                    new Grenade(4, 50, 10, fixedAngle: 270, coolDown: 999999, flightMs: 1600, thrown: "Ancient Stone Sword", evenShiftX: -0.5),
                    new TimedTransition(200, "SwordGone")
                    ),
                new State("SwordGone",
                    new Decay(0)
                    )
                );
        }

        private static State InfestedStoneGuardian(bool left)
        {
            string other = left ? "Infested Oryx Stone Guardian Right" : "Infested Oryx Stone Guardian Left";
            return new State(
                new HeroicHealthScale(BossShare),
                new ConditionalEffect(ConditionEffectIndex.Armored, true),
                new State("Asleep",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("Statue",
                        InfestedPulse(),
                        new PlayerWithinTransition(12, "Waking")
                        ),
                    new State("Waking",
                        new Flash(0x888888, 1.0, 3),
                        new TimedTransition(3200, "Rest")
                        )
                    ),
                new State("Fight",
                    InfestedPulse(),
                    new EntityNotExistsTransition(other, 80, "Mend"),
                    left ? IgLead() : IgFollow()
                    ),
                IgAlone(left)
                );
        }

        private _ OryxInfestedGuardians = () => Behav()
            .Init("Infested Oryx Stone Guardian Left", InfestedStoneGuardian(true))
            .Init("Infested Oryx Stone Guardian Right", InfestedStoneGuardian(false))
            .Init("Infested Oryx Guardian Sword", IgSword());
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
