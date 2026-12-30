using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.logic.plugins
{
    partial class PluginFight
    {
        private const int MaxMarks = 1000;
        private static readonly double[] NoAim = { 0 };

        private readonly List<KeyValuePair<string, int>> marked = new List<KeyValuePair<string, int>>();
        private readonly HashSet<string> unused = new HashSet<string>();
        private readonly Dictionary<string, int> kills = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SavedAims> saved = new Dictionary<string, SavedAims>();
        private bool shielded, trailing;
        private readonly PluginArea area;
        private readonly HashSet<int> took = new HashSet<int>();
        private readonly Dictionary<int, int> left = new Dictionary<int, int>();
        private BossDef.Phase paused;
        private int begun, scaledFor;

        internal bool Running { get { return phase != null && !over; } }

        private void Mark(BossDef.Step s)
        {
            if (phase == null || !s.Has("marks")) return;
            string name = s.Text("marks");
            unused.Add(name);
            if (marked.Count(m => m.Key == name) < MaxMarks) marked.Add(new KeyValuePair<string, int>(name, phaseMs));
        }

        private bool MarksCame(string name, BossDef.Test t)
        {
            var last = marked.Where(m => m.Key == name).Skip(t.Times - 1).Take(1).ToList();
            return last.Count > 0 && phaseMs - last[0].Value >= t.After;
        }

        private bool OrderCame(BossDef.Test t)
        {
            int next = 0;
            foreach (var m in marked)
                if (m.Key == t.Order[next] && ++next == t.Order.Length) return phaseMs - m.Value >= t.After;
            return false;
        }

        private int KillsOf(string name) { int n; return kills.TryGetValue(name, out n) ? n : 0; }
        private void Count(string name) { kills[name] = KillsOf(name) + 1; }

        private void Shield()
        {
            bool at = phase.Shield && host.HP <= host.HpFloor;
            if (at == shielded) return;
            shielded = at;
            if (at || !worn.Contains(ConditionEffectIndex.Invulnerable)) host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, at);
        }

        private void CleanSecond()
        {
            marked.Clear();
            unused.Clear();
            kills.Clear();
            saved.Clear();
            if (trailing) world.PluginEffects.Cancel(host, "*");
            trailing = false;
            if (shielded) host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            shielded = false;
        }

        private bool SomeoneNear()
        {
            return area == null ? host.GetNearestEntity(def.WakeAt, null) != null : InRoom().Any(p => Seen(p) && host.Dist(p) <= def.WakeAt);
        }

        private void CountPlayers()
        {
            if (def.Area != null) foreach (var p in InRoom()) took.Add(p.AccountId);
            ScaleHealth();
            if (!def.Pause) return;
            host.DamageCounter.Bank(left);
            if (left.Count == 0) return;
            int damage;
            foreach (var p in InRoom()) if (left.Remove(p.AccountId, out damage)) host.DamageCounter.GiveBack(p, damage);
        }

        private void ScaleHealth()
        {
            if (def.HpPerPlayer == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = InRoom().Count();
            if (players == 0 || players == scaledFor) return;
            scaledFor = players;
            HeroicHealthScale.Scale(host, def.HpPerPlayer.Value, players);
            if (phase != null) HoldHp();
        }

        private void Forget()
        {
            took.Clear();
            left.Clear();
        }

        internal void Won()
        {
            SettleCredit();
            if (def.Area == null) return;
            foreach (var p in InRoom()) took.Add(p.AccountId);
            host.DamageCounter.Keep(took.Contains);
        }

        private void Pause(RealmTime time)
        {
            var was = phase;
            SettleCredit();
            End(time);
            TakeBack(b => b.Begun == begun);
            CancelShots(o => Of(o, host));
            CancelThrown(host);
            paused = was;
            host.HpFloor = Math.Max(1, host.HP);
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
        }

        private void Unpause()
        {
            if (paused == null) return;
            paused = null;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
        }

        private void Resume(RealmTime time)
        {
            var next = paused;
            Unpause();
            emptyMs = 0;
            Begin(next, time, true);
        }

        private int Index(BossDef.Step off, PluginSum.Values v) { return off.Has("index") ? off.Whole("index", v) : -1; }

        private void Capture(BossDef.Step s, PluginSum.Values v)
        {
            var spots = Spots(s.At("at"), v).ToList();
            Position? frame = null;
            if (s.On("frame"))
            {
                var origin = s.Has("from") ? Spots(s.At("from"), v).Take(1).ToList() : new List<Position> { Fx.Spot(host.X, host.Y) };
                if (origin.Count == 0) spots.Clear();
                else frame = origin[0];
            }
            saved[s.Text("name")] = new SavedAims(spots, s.Int("most"), s.Num("apart", v), host, s.Flag("bearings"), frame);
        }

        private IEnumerable<Position> SavedSpots(BossDef.Spot at, PluginSum.Values v)
        {
            SavedAims aims;
            if (!saved.TryGetValue(at.Saved, out aims)) return new Position[0];
            return aims.Spots(host, Index(at.Off, v), at.Off.Num("angle", v), at.Off.Num("distance", v), at.Off.Or("forward", v), at.Off.Or("side", v));
        }

        internal List<Position> Saved(string name, double forward, double side)
        {
            SavedAims aims;
            return saved.TryGetValue(name, out aims) ? aims.Spots(host, -1, 0, 0, forward, side).ToList() : new List<Position>();
        }

        private IEnumerable<double> Aims(BossDef.Step s, Position from, PluginSum.Values v)
        {
            SavedAims aims;
            var at = s.At("aim");
            return saved.TryGetValue(at.Saved, out aims) ? aims.Angles(from, Index(at.Off, v)) : new double[0];
        }

        private bool Hurt(BossDef.Step s, PluginSum.Values v)
        {
            string name = s.Text("target");
            var target = world.Enemies.Values.Where(e => e != host && !e.isDead && string.Equals(e.ObjectDesc.ObjectId, name, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => host.Dist(e)).FirstOrDefault();
            return PluginLink.Hurt(host, target, s.Num("share", v), s.Plain("floor"), s.Plain("most"), s.Has("absorbed") ? s.Plain("absorbed") : (double?)null);
        }

        private IEnumerable<int> Dash(BossDef.Step s, PluginSum.Values v)
        {
            var to = Spots(s.At("to"), v).Take(1).ToList();
            double speed = s.Num("speed", v);
            if (to.Count == 0) { yield return 0; yield break; }
            var dash = new WallDash(host, to[0], s.Num("past", v));
            Action<Position> passed = at =>
            {
                if (s.Effect != null && world.PluginEffects.Show(s.Effect, EffectPlace.At(at.X, at.Y), owner: host, room: 0) != 0) trailing = true;
            };
            moving++;
            for (bool there = false; !there;)
            {
                if (!host.HasConditionEffect(ConditionEffects.Paralyzed)) there = dash.Go(host, speed * script.Time.thisTickTimes / 1000.0, passed);
                yield return 0;
            }
            moving--;
            if (dash.Moved) Mark(s);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
