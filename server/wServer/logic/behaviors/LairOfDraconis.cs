using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal enum LodAim
    {
        Aimed,
        Fixed,
        Turn,
        Heading,
        Random
    }

    internal sealed class LodVolley
    {
        public int Id, Count = 1;
        public double Gap;
        public int PeriodMs = 1000;
        public int FromMs, ToMs = int.MaxValue;
        public int CycleMs;
        public LodAim Aim = LodAim.Aimed;
        public double Angle, Turn;
        public double[] Also;
        public Func<LairOfDraconis, bool> If;
        public double Range = 15;
    }

    internal enum LodMove
    {
        Stay,
        Home,
        Circle,
        Follow,
        CirclePlayer,
        Charge,
        Dash
    }

    internal sealed class LodMoveStep
    {
        public int FromMs, ToMs = int.MaxValue, CycleMs;
        public LodMove Move;
        public double Radius, Speed;
        public bool Vanish;
    }

    internal sealed class LodStyleStep
    {
        public int AtMs, CycleMs;
        public string Style;
        public int Size = -1;
    }

    internal sealed class LodCondWindow
    {
        public int FromMs, ToMs, CycleMs;
        public ConditionEffectIndex Effect = ConditionEffectIndex.Invulnerable;
    }

    internal sealed class LodSpawnStep
    {
        public string Name;
        public int FromMs, PeriodMs, ToMs = int.MaxValue, CycleMs;
        public int Count = 1;
        public float[] At;
        public int LandMs;
        public Func<LairOfDraconis, bool> If;
    }

    internal sealed class LodPhase
    {
        public string Name;
        public double StartBelow = -1;
        public bool StartOnClear;
        public string[] ClearOf;
        public int ClearFromMs;
        public int ClearDelayMs;
        public int StartAfterMs = -1;
        public double SetHp = -1;
        public int InvulnerableMs, InvincibleMs;
        public bool Invincible, Invulnerable;
        public string Say;
        public int SayMs;
        public string[] RemoveOnEntry;
        public int RemoveAfterMs;
        public readonly List<LodVolley> Volleys = new List<LodVolley>();
        public readonly List<LodMoveStep> Moves = new List<LodMoveStep>();
        public readonly List<LodCondWindow> Windows = new List<LodCondWindow>();
        public readonly List<LodSpawnStep> Spawns = new List<LodSpawnStep>();
        public readonly List<LodStyleStep> Styles = new List<LodStyleStep>();
        public Action<Enemy, LairOfDraconis> OnEntry;
    }

    internal sealed class LodFightDef
    {
        public LodDragon Kind;
        public double WakeBelow = 0.95;
        public int WakeInvulnerableMs = 8000;
        public int OpeningMs = 1410;
        public double DeathBelow = 0.05;
        public double DeathHp = 1;
        public int GoneMs = 2000;
        public bool Dormant = true;
        public bool Wyvern;
        public int DeathInvulnerableMs, DeathInvincibleMs;
        public string DeathLine;
        public double Reach;
        public readonly List<LodPhase> Phases = new List<LodPhase>();
    }

    internal class LodFight : Behavior
    {
        private readonly LodFightDef def;

        internal const string PhaseKey = "LodPhase";

        internal const double RoomReach = 46;

        public LodFight(LodFightDef def)
        {
            this.def = def;
        }

        internal sealed class Run
        {
            public int Phase = -2;
            public double Clock, Woke = -1, Dying = -1;
            public bool Spoke;
            public readonly Dictionary<object, long> Slots = new Dictionary<object, long>();
            public readonly Dictionary<object, int> Turns = new Dictionary<object, int>();
            public float AimX, AimY, LastX, LastY;
            public double Heading;
            public object MoveStep;
            public double OrbitAngle = double.NaN;
            public bool Vanished;
            public bool Styled;
            public double DashX, DashY;
            public double ClearedAt = -1;
            public bool Said;
            public int HitsWhenKillable = -1;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            var r = state as Run;
            if (r == null)
            {
                r = new Run { LastX = host.X, LastY = host.Y };
                state = r;
                e.HpFloor = 1;
                host.StateStorage[PhaseKey] = "dormant";
                if (def.Dormant) host.ForceConditionEffect(ConditionEffectIndex.Armored, true);
            }
            int dt = time.thisTickTimes;
            double dx = host.X - r.LastX, dy = host.Y - r.LastY;
            if (dx * dx + dy * dy > 0.0001) r.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
            r.LastX = host.X;
            r.LastY = host.Y;

            if (r.Dying >= 0)
            {
                r.Dying += dt;
                if (def.Wyvern)
                {
                    bool inv = r.Dying < def.DeathInvulnerableMs;
                    bool vinc = !inv && r.Dying < def.DeathInvulnerableMs + def.DeathInvincibleMs;
                    host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, inv);
                    host.ForceConditionEffect(ConditionEffectIndex.Invincible, vinc);
                    if (!inv && !vinc)
                    {
                        e.HpFloor = 0;
                        if (r.HitsWhenKillable < 0) r.HitsWhenKillable = e.HitsTaken;
                        else if (e.HitsTaken > r.HitsWhenKillable && e.HP <= 1) e.Death(time);
                    }
                }
                else if (r.Dying >= def.GoneMs) w.DragonDown(e, time);
                return;
            }
            if (r.Phase == -2)
            {
                if (def.Dormant && e.HP > e.MaxHP * def.WakeBelow) return;
                r.Phase = -1;
                r.Woke = 0;
                host.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                e.HP = e.MaxHP;
                host.UpdateCount++;
                Timed(host, ConditionEffectIndex.Invulnerable, def.WakeInvulnerableMs);
                if (!def.Wyvern) w.DragonWoke(e);
                Enter(e, w, r, 0, time);
                return;
            }
            r.Woke += dt;
            if (!r.Spoke && r.Woke >= def.OpeningMs)
            {
                r.Spoke = true;
                if (!def.Wyvern) w.Opening(e, def.Kind);
            }
            if (e.HP <= Math.Max(1, e.MaxHP * def.DeathBelow))
            {
                r.Dying = 0;
                host.StateStorage[PhaseKey] = "dying";
                if (r.Phase >= 0) foreach (var win in def.Phases[r.Phase].Windows) e.ForceConditionEffect(win.Effect, false);
                if (def.Wyvern)
                {
                    w.Say(host, w.NameOf(host), def.DeathLine);
                    w.WyvernDying(e);
                }
                else
                {
                    w.DeathLine(e, def.Kind);
                    host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                    host.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                    host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                    e.HP = (int)Math.Round(e.MaxHP * def.DeathHp);
                    host.UpdateCount++;
                }
                Unvanish(host, r);
                Unstyle(e, r, time);
                if (def.Wyvern) w.ToAltar(e);
                return;
            }
            var phase = def.Phases[r.Phase];
            r.Clock += dt;
            if (r.Phase + 1 < def.Phases.Count)
            {
                var next = def.Phases[r.Phase + 1];
                bool cleared = next.StartOnClear && r.Clock >= next.ClearFromMs && next.ClearOf.All(n => w.Count(n) == 0);
                if (!cleared) r.ClearedAt = -1;
                else if (r.ClearedAt < 0) r.ClearedAt = r.Clock;
                bool go = next.StartBelow >= 0 && e.HP <= e.MaxHP * next.StartBelow
                          || next.StartAfterMs >= 0 && r.Clock >= next.StartAfterMs
                          || cleared && r.Clock - r.ClearedAt >= next.ClearDelayMs;
                if (go)
                {
                    Enter(e, w, r, r.Phase + 1, time);
                    return;
                }
            }
            Step(e, w, r, phase, time);
        }

        private static void Timed(Entity host, ConditionEffectIndex effect, int ms)
        {
            if (ms <= 0) return;
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        private void Enter(Enemy e, LairOfDraconis w, Run r, int index, RealmTime time)
        {
            var phase = def.Phases[index];
            if (r.Phase >= 0)
            {
                var old = def.Phases[r.Phase];
                if (old.Invincible) e.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                if (old.Invulnerable) e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                foreach (var win in old.Windows) e.ForceConditionEffect(win.Effect, false);
            }
            r.Phase = index;
            e.StateStorage[PhaseKey] = phase.Name ?? "p" + index;
            r.Clock = 0;
            r.ClearedAt = -1;
            r.Said = false;
            r.Slots.Clear();
            r.MoveStep = null;
            Unvanish(e, r);
            Unstyle(e, r, time);
            if (phase.SetHp >= 0)
            {
                e.HP = (int)Math.Round(e.MaxHP * phase.SetHp);
                e.UpdateCount++;
            }
            if (phase.Invincible) e.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            if (phase.Invulnerable) e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            Timed(e, ConditionEffectIndex.Invulnerable, phase.InvulnerableMs);
            Timed(e, ConditionEffectIndex.Invincible, phase.InvincibleMs);
            if (phase.RemoveOnEntry != null)
            {
                if (phase.RemoveAfterMs <= 0) w.RemoveAll(phase.RemoveOnEntry);
                else w.Later(phase.RemoveAfterMs, () => w.RemoveAll(phase.RemoveOnEntry));
            }
            if (phase.OnEntry != null) phase.OnEntry(e, w);
        }

        private static bool In(int fromMs, int toMs, int cycleMs, double clock, out double local)
        {
            local = cycleMs > 0 ? clock % cycleMs : clock;
            return local >= fromMs && local < toMs;
        }

        private void Step(Enemy e, LairOfDraconis w, Run r, LodPhase phase, RealmTime time)
        {
            double local;
            if (phase.Say != null && !r.Said && r.Clock >= phase.SayMs)
            {
                r.Said = true;
                w.Say(e, w.NameOf(e), phase.Say);
            }
            foreach (var win in phase.Windows)
                e.ForceConditionEffect(win.Effect, In(win.FromMs, win.ToMs, win.CycleMs, r.Clock, out local));
            LodMoveStep move = null;
            foreach (var m in phase.Moves)
                if (In(m.FromMs, m.ToMs, m.CycleMs, r.Clock, out local)) { move = m; break; }
            Move(e, w, r, move, time);
            foreach (var st in phase.Styles)
            {
                long cycle = st.CycleMs > 0 ? (long)(r.Clock / st.CycleMs) : 0;
                double at = st.CycleMs > 0 ? r.Clock % st.CycleMs : r.Clock;
                long done;
                if (at < st.AtMs || r.Slots.TryGetValue(st, out done) && done == cycle) continue;
                r.Slots[st] = cycle;
                r.Styled = true;
                if (st.Style != null) e.SetPresentationStyle(st.Style, time);
                if (st.Size >= 0 && e.Size != st.Size)
                {
                    e.Size = st.Size;
                    e.UpdateCount++;
                }
            }
            foreach (var s in phase.Spawns)
            {
                if (s.If != null && !s.If(w)) continue;
                if (!In(s.FromMs, s.ToMs, s.CycleMs, r.Clock, out local)) continue;
                long slot = s.PeriodMs > 0 ? (long)((local - s.FromMs) / s.PeriodMs) : 0;
                if (s.CycleMs > 0) slot += (long)(r.Clock / s.CycleMs) * 100000;
                long last;
                if (r.Slots.TryGetValue(s, out last) && last == slot) continue;
                r.Slots[s] = slot;
                for (int i = 0; i < s.Count; i++)
                {
                    float x = e.X, y = e.Y;
                    float cx = def.Wyvern ? LairOfDraconis.AltarX : LairOfDraconis.DragonOf(def.Kind).RoomX;
                    float cy = def.Wyvern ? LairOfDraconis.AltarY : LairOfDraconis.DragonOf(def.Kind).RoomY;
                    if (s.At != null && s.At.Length >= 2 * (i + 1))
                    {
                        x = cx + s.At[2 * i];
                        y = cy + s.At[2 * i + 1];
                    }
                    string name = s.Name;
                    if (s.LandMs > 0) w.Later(s.LandMs, () => w.Add(name, x, y));
                    else w.Add(name, x, y);
                }
            }
            if (r.Vanished) return;
            foreach (var v in phase.Volleys)
                Volley(e, w, r, v, r.Clock, time, def.Reach);
        }

        internal static void Volley(Entity host, LairOfDraconis w, Run r, LodVolley v, double clock, RealmTime time, double reach = 0)
        {
            if (v.If != null && !v.If(w)) return;
            double local;
            if (!In(v.FromMs, v.ToMs, v.CycleMs, clock, out local)) return;
            long slot = (long)((local - v.FromMs) / Math.Max(1, v.PeriodMs));
            if (v.CycleMs > 0) slot += (long)(clock / v.CycleMs) * 100000;
            long last;
            if (r.Slots.TryGetValue(v, out last) && last == slot) return;
            r.Slots[v] = slot;
            var p = host.GetNearestEntity(Math.Max(v.Range, reach), null) as Player;
            if (p == null) return;
            double angle;
            int turn;
            switch (v.Aim)
            {
                case LodAim.Fixed: angle = v.Angle; break;
                case LodAim.Turn:
                    r.Turns.TryGetValue(v, out turn);
                    angle = v.Angle + v.Turn * turn;
                    r.Turns[v] = turn + 1;
                    break;
                case LodAim.Heading: angle = r.Heading + v.Angle; break;
                case LodAim.Random: angle = v.Angle + v.Turn * Random.Next(Math.Max(1, (int)Math.Round(360 / Math.Max(1, v.Turn)))); break;
                default: angle = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + v.Angle; break;
            }
            LibraryShots.Fire(host, v.Id, host.X, host.Y, angle, time, v.Count, v.Gap, v.Aim == LodAim.Turn);
            if (v.Also != null)
                foreach (var o in v.Also)
                    LibraryShots.Fire(host, v.Id, host.X, host.Y, angle + o, time, v.Count, v.Gap, v.Aim == LodAim.Turn);
        }

        private static void Unvanish(Entity host, Run r)
        {
            if (!r.Vanished) return;
            r.Vanished = false;
            host.Size = 180;
            host.UpdateCount++;
        }

        private static void Unstyle(Enemy e, Run r, RealmTime time)
        {
            if (!r.Styled) return;
            r.Styled = false;
            e.SetPresentationStyle("", time);
            if (e.Size != 180)
            {
                e.Size = 180;
                e.UpdateCount++;
            }
        }

        private void Move(Enemy e, LairOfDraconis w, Run r, LodMoveStep m, RealmTime time)
        {
            if (!ReferenceEquals(r.MoveStep, m))
            {
                r.MoveStep = m;
                r.OrbitAngle = double.NaN;
                var near = e.GetNearestEntity(RoomReach, null) as Player;
                r.AimX = near != null ? near.X : e.X;
                r.AimY = near != null ? near.Y : e.Y;
                double dash = near != null ? Math.Atan2(near.Y - e.Y, near.X - e.X) : r.Heading * Math.PI / 180;
                r.DashX = Math.Cos(dash);
                r.DashY = Math.Sin(dash);
                if (m != null && m.Vanish && !r.Vanished)
                {
                    r.Vanished = true;
                    e.Size = 0;
                    e.UpdateCount++;
                }
                else if ((m == null || !m.Vanish) && r.Vanished) Unvanish(e, r);
            }
            if (m == null || m.Move == LodMove.Stay || e.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            float roomX = def.Wyvern ? LairOfDraconis.AltarX : LairOfDraconis.DragonOf(def.Kind).RoomX;
            float roomY = def.Wyvern ? LairOfDraconis.AltarY : LairOfDraconis.DragonOf(def.Kind).RoomY;
            double step = Math.Abs(m.Speed) * time.thisTickTimes / 1000.0;
            var p = e.GetNearestEntity(RoomReach, null) as Player;
            switch (m.Move)
            {
                case LodMove.Home: Toward(e, roomX, roomY, step); break;
                case LodMove.Charge: Toward(e, r.AimX, r.AimY, step); break;
                case LodMove.Dash:
                {
                    double x = e.X + r.DashX * step, y = e.Y + r.DashY * step;
                    if (m.Radius > 0)
                    {
                        x = Math.Max(roomX - m.Radius, Math.Min(roomX + m.Radius, x));
                        y = Math.Max(roomY - m.Radius, Math.Min(roomY + m.Radius, y));
                    }
                    e.Move((float)x, (float)y);
                    e.UpdateCount++;
                    break;
                }
                case LodMove.Follow: if (p != null) Toward(e, p.X, p.Y, step); break;
                case LodMove.Circle:
                {
                    if (double.IsNaN(r.OrbitAngle)) r.OrbitAngle = Math.Atan2(e.Y - roomY, e.X - roomX);
                    r.OrbitAngle += Math.Sign(m.Speed) * step / Math.Max(0.5, m.Radius);
                    Toward(e, roomX + (float)(Math.Cos(r.OrbitAngle) * m.Radius), roomY + (float)(Math.Sin(r.OrbitAngle) * m.Radius),
                        Math.Max(step * 2, 0.5));
                    break;
                }
                case LodMove.CirclePlayer:
                {
                    if (p == null) break;
                    if (double.IsNaN(r.OrbitAngle)) r.OrbitAngle = Math.Atan2(e.Y - p.Y, e.X - p.X);
                    r.OrbitAngle += m.Speed * Math.PI / 180 * time.thisTickTimes / 1000.0;
                    e.Move(p.X + (float)(Math.Cos(r.OrbitAngle) * m.Radius), p.Y + (float)(Math.Sin(r.OrbitAngle) * m.Radius));
                    e.UpdateCount++;
                    break;
                }
            }
        }

        internal static void Toward(Entity e, float x, float y, double step)
        {
            double dx = x - e.X, dy = y - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01) return;
            double k = Math.Min(1, step / len);
            e.Move(e.X + (float)(dx * k), e.Y + (float)(dy * k));
            e.UpdateCount++;
        }
    }

    internal class LodShots : Behavior
    {
        private readonly LodVolley[] volleys;

        public LodShots(params LodVolley[] volleys)
        {
            this.volleys = volleys;
        }

        private sealed class Clock { public double Ms; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var c = state as Clock ?? new Clock();
            state = c;
            double dx = host.X - c.Run.LastX, dy = host.Y - c.Run.LastY;
            if (dx * dx + dy * dy > 0.0001) c.Run.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
            c.Run.LastX = host.X;
            c.Run.LastY = host.Y;
            c.Ms += time.thisTickTimes;
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            foreach (var v in volleys) LodFight.Volley(host, w, c.Run, v, c.Ms, time);
        }
    }

    internal class LodStatue : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            e.HpFloor = 1;
            if (e.HP <= 1) w.StatueBroken(e);
        }
    }

    internal class LodOrder : ConditionalBehavior
    {
        private readonly Func<LairOfDraconis, bool> test;

        public LodOrder(Func<LairOfDraconis, bool> test)
        {
            this.test = test;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            Result = w != null && test(w);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
