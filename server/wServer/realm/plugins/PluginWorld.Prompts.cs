using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private void DoControls(PluginAction a, Player player)
        {
            switch (a.Kind)
            {
                case PluginDo.Progress: Progress(a.Subject, player); break;
                case PluginDo.Release: ReleaseBoard(a.Subject); break;
                case PluginDo.Step: Step(a.Subject, a.N, player); break;
                case PluginDo.ResetTable: ResetTable(a.Subject); break;
                case PluginDo.PlayerTimer: foreach (var p in Known(a, player)) GuestOf(p).Timers[a.Subject] = clock + a.N; break;
                case PluginDo.StopPlayerTimer: foreach (var p in Known(a, player)) GuestOf(p).Timers.Remove(a.Subject); break;
                case PluginDo.Save: points[a.Subject] = new PluginSpot { X = (float)Math.Floor(player.X) + 0.5f, Y = (float)Math.Floor(player.Y) + 0.5f }; break;
                case PluginDo.Stamp: Stamp(a); break;
                case PluginDo.Carry: carrying.Add(a.Subject); break;
                case PluginDo.PutDown: carrying.Remove(a.Subject); break;
                case PluginDo.CancelStamp: foreach (var s in stamps.Where(s => s.Name == a.Subject).ToList()) TakeUp(s); break;
                case PluginDo.Prompt: foreach (var p in Known(a, player)) Prompt(p, a.Subject, player ?? p); break;
                case PluginDo.EndPrompt: foreach (var p in Known(a, player)) EndPrompt(p, a.Subject); break;
            }
        }

        private List<Player> Known(PluginAction a, Player player) { return Who(a, player).Where(p => GuestOf(p).PlayerId == p.Id).ToList(); }

        private void TickGuests()
        {
            foreach (var one in guests.Where(g => g.Value.Timers.Count > 0 || g.Value.Prompts.Count > 0).ToList())
            {
                var g = one.Value;
                var p = Players.Values.FirstOrDefault(x => x.AccountId == one.Key && x.Id == g.PlayerId && x.Owner == this);
                if (p == null)
                {
                    var lost = g.Timers.Keys.ToList();
                    g.Timers.Clear();
                    g.Prompts.Clear();
                    g.StepsOf = g.NoteOf = null;
                    foreach (var name in lost) Fire(PluginEvent.PlayerTimerLost, name, null);
                    continue;
                }
                foreach (var t in g.Timers.Where(t => t.Value <= clock).ToList())
                {
                    long now;
                    if (!g.Timers.TryGetValue(t.Key, out now) || now != t.Value) continue;
                    g.Timers.Remove(t.Key);
                    Fire(PluginEvent.PlayerTimer, t.Key, p);
                }
                foreach (var t in g.Prompts.Where(t => t.Value <= clock).ToList())
                {
                    long now;
                    if (!g.Prompts.TryGetValue(t.Key, out now) || now != t.Value) continue;
                    EndPrompt(p, t.Key);
                    Fire(PluginEvent.PromptEnded, t.Key, p);
                }
            }
        }

        private bool Prompted(Player p, string name)
        {
            long until;
            return GuestOf(p).Prompts.TryGetValue(name, out until) && clock < until;
        }

        private void Prompt(Player p, string name, Player by)
        {
            var d = def.Prompts[name];
            var g = GuestOf(p);
            g.Prompts[name] = clock + d.Ms;
            if (d.Say != null)
            {
                string text = Filled(d.Say, p, by);
                if (d.From == null) p.SendInfo(text); else p.SendEnemy(d.From, text);
            }
            else if (d.Note != null)
            {
                SendNote(p, d.Note, 0, by);
                g.NoteOf = name;
                g.NoteTitle = Filled(def.Notes[d.Note].Title, p, by);
            }
            else
            {
                g.StepsOf = name;
                SendSteps(p, d.Steps, d.Done);
            }
        }

        private void EndPrompt(Player p, string name)
        {
            var g = GuestOf(p);
            if (!g.Prompts.Remove(name)) return;
            if (g.NoteOf == name)
            {
                g.NoteOf = null;
                p.Client.SendPacket(new PluginPanelPacket(new PluginPanelMessage { Kind = PluginPanelKind.NoteGone, Title = g.NoteTitle }.ToBytes()));
            }
            if (g.StepsOf != name) return;
            g.StepsOf = null;
            if (steps != null) TellSteps(new[] { p }); else StepsGone(p);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
