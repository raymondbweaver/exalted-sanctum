using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using wServer.logic.behaviors;
using wServer.networking;

namespace wServer.realm.worlds
{
    public class Shaitan : World
    {
        public const string SHAITANMAP = "wServer.realm.worlds.shaitan.jm";
        internal const string FloorResource = "wServer.realm.worlds.shaitan.floor.txt";

        public Shaitan()
        {
            Id = SHAITAN_ID;
            Name = "Lair of Shaitan";
            Background = 0;
            AllowTeleport = true;
            ShowDisplays = false;
            SetRemovalMS(20 * 1000);
        }

        protected override void Init()
        {
            LoadMap(SHAITANMAP, MapType.Json);
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == ShaitanFight.Head) e.Size = 0;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new Shaitan());
        }

        private sealed class Change { public int X, Y; public string Ground; }
        private static Dictionary<string, List<KeyValuePair<int, List<Change>>>> relays;

        private static Dictionary<string, List<KeyValuePair<int, List<Change>>>> Relays()
        {
            if (relays != null) return relays;
            var all = new Dictionary<string, List<KeyValuePair<int, List<Change>>>>();
            using (var s = typeof(RealmManager).Assembly.GetManifestResourceStream(FloorResource))
            using (var r = new StreamReader(s))
            {
                string line;
                List<Change> now = null;
                while ((line = r.ReadLine()) != null)
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    var w = line.Split(' ');
                    if (w[0] == "relay")
                    {
                        now = new List<Change>();
                        if (!all.ContainsKey(w[1])) all[w[1]] = new List<KeyValuePair<int, List<Change>>>();
                        all[w[1]].Add(new KeyValuePair<int, List<Change>>(int.Parse(w[2]), now));
                    }
                    else if (now != null) now.Add(new Change { X = int.Parse(w[0]), Y = int.Parse(w[1]), Ground = string.Join(" ", w.Skip(2)) });
                }
            }
            return relays = all;
        }

        private int clock;
        private readonly List<KeyValuePair<int, Action>> due = new List<KeyValuePair<int, Action>>();

        private void After(int ms, Action a) { due.Add(new KeyValuePair<int, Action>(clock + ms, a)); }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            clock += time.thisTickTimes;
            if (due.Count == 0) return;
            foreach (var d in due.Where(d => d.Key <= clock).ToArray())
            {
                due.Remove(d);
                d.Value();
            }
        }

        internal void Relay(string step)
        {
            List<KeyValuePair<int, List<Change>>> list;
            if (!Relays().TryGetValue(step, out list)) return;
            foreach (var kv in list)
            {
                var changes = kv.Value;
                After(kv.Key, () =>
                {
                    foreach (var c in changes) SetGround(c.X, c.Y, Manager.GameData.IdToTileType[c.Ground]);
                });
            }
        }

        private readonly Dictionary<int, int> lavaBack = new Dictionary<int, int>();
        private bool headGone;

        internal void LavaAt(int x, int y, int ms, int back)
        {
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) return;
            ushort lava = Manager.GameData.IdToTileType["Hot Lava"], floor = Manager.GameData.IdToTileType["Earth Light"],
                dark = Manager.GameData.IdToTileType["Dark Shadow Earth"];
            int key = x << 16 | y;
            After(ms, () =>
            {
                ushort was = Map[x, y].TileId;
                if (was != floor && was != dark && !lavaBack.ContainsKey(key)) return;
                SetGround(x, y, lava);
                int at = clock + back;
                lavaBack[key] = at;
                After(back, () =>
                {
                    int last;
                    if (!lavaBack.TryGetValue(key, out last) || last != at) return;
                    lavaBack.Remove(key);
                    if (Map[x, y].TileId == lava) SetGround(x, y, floor);
                });
            });
        }

        internal void Gone()
        {
            headGone = true;
            Relay("Gone");
            After(200, () =>
            {
                foreach (var e in Enemies.Values.ToArray())
                {
                    string id = e.ObjectDesc == null ? null : e.ObjectDesc.ObjectId;
                    if (id == "md2 super hot jumping lava" || id == ShaitanFight.CreepyHead || id == ShaitanFight.CreepyHands) LeaveWorld(e);
                }
            });
        }

        internal void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            var next = Map[x, y].Clone();
            next.TileId = ground;
            Map[x, y] = next;
        }

    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
