using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State Wakes(params IStateChildren[] fight)
        {
            return new State(
                new HeroicHealthScale(MinionShare),
                new State("Idle", new PlayerWithinTransition(13, "Fight")),
                new State("Fight", fight));
        }

        private static State[] OfficerCycle(string p, int fireball, int arrow, int wave)
        {
            return new[]
            {
                Timed(p + "Waves", 2400, p + "Rest1", new Shoot(12, 5, 12, projectileIndex: wave, coolDown: 300)),
                Timed(p + "Rest1", 1200, p + "Radial"),
                Timed(p + "Radial", 2400, p + "Rest2", new ConditionalEffect(ConditionEffectIndex.Armored),
                    new ShootTurning(14, 12, 30, projectileIndex: arrow, turn: 15, coolDown: 600)),
                Timed(p + "Rest2", 1200, p + "Chase"),
                Timed(p + "Chase", 3000, p + "Rest3", new Follow(Sp(4.5), 13, 1), new Shoot(12, 3, 15, projectileIndex: fireball, coolDown: 400)),
                Timed(p + "Rest3", 1200, p + "Waves")
            };
        }

        private static State[] SergeantCycle(string p, int first)
        {
            var burst = new IStateChildren[4];
            for (int i = 0; i < 4; i++) burst[i] = new Shoot(14, 3, 90, projectileIndex: first + i, coolDown: 99999);
            return new[]
            {
                Timed(p + "Flash", 600, p + "Lunge", new Flash(0xffff0000, 0.15, 4)),
                Timed(p + "Lunge", 700, p + "Burst", new Charge(Sp(10), 12, 99999)),
                Timed(p + "Burst", 300, p + "Pause", burst),
                Timed(p + "Pause", 1500, p + "Flash", new Wander(Sp(1)))
            };
        }

        private static State[] MajorCycle(string p, int wave, int stab, int slash, int speedUp)
        {
            return new[]
            {
                Timed(p + "Charge", 2500, p + "Ring", new ConditionalEffect(ConditionEffectIndex.Armored), new Follow(Sp(6), 13, 0),
                    new Shoot(12, 3, 20, projectileIndex: wave, coolDown: 300 / speedUp)),
                Timed(p + "Ring", 300, p + "Rest", new Shoot(12, 12, 30, projectileIndex: stab, coolDown: 99999),
                    new Shoot(12, 12, 30, projectileIndex: slash, angleOffset: 15, coolDown: 99999)),
                Timed(p + "Rest", 2000 / speedUp, p + "Charge")
            };
        }

        private _ OryxSanctuaryWing = () => Behav()
            .Init("Oryx Officer", Wakes(
                new State("Calm", Concat(OfficerCycle("C", 0, 1, 2), new HpLessTransition(0.5, "Enraged"))),
                new State("Enraged", OfficerCycle("E", 3, 4, 5))))
            .Init("Oryx Sergeant", Wakes(
                new State("Calm", Concat(SergeantCycle("C", 0), new HpLessTransition(0.5, "Retreat"))),
                Timed("Retreat", 1500, "Enraged", new StayBack(Sp(5), 10)),
                new State("Enraged", SergeantCycle("E", 4))))
            .Init("Oryx Major", Wakes(
                new State("Calm", Concat(MajorCycle("C", 0, 1, 2, 1), new HpLessTransition(0.1, "Grow"))),
                Timed("Grow", 1500, "Enraged", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ChangeSize(20, 130), new FullHeal()),
                new State("Enraged", MajorCycle("E", 3, 4, 5, 2))))
            .Init("Oryx Minister", Wakes(
                new TossObject("Oryx Minister Portal", 1, 0, 99999),
                new TossObject("Oryx Minister Portal", 1, 180, 99999),
                new Follow(Sp(5.3), 13, 1),
                new TrailShoot(13, 0, 90, 200)))
            .Init("Oryx Minister Portal", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Turret", 3800, "Gone", new Shoot(15, 2, 9, projectileIndex: 0, coolDown: 1800, coolDownOffset: 600)),
                new State("Gone", new Suicide())))
            .Init("Oryx Ambassador", Wakes(
                new TossObject("Oryx Ambassador Portal", 0.5, null, 99999, 400, randomToss: true),
                new Follow(Sp(3), 13, 3),
                new SwingShoot(0, new double[] { 90, 270 }, 85, 14, 13, 200)))
            .Init("Oryx Ambassador Portal", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Turret", 5400, "Gone", new ShootTurning(20, 3, 120, projectileIndex: 0, turn: -10, coolDown: 200)),
                new State("Gone", new Suicide())))
            .Init("Oryx Noble", Wakes(
                new State("Volleys", new Follow(Sp(5.5), 13, 2), new Shoot(13, 2, 9, projectileIndex: 0, coolDown: 620),
                    new Shoot(13, 2, 17, projectileIndex: 0, coolDown: 620), new TimedTransition(2400, "Puff")),
                Timed("Puff", 200, "Brace", new RoomPuff()),
                Timed("Brace", 200, "Hop", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                Timed("Hop", 200, "Volleys", new ConditionalEffect(ConditionEffectIndex.Invincible), new Hop(3, 2))))
            .Init("Oryx Deacon", Wakes(
                new Follow(Sp(3.5), 13, 3),
                new Shoot(12, 3, 30, projectileIndex: 0, coolDown: 4900),
                new Shoot(12, 4, 30, projectileIndex: 0, coolDown: 4900, coolDownOffset: 2450),
                new Shoot(14, projectileIndex: 1, coolDown: 410),
                new Spawn("Oryx Deacon Holy Beam", 999, 0, 3000)))
            .Init("Oryx Deacon Holy Beam", Mark(new Follow(Sp(6), 15, 0), 2000, 0.7, "Oryx Deacon Holy Beam Strike"))
            .Init("Oryx Deacon Holy Beam Strike", Strike(1.4))
            .Init("Oryx Cleric", Wakes(
                Timed("Armor", 200, "Lunge", new ConditionalEffect(ConditionEffectIndex.Armored)),
                Timed("Lunge", 1000, "Guard", new ConditionalEffect(ConditionEffectIndex.Armored), new Lunge(0, 4, 15)),
                Timed("Guard", 200, "Spiral", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                Timed("Spiral", 3200, "Rest",
                    new ShootTurning(20, 2, 180, projectileIndex: 1, turn: 45, coolDown: 400),
                    new ShootTurning(20, 2, 180, projectileIndex: 2, turn: 45, coolDown: 400),
                    new ShootTurning(20, 2, 180, projectileIndex: 3, turn: 45, coolDown: 400),
                    new ShootTurning(20, 2, 180, projectileIndex: 4, turn: 45, coolDown: 400),
                    new ShootTurning(20, 2, 180, projectileIndex: 5, turn: 45, coolDown: 400),
                    new SlideMark("Oryx Cleric Holy Beam", 10, 90, 1600), new SlideMark("Oryx Cleric Holy Beam", 10, 270, 1600),
                    new SlideMark("Oryx Cleric Holy Beam", 10, 135, 1600, 400), new SlideMark("Oryx Cleric Holy Beam", 10, 315, 1600, 400),
                    new SlideMark("Oryx Cleric Holy Beam", 10, 0, 1600, 800), new SlideMark("Oryx Cleric Holy Beam", 10, 180, 1600, 800),
                    new SlideMark("Oryx Cleric Holy Beam", 10, 45, 1600, 1200), new SlideMark("Oryx Cleric Holy Beam", 10, 225, 1600, 1200)),
                Timed("Rest", 200, "Brace"),
                Timed("Brace", 600, "Armor", new ConditionalEffect(ConditionEffectIndex.Invulnerable))))
            .Init("Oryx Cleric Holy Beam", Mark(new Slide(10), 1000, 0.7, "Oryx Cleric Holy Beam Strike"))
            .Init("Oryx Cleric Holy Beam Strike", Strike(1.4))
            .Init("Oryx Aristocrat", Wakes(
                Timed("Walk", 1200, "Ring", new Follow(Sp(2), 13, 4),
                    new Shoot(13, 2, 30, projectileIndex: 0, coolDown: 99999, coolDownOffset: 200),
                    new Shoot(13, projectileIndex: 0, coolDown: 99999, coolDownOffset: 800)),
                Timed("Ring", 200, "Vanish", new Follow(Sp(2), 13, 4),
                    new Shoot(20, 20, 18, projectileIndex: 1, fixedAngle: 270, coolDown: 99999)),
                Timed("Vanish", 200, "Dash", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                Timed("Dash", 1200, "Stop", new ConditionalEffect(ConditionEffectIndex.Invincible), new Follow(Sp(11), 13, 2)),
                Timed("Stop", 400, "Walk", new RoomPuff(), new Shoot(13, 2, 60, projectileIndex: 0, coolDown: 99999))))
            .Init("Oryx Patrician", Wakes(
                new State("Dash", new Flash(0xffff0000, 0.2, 5), new Dash(4, 3, 15), new DashedTransition(800, "Barrage")),
                Timed("Barrage", 1500, "Eight", new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 400)),
                Timed("Eight", 200, "Pause", new Shoot(20, 8, 45, projectileIndex: 0, fixedAngle: 0, coolDown: 99999, coolDownOffset: 100)),
                Timed("Pause", 1400, "Dash", new ConditionalEffect(ConditionEffectIndex.Armored))))
            .Init("Oryx Cardinal", Wakes(
                new State("Chase",
                    new Follow(Sp(3.5), 13, 4),
                    new Shoot(13, projectileIndex: 0, coolDown: 415),
                    new TossObject("Oryx Cardinal Holy Beam", 8, null, 2500, 1200),
                    new TimedTransition(4000, "Look")),
                new State("Look", new PlayerWithinTransition(4, "Stand"), new TimedTransition(100, "Chase")),
                Timed("Stand", 1000, "Ring", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                Timed("Ring", 2600, "Chase", new ConditionalEffect(ConditionEffectIndex.Armored), new Flash(0xffff0000, 0.3, 8),
                    new Shoot(12, 5, 72, projectileIndex: 0, fixedAngle: 0, coolDown: 2670), new HolyRay(4, 200, 2500))))
            .Init("Oryx Cardinal Holy Beam", Mark(null, 1600, 1.4, "Oryx Cardinal Holy Beam Strike"))
            .Init("Oryx Cardinal Holy Beam Strike", Strike(2.5))
            .Init("Oryx Judge", Wakes(
                new State("Shoot",
                    new StayBack(Sp(3), 7),
                    new Shoot(13, 2, 60, projectileIndex: 1, coolDown: 800),
                    new Shoot(13, 2, 15, projectileIndex: 1, coolDown: 800),
                    new Shoot(13, 3, 30, projectileIndex: 0, coolDown: 800, coolDownOffset: 200),
                    new TimedTransition(12000, "Glow")),
                Timed("Glow", 3000, "Summon", new Flash(0xffffffff, 0.25, 12), new ChangeSize(10, 130)),
                Timed("Summon", 300, "Shoot", new ChangeSize(40, 100), new Spawn("Oryx Judge Portal", 1, 1, 99999))))
            .Init("Oryx Judge Portal", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new NearCondition(8, ConditionEffectIndex.Slowed, 1000),
                Timed("Chase", 11100, "Burst", new Follow(Sp(2.75), 15, 0),
                    new ShootTurning(15, 2, 180, projectileIndex: 0, turn: 15, coolDown: 200)),
                Timed("Burst", 200, "Gone", new Shoot(15, 30, 12, projectileIndex: 1, fixedAngle: 180, coolDown: 99999)),
                new State("Gone", new Suicide())))
            .Init("O3 Potion Chest", new State(new HeroicHealthScale(BossShare), new State("Stand")),
                new ItemLoot("Health Potion", 1), new ItemLoot("Health Potion", 1), new ItemLoot("Health Potion", 1),
                new ItemLoot("Health Potion", 1), new ItemLoot("Health Potion", 1),
                new ItemLoot("Magic Potion", 1), new ItemLoot("Magic Potion", 1), new ItemLoot("Magic Potion", 1),
                new ItemLoot("Magic Potion", 1), new ItemLoot("Magic Potion", 1));

        private static State Mark(IStateChildren move, int ms, double circle, string strike)
        {
            var track = move != null
                ? new State("Track", move, new TimedTransition(ms, "Strike"))
                : new State("Track", new TimedTransition(ms, "Strike"));
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new BirthEffect(EffectType.CircleTelegraph, ms / 1000.0, circle),
                track,
                Timed("Strike", 100, "Gone", new Spawn(strike, 1, 1)),
                new State("Gone", new Suicide()));
        }

        private static State Strike(double radius)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new BirthEffect(EffectType.HolyBeam, 1.0),
                Timed("Ray", 600, "Gone", new HolyRay(radius, 200)),
                new State("Gone", new Suicide()));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
