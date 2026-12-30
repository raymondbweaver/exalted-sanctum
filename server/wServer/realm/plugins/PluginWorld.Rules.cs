using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        internal const int MaxDepth = 16, MaxActions = 256;
        private const int MaxEnemies = 1000, MaxValue = 1000000000;

        private int depth, actions;
        private bool halted;
        private string haltedBy;
        private int haltedAt;
        private readonly HashSet<PluginRule> done = new HashSet<PluginRule>();
        private readonly HashSet<string> said = new HashSet<string>();

        private void NewBudget()
        {
            if (actions > 0) PluginPeaks.Used(PluginPeaks.Actions, actions, MaxActions);
            depth = 0;
            actions = 0;
            halted = false;
        }

        private void Fire(PluginEvent what, string subject, Player player)
        {
            foreach (var r in def.Rules)
                if (r.When == what && r.Subject == subject) Run(r, player);
        }

        private void Run(PluginRule rule, Player player)
        {
            if (player != null && player.Owner != this) return;
            if (halted) { PluginPeaks.Dropped(haltedBy, haltedAt, "rule \"" + rule.Name + "\" did not run"); return; }
            if (rule.OncePerWorld && done.Contains(rule) || rule.OncePerPlayer && GuestOf(player).Done.Contains(rule)) return;
            if (!rule.If.All(c => Holds(c, player))) return;
            if (depth >= MaxDepth) { Halt(rule, PluginPeaks.Deep, MaxDepth, "rules set each other off more than " + MaxDepth + " deep"); return; }
            if (rule.OncePerWorld) done.Add(rule);
            if (rule.OncePerPlayer) GuestOf(player).Done.Add(rule);
            depth++;
            if (depth > 1) PluginPeaks.Used(PluginPeaks.Deep, depth, MaxDepth);
            try
            {
                foreach (var a in rule.Do)
                {
                    if (halted) return;
                    if (++actions > MaxActions) { Halt(rule, PluginPeaks.Actions, MaxActions, "more than " + MaxActions + " actions in a tick"); return; }
                    Do(a, player);
                }
            }
            finally { depth--; }
        }

        private void Halt(PluginRule rule, string limit, int most, string why)
        {
            halted = true;
            haltedBy = limit;
            haltedAt = most;
            PluginPeaks.Dropped(limit, most, "rule \"" + rule.Name + "\" was cut short");
            Complain("rule \"" + rule.Name + "\": " + why + "; no rule runs until the next tick");
        }

        private void Complain(string what)
        {
            if (said.Add(what)) log.WarnFormat("Plugin world {0} ({1}): {2}", def.Name, Id, what);
        }

        private bool Holds(PluginCondition c, Player player)
        {
            switch (c.Kind)
            {
                case PluginSubject.Var: return c.Compare.Holds(vars[c.Subject]);
                case PluginSubject.PlayerVar: return c.Compare.Holds(GuestOf(player).Vars[c.Subject]);
                case PluginSubject.Alive: return c.Compare.Holds(Enemies.Values.Count(e => !e.isDead && e.ObjectDesc != null && e.ObjectDesc.ObjectId == c.Subject));
                case PluginSubject.Prompt: return Prompted(player, c.Subject);
                case PluginSubject.Inside: return c.Compare.Holds(Within(c.Subject).Count);
                default: return tileStates[c.Subject] == c.State;
            }
        }

        private void Do(PluginAction a, Player player)
        {
            switch (a.Kind)
            {
                case PluginDo.Set: SetVar(a.Subject, a.N); break;
                case PluginDo.Add: SetVar(a.Subject, (long)vars[a.Subject] + a.N); break;
                case PluginDo.Random: SetVar(a.Subject, wServer.logic.Behavior.Random.Next(a.N, a.M + 1)); break;
                case PluginDo.SetPlayer: foreach (var p in Who(a, player)) SetPlayerVar(p, a.Subject, a.N); break;
                case PluginDo.AddPlayer: foreach (var p in Who(a, player)) SetPlayerVar(p, a.Subject, (long)GuestOf(p).Vars[a.Subject] + a.N); break;
                case PluginDo.Tiles: SetTiles(a.Subject, a.To, a.Occupied, a.Margin); break;
                case PluginDo.Say: Say(a, player); break;
                case PluginDo.Timer: timers[a.Subject] = clock + a.N; break;
                case PluginDo.StopTimer: timers.Remove(a.Subject); break;
                case PluginDo.Spawn: Spawn(a); break;
                case PluginDo.Remove: Remove(a.Subject); break;
                case PluginDo.Move: foreach (var p in Who(a, player)) MoveTo(p, a.At); break;
                case PluginDo.Device: SetUsable(a.Subject, a.Flag); break;
                case PluginDo.Finish: Finish(a.Subject); break;
                case PluginDo.Credit: foreach (var p in Who(a, player)) Credit(a.Subject, p, a.Share); break;
                case PluginDo.Effect: ShowEffect(a, player); break;
                case PluginDo.CancelEffect: PluginEffects.Cancel(null, a.Subject); break;
                case PluginDo.Hide: SetHidden(a.Subject, true); break;
                case PluginDo.Show: SetHidden(a.Subject, false); break;
                case PluginDo.Look: ShowLook(a.Subject, a.Flag); break;
                case PluginDo.Beneath: ChangeBeneath(a); break;
                case PluginDo.Trail: foreach (var p in Who(a, player)) SetTrail(p, a.Subject, a.Flag); break;
                case PluginDo.Music: SetMusicIn(a); break;
                case PluginDo.Steps: SetSteps(a.Subject, a.N); break;
                case PluginDo.HideSteps: HideSteps(a.Subject); break;
                case PluginDo.Note: foreach (var p in Who(a, player)) SendNote(p, a.Subject, 0, player ?? p); break;
                default: DoControls(a, player); break;
            }
        }

        private List<Player> Who(PluginAction a, Player player)
        {
            if (a.Who == PluginWho.Player) return player != null && player.Owner == this ? new List<Player> { player } : new List<Player>();
            return a.Who == PluginWho.Area ? Within(a.To) : Players.Values.Where(p => p.Owner == this).ToList();
        }

        private static int Bounded(long n) { return (int)Math.Max(-MaxValue, Math.Min(MaxValue, n)); }

        private void SetVar(string name, long to)
        {
            int was = vars[name], now = Bounded(to);
            vars[name] = now;
            Changed(PluginEvent.Var, name, was, now, null);
        }

        private void SetPlayerVar(Player p, string name, long to)
        {
            var mine = GuestOf(p).Vars;
            int was = mine[name], now = Bounded(to);
            mine[name] = now;
            Changed(PluginEvent.PlayerVar, name, was, now, p);
        }

        private void Changed(PluginEvent what, string name, int was, int now, Player p)
        {
            if (was == now) return;
            foreach (var r in def.Rules)
                if (r.When == what && r.Subject == name && r.Compare.Holds(now) && !r.Compare.Holds(was)) Run(r, p);
        }

        private void Say(PluginAction a, Player player)
        {
            foreach (var p in Who(a, player))
            {
                string text = Filled(a.Text, p, player ?? p);
                if (a.From == null) p.SendInfo(text); else p.SendEnemy(a.From, text);
            }
        }

        private string Filled(string text, Player reader, Player by)
        {
            if (text.IndexOf('{') < 0) return text;
            foreach (var v in vars) text = text.Replace("{" + v.Key + "}", v.Value.ToString());
            foreach (var v in GuestOf(reader).Vars) text = text.Replace("{" + v.Key + "}", v.Value.ToString());
            return text.Replace("{player}", by.Name);
        }

        private void Spawn(PluginAction a)
        {
            for (int i = 0; i < a.N; i++)
            {
                PluginPeaks.Used(PluginPeaks.Enemies, Enemies.Count + 1, MaxEnemies);
                if (Enemies.Count >= MaxEnemies) { PluginPeaks.Dropped(PluginPeaks.Enemies, MaxEnemies, "rule action spawn \"" + a.Subject + "\""); Complain("no more \"" + a.Subject + "\" is made: " + MaxEnemies + " enemies are here"); return; }
                var e = Entity.Resolve(Manager, a.Subject);
                e.Move(a.At.X, a.At.Y);
                EnterWorld(e);
            }
        }

        private void Credit(string name, Player p, float share)
        {
            foreach (var e in Enemies.Values.Where(e => !e.isDead && e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList())
                e.DamageCounter.BledBy(p, (int)Math.Ceiling(share * e.MaxHP));
        }

        private void Remove(string name)
        {
            ushort type = Manager.GameData.IdToObjectType[name];
            foreach (var e in Enemies.Values.Where(e => e.ObjectType == type).ToList()) LeaveWorld(e);
            foreach (var e in StaticObjects.Values.Where(e => e.ObjectType == type && !devices.ContainsKey(e.Id)).ToList()) LeaveWorld(e);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
