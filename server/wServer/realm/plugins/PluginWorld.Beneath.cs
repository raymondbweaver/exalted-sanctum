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

        private Dictionary<string, PluginBeneathLayer> beneath;
        private readonly Dictionary<string, long> beneathSince = new Dictionary<string, long>();
        private readonly Dictionary<string, long> beneathShown = new Dictionary<string, long>();
        private readonly HashSet<string> beneathChanged = new HashSet<string>(), beneathTold = new HashSet<string>();
        private readonly HashSet<int> sawBeneath = new HashSet<int>();

        private Dictionary<string, PluginBeneathLayer> Layers
        {
            get
            {
                if (beneath != null) return beneath;
                beneath = def.Beneath.ToDictionary(b => b.Key, b =>
                {
                    var k = b.Value.Layer.Copy();
                    k.Grounds = GroundTypes(b.Value.Grounds);
                    return k;
                });
                foreach (var name in beneath.Keys) beneathSince[name] = beneathShown[name] = clock;
                return beneath;
            }
        }

        private int[] GroundTypes(List<string> names) { return names.Select(g => (int)Manager.GameData.IdToTileType[g]).ToArray(); }

        private void ChangeBeneath(PluginAction a)
        {
            var k = Layers[a.Subject];
            if (a.Shows == true && !k.Shown) beneathShown[a.Subject] = clock;
            if (a.Shows != null) k.Shown = a.Shows.Value;
            if (a.Path != null) { k.Path = a.Path; k.Speed = a.Speed; k.Loop = a.Loop; beneathSince[a.Subject] = clock; }
            if (a.Point != null) { k.HasPoint = true; k.Point = a.Point.Value; }
            beneathChanged.Add(a.Subject);
        }

        private bool Told(PluginBeneathLayer k)
        {
            return Hidden == null || !(k.Path.Any(p => Hidden.At(p.X, p.Y)) || k.HasPoint && Hidden.At(k.Point.X, k.Point.Y));
        }

        private PluginBeneathPacket BeneathPacket(IEnumerable<string> names, bool all)
        {
            return new PluginBeneathPacket(new PluginBeneathMessage { All = all, World = Id, Layers = names.Select(n =>
            {
                var k = Layers[n].Copy();
                k.AgeMs = (int)System.Math.Min(int.MaxValue, clock - beneathSince[n]);
                k.ShownMs = (int)System.Math.Min(int.MaxValue, clock - beneathShown[n]);
                return k;
            }).ToList() });
        }

        private void TickBeneath()
        {
            if (def.Beneath.Count == 0) return;
            var told = Layers.Where(k => Told(k.Value)).Select(k => k.Key).ToList();
            bool anew = !beneathTold.SetEquals(told);
            beneathTold.Clear();
            beneathTold.UnionWith(told);
            PluginBeneathPacket all = null;
            var changes = anew ? null : beneathChanged.Where(beneathTold.Contains).Select(n => BeneathPacket(new[] { n }, false)).ToList();
            beneathChanged.Clear();
            foreach (var p in Players.Values)
            {
                if (p.Owner != this) continue;
                if (sawBeneath.Add(p.Id) || anew) p.Client.SendPacket(all ?? (all = BeneathPacket(told, true)));
                else foreach (var c in changes) p.Client.SendPacket(c);
            }
        }

        private readonly Dictionary<int, string> walkers = new Dictionary<int, string>();
        private readonly Dictionary<int, byte[]> trailsTold = new Dictionary<int, byte[]>();

        private void SetTrail(Player p, string name, bool on)
        {
            string now;
            if (on) walkers[p.Id] = name;
            else if (walkers.TryGetValue(p.Id, out now) && now == name) walkers.Remove(p.Id);
        }

        private void TickTrails()
        {
            if (def.Trails.Count == 0 || walkers.Count == 0 && trailsTold.Count == 0) return;
            foreach (int id in walkers.Keys.Where(id => !Players.ContainsKey(id)).ToList()) walkers.Remove(id);
            foreach (int id in trailsTold.Keys.Where(id => !Players.ContainsKey(id)).ToList()) trailsTold.Remove(id);
            byte[] none = null, everyone = null;
            var seen = walkers.Keys.Where(id => Hidden == null || !Hidden.At(Players[id].X, Players[id].Y)).ToList();
            foreach (var p in Players.Values)
            {
                if (p.Owner != this) continue;
                bool alone = walkers.ContainsKey(p.Id) && !seen.Contains(p.Id);
                var body = alone ? TrailBody(seen.Concat(new[] { p.Id })) : everyone ?? (everyone = TrailBody(seen));
                byte[] last;
                if (!trailsTold.TryGetValue(p.Id, out last)) last = none ?? (none = TrailBody(new int[0]));
                if (last.SequenceEqual(body)) continue;
                trailsTold[p.Id] = body;
                p.Client.SendPacket(new PluginTrailPacket(body));
            }
        }

        private byte[] TrailBody(IEnumerable<int> who)
        {
            var m = new PluginTrailMessage { World = Id };
            foreach (int id in who.Take(PluginTrailRules.MaxWalkers))
            {
                var t = def.Trails[walkers[id]];
                if (t.Trail.Grounds.Length != t.Grounds.Count) t.Trail.Grounds = GroundTypes(t.Grounds);
                if (!m.Trails.Contains(t.Trail)) m.Trails.Add(t.Trail);
                m.Walkers.Add(new KeyValuePair<int, int>(id, t.Trail.Id));
            }
            return m.ToBytes();
        }

        private sealed class Track { public string Name, Area, Fight; public int FadeMs; }

        private readonly List<Track> tracks = new List<Track>();
        private readonly Dictionary<int, Track> heard = new Dictionary<int, Track>();
        private int stopFade = 2000;

        private void SetMusicIn(PluginAction a)
        {
            tracks.RemoveAll(t => t.Area == a.To);
            stopFade = a.N;
            if (a.Subject != null) tracks.Add(new Track { Name = a.Subject, Area = a.To, Fight = a.Fight, FadeMs = a.N });
        }

        private void TickMusic()
        {
            if (tracks.Count == 0 && heard.Count == 0) return;
            foreach (var t in tracks.Where(t => t.Fight != null && !Fights.Any(f => string.Equals(f.BossName, t.Fight, System.StringComparison.OrdinalIgnoreCase))).ToList())
            {
                tracks.Remove(t);
                stopFade = t.FadeMs;
            }
            foreach (int id in heard.Keys.Where(id => !Players.ContainsKey(id)).ToList()) heard.Remove(id);
            foreach (var p in Players.Values)
            {
                if (p.Owner != this) continue;
                Track was, now = tracks.LastOrDefault(t => t.Area != null && def.Areas[t.Area].Contains(p.X, p.Y)) ?? tracks.LastOrDefault(t => t.Area == null);
                heard.TryGetValue(p.Id, out was);
                if (was == now) continue;
                if (now == null) heard.Remove(p.Id); else heard[p.Id] = now;
                if (was != null && now != null && was.Name == now.Name) continue;
                p.Client.SendPacket(new PluginMusicPacket(new PluginMusicMessage { World = Id, Track = now == null ? "" : now.Name, FadeMs = now != null ? now.FadeMs : tracks.Contains(was) ? was.FadeMs : stopFade }));
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
