using wServer.logic.behaviors;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ LairOfDraconisLimoz = () => Behav()
            .Init("LOD Limoz the Viridian Dragon", new State(new LodFight(LimozFight()), new LodWakeLook(1420), new LimozControl()))
            .Init("LOD Abundant Shield Projectile", new State(new LimozShieldShot()))
            .Init("LOD Limoz Shot Spawner", new State(new LimozSpawner()))
            .Init("LOD Viridian Soul Shard", new State(
                new LimozShard(),
                new Prioritize(new StayCloseToSpawn(EncoreSpeed(2), 6), new Wander(EncoreSpeed(2))),
                new LodShots(LimozShardShots())));

        private static LodVolley[] LimozShardShots()
        {
            return new[]
            {
                new LodVolley { Id = 3, Count = 2, Gap = 10, PeriodMs = 1310, If = w => w.Third == null },
                new LodVolley { Id = 2, Count = 2, Gap = 8, PeriodMs = 1580, If = w => w.Third == LodDragon.Nikao },
                new LodVolley { Id = 1, Count = 2, Gap = 10, PeriodMs = 1310, If = w => w.Third == LodDragon.Feargus },
                new LodVolley { Id = 4, Count = 2, Gap = 10, PeriodMs = 1310, If = w => w.Third == LodDragon.Pyyr }
            };
        }

        private static LodVolley LimozV(int id, int count, double gap, int periodMs, int fromMs, LodAim aim, double angle, double turn,
            params double[] also)
        {
            return new LodVolley
            {
                Id = id, Count = count, Gap = gap, PeriodMs = periodMs, FromMs = fromMs, Aim = aim, Angle = angle, Turn = turn,
                Also = also.Length > 0 ? also : null, Range = LodFight.RoomReach
            };
        }

        private static LodFightDef LimozFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Limoz, Reach = LodFight.RoomReach,
                WakeBelow = 0.95,
                WakeInvulnerableMs = 0,
                OpeningMs = 2420,
                DeathBelow = 0.10,
                DeathHp = 0.10,
                GoneMs = 3000
            };

            var p1 = new LodPhase { Name = "shields", Invulnerable = true, OnEntry = (e, w) => w.LimozEnter(1) };
            p1.Volleys.Add(LimozV(8, 3, 18, 1210, 6420, LodAim.Turn, 51, 24, 180));
            p1.Volleys.Add(LimozExtra(LimozV(9, 3, 18, 1210, 6420, LodAim.Turn, 141, 24, 180), LodDragon.Feargus));
            p1.Volleys.Add(LimozExtra(LimozV(11, 3, 18, 1210, 6420, LodAim.Turn, 141, 24, 180), LodDragon.Pyyr));
            p1.Volleys.Add(LimozExtra(LimozV(10, 10, 36, 1210, 6420, LodAim.Turn, 141, 12), LodDragon.Nikao));
            def.Phases.Add(p1);

            var p2 = new LodPhase { Name = "chase", StartBelow = 0.99999, SetHp = 1, InvulnerableMs = 4000, OnEntry = (e, w) => w.LimozEnter(2) };
            p2.Volleys.Add(LimozCycle(LimozV(0, 10, 36, 820, 2000, LodAim.Turn, 282, 12), 7500, 10000));
            p2.Volleys.Add(LimozV(2, 5, 16, 1420, 2000, LodAim.Aimed, 0, 0, 120, 240));
            p2.Volleys.Add(LimozExtra(LimozV(5, 2, 60, 800, 2000, LodAim.Aimed, 0, 0, 180), LodDragon.Feargus));
            p2.Volleys.Add(LimozExtra(LimozV(5, 2, 20, 1600, 2400, LodAim.Aimed, 0, 0, 180), LodDragon.Feargus));
            p2.Volleys.Add(LimozExtra(LimozV(5, 2, 40, 1600, 3200, LodAim.Aimed, 0, 0, 180), LodDragon.Feargus));
            p2.Volleys.Add(LimozExtra(LimozV(7, 4, 90, 1000, 2000, LodAim.Turn, 0, 45), LodDragon.Pyyr));
            p2.Volleys.Add(LimozExtra(LimozV(6, 10, 36, 1000, 2000, LodAim.Turn, 0, 12), LodDragon.Nikao));
            p2.Spawns.Add(new LodSpawnStep { Name = "LOD Viridian Soul Shard", FromMs = 2000, PeriodMs = 1000, ToMs = 5000, CycleMs = 10000 });
            def.Phases.Add(p2);

            var p3 = new LodPhase
            {
                Name = "shards", StartBelow = 2.0 / 3, SetHp = 0.75, RemoveOnEntry = new[] { "LOD Viridian Soul Shard" }, RemoveAfterMs = 1000,
                OnEntry = (e, w) => w.LimozEnter(3)
            };
            p3.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            p3.Volleys.Add(LimozV(4, 5, 72, 400, 5000, LodAim.Turn, 314, 8));
            p3.Volleys.Add(LimozV(1, 10, 20, 2020, 5000, LodAim.Turn, 320, -120));
            p3.Spawns.Add(new LodSpawnStep { Name = "LOD Limoz Shot Spawner", FromMs = 2000, At = new[] { 0f, 0f } });
            foreach (int ms in new[] { 5000, 5800, 6700 })
                p3.Spawns.Add(new LodSpawnStep { Name = "LOD Viridian Soul Shard", FromMs = ms, Count = 2 });
            def.Phases.Add(p3);

            var p4 = new LodPhase { Name = "tight shields", StartBelow = 0.5, SetHp = 0.5, InvulnerableMs = 6000, OnEntry = (e, w) => w.LimozEnter(4) };
            p4.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            p4.Spawns.Add(new LodSpawnStep { Name = "LOD Limoz Shot Spawner", FromMs = 2000, At = new[] { 0f, 0f } });
            def.Phases.Add(p4);

            var p5 = new LodPhase
            {
                Name = "far shields", StartBelow = 0.30, SetHp = 0.25, InvulnerableMs = 9060, RemoveOnEntry = new[] { "LOD Limoz Shot Spawner" },
                OnEntry = (e, w) => w.LimozEnter(5)
            };
            p5.Windows.Add(new LodCondWindow { FromMs = 2000, ToMs = int.MaxValue, Effect = ConditionEffectIndex.Armored });
            p5.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            p5.Volleys.Add(LimozV(3, 4, 90, 1410, 4100, LodAim.Turn, 45, 45, -20, -10, 10, 20));
            p5.Volleys.Add(LimozExtra(LimozV(9, 4, 90, 1410, 4100, LodAim.Turn, 0, 45), LodDragon.Feargus));
            p5.Volleys.Add(LimozExtra(LimozV(11, 4, 90, 1410, 4100, LodAim.Turn, 0, 45), LodDragon.Pyyr));
            p5.Volleys.Add(LimozExtra(LimozV(10, 4, 90, 1410, 4100, LodAim.Turn, 0, 45), LodDragon.Nikao));
            def.Phases.Add(p5);
            return def;
        }

        private static LodVolley LimozExtra(LodVolley v, LodDragon second)
        {
            v.If = w => w.Second == second;
            return v;
        }

        private static LodVolley LimozCycle(LodVolley v, int toMs, int cycleMs)
        {
            v.ToMs = toMs;
            v.CycleMs = cycleMs;
            return v;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
