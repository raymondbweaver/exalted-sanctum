using System;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double NikaoRange = NikaoBody.Range;

        private static Func<LairOfDraconis, bool> NikaoSecond(LodDragon d) { return w => w.Second == d; }

        private static Func<LairOfDraconis, bool> NikaoThird(LodDragon d) { return w => w.Third == d; }

        private static LodFightDef NikaoFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Nikao, WakeBelow = 0.95, WakeInvulnerableMs = 4000, OpeningMs = 2400, Reach = LodFight.RoomReach,
                DeathBelow = 0.10, DeathHp = 0.10, GoneMs = 3000
            };

            var wake = new LodPhase
            {
                Name = "wake",
                OnEntry = (e, w) =>
                {
                    NikaoBody.Set(e, NikaoMode.Wake);
                    w.Later(2400, w.NikaoFlood);
                }
            };
            wake.Windows.Add(new LodCondWindow { FromMs = 4000, ToMs = 4200, Effect = ConditionEffectIndex.Armored });
            def.Phases.Add(wake);

            var p1 = new LodPhase { Name = "P1", StartAfterMs = 4200, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P1) };
            p1.Windows.Add(new LodCondWindow { FromMs = 0, ToMs = int.MaxValue, Effect = ConditionEffectIndex.ArmorBroken });
            def.Phases.Add(p1);

            def.Phases.Add(new LodPhase
            {
                Name = "t12", StartBelow = 0.80, SetHp = 0.80, InvulnerableMs = 2000, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.T12)
            });

            var p2 = new LodPhase { Name = "P2", StartAfterMs = 2000, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P2) };
            p2.Volleys.Add(new LodVolley
            {
                Id = 0, Count = 10, Gap = 36, PeriodMs = 600, Aim = LodAim.Turn, Turn = 12, Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 2, Gap = 14, PeriodMs = 1200, CycleMs = 2400, FromMs = 0, ToMs = 1200, Aim = LodAim.Fixed, Angle = 38,
                Also = new double[] { 90, 180, 270 }, Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 2, Gap = 14, PeriodMs = 1200, CycleMs = 2400, FromMs = 1200, ToMs = 2400, Aim = LodAim.Fixed, Angle = 83,
                Also = new double[] { 90, 180, 270 }, Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley { Id = 14, Count = 5, Gap = 20, PeriodMs = 800, If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley { Id = 14, Count = 3, Gap = 15, PeriodMs = 800, Angle = 180, If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley { Id = 17, Count = 5, Gap = 25, PeriodMs = 1200, If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley
            {
                Id = 17, Count = 5, Gap = 18, PeriodMs = 1200, FromMs = 600, Angle = 90, Also = new double[] { 180 },
                If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p2.Volleys.Add(new LodVolley { Id = 16, Count = 5, Gap = 25, PeriodMs = 1200, If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange });
            p2.Volleys.Add(new LodVolley
            {
                Id = 16, Count = 5, Gap = 18, PeriodMs = 1200, FromMs = 600, Angle = 90, Also = new double[] { 180 },
                If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange
            });
            def.Phases.Add(p2);

            var t23 = new LodPhase
            {
                Name = "t23", StartBelow = 0.55, InvulnerableMs = 5000,
                OnEntry = (e, w) =>
                {
                    NikaoBody.Set(e, NikaoMode.T23);
                    w.NikaoPools();
                }
            };
            t23.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 10 });
            def.Phases.Add(t23);

            def.Phases.Add(new LodPhase { Name = "P3", StartAfterMs = 5000, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P3) });

            var p4 = new LodPhase
            {
                Name = "P4", StartBelow = 0.25, SetHp = 0.25, Invulnerable = true,
                OnEntry = (e, w) =>
                {
                    NikaoBody.Set(e, NikaoMode.P4);
                    w.NikaoP4();
                }
            };
            p4.Spawns.Add(new LodSpawnStep { Name = "LOD Nikao Shot Spawner 1", FromMs = 9100, At = new float[] { 0, 0 } });
            p4.Spawns.Add(new LodSpawnStep { Name = "LOD Nikao Shot Spawner 2", FromMs = 9100, At = new float[] { 0, 0 } });
            p4.Volleys.Add(new LodVolley
            {
                Id = 13, Count = 2, Gap = 14, PeriodMs = 400, FromMs = 9300, Aim = LodAim.Turn, Angle = 333, Turn = -20,
                Also = new double[] { 180 }, If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p4.Volleys.Add(new LodVolley
            {
                Id = 12, Count = 4, Gap = 90, PeriodMs = 1600, FromMs = 9300, Aim = LodAim.Turn, Angle = 90, Turn = 45,
                If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p4.Volleys.Add(new LodVolley
            {
                Id = 5, Count = 2, Gap = 14, PeriodMs = 400, FromMs = 9300, Aim = LodAim.Turn, Angle = 333, Turn = -20,
                Also = new double[] { 180 }, If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange
            });
            def.Phases.Add(p4);

            var p5 = new LodPhase
            {
                Name = "P5", StartOnClear = true, ClearOf = new[] { "LOD Nikao Shot Spawner 1", "LOD Nikao Shot Spawner 2" },
                ClearFromMs = 9500, ClearDelayMs = 800, OnEntry = (e, w) => NikaoBody.Set(e, NikaoMode.P5)
            };
            p5.Moves.Add(new LodMoveStep { FromMs = 6200, ToMs = 9400, Move = LodMove.Circle, Radius = 4.5, Speed = -6.75 });
            p5.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 3, Gap = 14, PeriodMs = 800, ToMs = 9400, Aim = LodAim.Turn, Angle = 36, Turn = 36,
                Also = new double[] { 72, 144, 216, 288 }, Range = NikaoRange
            });
            p5.Volleys.Add(new LodVolley
            {
                Id = 1, Count = 3, Gap = 14, PeriodMs = 800, FromMs = 9400, Aim = LodAim.Turn, Angle = 36, Turn = 36,
                Also = new double[] { 72, 144, 216, 288 }, Range = NikaoRange
            });
            p5.Volleys.Add(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 2000, ToMs = 6200, Aim = LodAim.Turn, Angle = -5, Turn = 10, Range = NikaoRange });
            p5.Volleys.Add(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 800, FromMs = 6200, ToMs = 9400, Aim = LodAim.Turn, Angle = -5, Turn = 10, Range = NikaoRange });
            p5.Volleys.Add(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 2000, FromMs = 9400, Aim = LodAim.Turn, Angle = -5, Turn = 10, Range = NikaoRange });
            p5.Volleys.Add(new LodVolley
            {
                Id = 14, Count = 4, Gap = 12, PeriodMs = 800, Angle = 45, Also = new double[] { 180 }, If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange
            });
            p5.Volleys.Add(new LodVolley { Id = 17, Count = 5, Gap = 16, PeriodMs = 1400, If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange });
            p5.Volleys.Add(new LodVolley
            {
                Id = 17, Count = 6, Gap = 10, PeriodMs = 1400, FromMs = 800, Angle = 90, Also = new double[] { 180 },
                If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
            });
            p5.Volleys.Add(new LodVolley
            {
                Id = 16, Count = 4, Gap = 12, PeriodMs = 800, Angle = 45, Also = new double[] { 90, 180, 270 }, If = NikaoSecond(LodDragon.Limoz),
                Range = NikaoRange
            });
            def.Phases.Add(p5);
            return def;
        }

        private static LodVolley[] NikaoP1()
        {
            return new[]
            {
                new LodVolley { Id = 4, Count = 2, PeriodMs = 400, CycleMs = 2600, FromMs = 800, ToMs = 2000, Range = NikaoRange },
                new LodVolley { Id = 1, Count = 4, Gap = 10, PeriodMs = 800, CycleMs = 2600, FromMs = 1000, ToMs = 2600, Range = NikaoRange }
            };
        }

        private static LodVolley[] NikaoP3()
        {
            return new[]
            {
                new LodVolley { Id = 19, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Turn = 15, Also = new double[] { 180 }, Range = NikaoRange },
                new LodVolley { Id = 6, Count = 5, Gap = 16, PeriodMs = 60000, FromMs = 400, Range = NikaoRange },
                new LodVolley { Id = 6, Count = 7, Gap = 20, PeriodMs = 60000, FromMs = 1400, Range = NikaoRange },
                new LodVolley { Id = 6, Count = 4, Gap = 15, PeriodMs = 60000, FromMs = 2200, Range = NikaoRange },
                new LodVolley
                {
                    Id = 7, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Angle = -90, Turn = 15, Also = new double[] { 180 },
                    If = NikaoSecond(LodDragon.Feargus), Range = NikaoRange
                },
                new LodVolley
                {
                    Id = 10, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Angle = -90, Turn = 15, Also = new double[] { 180 },
                    If = NikaoSecond(LodDragon.Pyyr), Range = NikaoRange
                },
                new LodVolley
                {
                    Id = 9, Count = 2, Gap = 4, PeriodMs = 400, Aim = LodAim.Turn, Angle = -90, Turn = 15, Also = new double[] { 180 },
                    If = NikaoSecond(LodDragon.Limoz), Range = NikaoRange
                }
            };
        }

        private _ LairOfDraconisNikao = () => Behav()
            .Init("LOD Nikao the Azure Dragon", new State(new LodFight(NikaoFight()), new NikaoBody(NikaoP1(), NikaoP3()), new NikaoLook()))
            .Init("LOD Nikao Shot Spawner 1", new State(
                new LodShots(new LodVolley { Id = 0, Count = 12, Gap = 30, PeriodMs = 800, Aim = LodAim.Turn, Turn = 10, Range = NikaoRange }),
                new NikaoSpawnerEnd(1200)))
            .Init("LOD Nikao Shot Spawner 2", new State(
                new LodShots(
                    new LodVolley { Id = 0, Count = 7, Gap = 12, PeriodMs = 800, CycleMs = 3200, FromMs = 0, ToMs = 1600, Aim = LodAim.Fixed, Angle = 135, Also = new double[] { 180 }, Range = NikaoRange },
                    new LodVolley { Id = 0, Count = 7, Gap = 12, PeriodMs = 800, CycleMs = 3200, FromMs = 1600, ToMs = 3200, Aim = LodAim.Fixed, Angle = 45, Also = new double[] { 180 }, Range = NikaoRange },
                    new LodVolley { Id = 0, Count = 6, Gap = 14, PeriodMs = 1600, CycleMs = 3200, FromMs = 400, ToMs = 1600, Aim = LodAim.Fixed, Angle = 134, Also = new double[] { 180 }, Range = NikaoRange },
                    new LodVolley { Id = 0, Count = 6, Gap = 14, PeriodMs = 1600, CycleMs = 3200, FromMs = 2000, ToMs = 3200, Aim = LodAim.Fixed, Angle = 44, Also = new double[] { 180 }, Range = NikaoRange }),
                new NikaoSpawnerEnd(2400)))
            .Init("LOD Blue Egg", new State(new NikaoEgg()))
            .Init("LOD Azure Soul Shard", new State(
                new NikaoShardStart(),
                new Follow(EncoreSpeed(3.0), 20, 3.5),
                new LodShots(
                    new LodVolley { Id = 6, PeriodMs = 900, If = w => w.Third == null, Range = NikaoRange },
                    new LodVolley { Id = 5, PeriodMs = 700, If = NikaoThird(LodDragon.Limoz), Range = NikaoRange },
                    new LodVolley { Id = 4, Count = 8, Gap = 45, PeriodMs = 1800, If = NikaoThird(LodDragon.Feargus), Range = NikaoRange },
                    new LodVolley { Id = 3, Count = 3, Gap = 15, PeriodMs = 900, If = NikaoThird(LodDragon.Pyyr), Range = NikaoRange })));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
