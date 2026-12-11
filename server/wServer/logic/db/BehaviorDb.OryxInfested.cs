using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State Infested(string name, int ms, string next, params IStateChildren[] children)
        {
            return BeisaPhase(name, ms, next, children);
        }

        private static State Host(double speed, params IStateChildren[] fire)
        {
            return Minion(Concat(fire, new Follow(speed, 20, 1), new Wander(0.2)));
        }

        private static FlashRepeat InfestedPulse(int offset = 0)
        {
            return new FlashRepeat(0x2B47FE, 0.8, 1, 810, offset);
        }

        private static State Colony(System.Func<bool, IStateChildren[]> work, params IStateChildren[] whole)
        {
            return new State(Concat(whole, InfestedPulse(),
                new State("Shield1", Concat(work(false), new ConditionalEffect(ConditionEffectIndex.Invulnerable), new HpLessTransition(0.5, "Shield2"))),
                new State("Shield2", Concat(work(true), new ConditionalEffect(ConditionEffectIndex.Invulnerable)))));
        }

        private _ OryxInfested = () => Behav()
            .Init("pD Barrel No PvP", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new RollingBarrel()))

            .Init("Infested pD Blob Colony", Colony(second => new IStateChildren[]
            {
                new Grenade(3, 150, 11, coolDown: second ? 1400 : 2000, flightMs: 1600)
            },
                new ColonyPairs(5000, 4, 6, 15, "pD Blob", "pD Blob Guardian")))
            .Init("Infested pD Pterasite Colony", Colony(second => new IStateChildren[0], new Spawn("pD Pterasite", 2, 1, 999999)))
            .Init("Infested pD Swarm Colony", Colony(second => new IStateChildren[]
            {
                new Shoot(20, projectileIndex: 1, fixedAngle: 0, coolDown: 1000),
                new Shoot(20, projectileIndex: 3, fixedAngle: 0, coolDown: 1000, coolDownOffset: 200),
                new Shoot(20, projectileIndex: 4, fixedAngle: 90, coolDown: 2000, coolDownOffset: 200),
                new Shoot(20, 4, 3, projectileIndex: 2, coolDown: 1400, coolDownOffset: 200)
            }))
            .Init("pD Blob", Blob(0.37, 3, () => new IStateChildren[] {
                new Shoot(15, 3, 45, projectileIndex: 0, coolDown: 2000),
                new Shoot(15, projectileIndex: 0, coolDown: 2000, coolDownOffset: 1000) }))
            .Init("pD Blob Guardian", Blob(0.31, 4, () => new IStateChildren[] {
                new Shoot(15, 4, 50, projectileIndex: 0, coolDown: 2000),
                new Shoot(15, 3, 45, projectileIndex: 0, coolDown: 2000, coolDownOffset: 1000) }))
            .Init("pD Pterasite", new State(
                new Shoot(12, 4, 90, projectileIndex: 0, coolDown: 1600),
                new DropObject("pD Pterasite Bomb", 6, 1600),
                new State("Guard",
                    new Prioritize(new Protect(0.62, "Infested pD Pterasite Colony", 15, 6, 3), new Protect(0.62, "pD Pterasite Colony", 15, 6, 3),
                        new Wander(0.62)),
                    new EntitiesNotExistsTransition(15, "Orphan", "Infested pD Pterasite Colony", "pD Pterasite Colony")),
                new State("Orphan", new Wander(0.62), new Decay(wServer.realm.worlds.OryxCastle.PterasiteLeaveMs))))
            .Init("pD Pterasite Bomb", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new State("Fuse", new TimedTransition(600, "Pop")),
                new State("Pop",
                    new Shoot(99, 6, 60, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                    new SanctuaryBlast(SanctuaryBlast.Where.Ring, 1, 2, 120, 0, 999999, maxRange: 0),
                    new TimedTransition(200, "Gone")),
                new State("Gone", new Suicide())))
            .Init("pD Painling", Painling())
            .Init("Infested pD Painling C", Painling())
            .Init("Infested pD Painling 2", Painling())
            .Init("Infested Suit of Armor", new State())

            .Init("Infested pD Stalker C", Host(0.12, new Shoot(20, 2, 30, projectileIndex: 0, coolDown: 400)))
            .Init("Infested pD Stalker", O1Host(Host(0.41, new Shoot(20, 2, 30, projectileIndex: 0, coolDown: 400))))
            .Init("pD Stalker", Host(0.12, new Shoot(20, 2, 30, projectileIndex: 0, coolDown: 400), new ChambersHealthScale()))
            .Init("Infested pD Walker C", Walker(0.59, new Shoot(20, projectileIndex: 0, coolDown: 400)))
            .Init("Infested pD Walker", O1Host(Host(0.23, new Shoot(20, projectileIndex: 0, coolDown: 400), new Grenade(3, 110, 6, coolDown: 2400))))
            .Init("Infested pD Walker 2", Host(1.32, new Shoot(20, projectileIndex: 0, coolDown: 400), new Grenade(3, 110, 6, coolDown: 2400)))
            .Init("Infested pD Maw C", Host(0.37,
                new Shoot(20, 2, 0, projectileIndex: 0, coolDown: 800), new Shoot(20, 2, 0, projectileIndex: 1, coolDown: 800)))
            .Init("Infested pD Maw 2", Host(0.73, new Shoot(20, projectileIndex: 0, coolDown: 800), new Shoot(20, projectileIndex: 1, coolDown: 800)))
            .Init("Infested pD Tongue C", Host(0.62,
                new Shoot(20, projectileIndex: 0, coolDown: 800),
                new Shoot(20, 2, 40, projectileIndex: 0, coolDown: 800, coolDownOffset: 400),
                new Shoot(20, 6, 30, projectileIndex: 0, coolDown: 1200, coolDownOffset: 600)))
            .Init("Infested pD Tongue 2", Host(0.62, new Shoot(20, projectileIndex: 0, coolDown: 800), new Shoot(20, 6, 30, projectileIndex: 0, coolDown: 1200, coolDownOffset: 600)))

            .SameLootAs("Infested Oryx the Mad God 1", "Oryx the Mad God 1")

            .Init("Infested Oryx the Mad God 1", new State(
                new HeroicHealthScale(BossShare),
                new ConditionalEffect(ConditionEffectIndex.Armored, true),
                new HpFloor(0.55, "Minions2"),
                new OnDeath(O1Helpers(true, new Taunt(true, "This host is no more but we have plenty, follow us to the wine cellar if you dare!"),
                    new Order(99, "Infested pD Stalker", "Burst"), new Order(99, "Infested pD Walker", "Burst"))),
                new State("Fight",
                    new State("Waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(12, "Opening")),
                    new State("Opening",
                        new Wander(0.23), new StayCloseToSpawn(0.23, 4, true),
                        new Shoot(25, 9, 9, projectileIndex: 3, coolDown: 1008, coolDownOffset: 800),
                        new Shoot(25, projectileIndex: 4, coolDown: 1008, coolDownOffset: 800),
                        new HpLessTransition(0.97, "Minions1")),
                    new State("Minions1",
                        new Taunt(true, "Fools! We still have {HP} hitpoints!", "Puny mortals! Our {HP} hitpoints are more than enough!",
                    "We have {HP} hitpoints and we shall destroy you!", "Insignificant peons! We have {HP} hitpoints!",
                    "You cosmic peasants! Our {HP} hitpoints make us mightier than you!"),
                        new Taunt(2 / 3.0, true, "Go forth hosts! Crush these weaklings!!!"),
                        new InvulnerableWindows(12290, 13700),
                        new Wander(0.23), new StayCloseToSpawn(0.23, 4, true),
                        new State("Minions1Swarm",
                            new Reproduce("Infested pD Stalker", 30, 3, 400, 0),
                            new Shoot(25, 4, 9, projectileIndex: 4, coolDown: 800),
                            new TimedTransition(12100, "Minions1Quiet")),
                        new State("Minions1Quiet"),
                        new TimedTransition(13700, "Despawn1")),
                    O1Despawn("Despawn1", 5240, O1DespawnLines),
                    new State("Rest", new TimedTransition(2020, "Choose")),
                    new State("Choose",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new HpLessOnceTransition(0.551, "Minions2"),
                        new HpLessTransition(0.551, "ChooseB"),
                        new PickUnusedTransition(0, "O1PoolA", "Silent", "Control", "GazeA", "Guardians")),
                    new State("ChooseB",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new HpLessTransition(0.066, "Grave"),
                        new PickUnusedTransition(0, "O1PoolB", "Dance", "Chase", "Planets", "GazeB", "Control")),
                    O1Attack("Silent", null,
                        new Taunt(true, "BE SILENT!!!"),
                        new InvulnerableWindows(6450, 7660, 13500, 14710),
                        InfestedRing("SilentRing"),
                        new Shoot(99, 36, 10, projectileIndex: 13, fixedAngle: 5, coolDown: 7050, coolDownOffset: 4030),
                        new Shoot(99, 36, 10, projectileIndex: 14, fixedAngle: 0, coolDown: 7050, coolDownOffset: 4640),
                        new Shoot(99, 15, 24, projectileIndex: 0, fixedAngle: 90, coolDown: 600, coolDownOffset: 4840),
                        new SanctuaryBlast(SanctuaryBlast.Where.Scatter, 3, 2.5, 220, 1600, 1210, minRange: 3.7, maxRange: 5.5, coolDownOffset: 5040),
                        new TimedTransition(20560, "Rest")),
                    O1Attack("Control", null,
                        new Taunt(true, "We control your fate!", "We are the master of this existence!!!", "The universe bends to our will alone!!!"),
                        new TossObject("Infested White Planet", 8.5, 45, 999999, 1650), new TossObject("Infested White Planet", 8.5, 135, 999999, 1650),
                        new TossObject("Infested White Planet", 8.5, 225, 999999, 1650), new TossObject("Infested White Planet", 8.5, 315, 999999, 1650),
                        new TossObject("Infested White Moon", 13, 0, 999999, 1650), new TossObject("Infested White Moon", 13, 90, 999999, 1650),
                        new TossObject("Infested White Moon", 13, 180, 999999, 1650), new TossObject("Infested White Moon", 13, 270, 999999, 1650),
                        new Shoot(99, 24, 15, projectileIndex: 6, fixedAngle: 352.5, coolDown: 2020, coolDownOffset: 1830),
                        new ShootTurning(99, 10, 36, projectileIndex: 16, startAngle: 342, turn: 18, coolDown: 1010, coolDownOffset: 2850),
                        new State("ControlA",
                            new InvulnerableWindows(5670, 6070, 7480, 8900, 12520, 13940),
                            new Shoot(99, 36, 10, projectileIndex: 13, fixedAngle: 5, coolDown: 999999, coolDownOffset: 2440),
                            new ShootTurning(99, 5, 72, projectileIndex: 5, startAngle: 9.6, turn: 9.6, coolDown: 200, coolDownOffset: 5870),
                            new TimedTransition(13950, "ControlB")),
                        new State("ControlB",
                            new Taunt(true, "You have uttered your last pathetic whimper!", "Speak no more, fools!", "You have spoken your last!", "SILENCE!"),
                            new InvulnerableWindows(1820, 2630, 5860, 7680),
                            new Shoot(99, 36, 10, projectileIndex: 13, fixedAngle: 5, coolDown: 999999, coolDownOffset: 620),
                            new State("ControlBEarly", new HpLessOpenTransition(0.066, "GraveHeal"), new TimedTransition(2630, "ControlBLate")),
                            new State("ControlBLate"),
                            new TimedTransition(7680, "Choose"))),
                    O1Attack("GazeA", "Insufferable fools! If we see you, we will kill you!",
                        new Taunt(true, "All who look upon our face shall die."),
                        new InvulnerableWindows(3840, 4860, 7880, 9310),
                        new State("GazeAFire",
                            new Shoot(25, 2, 10, projectileIndex: 1, coolDown: 1010), new Shoot(25, 2, 10, projectileIndex: 1, coolDown: 1010, coolDownOffset: 610),
                            new TimedTransition(7700, "GazeAStill")),
                        new State("GazeAStill", new SetMark(O1Skip), new TimedTransition(3620, "Choose"))),
                    O1Attack("GazeB", "Insufferable fools! If we see you, we will kill you!",
                        new Taunt(true, "All who look upon our face shall die."),
                        new InvulnerableWindows(3840, 4850, 8480, 9490, 13130, 15140),
                        new State("GazeBFire",
                            new Shoot(25, 2, 10, projectileIndex: 1, coolDown: 1010), new Shoot(25, 2, 10, projectileIndex: 1, coolDown: 1010, coolDownOffset: 610),
                            new RandomVolleys(5, 1, 22.5, 200, 200, opposite: true),
                            new TimedTransition(13550, "GazeBStill")),
                        new State("GazeBStill", new SetMark(O1Skip), new TimedTransition(2400, "Choose"))),
                    O1Attack("Guardians", null,
                        new InvulnerableWindows(2830, 3840, 8880, 9890, 13920, 14930, 19970, 20970, 32160, 33570),
                        new TossObject("Infested Guardian Element 1", 2, 0, 999999), new TossObject("Infested Guardian Element 2", 2, 90, 999999),
                        new TossObject("Infested Guardian Element 3", 2, 180, 999999), new TossObject("Infested Guardian Element 4", 2, 270, 999999),
                        new TossObject("Infested Outer Guardian Element", 9, 0, 999999), new TossObject("Infested Outer Guardian Element", 9, 120, 999999),
                        new TossObject("Infested Outer Guardian Element", 9, 240, 999999),
                        new Shoot(99, 10, 30, projectileIndex: 7, fixedAngle: 75, coolDown: 1620, coolDownOffset: 1620),
                        new Shoot(25, 3, 120, projectileIndex: 9, coolDown: 1620, coolDownOffset: 1620),
                        new Shoot(25, 6, 45, projectileIndex: 8, coolDown: 1610, coolDownOffset: 6070),
                        new TimedTransition(33570, "Choose")),
                    O1Attack("Minions2", null,
                        new Taunt(true, "Fools! We still have {HP} hitpoints!", "Puny mortals! Our {HP} hitpoints are more than enough!",
                    "We have {HP} hitpoints and we shall destroy you!", "Insignificant peons! We have {HP} hitpoints!",
                    "You cosmic peasants! Our {HP} hitpoints make us mightier than you!"),
                        new InvulnerableWindows(3460, int.MaxValue),
                        new Wander(0.41), new StayCloseToSpawn(0.41, 6, true),
                        new Shoot(25, projectileIndex: 2, coolDown: 1020),
                        new Shoot(25, 2, 180, projectileIndex: 2, angleOffset: 90, coolDown: 1020),
                        new Shoot(25, 4, 9, projectileIndex: 4, coolDown: 2430),
                        new TossObject("Infested pD Stalker", 3.3, 16, 999999, 2050), new TossObject("Infested pD Stalker", 2.5, 194, 999999, 2050),
                        new TossObject("Infested pD Walker", 3.8, 327, 999999, 2050),
                        new TossObject("Infested pD Stalker", 3.9, 132, 999999, 2450), new TossObject("Infested pD Stalker", 4.7, 254, 999999, 2450),
                        new TossObject("Infested pD Walker", 3.2, 39, 999999, 2450),
                        new TossObject("Infested pD Stalker", 5.5, 213, 999999, 2860), new TossObject("Infested pD Stalker", 6.3, 305, 999999, 2860),
                        new TossObject("Infested pD Walker", 5.7, 115, 999999, 2860),
                        new TossObject("Infested pD Stalker", 11.0, 3, 999999, 3260), new TossObject("Infested pD Stalker", 11.5, 119, 999999, 3260),
                        new TossObject("Infested pD Walker", 10.5, 238, 999999, 3260),
                        new HpLessTransition(0.40, "Despawn2")),
                    O1Despawn("Despawn2", 5270, O1DespawnLines),
                    O1Attack("Dance", null,
                        new Taunt(true, "Time for more dancing! Hahahaha!!"),
                        new InvulnerableWindows(2220, 3830, 7060, 8680, 11900, 13520, 16740, 18360, 21190, 22610),
                        InfestedRing("DanceRing"),
                        new RandomVolleys(12, 4, 7.5, 200, 2220),
                        new Shoot(99, 36, 10, projectileIndex: 13, fixedAngle: 5, coolDown: 9680, coolDownOffset: 2830),
                        new Shoot(99, 36, 10, projectileIndex: 14, fixedAngle: 0, coolDown: 9680, coolDownOffset: 3430),
                        new SanctuaryBlast(SanctuaryBlast.Where.Scatter, 1, 2.5, 220, 1600, 810, minRange: 4.5, maxRange: 4.5, coolDownOffset: 2020),
                        new TimedTransition(22610, "Choose")),
                    O1Attack("Chase", null,
                        new Taunt(true, "You WILL fear us!!!"),
                        new InvulnerableWindows(7700, 8720, 12340, 13350, 16980, 18000, 21640, 22640, 25290, 26700),
                        new Shoot(25, 5, 25, projectileIndex: 18, coolDown: 2020, coolDownOffset: 4050),
                        new Shoot(25, 2, 30, projectileIndex: 17, coolDown: 1210, coolDownOffset: 4450),
                        new Shoot(25, 3, 20, projectileIndex: 17, coolDown: 1210, coolDownOffset: 5060),
                        new State("ChaseWait", Concat(ChaseGrid(), new TimedTransition(4250, "ChaseRun"))),
                        new State("ChaseRun", new Follow(0.95, 30, 1), new TimedTransition(17590, "ChaseStand")),
                        new State("ChaseStand"),
                        new TimedTransition(27100, "Choose")),
                    O1Attack("Planets", "Tremble before our cosmic might!!!",
                        new InvulnerableWindows(3830, 4840, 8480, 9490, 13120, 14140, 17780, 18790, 22420, 24640),
                        new HpLessOpenTransition(0.066, "GraveHeal"),
                        new State("PlanetsOn", Concat(PlanetRing(),
                            new Shoot(99, 3, 120, projectileIndex: 15, fixedAngle: 0, coolDown: 1010, coolDownOffset: 400),
                            new Shoot(25, 3, 120, projectileIndex: 16, coolDown: 1210, coolDownOffset: 1210),
                            new Shoot(99, 10, 36, projectileIndex: 19, fixedAngle: 342, coolDown: 4230, coolDownOffset: 3030),
                            new Shoot(99, 10, 36, projectileIndex: 19, fixedAngle: 0, coolDown: 4230, coolDownOffset: 3630),
                            new TimedTransition(22620, "PlanetsOff"))),
                        new State("PlanetsOff", Concat(O1Planets(), new TimedTransition(3640, "Choose"))))
                    ),
                new State("Grave",
                    new State("GraveCheck", new SkipTransition(O1Skip, "GraveHeal"), new TimedTransition(0, "GraveRest")),
                    new State("GraveRest", Concat(O1Helpers(false), new ConditionalEffect(ConditionEffectIndex.Invulnerable), new Flash(0x00ff00, 0.2, 20),
                        new ReturnToSpawn(false, 0.8), new TimedTransition(5230, "GraveHeal"))),
                    new State("GraveHeal", Concat(O1Helpers(true),
                        new Taunt(true, "THIS SHALL BE YOUR GRAVE!!!", "ENOUGH!!!"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(false, 0.8),
                        new HealSteps(0, 7, 400, 400, amount: 2500),
                        new TimedTransition(3020, "GraveThrow"))),
                    new State("GraveThrow",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xff0000, 0.2, 10),
                        new Shoot(99, 12, 30, projectileIndex: 18, fixedAngle: 106.5, coolDown: 999999, coolDownOffset: 200),
                        new TossObject("Infested pD Walker", 4.3, 270, 999999), new TossObject("Infested pD Walker", 4.3, 30, 999999),
                        new TimedTransition(410, "GraveSwell")),
                    new State("GraveSwell",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(8, 160),
                        new TimedTransition(600, "GraveSpawn")),
                    new State("GraveSpawn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(8, 160),
                        new Spawn("Infested pD Walker", 1, 1, 999999),
                        new TossObject("Infested pD Stalker", 3, 45, 999999), new TossObject("Infested pD Stalker", 3, 225, 999999),
                        new TimedTransition(200, "GraveOpen")),
                    new State("GraveOpen",
                        new ChangeSize(8, 160),
                        new Follow(0.95, 30, 1),
                        new Shoot(14, 2, 16, projectileIndex: 1, coolDown: 1210),
                        new Shoot(8, 4, 90, projectileIndex: 17, angleOffset: 45, coolDown: 2010),
                        new Shoot(8, 6, 25, projectileIndex: 18, coolDown: 3430),
                        new Reproduce("Infested pD Walker", 40, 99, 5030, 0),
                        new TossObject("Infested pD Stalker", 3, 45, 15100, 15100), new TossObject("Infested pD Stalker", 3, 225, 15100, 15100)))
                ))
            .Init("Infested Ring Element", Minion(new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new TimedTransition(19300, "Gone"),
                new State("RingWarm",
                    new Shoot(99, 12, 30, projectileIndex: 9, fixedAngle: 75, coolDown: 800, coolDownOffset: 1000),
                    new TimedTransition(2000, "RingFire")),
                new State("RingFire", new Shoot(99, 12, 30, projectileIndex: 0, fixedAngle: 75, coolDown: 800))))
            .Init("Infested Anti-Spectator", Minion(new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Orbit(3.47, 12, 30, "Infested Oryx the Mad God 1", speedVariance: 0, reverse: true),
                new Shoot(99, 10, 36, projectileIndex: 0, fixedAngle: 342, coolDown: 1600, coolDownOffset: 1600),
                new Shoot(99, 10, 36, projectileIndex: 0, fixedAngle: 0, coolDown: 2000, coolDownOffset: 2000),
                new TimedTransition(18400, "Gone")))
            .Init("Infested White Planet", Minion(new Orbit(0.77, 8.5, 30, "Infested Oryx the Mad God 1"),
                new Shoot(20, 10, 36, projectileIndex: 0, coolDown: 1400), new OnDeath(new Shoot(99, 8, 45, projectileIndex: 1, fixedAngle: 157.5))))
            .Init("Infested White Moon", Minion(new Orbit(0.9, 13, 30, "Infested Oryx the Mad God 1"),
                new Shoot(20, 10, 36, projectileIndex: 0, coolDown: 800)))
            .Init("Infested Black Planet", Minion(new Orbit(0.41, 9.5, 30, "Infested Oryx the Mad God 1", radiusVariance: 5),
                new Shoot(20, 10, 36, projectileIndex: 0, coolDown: 2000), new OnDeath(new Shoot(99, 8, 45, projectileIndex: 1, fixedAngle: 157.5))))
            .Init("Infested Black Moon", Minion(new Follow(1.48, 20, 2),
                new Shoot(20, 3, 15, projectileIndex: 0, coolDown: 3000)))
            .Init("Infested Chase Element", Minion(
                new State("ChaseLand", new TimedTransition(200, "ChaseArmed")),
                new State("ChaseArmed",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new Shoot(99, 10, 36, projectileIndex: 0, fixedAngle: 72, coolDown: 810, coolDownOffset: 200),
                    new Shoot(99, 4, 90, projectileIndex: 1, fixedAngle: 315, coolDown: 2430, coolDownOffset: 200),
                    new TimedTransition(19620, "Gone"))))
            .Init("Infested Guardian Element 1", GuardianElement(0))
            .Init("Infested Guardian Element 2", GuardianElement(90))
            .Init("Infested Guardian Element 3", GuardianElement(180))
            .Init("Infested Guardian Element 4", GuardianElement(270))
            .Init("Infested Outer Guardian Element", new State(
                new State("Land", new GuardianOrbit("Infested Oryx the Mad God 1", 8.47, 105, 0.9, 1000, 400), new TimedTransition(200, "Fight")),
                new State("Fight",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new GuardianOrbit("Infested Oryx the Mad God 1", 8.47, 105, 0.9, 1000, 200),
                    new Shoot(20, 3, 9, projectileIndex: 0, coolDown: 800, coolDownOffset: 600),
                    new TimedTransition(31940, "Gone")),
                new State("Gone", new Suicide())))
            .Init("Infested O2 Bullet Split", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new State("Fire", new RandomRing(0, 6), new TimedTransition(200, "Gone")),
                new State("Gone", new Suicide())))

            .Init("Infested Oryx the Mad God 2", new State(
                new HeroicHealthScale(BossShare),
                new ConditionalEffect(ConditionEffectIndex.Armored, true),
                new Taunt(true, new Cooldown(20100, 0),
                    "Pathetic mortals! We have {HP} hitpoints!", "Foolish humans! Our {HP} hitpoints give us strength!",
                    "We have {HP} hitpoints and we shall annihilate you!", "Miniscule worms! We still have {HP} hitpoints!",
                    "Galactic serfs! Cower before our {HP} hitpoints!"),
                new State("Waiting", new StayCloseToSpawn(0.23, 10, true), new Wander(0.23),
                    new PlayerWithinTransition(15, "Volleys")),
                new State("Volleys", Concat(O2Volleys(1600, 2900, 0),
                    new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 337.5, coolDown: 2820),
                    new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 357.5, coolDown: 2820),
                    new StayCloseToSpawn(0.23, 10, true), new Wander(0.23),
                    new Spawn("Infested pD Walker 2", 2, 1, 999999), new Spawn("Infested pD Maw 2", 2, 1, 999999),
                    new HpLessTransition(0.8, "At80"))),
                new State("At80", new PickUnusedTransition(0, "O2Attack", "Dance", "Whole", "Power", "Hivemind")),
                new State("Dance", Concat(Concat(O2Ring(), O2Immune()),
                    new Taunt(true, "Do you still remember how to dance? Haha!"),
                    new InvulnerableSpells(6030, 6030, 2000),
                    new ReturnToSpawn(false, 1.0),
                    new ShootTurning(99, 10, 36, projectileIndex: 11, startAngle: 342, turn: 18, coolDown: 800, coolDownOffset: 4000),
                    new ArtifactRing("Infested O2 Bomb Artifact 2", 8, 40, 10, 3600),
                    new SanctuaryBlast(SanctuaryBlast.Where.Players, 0, 3, 250, 1500, 2000, maxRange: 15),
                    new HpLessOnceTransition(0.5, "Painlings"), new HpLessTransition(0.1, "Enough"))),
                new State("Whole", Concat(O2Immune(),
                    new Taunt(true, "There is no point in running from us, let's become whole!"),
                    new InvulnerableSpells(6030, 6040, 2010),
                    new CircleSpot(0.65, 88, 4400),
                    new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 337.5, coolDown: 999999, coolDownOffset: 2000),
                    new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 357.5, coolDown: 999999, coolDownOffset: 3000),
                    new Shoot(25, 7, 22, projectileIndex: 17, coolDown: 1810, coolDownOffset: 4020),
                    new Shoot(25, 6, 22, projectileIndex: 17, coolDown: 1810, coolDownOffset: 5020),
                    new ShootTurning(99, 1, projectileIndex: 18, startAngle: 120, turn: 30, coolDown: 604, coolDownOffset: 4020),
                    new SelfBlast(14, 5, 10080, 4000, ConditionEffectIndex.Slowed, 3000),
                    new SanctuaryBlast(SanctuaryBlast.Where.Players, 0, 3, 200, 2000, 10080, maxRange: 15, coolDownOffset: 4000),
                    new HpLessOnceTransition(0.5, "Painlings"), new HpLessTransition(0.1, "Enough"))),
                new State("Painlings", Concat(Concat(O2Volleys(1600, 2900, 4000), O2SpellRings()),
                    new Taunt(true, "Our painlings will teach you the meaning of fear!"),
                    new Flash(0xffffff, 0.5, 8),
                    new InvulnerableSpells(4000),
                    new Order(30, "Infested O2 Bomb Artifact 2", "Leave"),
                    new State("PainlingsWait", new TimedTransition(5600, "PainlingsCome")),
                    new State("PainlingsCome", new Spawn("Infested pD Painling 2", 3, 1, 999999)),
                    new WanderNear(0.23, 1, 7.5),
                    new HpLessTransition(0.4, "At40"))),
                new State("At40", new PickUnusedTransition(0, "O2Attack", "Dance", "Whole", "Power", "Hivemind")),
                new State("Power", Concat(O2Immune(),
                    new Taunt(true, "You cannot withstand this power!"),
                    new InvulnerableSpells(6040, 6070, 2020),
                    new ShootTurning(99, 4, 12, projectileIndex: 16, startAngle: 64, turn: -20, coolDown: 600, coolDownOffset: 4000),
                    new ShootTurning(99, 4, 12, projectileIndex: 16, startAngle: 244, turn: -20, coolDown: 600, coolDownOffset: 4000),
                    new Shoot(99, 5, 72, projectileIndex: 6, fixedAngle: 0, coolDown: 2800, coolDownOffset: 4000),
                    new Shoot(99, 5, 72, projectileIndex: 6, fixedAngle: 5, coolDown: 5600, coolDownOffset: 5400),
                    new Shoot(99, 5, 72, projectileIndex: 6, fixedAngle: -5, coolDown: 5600, coolDownOffset: 8200),
                    new ArtifactSpiral("Infested O2 Bomb Artifact", 400, 30, 4000),
                    new Order(30, "Infested O2 Bomb Artifact 2", "Leave"),
                    new HpLessOnceTransition(0.5, "Painlings"), new HpLessTransition(0.1, "Enough"))),
                new State("Hivemind", Concat(O2Immune(),
                    new Taunt(true, "Ignorant fools! We wield the power of a hivemind!"),
                    new Order(30, "Infested O2 Bomb Artifact 2", "Leave"),
                    new InvulnerableSpells(6040, 6030, 2010),
                    new CircleSpot(0.65, 88, 4400),
                    new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 357.5, coolDown: 999999, coolDownOffset: 3020),
                    new SplitCross("Infested O2 Bullet Split", 15, 4, 0, 20, 603, 4030),
                    new HpLessOnceTransition(0.5, "Painlings"), new HpLessTransition(0.1, "Enough"))),
                new State("Enough", Concat(Concat(O2Volleys(800, 1500, 4000), O2SpellRings()),
                    new Taunt(true, "That's ENOUGH!"),
                    new Flash(0xffffff, 0.5, 8),
                    new InvulnerableSpells(14000),
                    InfestedPulse(14200),
                    new WanderNear(0.23, 1, 7.5),
                    new Order(30, "Infested O2 Bomb Artifact 2", "Leave"),
                    new ShootTurning(25, 9, 40, projectileIndex: 0, turn: 20, coolDown: 800, coolDownOffset: 7800),
                    new Shoot(99, 36, 10, projectileIndex: 13, fixedAngle: 5, coolDown: 7050, coolDownOffset: 7000),
                    new Shoot(99, 36, 10, projectileIndex: 14, fixedAngle: 0, coolDown: 7050, coolDownOffset: 7600),
                    new State("EnoughSpell", new TimedTransition(15680, "EnoughPainlings")),
                    new State("EnoughPainlings", new Spawn("Infested pD Painling 2", 3, 1, 999999))))
                ));

        private static IStateChildren[] O2Volleys(int id2, int id6, int after)
        {
            return new IStateChildren[]
            {
                new Shoot(11, 3, 9, projectileIndex: 1, coolDown: 800, coolDownOffset: after), new Shoot(11, 2, 9, projectileIndex: 5, coolDown: 800, coolDownOffset: after),
                new Shoot(12, 2, 9, projectileIndex: 3, coolDown: 1000, coolDownOffset: after + 200),
                new Shoot(13, 3, 9, projectileIndex: 4, coolDown: 1200, coolDownOffset: after + 400),
                new Shoot(5, 3, 9, projectileIndex: 2, coolDown: id2, coolDownOffset: after + 600),
                new Shoot(12, 3, 9, projectileIndex: 6, coolDown: id6, coolDownOffset: after + 800)
            };
        }

        private static IStateChildren[] O2Ring()
        {
            return new IStateChildren[]
            {
                new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 337.5, coolDown: 3000),
                new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 357.5, coolDown: 3000, coolDownOffset: 1000)
            };
        }

        private static IStateChildren[] O2SpellRings()
        {
            return new IStateChildren[]
            {
                new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 337.5, coolDown: 999999),
                new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 357.5, coolDown: 999999, coolDownOffset: 1810),
                new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 337.5, coolDown: 999999, coolDownOffset: 3620),
                new Shoot(99, 8, 45, projectileIndex: 0, fixedAngle: 337.5, coolDown: 999999, coolDownOffset: 4020)
            };
        }

        private static IStateChildren[] O2Immune()
        {
            return new IStateChildren[]
            {
                new ConditionalEffect(ConditionEffectIndex.StunImmune), new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                new ConditionalEffect(ConditionEffectIndex.DazedImmune), new ConditionalEffect(ConditionEffectIndex.ParalyzedImmune)
            };
        }

        private static Behavior[] O1Helpers(bool guardians, params Behavior[] first)
        {
            var list = new System.Collections.Generic.List<Behavior>(first);
            var kinds = new System.Collections.Generic.List<string> { "Infested Ring Element", "Infested Anti-Spectator", "Infested White Planet",
                "Infested White Moon", "Infested Black Planet", "Infested Black Moon" };
            if (guardians) kinds.AddRange(new[] { "Infested Guardian Element 1", "Infested Guardian Element 2", "Infested Guardian Element 3",
                "Infested Guardian Element 4", "Infested Outer Guardian Element" });
            foreach (var k in kinds) list.Add(new Order(99, k, "Gone"));
            return list.ToArray();
        }

        private static State GuardianElement(double angle)
        {
            const string oryx = "Infested Oryx the Mad God 1";
            return new State(
                new State("Land", new GuardianOrbit(oryx, 2, 215), new TimedTransition(200, "Wait")),
                new State("Armed",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                    new State("Wait", new GuardianOrbit(oryx, 2, 215), new TimedTransition(1800, "BurstA")),
                    new State("BurstA", new GuardianOrbit(oryx, 2, 215),
                        new Shoot(99, projectileIndex: 0, fixedAngle: angle, coolDown: 400),
                        new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 90, coolDown: 999999, coolDownOffset: 6040),
                        new TimedTransition(6440, "SwellA")),
                    new State("SwellA", new GuardianOrbit(oryx, 2, 715), new ChangeSize(8, 230),
                        new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 90, coolDown: 999999, coolDownOffset: 400),
                        new TimedTransition(4820, "ShrinkA")),
                    new State("ShrinkA", new GuardianOrbit(oryx, 2, 215), new ChangeSize(-13, 130), new TimedTransition(600, "BurstB")),
                    new State("BurstB", new GuardianOrbit(oryx, 2, 215), new ChangeSize(-13, 130),
                        new Shoot(99, projectileIndex: 0, fixedAngle: angle + 45, coolDown: 400),
                        new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 90, coolDown: 999999, coolDownOffset: 5230),
                        new TimedTransition(5630, "SwellB")),
                    new State("SwellB", new GuardianOrbit(oryx, 2, 715), new ChangeSize(8, 230),
                        new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 90, coolDown: 999999, coolDownOffset: 400),
                        new TimedTransition(4820, "ShrinkB")),
                    new State("ShrinkB", new GuardianOrbit(oryx, 2, 215), new ChangeSize(-13, 130), new TimedTransition(600, "BurstC")),
                    new State("BurstC", new GuardianOrbit(oryx, 2, 215), new ChangeSize(-13, 130),
                        new Shoot(99, projectileIndex: 0, fixedAngle: angle, coolDown: 400),
                        new TimedTransition(5220, "Flash")),
                    new State("Flash", new GuardianOrbit(oryx, 2, 215), new Flash(0x00ff00, 0.2, 12), new TimedTransition(2410, "Pop")),
                    new State("Pop", new Shoot(99, 8, 45, projectileIndex: 1, fixedAngle: 157.5, coolDown: 999999), new TimedTransition(200, "Gone"))),
                new State("Gone", new Suicide()));
        }

        private static IStateChildren InfestedRing(string name)
        {
            var list = new System.Collections.Generic.List<IStateChildren>();
            for (int i = 0; i < 15; i++) list.Add(new TossObject("Infested Ring Element", 8, i * 24, 999999));
            list.Add(new Spawn("Infested Anti-Spectator", 4, 0.25, 600));
            return new State(name, list.ToArray());
        }

        private static Behavior[] PlanetRing()
        {
            var list = new System.Collections.Generic.List<Behavior>();
            for (int i = 0; i < 8; i++)
            {
                list.Add(new TossObject("Infested Black Planet", 9.5, i * 45, 999999));
                list.Add(new TossObject("Infested Black Moon", 9.5, i * 45, 999999));
            }
            return list.ToArray();
        }

        private static Behavior[] O1Planets()
        {
            return new Behavior[] { new Order(99, "Infested Black Planet", "Gone"), new Order(99, "Infested Black Moon", "Gone") };
        }

        private static Behavior[] ChaseGrid()
        {
            var at = new[] { 0, 0, 8, 0, 0, 8, -8, 0, 0, -8, 8, 8, -8, 8, -8, -8, 8, -8, 16, 0, 0, 16, -16, 0, 0, -16, -16, 16, -16, -16 };
            var list = new System.Collections.Generic.List<Behavior>();
            for (int i = 0; i < at.Length; i += 2)
                list.Add(new TossObject("Infested Chase Element", System.Math.Sqrt(at[i] * at[i] + at[i + 1] * at[i + 1]),
                    System.Math.Atan2(at[i + 1], at[i]) * 180 / System.Math.PI, 999999, 1620));
            return list.ToArray();
        }

        private const string O1Skip = "O1Skip";

        private static readonly string[] O1DespawnLines =
        {
            "Fools! You will soon join us!", "Lesser hosts will only get in our way!!!", "Bah! We need no brethren to destroy you!!",
            "We will finish you off ourselves!", "Leave us brethren... we will need you to crush them!"
        };

        private static State O1Attack(string name, string warn, params IStateChildren[] go)
        {
            var rest = new System.Collections.Generic.List<IStateChildren>(O1Helpers(false));
            rest.Add(new ConditionalEffect(ConditionEffectIndex.Invulnerable));
            rest.Add(new Flash(0x00ff00, 0.2, 20));
            rest.Add(new ReturnToSpawn(false, 0.8));
            if (warn != null) rest.Add(new Taunt(true, warn));
            rest.Add(new TimedTransition(5200, name + "Go"));
            return new State(name,
                new State(name + "Check", new SkipTransition(O1Skip, name + "Go"), new TimedTransition(0, name + "Rest")),
                new State(name + "Rest", rest.ToArray()),
                new State(name + "Go", go));
        }

        private static State O1Despawn(string name, int ms, string[] lines)
        {
            return new State(name,
                new Taunt(true, lines),
                new Flash(0x00ff00, 0.2, 20),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Order(99, "Infested pD Stalker", "Gone"), new Order(99, "Infested pD Walker", "Gone"),
                new SetMark(O1Skip),
                new TimedTransition(ms, "Choose"));
        }

        private static State Painling()
        {
            return new State(
                new State("Run", new Follow(1.15, 20, 0), new PlayerWithinTransition(1.5, "Flash")),
                new State("Flash", new Follow(1.15, 20, 0), new Flash(0xffff0000, 0.4, 6), new TimedTransition(200, "Still")),
                new State("Still", new TimedTransition(1000, "Burst")),
                new State("Burst",
                    new Shoot(99, 10, 36, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                    new BlastLeaving(2.4, 150, "pD Painling Explosion", 400),
                    new TimedTransition(200, "Gone")),
                new State("Gone", new Suicide()));
        }

        private static State Walker(double speed, params IStateChildren[] fire)
        {
            return new State(
                new State("Idle", new Wander(0.2), new PlayerWithinTransition(20, "Chase")),
                new State("Fight",
                    new NoPlayerWithinTransition(20, "Idle"),
                    new State("Chase", Concat(fire, new Follow(speed, 20, 1), new Wander(0.2), new SelfBlast(3, 110, 400),
                        new TimedTransition(2000, "Circle"))),
                    new State("Circle", Concat(fire, new CircleInPlace(speed, 1.4), new TimedTransition(3400, "Chase")))),
                new State("Gone", new Suicide()));
        }

        private static State Blob(double speed, double radius, System.Func<IStateChildren[]> fire)
        {
            return new State(
                new State("Circle", Concat(fire(), new Prioritize(new Protect(speed, "Infested pD Blob Colony", 15, radius, 1.5),
                        new Protect(speed, "pD Blob Colony", 15, radius, 1.5), new Wander(speed)),
                    new EntitiesNotExistsTransition(15, "Chase", "Infested pD Blob Colony", "pD Blob Colony"))),
                new State("Chase", Concat(fire(), new Follow(speed, 15, 2))));
        }

        private static State O1Host(State host)
        {
            return new State(
                new State("Live", host, new EntityNotExistsTransition("Infested Oryx the Mad God 1", 99, "Burst")),
                new State("Burst",
                    new State("BurstFlash", new Flash(0xffffff, 0.2, 10), new TimedTransition(2010, "BurstFire")),
                    new State("BurstFire", new Shoot(99, 5, 72, projectileIndex: 0, fixedAngle: 144, coolDown: 999999), new TimedTransition(200, "BurstGone")),
                    new State("BurstGone", new Suicide())));
        }

        private static State Minion(params IStateChildren[] children)
        {
            return new State(
                new State("Fight", children),
                new State("Gone", new Suicide()));
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
