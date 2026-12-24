using System;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal enum NikaoMode { Dormant, Wake, P1, T12, P2, T23, P3, P4, P5, Dying }

    internal class NikaoBody : Behavior
    {
        private sealed class Shared { public NikaoMode Mode; }
        private static readonly ConditionalWeakTable<Entity, Shared> modes = new ConditionalWeakTable<Entity, Shared>();

        internal static void Set(Entity e, NikaoMode mode)
        {
            if (e != null) modes.GetOrCreateValue(e).Mode = mode;
        }

        internal static NikaoMode Of(Entity e)
        {
            Shared s;
            return e != null && modes.TryGetValue(e, out s) ? s.Mode : NikaoMode.Dormant;
        }

        internal const float MidX = 128.5f, MidY = 81.5f;
        internal const double Range = LodFight.RoomReach;

        private static readonly int[] DiveFrames = { 0, 200, 400, 600, 800, 1600, 1800, 2000, 2200, 2400, 3000 };
        private const int SurfaceMs = 6400;
        private static readonly int[] P4Frames = { 0, 200, 400, 600, 800, 1200, 1400, 1600, 1800, 8000 };

        private readonly LodVolley[] p1, p3;

        public NikaoBody(LodVolley[] p1, LodVolley[] p3)
        {
            this.p1 = p1;
            this.p3 = p3;
        }

        private sealed class Body
        {
            public NikaoMode Mode = NikaoMode.Dormant;
            public double Ms;
            public LodFight.Run Run = new LodFight.Run();
            public long Slot = -1;
            public int Step = -1;
            public bool Done;
            public double DiveAt;
            public float SpotX = MidX, SpotY = MidY;
            public int HpMark;
        }

        private static bool AtSpot(float[] s, Body b) { return Math.Abs(s[0] - b.SpotX) < 0.01f && Math.Abs(s[1] - b.SpotY) < 0.01f; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            var b = state as Body;
            if (b == null)
            {
                state = b = new Body();
                host.SetPresentationStyle("SetAlt1", time);
            }
            var mode = Of(host);
            if (mode != b.Mode) Begin(e, b, mode, time);
            else b.Ms += time.thisTickTimes;

            switch (b.Mode)
            {
                case NikaoMode.Wake:
                    if (!b.Done && b.Ms >= 1400)
                    {
                        b.Done = true;
                        e.HP = e.MaxHP;
                        e.UpdateCount++;
                        host.SetPresentationStyle("", time);
                    }
                    break;
                case NikaoMode.P1: P1(e, w, b, time); break;
                case NikaoMode.P2: Chase(e, 3, time); break;
                case NikaoMode.P3: P3(e, w, b, time); break;
                case NikaoMode.P4: P4(e, w, b, time); break;
                case NikaoMode.P5: P5(e, b, time); break;
                case NikaoMode.Dying: Dying(e, b, time); break;
            }
        }

        private static void Begin(Enemy e, Body b, NikaoMode mode, RealmTime time)
        {
            b.Mode = mode;
            b.Ms = 0;
            b.Run = new LodFight.Run();
            b.Slot = -1;
            b.Step = -1;
            b.Done = false;
            b.DiveAt = 0;
            switch (mode)
            {
                case NikaoMode.Wake: e.SetPresentationStyle("SetAlt2", time); break;
                case NikaoMode.P3:
                    b.SpotX = MidX;
                    b.SpotY = MidY;
                    break;
                case NikaoMode.P5:
                    e.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                    e.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                    break;
                case NikaoMode.Dying:
                    e.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                    e.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                    e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                    break;
            }
        }

        private static Player Near(Entity host)
        {
            return host.GetNearestEntity(Range, null) as Player;
        }

        private static double AngleTo(Entity host, Entity p)
        {
            return Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        private static void Size(Entity host, int size)
        {
            if (host.Size == size) return;
            host.Size = size;
            host.UpdateCount++;
        }

        private void P1(Enemy e, LairOfDraconis w, Body b, RealmTime time)
        {
            double c = b.Ms - 800;
            if (c < 0) return;
            long k = (long)(c / 2600);
            if (k != b.Slot)
            {
                b.Slot = k;
                var p = Near(e);
                if (p != null) Storm(e, AngleTo(e, p), time);
            }
            foreach (var v in p1) LodFight.Volley(e, w, b.Run, v, c, time);
        }

        private static void Storm(Entity host, double axis, RealmTime time)
        {
            double side = (axis - 90) * Math.PI / 180;
            for (int k = 1; k <= 3; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    double x = host.X + s * k * Math.Cos(side), y = host.Y + s * k * Math.Sin(side), a = axis + s * 5 * k;
                    LibraryShots.Fire(host, 2, x, y, a, time);
                    LibraryShots.Fire(host, 2, x, y, a + 180, time);
                }
        }

        private static void Chase(Enemy e, double keep, RealmTime time)
        {
            var p = Near(e);
            if (p == null || e.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double d = Math.Sqrt((p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y));
            if (d > keep) LodFight.Toward(e, p.X, p.Y, Math.Min(d - keep, 4.0 * time.thisTickTimes / 1000.0));
        }

        private void P3(Enemy e, LairOfDraconis w, Body b, RealmTime time)
        {
            double t = b.Ms - b.DiveAt;
            Frames(e, w, b, t, time);
            if (b.Step < 9) return;
            foreach (var v in p3) LodFight.Volley(e, w, b.Run, v, t - 2400, time);
            if (t >= SurfaceMs || b.HpMark - e.HP >= e.MaxHP * 0.10)
            {
                b.DiveAt = b.Ms;
                b.Step = -1;
                Frames(e, w, b, 0, time);
            }
        }

        private static void Frames(Enemy e, LairOfDraconis w, Body b, double t, RealmTime time)
        {
            while (b.Step + 1 < DiveFrames.Length && t >= DiveFrames[b.Step + 1])
            {
                b.Step++;
                switch (b.Step)
                {
                    case 0:
                        e.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                        e.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                        e.SetPresentationStyle("SetAlt4", time);
                        break;
                    case 1: e.SetPresentationStyle("SetAlt5", time); break;
                    case 2: e.SetPresentationStyle("SetAlt6", time); break;
                    case 3: e.SetPresentationStyle("SetAlt3", time); break;
                    case 4:
                        Size(e, 0);
                        e.SetPresentationStyle("", time);
                        break;
                    case 5:
                        Pick(w, b);
                        e.Move(b.SpotX, b.SpotY);
                        e.UpdateCount++;
                        Size(e, 60);
                        e.SetPresentationStyle("SetAlt6", time);
                        w.NikaoSurface(b.SpotX, b.SpotY);
                        break;
                    case 6:
                        Size(e, 200);
                        e.SetPresentationStyle("SetAlt5", time);
                        break;
                    case 7: e.SetPresentationStyle("SetAlt4", time); break;
                    case 8: e.SetPresentationStyle("", time); break;
                    case 9:
                        e.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                        e.ForceConditionEffect(ConditionEffectIndex.Armored, true);
                        b.HpMark = e.HP;
                        b.Run = new LodFight.Run();
                        break;
                    case 10: e.ForceConditionEffect(ConditionEffectIndex.Armored, false); break;
                }
            }
        }

        private static void Pick(LairOfDraconis w, Body b)
        {
            var spots = w.NikaoSpots();
            int left = 0;
            foreach (var s in spots) if (!AtSpot(s, b)) left++;
            if (left == 0) return;
            int n = Random.Next(left);
            foreach (var s in spots)
            {
                if (AtSpot(s, b)) continue;
                if (n-- > 0) continue;
                b.SpotX = s[0];
                b.SpotY = s[1];
                return;
            }
        }

        private static void P4(Enemy e, LairOfDraconis w, Body b, RealmTime time)
        {
            while (b.Step + 1 < P4Frames.Length && b.Ms >= P4Frames[b.Step + 1])
            {
                b.Step++;
                switch (b.Step)
                {
                    case 0:
                        e.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                        e.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                        e.SetPresentationStyle("SetAlt4", time);
                        break;
                    case 1: e.SetPresentationStyle("SetAlt5", time); break;
                    case 2: e.SetPresentationStyle("SetAlt6", time); break;
                    case 3: e.SetPresentationStyle("SetAlt3", time); break;
                    case 4:
                        Size(e, 0);
                        e.SetPresentationStyle("", time);
                        e.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                        break;
                    case 5:
                        e.Move(MidX, MidY);
                        e.UpdateCount++;
                        Size(e, 60);
                        e.SetPresentationStyle("SetAlt6", time);
                        break;
                    case 6:
                        Size(e, 200);
                        e.SetPresentationStyle("SetAlt5", time);
                        break;
                    case 7: e.SetPresentationStyle("SetAlt4", time); break;
                    case 8: e.SetPresentationStyle("", time); break;
                    case 9: Corners(e, time); break;
                }
            }
            if (w.Second == LodDragon.Feargus && b.Ms >= 9300)
            {
                double c = b.Ms - 9300, local = c % 2000;
                long key = (long)(c / 2000) * 3 + (local < 400 ? 0 : local < 1000 ? 1 : 2);
                if (key != b.Slot && Near(e) != null)
                {
                    b.Slot = key;
                    switch (key % 3)
                    {
                        case 0: Wall(e, 90, time); Wall(e, 270, time); break;
                        case 1: for (int a = 45; a < 360; a += 90) Pair(e, a, time); break;
                        default: Wall(e, 0, time); Wall(e, 180, time); break;
                    }
                }
            }
        }

        private static void Corners(Entity host, RealmTime time)
        {
            LibraryShots.Fire(host, 11, 112.5, 65.5, 45, time);
            LibraryShots.Fire(host, 11, 144.5, 65.5, 135, time);
            LibraryShots.Fire(host, 11, 144.5, 97.5, 225, time);
            LibraryShots.Fire(host, 11, 112.5, 97.5, 315, time);
        }

        private static void Wall(Entity host, double a, RealmTime time)
        {
            double across = (a - 90) * Math.PI / 180, ahead = a * Math.PI / 180;
            for (int s = -1; s <= 1; s += 2)
            {
                LibraryShots.Fire(host, 3, host.X + s * 3 * Math.Cos(across), host.Y + s * 3 * Math.Sin(across), a, time);
                LibraryShots.Fire(host, 3, host.X + s * 2 * Math.Cos(across) + 0.5 * Math.Cos(ahead),
                    host.Y + s * 2 * Math.Sin(across) + 0.5 * Math.Sin(ahead), a, time);
            }
        }

        private static void Pair(Entity host, double a, RealmTime time)
        {
            double across = (a - 90) * Math.PI / 180;
            for (int s = -1; s <= 1; s += 2)
                LibraryShots.Fire(host, 3, host.X + s * 2.55 * Math.Cos(across), host.Y + s * 2.55 * Math.Sin(across), a, time);
        }

        private static void P5(Enemy e, Body b, RealmTime time)
        {
            if (b.Ms < 6200 || b.Ms >= 9400)
            {
                Chase(e, 3.5, time);
                return;
            }
            if (b.Ms < 6400) return;
            long k = (long)((b.Ms - 6400) / 800);
            if (k >= 4 || k == b.Slot) return;
            b.Slot = k;
            var p = Near(e);
            if (p != null) Converge(e, AngleTo(e, p), time);
        }

        private static void Converge(Entity host, double axis, RealmTime time)
        {
            double side = (axis - 90) * Math.PI / 180;
            for (int s = -1; s <= 1; s++)
                LibraryShots.Fire(host, 15, host.X + s * Math.Cos(side), host.Y + s * Math.Sin(side), axis + s * 10, time);
        }

        private static void Dying(Enemy e, Body b, RealmTime time)
        {
            LodFight.Toward(e, MidX, MidY, 7.5 * time.thisTickTimes / 1000.0);
            if (e.Size > 180) Size(e, Math.Max(180, Math.Min(e.Size, 200 - 3 * (int)(b.Ms / 200))));
        }
    }

    internal class NikaoEgg : Behavior
    {
        private sealed class Egg { public double Ms; public bool Decor, Hatched; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            var g = state as Egg;
            if (g == null)
            {
                state = g = new Egg { Decor = host.HasConditionEffect(ConditionEffects.Invincible) };
                if (g.Decor) return;
                e.HpFloor = 1;
                host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                host.SetPresentationStyle("SetAlt5", time);
                host.Size = 140;
                host.UpdateCount++;
                LodFeargusLook.Flash(host, 1, 4, 0xFFFFFFFF);
                LodFeargusLook.Flash(host, 1.6f, 1, 0xFFFFFFFF);
                return;
            }
            if (g.Decor || g.Hatched) return;
            g.Ms += time.thisTickTimes;
            int size = Math.Min(180, 140 + 5 * (int)(g.Ms / 200));
            if (host.Size < size)
            {
                host.Size = size;
                host.UpdateCount++;
            }
            if (g.Ms >= 1600 && host.HasConditionEffect(ConditionEffects.Invulnerable))
                host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            if (e.HP <= e.MaxHP * 0.5)
            {
                g.Hatched = true;
                e.HP = e.MaxHP;
                e.UpdateCount++;
                host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                host.SetPresentationStyle("SetAlt1", time);
                LimozFx.Sound(host, 0);
                for (int i = 0; i < 2; i++)
                    w.Add("LOD Azure Soul Shard", host.X + (float)(Random.NextDouble() - 0.5), host.Y + (float)(Random.NextDouble() - 0.5));
                return;
            }
            if (e.HP <= e.MaxHP * 0.75) host.SetPresentationStyle("SetAlt3", time);
            else if (e.HP <= e.MaxHP * 0.93) host.SetPresentationStyle("SetAlt2", time);
        }
    }

    internal class NikaoShardStart : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            double ms = state is double d ? d : -1;
            if (ms < 0)
            {
                host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                LodFeargusLook.Flash(host, 0.2f, 5, 0xFFFFFFFF);
            }
            if (ms >= 1000) return;
            ms = Math.Max(0, ms) + time.thisTickTimes;
            if (ms >= 1000) host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            state = ms;
        }
    }

    internal class NikaoSpawnerEnd : Behavior
    {
        private readonly int ms;

        public NikaoSpawnerEnd(int ms)
        {
            this.ms = ms;
        }

        private sealed class End { public bool Armed; public double Clear; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var s = state as End ?? new End();
            state = s;
            ushort egg = w.Type("LOD Blue Egg"), shard = w.Type("LOD Azure Soul Shard");
            bool any = false, left = false;
            foreach (var en in w.Enemies.Values)
            {
                if (en.ObjectType == shard) { any = left = true; break; }
                if (en.ObjectType != egg) continue;
                any = true;
                if (!en.HasConditionEffect(ConditionEffects.Invincible)) { left = true; break; }
            }
            if (any) s.Armed = true;
            if (left || !s.Armed)
            {
                s.Clear = 0;
                return;
            }
            s.Clear += time.thisTickTimes;
            if (s.Clear >= ms) w.Remove(host);
        }
    }
    internal class NikaoLook : Behavior
    {
        private sealed class Look { public string Phase; public double Woke = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var look = state as Look ?? (Look)(state = new Look());
            object o;
            host.StateStorage.TryGetValue(LodFight.PhaseKey, out o);
            var phase = o as string;
            if (phase != look.Phase)
            {
                if (look.Phase == "dormant" && phase != "dying")
                {
                    LodFeargusLook.Flash(host, 1, 5, 0xFFFFFFFF);
                    LodFeargusLook.Flash(host, 1, 1, 0xFFFFFFFF);
                    look.Woke = 0;
                }
                else if (phase == "t12" || phase == "t23") LodFeargusLook.Flash(host, 1, 2, 0xFFFFFFFF);
                look.Phase = phase;
            }
            if (look.Woke < 0) return;
            look.Woke += time.thisTickTimes;
            if (look.Woke < 1200) return;
            look.Woke = -1;
            if (phase != "dying") LodFeargusLook.Flash(host, 1, 1, 0x000000FF);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
