using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.realm.worlds;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double FgRange = LodFight.RoomReach;

        private static LodVolley FgV(int id, int count, double gap, int periodMs, int fromMs, int toMs, LodAim aim, double angle = 0,
            double turn = 0, int cycleMs = 0, Func<LairOfDraconis, bool> when = null, double[] also = null)
        {
            return new LodVolley
            {
                Id = id, Count = count, Gap = gap, PeriodMs = periodMs, FromMs = fromMs, ToMs = toMs, Aim = aim, Angle = angle, Turn = turn,
                CycleMs = cycleMs, If = when, Also = also, Range = FgRange
            };
        }

        private static readonly double[] FgBack = { 180 }, FgSides = { -80 };

        private static bool FgNikao2(LairOfDraconis w) { return w.Second == LodDragon.Nikao; }
        private static bool FgLimoz2(LairOfDraconis w) { return w.Second == LodDragon.Limoz; }
        private static bool FgPyyr2(LairOfDraconis w) { return w.Second == LodDragon.Pyyr; }

        private static LodFightDef FeargusFight()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Feargus, Reach = LodFight.RoomReach,
                WakeInvulnerableMs = 8070,
                DeathBelow = 0.05, DeathHp = 1, GoneMs = 2000
            };

            def.Phases.Add(new LodPhase { Name = "wake" });

            var p1 = new LodPhase { Name = "p1", StartAfterMs = 5050 };
            const int c1 = 7250;
            p1.Volleys.Add(FgV(3, 5, 45, c1, 0, 600, LodAim.Aimed, cycleMs: c1));
            p1.Volleys.Add(FgV(3, 3, 15, c1, 1210, 1810, LodAim.Aimed, cycleMs: c1));
            p1.Volleys.Add(FgV(3, 3, 10, c1, 2420, 3020, LodAim.Aimed, 40, cycleMs: c1, also: FgSides));
            p1.Volleys.Add(FgV(3, 12, 30, c1, 3630, 4230, LodAim.Aimed, cycleMs: c1));
            p1.Volleys.Add(FgV(3, 5, 20, c1, 4840, 5440, LodAim.Aimed, cycleMs: c1, also: FgBack));
            p1.Volleys.Add(FgV(3, 5, 20, c1, 6050, 6650, LodAim.Aimed, 90, cycleMs: c1, also: FgBack));
            p1.Volleys.Add(FgV(6, 3, 120, 200, 0, int.MaxValue, LodAim.Turn, 10, 10, when: FgNikao2));
            p1.Volleys.Add(FgV(10, 8, 45, 1000, 0, int.MaxValue, LodAim.Fixed, 337, when: FgLimoz2));
            p1.Volleys.Add(FgV(9, 3, 120, 600, 0, int.MaxValue, LodAim.Random, 0, 45, when: FgLimoz2));
            p1.Volleys.Add(FgV(7, 8, 45, 1000, 0, int.MaxValue, LodAim.Fixed, 337, when: FgPyyr2));
            p1.Volleys.Add(FgV(8, 3, 120, 600, 0, int.MaxValue, LodAim.Random, 0, 45, when: FgPyyr2));
            p1.Spawns.Add(new LodSpawnStep { Name = "LOD Shade of Feargus Ram", FromMs = 0, PeriodMs = 2000 });
            def.Phases.Add(p1);

            var t12 = new LodPhase
            {
                Name = "t12", StartBelow = 0.66, SetHp = 0.66, InvulnerableMs = 8050,
                RemoveOnEntry = new[] { "LOD Shade of Feargus Ram" }, RemoveAfterMs = 3050
            };
            foreach (var shade in new[] { "LOD Shade of Feargus N", "LOD Shade of Feargus E", "LOD Shade of Feargus S", "LOD Shade of Feargus W" })
                t12.Spawns.Add(new LodSpawnStep { Name = shade, FromMs = 3050, At = new[] { 0f, 0f } });
            FgP2Shots(t12, 5000, 5000, 10, 5000);
            def.Phases.Add(t12);

            var p2 = new LodPhase { Name = "p2", StartAfterMs = 8050 };
            FgP2Shots(p2, 150, 1180, 40, 0);
            def.Phases.Add(p2);

            var p3 = new LodPhase
            {
                Name = "p3", StartBelow = 0.33, SetHp = 0.33, Invincible = true,
                RemoveOnEntry = new[] { "LOD Shade of Feargus N", "LOD Shade of Feargus E", "LOD Shade of Feargus S", "LOD Shade of Feargus W" },
                OnEntry = (e, w) => w.FeargusShardsWake()
            };
            const int c3 = 9250;
            for (int k = 0; k < 6; k++)
            {
                p3.Styles.Add(new LodStyleStep { AtMs = 200 * k, CycleMs = c3, Style = "SetAlt" + (7 - k) });
                p3.Styles.Add(new LodStyleStep { AtMs = 4230 + 200 * k, CycleMs = c3, Style = k < 5 ? "SetAlt" + (3 + k) : "", Size = k == 0 ? 180 : -1 });
            }
            p3.Styles.Add(new LodStyleStep { AtMs = 4030, CycleMs = c3, Size = 60 });
            p3.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 1200, CycleMs = c3, Move = LodMove.Stay });
            p3.Moves.Add(new LodMoveStep { FromMs = 1200, ToMs = 4030, CycleMs = c3, Move = LodMove.CirclePlayer, Radius = 9, Speed = 140, Vanish = true });
            p3.Moves.Add(new LodMoveStep { FromMs = 4030, ToMs = c3, CycleMs = c3, Move = LodMove.Dash, Speed = 2.85, Radius = 15.5 });
            for (int k = 0; k < 10; k++)
                p3.Volleys.Add(FgV(3, k == 0 ? 1 : 2, 20 * (k <= 5 ? k : 10 - k), 2000, 5230 + 200 * k, c3, LodAim.Heading, cycleMs: c3));
            for (int k = 0; k < 20; k++)
            {
                p3.Volleys.Add(FgV(5, 4, 90, c3, 5230 + 200 * k, 5430 + 200 * k, LodAim.Fixed, 55 + 10 * k, cycleMs: c3, when: FgNikao2));
            }
            p3.Volleys.Add(FgV(9, 10, 36, 600, 5230, c3, LodAim.Fixed, 72, cycleMs: c3, when: FgLimoz2));
            p3.Volleys.Add(FgV(8, 5, 15, 600, 5230, c3, LodAim.Aimed, cycleMs: c3, when: FgPyyr2));
            def.Phases.Add(p3);

            var t34 = new LodPhase
            {
                Name = "t34", StartOnClear = true, ClearOf = new[] { "LOD Obsidian Soul Shard" }, ClearDelayMs = 200,
                SetHp = 0.33, Invulnerable = true, OnEntry = (e, w) => w.FeargusArena()
            };
            t34.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 4 });
            def.Phases.Add(t34);

            var p4 = new LodPhase { Name = "p4", StartAfterMs = 8220, OnEntry = (e, w) => w.FeargusWindOn = true };
            const int c4 = 14100;
            p4.Windows.Add(new LodCondWindow { FromMs = 0, ToMs = 3000, CycleMs = c4 });
            p4.Windows.Add(new LodCondWindow { FromMs = 7000, ToMs = 10000, CycleMs = c4 });
            p4.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 7000, CycleMs = c4, Move = LodMove.Circle, Radius = 9, Speed = -4.96 });
            p4.Moves.Add(new LodMoveStep { FromMs = 7000, ToMs = c4, CycleMs = c4, Move = LodMove.Follow, Speed = 2 });
            for (int k = 0; k < 21; k++)
            {
                p4.Volleys.Add(FgV(3, 2, 10, c4, 200 * k, 200 * k + 200, LodAim.Fixed, 5 + 10 * k, cycleMs: c4, also: FgBack));
                p4.Volleys.Add(FgV(6, 2, 10, c4, 200 * k, 200 * k + 200, LodAim.Fixed, 275 + 10 * k, cycleMs: c4, when: FgNikao2, also: FgBack));
            }
            p4.Volleys.Add(FgV(8, 5, 15, 800, 0, 4100, LodAim.Aimed, cycleMs: c4, when: FgPyyr2));
            p4.Volleys.Add(FgV(2, 18, 61, 1600, 4000, 5700, LodAim.Aimed, cycleMs: c4));
            p4.Volleys.Add(FgV(3, 5, 15, c4, 7000, 7500, LodAim.Aimed, 90, cycleMs: c4, also: FgBack));
            p4.Volleys.Add(FgV(3, 5, 15, c4, 8400, 8900, LodAim.Aimed, 0, cycleMs: c4, also: FgBack));
            p4.Volleys.Add(FgV(3, 5, 15, c4, 9850, 10350, LodAim.Aimed, 90, cycleMs: c4, also: FgBack));
            p4.Volleys.Add(FgV(0, 5, 72, 600, 11000, c4, LodAim.Aimed, cycleMs: c4));
            for (int k = 0; k < 4; k++)
                p4.Volleys.Add(FgV(1, 1, 0, c4, 11000 + 1000 * k, 11500 + 1000 * k, LodAim.Fixed, 148 + 58 * k, cycleMs: c4));
            foreach (int at in new[] { 5000, 6600, 11100, 12800 })
                p4.Volleys.Add(FgV(5, 8, 45, c4, at, at + 500, LodAim.Fixed, 68, cycleMs: c4, when: FgNikao2));
            p4.Volleys.Add(FgV(6, 2, 10, 600, 7200, 10900, LodAim.Aimed, cycleMs: c4, when: FgNikao2));
            foreach (int at in new[] { 5000, 6600, 11100, 12800 })
                p4.Volleys.Add(FgV(7, 8, 45, c4, at, at + 500, LodAim.Fixed, 68, cycleMs: c4, when: FgPyyr2));
            p4.Volleys.Add(FgV(8, 2, 10, 600, 7200, 10900, LodAim.Aimed, cycleMs: c4, when: FgPyyr2));
            p4.Volleys.Add(FgV(10, 2, 180, 400, 0, 4100, LodAim.Random, 0, 1, cycleMs: c4, when: FgLimoz2));
            foreach (int at in new[] { 4900, 6500, 11900, 13500 })
                p4.Volleys.Add(FgV(9, 8, 45, c4, at, at + 500, LodAim.Fixed, 68, cycleMs: c4, when: FgLimoz2));
            p4.Volleys.Add(FgV(10, 2, 10, 600, 7100, 10800, LodAim.Aimed, cycleMs: c4, when: FgLimoz2));
            def.Phases.Add(p4);
            return def;
        }

        private static void FgP2Shots(LodPhase phase, int rayFrom, int spinFrom, double spinStart, int extraFrom)
        {
            phase.Volleys.Add(FgV(0, 1, 0, 800, rayFrom, int.MaxValue, LodAim.Aimed));
            phase.Volleys.Add(FgV(1, 1, 0, 1410, spinFrom, int.MaxValue, LodAim.Turn, spinStart, 10));
            phase.Volleys.Add(FgV(6, 2, 180, 200, extraFrom, int.MaxValue, LodAim.Turn, 0, 6, when: FgNikao2));
            phase.Volleys.Add(FgV(7, 2, 10, 600, extraFrom, int.MaxValue, LodAim.Aimed, when: FgPyyr2));
            phase.Volleys.Add(FgV(10, 12, 30, 2000, extraFrom, int.MaxValue, LodAim.Random, 0, 1, when: FgLimoz2));
        }

        private static LodShots FgShadeShots(double angle)
        {
            return new LodShots(
                FgV(0, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == null),
                FgV(3, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == LodDragon.Pyyr),
                FgV(1, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == LodDragon.Nikao),
                FgV(2, 1, 0, 200, 2150, int.MaxValue, LodAim.Fixed, angle, when: w => w.Third == LodDragon.Limoz));
        }

        private static LodVolley[] FgShardShots()
        {
            return new[]
            {
                FgV(0, 3, 20, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == null),
                FgV(1, 2, 10, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == LodDragon.Pyyr),
                FgV(2, 2, 10, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == LodDragon.Nikao),
                FgV(3, 2, 10, 700, 200, int.MaxValue, LodAim.Aimed, when: w => w.Third == LodDragon.Limoz)
            };
        }

        private _ LairOfDraconisFeargus = () => Behav()
            .Init("LOD Feargus the Obsidian Dragon", new State(new LodFight(FeargusFight()), new LodFeargusLook(), new LodFeargusDeathWalk()))
            .Init("LOD Shade of Feargus Ram", new State(new LodFeargusRam()))
            .Init("LOD Shade of Feargus N", new State(new LodFeargusShade(270), FgShadeShots(270)))
            .Init("LOD Shade of Feargus E", new State(new LodFeargusShade(0), FgShadeShots(0)))
            .Init("LOD Shade of Feargus S", new State(new LodFeargusShade(90), FgShadeShots(90)))
            .Init("LOD Shade of Feargus W", new State(new LodFeargusShade(180), FgShadeShots(180)))
            .Init("LOD Obsidian Soul Shard", new State(new LodFeargusShard(FgShardShots())))
            .Init("LOD Feargus Wind N", new State(new LodFeargusWind(null, 90, true)))
            .Init("LOD Feargus Wind W", new State(new LodFeargusWind(LodDragon.Pyyr, 0, false)))
            .Init("LOD Feargus Wind S", new State(new LodFeargusWind(LodDragon.Nikao, 270, true)))
            .Init("LOD Feargus Wind E", new State(new LodFeargusWind(LodDragon.Limoz, 180, false)));
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
