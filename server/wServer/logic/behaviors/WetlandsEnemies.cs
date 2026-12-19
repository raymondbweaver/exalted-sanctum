using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal sealed class WetCtx
    {
        public int Step, Wait, K;
        public double Aim;
        public Entity Target;
        public int Mode = -1;
    }

    internal delegate void WetStep(Entity host, RealmTime time, WetCtx c);

    internal sealed class WetAt
    {
        public readonly int Ms;
        public readonly WetStep Do;
        public WetAt(int ms, WetStep step) { Ms = ms; Do = step; }
    }

    internal sealed class WetScript : Behavior
    {
        private readonly double sight;
        private readonly WetAt[] steps;
        private readonly bool once;

        public WetScript(double sight, params WetAt[] steps) : this(sight, false, steps) { }

        private WetScript(double sight, bool once, WetAt[] steps)
        {
            this.sight = sight;
            this.once = once;
            this.steps = steps;
        }

        public static WetScript Once(params WetAt[] steps) { return new WetScript(0, true, steps); }

        internal static Random Dice { get { return Random; } }

        private int StartWait { get { return once ? Math.Max(steps[0].Ms, 1) : 1; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new WetCtx { Wait = StartWait };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as WetCtx;
            if (c == null) { state = new WetCtx { Wait = StartWait }; return; }
            if (host.Owner == null || (once && c.K > 0)) return;
            c.Wait -= time.thisTickTimes;
            if (c.Wait > 0) return;
            if (!once)
            {
                c.Target = host.GetNearestEntity(sight, null);
                if (c.Target == null || host.HasConditionEffect(ConditionEffects.Stunned)) { c.Wait = 0; c.Step = 0; return; }
            }
            for (int guard = 0; c.Wait <= 0 && guard < steps.Length; guard++)
            {
                if (c.Target != null) c.Aim = Math.Atan2(c.Target.Y - host.Y, c.Target.X - host.X) * 180 / Math.PI;
                steps[c.Step].Do(host, time, c);
                if (host.Owner == null) return;
                if (++c.Step == steps.Length) { c.Step = 0; c.K++; if (once) return; }
                c.Wait += steps[c.Step].Ms;
            }
        }
    }

    internal sealed class WetAtOneTransition : Transition
    {
        public WetAtOneTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            return e != null && e.Owner != null && e.MaxHP > 1 && e.HP <= 1;
        }
    }

    internal sealed class WetLifeTransition : Transition
    {
        private readonly int ms;
        private readonly string parent;
        private readonly double reach;
        private ushort? parentType;

        public WetLifeTransition(int ms, string parent, double reach, string targetState) : base(targetState)
        {
            this.ms = ms;
            this.parent = parent;
            this.reach = reach;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int age = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = age;
            if (host.Owner == null) return false;
            if (age >= ms) return true;
            if (parent == null) return false;
            if (parentType == null)
            {
                ushort t;
                if (!host.Manager.GameData.IdToObjectType.TryGetValue(parent, out t)) return false;
                parentType = t;
            }
            return age > 400 && host.GetNearestEntity(reach, parentType) == null;
        }
    }

    internal static class WetFire
    {
        internal static void Shot(Entity host, int id, double angle, RealmTime time, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, angle, time, count, gap);
        }

        internal static void FromFirst(Entity host, int id, double first, RealmTime time, int count, double gap)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap);
        }

        internal static void At(Entity host, int id, double x, double y, double angle, RealmTime time)
        {
            LibraryShots.Fire(host, id, x, y, angle, time);
        }

        internal static void Later(Entity host, int ms, Action<Entity, RealmTime> act)
        {
            World w = host.Owner;
            if (w == null) return;
            w.Timers.Add(new WorldTimer(ms, (world, t) => { if (host.Owner == world) act(host, t); }));
        }

        internal static void Flash(Entity host, uint color, float period, int cycles)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, Color = new ARGB(0xff000000 | color), PosA = new Position { X = period, Y = cycles }
            }, null);
        }

        internal static void Aoe(Entity host, double x, double y, float radius, int damage, uint color, ConditionEffectIndex effect = ConditionEffectIndex.Nothing,
            int effectMs = 0, bool pierce = false)
        {
            World w = host.Owner;
            if (w == null) return;
            var at = new Position { X = (float)x, Y = (float)y };
            w.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = radius, Damage = (ushort)damage, Effects = effectMs > 0 ? effect : ConditionEffectIndex.Nothing,
                EffectDuration = effectMs / 1000f, OriginType = host.ObjectType, Color = (int)(color & 0xFFFFFF), ArmorPierce = pierce
            }, null);
            w.FoesAOE(at, radius, p =>
            {
                if (damage > 0) p.Damage(damage, host as Character, pierce);
                if (effectMs > 0) (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }

        internal static void Throw(Entity host, double x, double y, float radius, int damage, uint color, int flightMs,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0, bool pierce = false)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xff000000 | color), TargetId = host.Id,
                PosA = new Position { X = (float)x, Y = (float)y }, PosB = new Position { X = host.X, Y = host.Y }, Duration = flightMs / 1000f
            }, null);
            Later(host, flightMs, (h, t) => Aoe(h, x, y, radius, damage, color, effect, effectMs, pierce));
        }

        internal static void Toss(Entity host, ushort kind, double x, double y, int flightMs)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, Color = new ARGB(kind), TargetId = host.Id,
                PosA = new Position { X = (float)x, Y = (float)y }, PosB = new Position { X = host.X, Y = host.Y }, Duration = flightMs / 1000f
            }, null);
        }

        internal static Entity Place(Entity host, string kind, double x, double y)
        {
            World w = host.Owner;
            ushort type;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(kind, out type)) return null;
            Entity e = Entity.Resolve(w.Manager, type);
            e.Move((float)x, (float)y);
            w.EnterWorld(e);
            return e;
        }

        internal static void Grow(Entity host, int by)
        {
            host.Size = Math.Max(0, host.Size + by);
            host.UpdateCount++;
        }

        internal static void Shield(Entity host, ConditionEffectIndex which, bool on)
        {
            if (host.Owner != null) host.ForceConditionEffect(which, on);
        }

        internal static void Die(Entity host, RealmTime time)
        {
            var e = host as Enemy;
            if (e != null && e.Owner != null) e.Death(time);
        }

        internal static void Leave(Entity host)
        {
            host.Owner?.LeaveWorld(host);
        }

        internal static double Dist(Entity a, Entity b)
        {
            return b == null ? double.MaxValue : Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        }

        internal static void Aimed(Entity host, int id, double sight, RealmTime time, double offset = 0, int count = 1, double gap = 0)
        {
            Entity p = host.GetNearestEntity(sight, null);
            if (p != null) Shot(host, id, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + offset, time, count, gap);
        }
    }

    internal static class WetFoes
    {
        internal static void SludgeRing(Entity host)
        {
            ushort kind;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue("SulfW Sludget", out kind)) return;
            for (int i = 0; i < 5; i++)
            {
                double a = i * 72 * Math.PI / 180, x = host.X + 5 * Math.Cos(a), y = host.Y + 5 * Math.Sin(a);
                WetFire.Toss(host, kind, x, y, 1000);
                WetFire.Later(host, 1000, (h, t) => WetFire.Place(h, "SulfW Sludget", x, y));
            }
        }

        internal static bool SpitterBurst(Entity host, WetCtx c)
        {
            if (WetFire.Dist(host, c.Target) > 5.5 || (c.Mode >= 0 && c.K - c.Mode < 4)) return false;
            c.Mode = c.K;
            WetFire.Flash(host, 0xFF0000, 0.4f, 3);
            for (int i = 0; i < 4; i++)
            {
                int id = i;
                WetFire.Later(host, 400 + 200 * i, (h, t) => WetFire.Aimed(h, id, 12, t));
            }
            c.Wait += 1000;
            return true;
        }

        internal static void ThornBurst(Entity host, RealmTime time)
        {
            int id = WetScript.Dice.Next(2);
            for (int i = 0; i < 8; i++)
            {
                double a = i * 45, r = a * Math.PI / 180;
                WetFire.At(host, id, host.X + 0.3 * Math.Cos(r), host.Y + 0.3 * Math.Sin(r), a, time);
            }
            host.SetPresentationStyle("SetAlt1", time);
            WetFire.Later(host, 200, (h, t) => h.SetPresentationStyle("SetAlt2", t));
            WetFire.Later(host, 400, (h, t) => h.SetPresentationStyle("SetAlt3", t));
            WetFire.Later(host, 1000, (h, t) => h.SetPresentationStyle("", t));
        }

        internal static void JawsBite(Entity host)
        {
            WetFire.Flash(host, 0xFF0000, 0.2f, 5);
            WetFire.Later(host, 600, (h, t) => h.SetPresentationStyle("SetAlt1", t));
            WetFire.Later(host, 800, (h, t) =>
            {
                h.SetPresentationStyle("SetAlt2", t);
                WetFire.Aoe(h, h.X, h.Y, 2.4f, 125, 0xFF0000, ConditionEffectIndex.Slowed, 4000);
                WetFire.Aoe(h, h.X, h.Y, 2.4f, 0, 0xFFFFFF, ConditionEffectIndex.Bleeding, 6000);
            });
            WetFire.Later(host, 2000, (h, t) => h.SetPresentationStyle("SetAlt1", t));
            WetFire.Later(host, 3200, (h, t) => h.SetPresentationStyle("", t));
        }

        internal static void SpikeWall(Entity host, double aim, RealmTime time)
        {
            double p = (aim + 90) * Math.PI / 180;
            int[] ids = { 8, 8, 9 };
            for (int i = 0; i < 3; i++)
                WetFire.At(host, ids[i], host.X + (i - 1) * Math.Cos(p), host.Y + (i - 1) * Math.Sin(p), aim, time);
        }

        internal static void DrakeSpecial(Entity host, WetCtx c)
        {
            c.Mode = c.Mode < 0 ? WetScript.Dice.Next(2) : c.Mode ^ 1;
            if (c.Mode == 0)
                for (int i = 0; i < 13; i++)
                    WetFire.Later(host, 200 * i, (h, t) =>
                    {
                        for (int n = 1 + WetScript.Dice.Next(3); n > 0; n--)
                            WetFire.Aimed(h, 3 + WetScript.Dice.Next(2), 15, t, WetScript.Dice.NextDouble() * 40 - 20);
                    });
            else
                for (int g = 0; g < 3; g++)
                    for (int v = 0; v < 3; v++)
                        WetFire.Later(host, 1200 * g + 200 * v, (h, t) => WetFire.Aimed(h, 2, 15, t, 0, 2, 180));
        }

        internal static void GuardianVolley(Entity host, int set)
        {
            for (int i = 0; i < 3; i++)
            {
                double a = (set * 60 + i * 120) * Math.PI / 180;
                WetFire.Throw(host, host.X + 5 * Math.Cos(a), host.Y + 5 * Math.Sin(a), 3f, 130, 0xE20000, 1600);
            }
            WetFire.Later(host, 200, (h, t) => WetFire.FromFirst(h, 0, set * 60 + 60, t, 3, 120));
        }

        internal static void FruitBurst(Entity host, string helper, ConditionEffectIndex boon, uint boonColor)
        {
            WetFire.Shield(host, ConditionEffectIndex.Invincible, true);
            WetFire.Aoe(host, host.X, host.Y, 4.5f, 0, 0xE50404, ConditionEffectIndex.Curse, 4000);
            WetFire.Aoe(host, host.X, host.Y, 4.5f, 0, boonColor, boon, 8000);
            WetFire.Place(host, helper, host.X, host.Y);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
