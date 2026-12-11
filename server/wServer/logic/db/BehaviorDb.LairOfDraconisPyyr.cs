using System;
using wServer.logic.behaviors;
using wServer.realm.worlds;
using LodWorld = wServer.realm.worlds.LairOfDraconis;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly double[] PyyrArms = { 90, 180, 270 };
        private static readonly double[] PyyrThree = { 120, 240 };
        private static readonly double[] PyyrBack = { 180 };

        private static readonly Func<LairOfDraconis, bool> PyyrLimoz2 = w => w.Second == LodDragon.Limoz;
        private static readonly Func<LairOfDraconis, bool> PyyrNikao2 = w => w.Second == LodDragon.Nikao;
        private static readonly Func<LairOfDraconis, bool> PyyrFeargus2 = w => w.Second == LodDragon.Feargus;

        private static double PyyrMid(double first, int count, double gap)
        {
            return first + gap * (count - 1) / 2;
        }

        private const int PyyrOpeningMs = 1350;

        private static LodFightDef PyyrFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Pyyr, Reach = LodFight.RoomReach,
                WakeBelow = 0.96,
                WakeInvulnerableMs = 0,
                OpeningMs = PyyrOpeningMs,
                DeathBelow = 0.07,
                DeathHp = 1,
                GoneMs = 2000
            };

            def.Phases.Add(new LodPhase { Name = "p1", Invincible = true, OnEntry = (e, w) => w.PyyrFlood(3600, false) });

            var stream = new LodPhase { Name = "p1 stream", StartAfterMs = 8400, Invincible = true };
            PyyrStream(stream);
            stream.Volleys.AddRange(PyyrFloodExtras(0));
            PyyrHatch(stream, LodWorld.PyyrEgg1, 1000);
            def.Phases.Add(stream);

            def.Phases.Add(new LodPhase
            {
                Name = "p1 end", StartOnClear = true, ClearOf = new[] { "LOD Crimson Soul Shard" }, ClearFromMs = 4800, Invincible = true,
                OnEntry = (e, w) => w.PyyrRecede(1000)
            });

            var chase = new LodPhase { Name = "t12 p2", StartAfterMs = 3400, InvulnerableMs = 2000 };
            chase.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 2000, Move = LodMove.Charge, Speed = 6 });
            chase.Moves.Add(new LodMoveStep { FromMs = 2000, Move = LodMove.Follow, Speed = 5 });
            chase.Volleys.AddRange(PyyrChaseVolleys(0));
            def.Phases.Add(chase);

            var centre = new LodPhase { Name = "t23 p3", StartBelow = 0.66, SetHp = 0.66, InvulnerableMs = 2000 };
            centre.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 6 });
            centre.Volleys.AddRange(PyyrCentreVolleys(800));
            def.Phases.Add(centre);

            var p4 = new LodPhase
            {
                Name = "p4", StartBelow = 0.34, SetHp = 0.5, Invincible = true, OnEntry = (e, w) => w.PyyrFlood(150, true)
            };
            p4.Volleys.Add(new LodVolley { Id = 0, Count = 8, Gap = 45, PeriodMs = 1210, FromMs = 6200, Aim = LodAim.Fixed, Angle = PyyrMid(270, 8, 45) });
            p4.Volleys.AddRange(PyyrFloodExtras(6200));
            PyyrHatch(p4, LodWorld.PyyrEgg2, 6800);
            def.Phases.Add(p4);

            def.Phases.Add(new LodPhase
            {
                Name = "p4 end", StartOnClear = true, ClearOf = new[] { "LOD Crimson Soul Shard" }, ClearFromMs = 10600, Invincible = true,
                OnEntry = (e, w) => LibraryShots.Flash(e, 0.2f, 15, 0x0000FF00)
            });

            def.Phases.Add(new LodPhase { Name = "p5", StartAfterMs = 3200, OnEntry = (e, w) => w.PyyrDiamondOn = true });
            return def;
        }

        private static void PyyrStream(LodPhase p)
        {
            double cross = PyyrMid(74, 4, 8);
            int t = 0;
            foreach (int sign in new[] { 1, -1 })
            {
                int hold = sign > 0 ? 1200 : 1000;
                p.Volleys.Add(new LodVolley
                {
                    Id = 19, Count = 4, Gap = 8, PeriodMs = 200, FromMs = t, ToMs = t + hold, CycleMs = 10600, Aim = LodAim.Fixed, Angle = cross,
                    Also = PyyrArms
                });
                t += hold;
                for (int k = 1; k <= 21; k++, t += 200)
                    p.Volleys.Add(new LodVolley
                    {
                        Id = 19, Count = 4, Gap = 8, PeriodMs = 200, FromMs = t, ToMs = t + 200, CycleMs = 10600, Aim = LodAim.Fixed,
                        Angle = cross + sign * 5 * k, Also = PyyrArms
                    });
            }
        }

        private static LodVolley[] PyyrFloodExtras(int from)
        {
            return new[]
            {
                new LodVolley { Id = 3, Count = 8, Gap = 45, PeriodMs = 1210, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(202.5, 8, 45), If = PyyrLimoz2 },
                new LodVolley { Id = 2, Count = 7, Gap = 12, PeriodMs = 5240, FromMs = from, Aim = LodAim.Fixed, Angle = 0, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 2, Count = 7, Gap = 12, PeriodMs = 5240, FromMs = from + 2620, Aim = LodAim.Fixed, Angle = 90, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 1, Count = 7, Gap = 12, PeriodMs = 2620, FromMs = from, Also = PyyrBack, If = PyyrFeargus2 }
            };
        }

        private static LodVolley[] PyyrChaseVolleys(int from)
        {
            return new[]
            {
                new LodVolley { Id = 5, Count = 3, Gap = 20, PeriodMs = 800, FromMs = from, Also = PyyrThree },
                new LodVolley { Id = 5, Count = 2, Gap = 15, PeriodMs = 800, FromMs = from + 400, Also = PyyrThree },
                new LodVolley { Id = 4, Count = 16, Gap = 22.5, PeriodMs = 3220, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(270, 16, 22.5) },
                new LodVolley { Id = 10, Count = 4, Gap = 90, PeriodMs = 200, FromMs = from, ToMs = from + 600, CycleMs = 1430, If = PyyrLimoz2 },
                new LodVolley { Id = 9, Count = 16, Gap = 22.5, PeriodMs = 3230, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(191.25, 16, 22.5), If = PyyrNikao2 },
                new LodVolley { Id = 8, Count = 16, Gap = 22.5, PeriodMs = 3230, FromMs = from, Aim = LodAim.Fixed, Angle = PyyrMid(191.25, 16, 22.5), If = PyyrFeargus2 }
            };
        }

        private static LodVolley[] PyyrCentreVolleys(int from)
        {
            return new[]
            {
                new LodVolley { Id = 6, Count = 5, Gap = 20, PeriodMs = 400, FromMs = from, Aim = LodAim.Turn, Angle = 45, Turn = 90 },
                new LodVolley { Id = 7, Count = 4, Gap = 90, PeriodMs = 800, FromMs = from, Angle = 45 },
                new LodVolley { Id = 13, Count = 4, Gap = 90, PeriodMs = 400, FromMs = from, Aim = LodAim.Turn, Angle = PyyrMid(190, 4, 90), Turn = 10, If = PyyrLimoz2 },
                new LodVolley { Id = 12, Count = 8, Gap = 12, PeriodMs = 1620, FromMs = from, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 11, Count = 8, Gap = 12, PeriodMs = 1620, FromMs = from, Also = PyyrBack, If = PyyrFeargus2 }
            };
        }

        private static LodVolley[] PyyrStopVolleys()
        {
            return new[]
            {
                new LodVolley { Id = 6, Count = 5, Gap = 20, PeriodMs = 400, Aim = LodAim.Turn, Angle = 45, Turn = 90 },
                new LodVolley { Id = 13, Count = 4, Gap = 90, PeriodMs = 400, Aim = LodAim.Turn, Angle = PyyrMid(190, 4, 90), Turn = 10, If = PyyrLimoz2 },
                new LodVolley { Id = 12, Count = 8, Gap = 12, PeriodMs = 1620, Also = PyyrBack, If = PyyrNikao2 },
                new LodVolley { Id = 11, Count = 8, Gap = 12, PeriodMs = 1620, Also = PyyrBack, If = PyyrFeargus2 }
            };
        }

        private static LodVolley[] PyyrMoveVolleys()
        {
            return PyyrChaseVolleys(0);
        }

        private static void PyyrHatch(LodPhase p, float[] eggs, int fromMs)
        {
            var room = LodWorld.DragonOf(LodDragon.Pyyr);
            for (int i = 0; i < eggs.Length / 2; i++)
                p.Spawns.Add(new LodSpawnStep
                {
                    Name = "LOD Crimson Soul Shard", FromMs = fromMs + 400 * i,
                    At = new[] { eggs[2 * i] - room.RoomX, eggs[2 * i + 1] - room.RoomY }
                });
        }

        private _ LairOfDraconisPyyr = () => Behav()
            .Init("LOD Pyyr the Crimson Dragon", new State(
                new LodFight(PyyrFight()),
                new LodWakeLook(PyyrOpeningMs, 0.2f, 15, 0x00FFFFFF),
                new PyyrDiamond(PyyrMoveVolleys(), PyyrStopVolleys())))
            .Init("LOD Crimson Soul Shard", new State(
                new PyyrShard(),
                new LodShots(
                    new LodVolley { Id = 0, PeriodMs = 1210, If = w => w.Third != LodDragon.Feargus && w.Third != LodDragon.Nikao && w.Third != LodDragon.Limoz },
                    new LodVolley { Id = 1, PeriodMs = 1810, If = w => w.Third == LodDragon.Feargus },
                    new LodVolley { Id = 2, PeriodMs = 1210, If = w => w.Third == LodDragon.Nikao },
                    new LodVolley { Id = 3, PeriodMs = 1210, If = w => w.Third == LodDragon.Limoz })))
            .Init("LOD Shade Tornado", new State(
                new WanderNear(0.1, 0.6, 1),
                new LodShots(new LodVolley { Id = 0, PeriodMs = 1210, Range = 7.5 })));
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
