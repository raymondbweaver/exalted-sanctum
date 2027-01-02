using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace wServer.realm.plugins
{
    internal static class PluginAdmin
    {
        internal static JToken Read(RealmManager manager)
        {
            var data = manager.GameData;
            var set = data.Plugins;
            var live = FolderWorlds.All(manager).Where(l => l.Plugin).Select(l => l.Map).ToList();
            var closed = PluginDungeons.Closed.ToList();
            return new JObject
            {
                ["hash"] = set.ContentHash, ["freeObjects"] = set.FreeObjects, ["freeGrounds"] = set.FreeGrounds,
                ["loaded"] = new JArray(set.Loaded.Select(l =>
                {
                    int cut = l.LastIndexOf(' ');
                    string id = l.Substring(0, cut), prefix = id + ":", client = ContentCatalog.Root + id + "/";
                    Func<string, bool> own = name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
                    var objects = data.IdToObjectType.Where(o => PluginIds.IsObject(o.Value) && own(o.Key)).ToList();
                    var sent = set.Client.Catalog.Files.Where(f => f.Path.StartsWith(client, StringComparison.Ordinal)).ToList();
                    return new JObject
                    {
                        ["id"] = id, ["version"] = l.Substring(cut + 1),
                        ["objects"] = objects.Count, ["items"] = objects.Count(o => data.Items.ContainsKey(o.Value)), ["grounds"] = data.IdToTileType.Count(g => PluginIds.IsGround(g.Value) && own(g.Key)),
                        ["enemies"] = set.Enemies.Count(e => own(e.Name)), ["bosses"] = set.Bosses.Count(e => own(e.Name)),
                        ["dungeons"] = live.Count(own), ["clientFiles"] = sent.Count, ["clientBytes"] = sent.Sum(f => f.Size),
                        ["closed"] = new JArray(closed.Where(c => own(c.Key)).Select(c => c.Key.Substring(prefix.Length) + ": " + c.Value))
                    };
                })),
                ["refused"] = new JArray(set.Refused.Select(r => new JObject { ["id"] = r.Key, ["why"] = r.Value })),
                ["disabled"] = new JArray(set.Disabled)
            };
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
