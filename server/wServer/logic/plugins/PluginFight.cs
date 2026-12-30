using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using log4net;
using wServer.logic.behaviors;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.logic.plugins
{
    internal sealed partial class PluginFight
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginFight));

        private sealed class Brought { public Enemy Enemy; public DamageCounter Hits; public bool Credit, WithPhase; public int Begun; }

        private readonly BossDef def;
        private readonly Enemy host;
        private readonly World world;
        private readonly BossScript script;
        private readonly float homeX, homeY;

        private BossDef.Phase phase;
        private BossScript.Routine main;
        private int phaseMs, emptyMs, hitsAsleep, moving, beside;
        private bool over;
        private readonly List<Brought> brought = new List<Brought>();
        private readonly List<int> warnings = new List<int>();
        private readonly List<WorldTimer> blasts = new List<WorldTimer>();
        private readonly HashSet<ConditionEffectIndex> worn = new HashSet<ConditionEffectIndex>();
        private int look;
        private long tintEnds;
        private bool saidTooMany;

        internal string BossName { get { return def.Name; } }

        internal PluginFight(BossDef def, Enemy host)
        {
            this.def = def;
            this.host = host;
            world = host.Owner;
            script = new BossScript(host);
            homeX = host.X;
            homeY = host.Y;
            hitsAsleep = host.HitsTaken;
            area = def.Area == null ? null : Rules?.FightArea(def.Area);
        }

        private PluginWorld Rules { get { return world as PluginWorld; } }

        internal void Tick(RealmTime time)
        {
            if (over) return;
            if (paused != null)
            {
                if (InRoom().Any()) Resume(time);
                return;
            }
            if (phase == null)
            {
                ScaleHealth();
                if (host.HitsTaken == hitsAsleep && !SomeoneNear()) return;
                emptyMs = 0;
                if (!world.Fights.Contains(this)) world.Fights.Add(this);
                Begin(def.Phases[0], time);
                return;
            }
            phaseMs += time.thisTickTimes;
            SettleCredit();
            if (Ended())
            {
                string next = phase.Next[Behavior.Random.Next(phase.Next.Length)];
                Rules?.Tell(PluginEvent.PhaseEnded, def.Name + "|" + phase.Name);
                End(time);
                Begin(def.Phases.First(p => p.Name == next), time);
                return;
            }
            HoldHp();
            Shield();
            script.Tick(time);
            if (phase != null && moving == 0) phase.Walk?.Tick(host, time);
        }

        private void HoldHp() { host.HpFloor = phase.HoldHpAt == null ? 0 : Math.Max(1, (int)(phase.HoldHpAt.Value * host.MaxHP)); }

        private bool Ended()
        {
            return phase.Next != null && phase.Until.All(Holds);
        }

        private bool Holds(BossDef.Test p)
        {
            return p.HpBelow != null && Foe.Share(host) <= p.HpBelow || p.Ms != null && phaseMs >= p.Ms || p.Done && main.Done && beside == 0
                || p.Gone != null && Living(p.Gone) == 0 || p.Var != null && Rules?.Var(p.Var) is int n && p.Compare.Holds(n)
                || p.Marked != null && MarksCame(p.Marked, p) || p.Order != null && OrderCame(p) || p.Killed != null && KillsOf(p.Killed) >= p.Kills;
        }

        private void Begin(BossDef.Phase next, RealmTime time, bool again = false)
        {
            phase = next;
            begun++;
            phaseMs = moving = beside = 0;
            HoldHp();
            phase.Walk?.OnStateEntry(host, time);
            if (!again) Rules?.Tell(PluginEvent.Phase, def.Name + "|" + phase.Name);
            main = script.Run(Run(phase.Run, 0));
            var now = time;
            now.thisTickTimes = 0;
            script.Tick(now);
        }

        private void End(RealmTime time)
        {
            script.StopAll();
            phase.Walk?.OnStateExit(host, time);
            Clean();
            TakeBack(b => b.WithPhase);
            CancelShots(o => o == host);
            phase = null;
        }

        private void Clean()
        {
            if (warnings.Count > 0) world.PluginEffects.Cancel(host, "*");
            warnings.Clear();
            foreach (var b in blasts) b.Cancel();
            blasts.Clear();
            CleanSecond();
            foreach (var c in worn) host.ForceConditionEffect(c, false);
            worn.Clear();
            if (tintEnds > script.Time.tickTimes) script.Tint(0, 0, 0);
            tintEnds = 0;
            if (look != 0) SetLook(0);
        }

        private void SetLook(int index)
        {
            look = index;
            if (host.AltTextureIndex == index) return;
            host.AltTextureIndex = index;
            host.UpdateCount++;
        }

        internal void Watch(RealmTime time)
        {
            if (over || phase == null) return;
            CountPlayers();
            if (InRoom().Any()) { emptyMs = 0; return; }
            emptyMs += time.thisTickTimes;
            if (emptyMs < def.WipeMs) return;
            if (def.Pause) { Pause(time); return; }
            End(time);
            TakeBackAll();
            world.Fights.Remove(this);
            host.HpFloor = 0;
            host.HP = host.MaxHP;
            Forget();
            host.SetDamageCounter(host.DamageCounter.Afresh(), host);
            host.Move(homeX, homeY);
            host.UpdateCount++;
            hitsAsleep = host.HitsTaken;
            Rules?.Tell(PluginEvent.FightLost, def.Name);
        }

        internal void Left()
        {
            if (over) return;
            over = true;
            host.Fight = null;
            script.StopAll();
            Clean();
            TakeBackAll();
            world.Fights.Remove(this);
        }

        private IEnumerable<Player> InRoom()
        {
            return world.Players.Values.Where(p => p.Owner == world && p.HP > 0 && (area != null ? area.Contains(p.X, p.Y) : MathsUtils.Dist(p.X, p.Y, homeX, homeY) <= def.Room));
        }

        private static bool Of(Entity e, Entity maker)
        {
            for (var m = e as Enemy; m != null; m = m.BroughtBy) if (m == maker) return true;
            return false;
        }

        private int Living(string name)
        {
            return world.Enemies.Values.Count(e => e != host && !e.isDead && e.ObjectDesc.ObjectId == name && Of(e, host));
        }

        private void TakeBackAll()
        {
            brought.Clear();
            foreach (var e in world.Enemies.Values.Where(e => e != host && Of(e, host)).ToList()) Foe.Leave(e);
            CancelShots(o => Of(o, host));
            CancelThrown(host);
        }

        private void TakeBack(Func<Brought, bool> which)
        {
            foreach (var b in brought.Where(which).ToList())
            {
                brought.Remove(b);
                foreach (var e in world.Enemies.Values.Where(e => Of(e, b.Enemy)).ToList()) Foe.Leave(e);
                CancelShots(o => Of(o, b.Enemy));
                CancelThrown(b.Enemy);
            }
        }

        private void CancelShots(Func<Entity, bool> whose)
        {
            var ended = world.Projectiles.Values.Where(s => s.ProjectileOwner != null && whose(s.ProjectileOwner.Self)).ToList();
            if (ended.Count == 0) return;
            foreach (var s in ended) s.Cancel();
            foreach (var some in ended.Chunk(ShotsEndedPacket.Most))
                world.BroadcastPacket(new ShotsEndedPacket(some.Select(s => new KeyValuePair<int, byte>(s.ProjectileOwner.Self.Id, s.ProjectileId)).ToArray()), null);
        }

        private void CancelThrown(Enemy by)
        {
            foreach (var t in world.Timers.Where(t => t.By != null && Of(t.By, by)))
            {
                t.Cancel();
                if (t.Shows != 0) world.PluginEffects.Cancel(t.Shows);
            }
        }

        internal void SettleCredit()
        {
            for (int i = brought.Count - 1; i >= 0; i--)
            {
                var b = brought[i];
                if (b.Enemy.Owner != null && !b.Enemy.isDead) continue;
                if (PluginLink.Killed(b.Enemy)) Count(b.Enemy.ObjectDesc.ObjectId);
                if (b.Credit && b.Enemy.isDead) host.DamageCounter.Absorb(b.Hits);
                brought.RemoveAt(i);
            }
        }

        internal string Describe()
        {
            int shots = world.Projectiles.Values.Count(s => s.ProjectileOwner != null && Of(s.ProjectileOwner.Self, host));
            int minions = world.Enemies.Values.Count(e => e != host && Of(e, host));
            int thrown = world.Timers.Count(t => !t.Cancelled && t.By != null && Of(t.By, host));
            return string.Format("{0}: {1}, {2} HP of {3}, {4} shots, {5} warnings, {6} routines, {7} minions, {8} thrown", def.Name,
                paused != null ? "paused in " + paused.Name : phase == null ? "asleep" : "phase " + phase.Name + " for " + phaseMs + " ms", host.HP, host.MaxHP, shots, warnings.Count, phase == null ? 0 : (main.Done ? 0 : 1) + beside, minions, thrown);
        }

        internal IEnumerable<string> PhaseNames { get { return def.Phases.Select(p => p.Name); } }

        internal bool Go(string name, RealmTime time)
        {
            var to = def.Phases.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (to == null || over) return false;
            if (phase != null) End(time);
            Unpause();
            emptyMs = 0;
            if (!world.Fights.Contains(this)) world.Fights.Add(this);
            Begin(to, time);
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
