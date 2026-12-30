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
        private readonly Dictionary<int, Device> panels = new Dictionary<int, Device>();
        private string steps;
        private readonly Dictionary<string, int> stepsDone = new Dictionary<string, int>();

        private void TellPanels(Player p)
        {
            if (panels.Count == 0 || p.Owner != this) return;
            var told = GuestOf(p).Panels;
            foreach (var d in panels)
            {
                float range = PluginPanelRules.TellRange, dx = p.X - d.Value.Def.At.X, dy = p.Y - d.Value.Def.At.Y;
                if (dx * dx + dy * dy > range * range || Hidden != null && Hidden.At(d.Value.Def.At.X, d.Value.Def.At.Y)) { told.Remove(d.Key); continue; }
                var bytes = PanelFor(p, d.Key, d.Value).ToBytes();
                byte[] last;
                if (told.TryGetValue(d.Key, out last) && last.SequenceEqual(bytes)) continue;
                told[d.Key] = bytes;
                p.Client.SendPacket(new PluginPanelPacket(bytes));
            }
        }

        private PluginPanelMessage PanelFor(Player p, int id, Device d)
        {
            var portal = GetEntity(id) as Portal;
            bool usable = portal != null && portal.Usable;
            return new PluginPanelMessage
            {
                Kind = PluginPanelKind.Device, Device = id, Title = Filled(d.Def.Panel.Title, p, p), Text = Filled(d.Def.Panel.Text, p, p),
                Buttons = d.Def.Panel.Buttons.Select(b => new PluginButton { Label = Filled(b.Label, p, p), Open = usable && b.If.All(c => Holds(c, p)) }).ToArray()
            };
        }

        internal bool Press(Player player, int id, int button, int answered, System.Func<Entity, bool> inReach)
        {
            Device d;
            if (!panels.TryGetValue(id, out d) || button >= d.Def.Panel.Buttons.Count) return false;
            var pressed = d.Def.Panel.Buttons[button];
            if (!Takes(player, GetEntity(id), d, pressed.If, answered, inReach)) return true;
            if (d.Def.Note != null) SendNote(player, d.Def.Note, id, player);
            Input(PluginEvent.Pressed, d.Name + "|" + pressed.Name, player);
            return true;
        }

        private void SetSteps(string name, int done)
        {
            int count = def.Steps[name].Count;
            int was;
            stepsDone.TryGetValue(name, out was);
            stepsDone[name] = done = done < 0 ? System.Math.Min(was + 1, count) : done;
            steps = name;
            TellSteps(Arrivals());
            if (done == count) steps = null;
        }

        private void HideSteps(string name)
        {
            if (steps != name) return;
            steps = null;
            foreach (var p in Arrivals().Where(p => GuestOf(p).StepsOf == null)) StepsGone(p);
        }

        private void TellSteps(IEnumerable<Player> to)
        {
            if (steps == null) return;
            foreach (var p in to.Where(p => GuestOf(p).StepsOf == null)) SendSteps(p, steps, stepsDone[steps]);
        }

        private void SendSteps(Player p, string name, int done)
        {
            var s = def.Steps[name];
            p.Client.SendPacket(new PluginPanelPacket(new PluginPanelMessage
            {
                Kind = PluginPanelKind.Steps, Title = s.Title, Count = s.Count, Done = done, Text = s.Names == null || done >= s.Count ? "" : s.Names[done]
            }.ToBytes()));
        }

        private static void StepsGone(Player p) { p.Client.SendPacket(new PluginPanelPacket(new PluginPanelMessage { Kind = PluginPanelKind.StepsGone }.ToBytes())); }

        private List<Player> Arrivals() { return Players.Values.Where(p => p.Owner == this && GuestOf(p).PlayerId == p.Id).ToList(); }

        private void SendNote(Player to, string name, int device, Player by)
        {
            var n = def.Notes[name];
            to.Client.SendPacket(new PluginPanelPacket(new PluginPanelMessage { Kind = n.Picture == null ? PluginPanelKind.Note : PluginPanelKind.PictureNote, Picture = n.Picture, Device = device, Title = Filled(n.Title, to, by), Text = Filled(n.Text, to, by) }.ToBytes()));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
