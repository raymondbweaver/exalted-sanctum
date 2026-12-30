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
        private readonly Dictionary<string, bool> looksShown = new Dictionary<string, bool>();
        private readonly HashSet<int> sawLooks = new HashSet<int>();

        private readonly HashSet<string> looksKept = new HashSet<string>();

        private void KeepLooks()
        {
            var kept = def.Looks.Where(l => InHidden(l.Value.Look)).Select(l => l.Key).ToList();
            if (looksKept.SetEquals(kept)) return;
            looksKept.Clear();
            looksKept.UnionWith(kept);
            foreach (var p in Players.Values) if (p.Owner == this && sawLooks.Contains(p.Id)) p.Client.SendPacket(new PluginLookPacket(AllLooks()));
        }

        private bool InHidden(PluginLook k)
        {
            if (Hidden == null) return false;
            for (int y = k.Y0; y <= k.Y1 && y < Map.Height; y++)
                for (int x = k.X0; x <= k.X1 && x < Map.Width; x++) if (!Hidden.At(x, y)) return false;
            return true;
        }

        private bool LookShown(string name)
        {
            bool shown;
            return looksShown.TryGetValue(name, out shown) ? shown : def.Looks[name].Look.Shown;
        }

        private void ShowLook(string name, bool show)
        {
            if (LookShown(name) == show) return;
            looksShown[name] = show;
            if (looksKept.Contains(name)) return;
            var packet = new PluginLookPacket(new PluginLookMessage { Kind = PluginLookMessage.Kinds.Change, World = Id, Id = def.Looks[name].Look.Id, Shown = show });
            foreach (var p in Players.Values) if (p.Owner == this && sawLooks.Contains(p.Id)) p.Client.SendPacket(packet);
        }

        private void TickLooks()
        {
            if (def.Looks.Count == 0) return;
            foreach (var p in Players.Values)
                if (p.Owner == this && sawLooks.Add(p.Id)) p.Client.SendPacket(new PluginLookPacket(AllLooks()));
        }

        private PluginLookMessage AllLooks()
        {
            var data = Manager.GameData;
            var all = def.Looks.Where(l => !looksKept.Contains(l.Key)).Select(l =>
            {
                var k = l.Value.Look.Copy();
                k.Shown = LookShown(l.Key);
                if (l.Value.Ground != null) k.Target = data.IdToTileType[l.Value.Ground];
                if (l.Value.Object != null) k.Target = data.IdToObjectType[l.Value.Object];
                return k;
            });
            return new PluginLookMessage { Kind = PluginLookMessage.Kinds.All, World = Id, Looks = all.ToList() };
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
