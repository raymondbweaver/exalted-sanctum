using System;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using Lod = wServer.realm.worlds.LairOfDraconis;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly string[] LodIvorySouls =
            { "LOD Ivory Pyyr Soul", "LOD Ivory Nikao Soul", "LOD Ivory Limoz Soul", "LOD Ivory Feargus Soul" };

        private static readonly string[] LodOrbs =
            { "LOD Red Dragon Orb", "LOD Blue Dragon Orb", "LOD Green Dragon Orb", "LOD Black Dragon Orb", "LOD White Dragon Orb" };

        private static Func<Lod, bool> LodSecond(LodDragon d) { return w => w.Second == d; }

        private static void LodWyvernRoam(LodPhase p, int fromMs = 0)
        {
            if (fromMs > 0) p.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = fromMs, Move = LodMove.Stay });
            p.Moves.Add(new LodMoveStep { FromMs = 0, ToMs = 2000, CycleMs = 4000, Move = LodMove.Charge, Speed = 5 });
            p.Moves.Add(new LodMoveStep { FromMs = 2000, ToMs = 4000, CycleMs = 4000, Move = LodMove.Charge, Speed = 5 });
        }

        private static void LodWyvernAltar(LodPhase p, int toMs = int.MaxValue)
        {
            p.Moves.Add(new LodMoveStep { Move = LodMove.Home, Speed = 20, ToMs = toMs });
        }

        private static void LodWyvernFirst(LodPhase p, int fromMs)
        {
            p.Volleys.Add(new LodVolley { Id = 0, Count = 10, Gap = 20, PeriodMs = 1410, FromMs = fromMs });
            p.Volleys.Add(new LodVolley { Id = 5, Count = 5, Gap = 25, PeriodMs = 1410, FromMs = fromMs, If = LodSecond(LodDragon.Feargus) });
            p.Volleys.Add(new LodVolley { Id = 8, Count = 8, Gap = 45, PeriodMs = 2430, FromMs = fromMs, Aim = LodAim.Fixed, Angle = 270 + 157.5,
                If = LodSecond(LodDragon.Pyyr) });
            p.Volleys.Add(new LodVolley { Id = 7, Count = 4, Gap = 10, PeriodMs = 600, FromMs = fromMs, Aim = LodAim.Turn, Turn = 100,
                If = LodSecond(LodDragon.Limoz) });
            p.Volleys.Add(new LodVolley { Id = 6, Count = 10, Gap = 20, PeriodMs = 1410, FromMs = fromMs, If = LodSecond(LodDragon.Nikao) });
        }

        private static void LodWyvernSeventh(LodPhase p)
        {
            p.Volleys.Add(new LodVolley { Id = 3, Count = 5, Gap = 72, PeriodMs = 400, Aim = LodAim.Turn, Turn = 8 });
            p.Volleys.Add(new LodVolley { Id = 9, Count = 2, Gap = 10, PeriodMs = 1000, Aim = LodAim.Turn, Turn = 15, Also = new double[] { 90, 180, 270 },
                If = LodSecond(LodDragon.Feargus) });
            p.Volleys.Add(new LodVolley { Id = 27, Count = 4, Gap = 90, PeriodMs = 1000, Aim = LodAim.Turn, Turn = 45, If = LodSecond(LodDragon.Pyyr) });
            p.Volleys.Add(new LodVolley { Id = 22, Count = 10, Gap = 20, PeriodMs = 2000, Aim = LodAim.Turn, Turn = -90, If = LodSecond(LodDragon.Limoz) });
            p.Volleys.Add(new LodVolley { Id = 10, Count = 12, Gap = 30, PeriodMs = 2000, Aim = LodAim.Turn, Turn = 10, If = LodSecond(LodDragon.Nikao) });
            p.Volleys.Add(new LodVolley { Id = 18, Count = 4, Gap = 10, PeriodMs = 1000, If = LodSecond(LodDragon.Nikao) });
        }

        private static void LodWyvernBarrier(Enemy e, Lod w)
        {
            w.Later(1400, () =>
            {
                if (e.Owner != w) return;
                foreach (var d in Lod.Dragons)
                    if (!(w.Fourth.HasValue && w.Fourth.Value == d.Kind)) LodWyvern.ThrowPicture(w, e, d.IvorySoul, d.StatueX, d.StatueY);
                w.RaiseBarrier();
            });
        }

        private static LodPhase LodBarrierDown(string name)
        {
            return new LodPhase { Name = name, StartOnClear = true, ClearOf = LodIvorySouls, ClearFromMs = 3500, ClearDelayMs = 200 };
        }

        private static LodFightDef LodWyvernDef()
        {
            var def = new LodFightDef
            {
                Kind = LodDragon.Pyyr,
                Dormant = false,
                Wyvern = true,
                WakeInvulnerableMs = 9800,
                DeathBelow = LodWyvern.DeathBelow,
                DeathLine = "You may have beaten me this time, but I will find a way to leave this place! And on that day, you will suffer greatly...",
                DeathInvulnerableMs = 4100,
                DeathInvincibleMs = 2200
            };

            var p1 = new LodPhase { Name = "P1" };
            LodWyvernFirst(p1, 6800);
            LodWyvernRoam(p1, 6800);
            def.Phases.Add(p1);

            var p2 = new LodPhase { Name = "P2", StartBelow = 0.9, SetHp = 0.9, InvulnerableMs = 4000 };
            p2.Volleys.Add(new LodVolley { Id = 2, Count = 3, Gap = 16, PeriodMs = 800, Aim = LodAim.Turn, Turn = 20, Also = new double[] { 72, 144, 216, 288 } });
            p2.Volleys.Add(new LodVolley { Id = 9, Count = 4, Gap = 12, PeriodMs = 600, Aim = LodAim.Turn, Turn = 180, If = LodSecond(LodDragon.Feargus) });
            p2.Volleys.Add(new LodVolley { Id = 12, Count = 5, Gap = 16, PeriodMs = 1440, If = LodSecond(LodDragon.Pyyr) });
            p2.Volleys.Add(new LodVolley { Id = 12, Count = 6, Gap = 10, PeriodMs = 1430, FromMs = 800, Aim = LodAim.Turn, Turn = 180,
                If = LodSecond(LodDragon.Pyyr) });
            p2.Volleys.Add(new LodVolley { Id = 10, Count = 12, Gap = 30, PeriodMs = 2000, Aim = LodAim.Turn, Turn = 10, If = LodSecond(LodDragon.Nikao) });
            LodWyvernRoam(p2);
            def.Phases.Add(p2);

            var b1 = new LodPhase
            {
                Name = "barrier 1", StartBelow = 0.8, SetHp = 0.8, Invulnerable = true, Say = "The elements are mine to control!", SayMs = 1400,
                OnEntry = LodWyvernBarrier
            };
            LodWyvernFirst(b1, 0);
            LodWyvernAltar(b1);
            def.Phases.Add(b1);

            var p3 = LodBarrierDown("P3");
            p3.Say = "My elemental barrier has vanished, what have you done?!";
            LodWyvernFirst(p3, 0);
            LodWyvernRoam(p3);
            def.Phases.Add(p3);

            var p4 = new LodPhase
            {
                Name = "P4", StartBelow = 0.7, SetHp = 0.7, InvulnerableMs = 6450,
                OnEntry = (e, w) => w.Later(3000, () =>
                {
                    if (e.Owner != w) return;
                    const float k = 7.778f;
                    float[] at = { k, k, -k, k, -k, -k, k, -k };
                    for (int i = 0; i < 4; i++)
                        LodWyvern.Throw(w, e, "LOD Mirror Wyvern", e.X, e.Y,
                            Lod.AltarX + at[2 * i], Lod.AltarY + at[2 * i + 1], EffectType.Throw);
                })
            };
            LodWyvernFirst(p4, 0);
            LodWyvernAltar(p4, 3600);
            LodWyvernRoam(p4);
            def.Phases.Add(p4);

            var p5 = new LodPhase { Name = "P5", StartBelow = 0.6, SetHp = 0.6, InvulnerableMs = 6050 };
            p5.Volleys.Add(new LodVolley { Id = 1, PeriodMs = 800 });
            p5.Volleys.Add(new LodVolley { Id = 17, PeriodMs = 1410, Aim = LodAim.Turn, Turn = 10, If = LodSecond(LodDragon.Feargus) });
            p5.Volleys.Add(new LodVolley { Id = 20, Count = 2, Gap = 30, PeriodMs = 800, Aim = LodAim.Turn, Turn = 180, If = LodSecond(LodDragon.Pyyr) });
            p5.Volleys.Add(new LodVolley { Id = 19, Count = 12, Gap = 30, PeriodMs = 2000, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Limoz) });
            p5.Volleys.Add(new LodVolley { Id = 18, Count = 2, Gap = 180, PeriodMs = 400, Aim = LodAim.Turn, Turn = 15, If = LodSecond(LodDragon.Nikao) });
            LodWyvernAltar(p5);
            def.Phases.Add(p5);

            var p6 = new LodPhase { Name = "P6", StartBelow = 0.5, SetHp = 0.5, InvulnerableMs = 4000 };
            p6.Volleys.Add(new LodVolley { Id = 23, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Feargus) });
            p6.Volleys.Add(new LodVolley { Id = 26, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Pyyr) });
            p6.Volleys.Add(new LodVolley { Id = 25, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Limoz) });
            p6.Volleys.Add(new LodVolley { Id = 24, Count = 24, Gap = 15, PeriodMs = 7000, Aim = LodAim.Fixed, Angle = 270 + 172.5, If = LodSecond(LodDragon.Nikao) });
            LodWyvernAltar(p6);
            def.Phases.Add(p6);

            var b2 = new LodPhase
            {
                Name = "barrier 2", StartBelow = 0.4, SetHp = 0.4, Invulnerable = true, RemoveOnEntry = new[] { "LOD Mirror Wyvern" },
                Say = "So you wish to fight your fate? Alright then, I will not hold back any longer.", SayMs = 1400, OnEntry = LodWyvernBarrier
            };
            LodWyvernSeventh(b2);
            LodWyvernAltar(b2);
            def.Phases.Add(b2);

            var p7 = LodBarrierDown("P7");
            LodWyvernSeventh(p7);
            LodWyvernAltar(p7);
            def.Phases.Add(p7);

            var p8 = new LodPhase
            {
                Name = "P8", StartBelow = 0.3, SetHp = 0.3, InvulnerableMs = 6200, Say = "Behold the glory of my true powers!",
                OnEntry = (e, w) => w.Later(3000, () =>
                {
                    if (e.Owner != w || !w.Third.HasValue) return;
                    string orb = "LOD " + Lod.Dragons[(int)w.Third.Value].Element + " Dragon Orb";
                    const float k = 9.899f;
                    float[] at = { k, k, -k, k, -k, -k, k, -k };
                    for (int i = 0; i < 4; i++)
                        LodWyvern.Throw(w, e, orb, e.X, e.Y,
                            Lod.AltarX + at[2 * i], Lod.AltarY + at[2 * i + 1], (EffectType)16);
                })
            };
            p8.Volleys.Add(new LodVolley { Id = 0, PeriodMs = 410 });
            p8.Volleys.Add(new LodVolley { Id = 21, Count = 8, Gap = 45, PeriodMs = 3000, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Feargus) });
            p8.Volleys.Add(new LodVolley { Id = 20, Count = 5, Gap = 20, PeriodMs = 3000, If = LodSecond(LodDragon.Pyyr) });
            p8.Volleys.Add(new LodVolley { Id = 11, Count = 4, Gap = 15, PeriodMs = 3300, If = LodSecond(LodDragon.Limoz) });
            p8.Volleys.Add(new LodVolley { Id = 18, Count = 3, Gap = 10, PeriodMs = 3000, If = LodSecond(LodDragon.Nikao) });
            LodWyvernAltar(p8, 3400);
            LodWyvernRoam(p8);
            def.Phases.Add(p8);

            var p9 = new LodPhase { Name = "P9", StartBelow = 0.2, SetHp = 0.2, InvulnerableMs = 4000 };
            p9.Volleys.Add(new LodVolley { Id = 4, Count = 2, Gap = 15, PeriodMs = 800, FromMs = 0, ToMs = 800, CycleMs = 1600, Also = new double[] { 120, 240 } });
            p9.Volleys.Add(new LodVolley { Id = 4, Count = 3, Gap = 20, PeriodMs = 800, FromMs = 800, ToMs = 1600, CycleMs = 1600, Also = new double[] { 120, 240 } });
            p9.Volleys.Add(new LodVolley { Id = 13, Count = 2, Gap = 15, PeriodMs = 800, Aim = LodAim.Fixed, Also = new double[] { 120, 240 }, If = LodSecond(LodDragon.Feargus) });
            p9.Volleys.Add(new LodVolley { Id = 16, Count = 16, Gap = 22.5, PeriodMs = 3150, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Pyyr) });
            p9.Volleys.Add(new LodVolley { Id = 15, Count = 4, Gap = 90, PeriodMs = 225, If = LodSecond(LodDragon.Limoz) });
            p9.Volleys.Add(new LodVolley { Id = 14, Count = 16, Gap = 22.5, PeriodMs = 3150, Aim = LodAim.Fixed, If = LodSecond(LodDragon.Nikao) });
            LodWyvernRoam(p9);
            def.Phases.Add(p9);

            var last = new LodPhase
            {
                Name = "5 %", StartBelow = 0.05, SetHp = 0.05, RemoveOnEntry = LodOrbs,
                OnEntry = (e, w) => w.Later(1500, () =>
                {
                    int line = (int)Math.Floor(e.MaxHP * LodWyvern.DeathBelow);
                    if (e.Owner != w || e.HP <= line) return;
                    e.HP = line;
                    e.UpdateCount++;
                })
            };
            last.Moves.Add(new LodMoveStep { Move = LodMove.Stay });
            def.Phases.Add(last);
            return def;
        }

        private static LodVolley[] LodSupport(LodDragon d)
        {
            switch (d)
            {
                case LodDragon.Limoz:
                    return new[]
                    {
                        new LodVolley { Id = 0, Count = 4, Gap = 15, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 8, Gap = 10, PeriodMs = 1210, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 90 },
                        new LodVolley { Id = 2, Count = 4, Gap = 90, PeriodMs = 600, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 10 }
                    };
                case LodDragon.Nikao:
                    return new[]
                    {
                        new LodVolley { Id = 0, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 4, Gap = 20, PeriodMs = 2620, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 90 },
                        new LodVolley { Id = 2, Count = 4, Gap = 90, PeriodMs = 200, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Fixed }
                    };
                case LodDragon.Feargus:
                    return new[]
                    {
                        new LodVolley { Id = 0, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 8, Gap = 45, PeriodMs = 1230, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 22.5 },
                        new LodVolley { Id = 2, Count = 3, Gap = 120, PeriodMs = 400, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 10 }
                    };
                default:
                    return new[]
                    {
                        new LodVolley { Id = 0, PeriodMs = 1000, FromMs = 0, ToMs = 8000, CycleMs = 24000 },
                        new LodVolley { Id = 1, Count = 8, Gap = 45, PeriodMs = 1230, FromMs = 8000, ToMs = 16000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 22.5 },
                        new LodVolley { Id = 2, Count = 3, Gap = 120, PeriodMs = 400, FromMs = 16000, ToMs = 24000, CycleMs = 24000, Aim = LodAim.Turn, Turn = 10 }
                    };
            }
        }

        private static State LodOrb(params LodVolley[] volleys)
        {
            return new State(new ConditionalEffect(ConditionEffectIndex.Invulnerable, true, true), new LodShots(volleys));
        }

        private _ LairOfDraconisWyvern = () => Behav()
            .Init("LOD Ivory Wyvern", new State(new LodFight(LodWyvernDef()), new LodWyvernParallel(), new LodWyvernLook()))
            .Init("LOD Ivory Pyyr Soul", new State(new LodIvoryOrbit()))
            .Init("LOD Ivory Nikao Soul", new State(new LodIvoryOrbit()))
            .Init("LOD Ivory Limoz Soul", new State(new LodIvoryOrbit()))
            .Init("LOD Ivory Feargus Soul", new State(new LodIvoryOrbit()))
            .Init("LOD Mirror Wyvern", new State(new LodMirrorWyvern()))
            .Init("LOD Pyyr Ivory Statue", new State(new LodIvoryGuard()))
            .Init("LOD Nikao Ivory Statue", new State(new LodIvoryGuard()))
            .Init("LOD Limoz Ivory Statue", new State(new LodIvoryGuard()))
            .Init("LOD Feargus Ivory Statue", new State(new LodIvoryGuard()))
            .Init("LOD Pyyr Ivory Support Statue", new State(new LodIvorySupport(LodSupport(LodDragon.Pyyr))))
            .Init("LOD Nikao Ivory Support Statue", new State(new LodIvorySupport(LodSupport(LodDragon.Nikao))))
            .Init("LOD Limoz Ivory Support Statue", new State(new LodIvorySupport(LodSupport(LodDragon.Limoz))))
            .Init("LOD Feargus Ivory Support Statue", new State(new LodIvorySupport(LodSupport(LodDragon.Feargus))))
            .Init("LOD Blue Dragon Orb", LodOrb(new LodVolley { Id = 0, Count = 2, Gap = 180, PeriodMs = 800, Aim = LodAim.Turn, Turn = 15 }))
            .Init("LOD Green Dragon Orb", LodOrb(new LodVolley { Id = 0, Count = 4, Gap = 90, PeriodMs = 800, Aim = LodAim.Turn, Turn = 15 }))
            .Init("LOD Red Dragon Orb", LodOrb(new LodVolley { Id = 0, Count = 8, Gap = 45, PeriodMs = 1250, Aim = LodAim.Turn, Turn = 22.5 }))
            .Init("LOD Black Dragon Orb", LodOrb(new LodVolley { Id = 0, Count = 4, Gap = 90, PeriodMs = 800, Aim = LodAim.Turn, Turn = 15 }));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
