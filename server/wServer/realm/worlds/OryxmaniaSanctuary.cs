using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxmaniaSanctuary : World
    {
        public const string MAP = "wServer.realm.worlds.oryxmaniasanctuary.jm";
        internal const float OryxX = 256.5f, OryxY = 88.5f;

        internal const double ShotDamage = 0.8;
        private static readonly HashSet<string> Reduced = new HashSet<string> { "Oryx the Mad God 3", "O3 Protector 1", "O3 Protector 2", "O3 Protector 3", "O3 Oryx Portal" };

        private static readonly Tuple<string, float, float>[] Banners =
        {
            Tuple.Create("O3 B Banner", 240.5f, 85.5f), Tuple.Create("O3 B Banner", 240.5f, 91.5f),
            Tuple.Create("O3 D Banner", 253.5f, 72.5f), Tuple.Create("O3 D Banner", 259.5f, 72.5f),
            Tuple.Create("O3 G Banner", 271.5f, 85.5f), Tuple.Create("O3 G Banner", 271.5f, 91.5f),
            Tuple.Create("O3 L Banner", 253.5f, 104.5f), Tuple.Create("O3 L Banner", 259.5f, 104.5f),
            Tuple.Create("O3 O Banner", 250.5f, 82.5f), Tuple.Create("O3 O Banner", 262.5f, 82.5f),
            Tuple.Create("O3 O Banner", 250.5f, 94.5f), Tuple.Create("O3 O Banner", 262.5f, 94.5f),
            Tuple.Create("O3 O Banner", 253.5f, 111.5f), Tuple.Create("O3 O Banner", 259.5f, 111.5f),
        };

        private const string EntryLine = "A sinful aura in my church? Surely this is what I have been tasked to purify!";
        private const int EntryLineMs = 2400;

        private float oryxX = OryxX, oryxY = OryxY;
        private bool oryxDead, entrySaid;
        private Random rand => wServer.logic.Behavior.Random;

        public OryxmaniaSanctuary()
        {
            Name = "Oryx Mania Sanctuary";
            Background = 0;
            AllowTeleport = false;
            SetMusic("Apostasy");
            RescanOnMapChange = true;
            SetRemovalMS(60 * 1000);
        }

        protected Entity Oryx { get; private set; }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var b in Banners) OryxmaniaRumble.Place(this, b.Item1, b.Item2, b.Item3);
            Oryx = OryxmaniaRumble.Place(this, "Oryx the Mad God 3", OryxX, OryxY);
            OryxmaniaRumble.Place(this, "O3 Protector 1", 246.5f, 96.5f);
            OryxmaniaRumble.Place(this, "O3 Protector 2", 266.5f, 96.5f);
            OryxmaniaRumble.Place(this, "O3 Protector 3", 256.5f, 77.5f);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Enemies == null || Players == null || Players.Count == 0) return;
            if (!entrySaid)
            {
                entrySaid = true;
                Timers.Add(new WorldTimer(EntryLineMs, (w, t) =>
                {
                    if (w.Players != null)
                        w.BroadcastPacket(new TextPacket { Name = "#Archbishop Leucoryx", ObjectId = -1, Stars = -1, BubbleTime = 0, Recipient = "", Text = EntryLine, CleanText = "" }, null);
                }));
            }
            if (Oryx != null && !oryxDead)
            {
                if (Enemies.ContainsKey(Oryx.Id)) { oryxX = Oryx.X; oryxY = Oryx.Y; }
                else OryxDied();
            }
        }

        public override int EnterWorld(Entity entity)
        {
            var enemy = entity as Enemy;
            if (enemy != null)
            {
                var form = OryxmaniaForms.For(entity.ObjectType);
                if (form != null) entity.SwitchToTree(form);
                if (enemy.ObjectDesc != null && Reduced.Contains(enemy.ObjectDesc.ObjectId)) enemy.ShotDamageMult = ShotDamage;
            }
            return base.EnterWorld(entity);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new OryxmaniaSanctuary());
        }

        public void OnFightEvent(string name, Entity by)
        {
            switch (name)
            {
                case "Exalt": LightUp(); break;
                case "DanceEnd":
                    foreach (var e in Enemies.Values.Where(e => e.ObjectDesc != null && (e.ObjectDesc.ObjectId == "O3 Bomb Artifact 1" || e.ObjectDesc.ObjectId == "O3 Bomb Artifact 2")).ToList())
                        LeaveWorld(e);
                    break;
                case "Void": Void(by); break;
            }
        }

        private string LightTwin(string id)
        {
            var g = Manager.GameData;
            string light = id.Replace("O3 Dark ", "O3 Light ");
            if (light == id || g.IdToTileType.ContainsKey(light) || g.IdToObjectType.ContainsKey(light)) return light;
            if (light.EndsWith(" NW") && g.IdToTileType.ContainsKey(light.Substring(0, light.Length - 3))) return light.Substring(0, light.Length - 3);
            return light.StartsWith("O3 Light Tile") ? "O3 Light Tile" : light;
        }

        private void SwapRoom(Func<string, string> map, bool live, float radius = float.MaxValue)
        {
            var g = Manager.GameData;
            var walls = new List<Tuple<int, int, ushort>>();
            for (int x = (int)OryxX - 22; x <= (int)OryxX + 22; x++)
                for (int y = (int)OryxY - 22; y <= (int)OryxY + 22; y++)
                {
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                    float dx = x + 0.5f - OryxX, dy = y + 0.5f - OryxY;
                    if (dx * dx + dy * dy > radius * radius) continue;
                    var tile = Map[x, y];
                    var next = tile.Clone();
                    bool changed = false;
                    string id;
                    ushort to;
                    if (g.TileTypeToId.TryGetValue(tile.TileId, out id) && g.IdToTileType.TryGetValue(map(id), out to) && to != tile.TileId)
                    {
                        next.TileId = to;
                        changed = true;
                    }
                    if (tile.ObjType != 0 && g.ObjectTypeToId.TryGetValue(tile.ObjType, out id) && id.StartsWith("O3 ") &&
                        g.IdToObjectType.TryGetValue(map(id), out to) && to != tile.ObjType)
                    {
                        if (live) { walls.Add(Tuple.Create(x, y, to)); next.ObjType = 0; }
                        else { next.ObjType = to; next.ObjectDesc = g.ObjectDescs[to]; }
                        changed = true;
                    }
                    if (changed) Map[x, y] = next;
                }
            if (walls.Count > 0)
                Timers.Add(new WorldTimer(400, (w, t) => { if (w.Players != null) foreach (var c in walls) PutObject(c.Item1, c.Item2, c.Item3); }));
        }

        private void PutObject(int x, int y, ushort type)
        {
            var next = Map[x, y].Clone();
            next.ObjType = type;
            next.ObjId = GetNextEntityId();
            next.ObjectDesc = Manager.GameData.ObjectDescs[type];
            Map[x, y] = next;
        }

        private void LightUp()
        {
            var steps = new[] { Tuple.Create(200, 8.9f), Tuple.Create(600, 11.4f), Tuple.Create(1000, 13.6f), Tuple.Create(1400, float.MaxValue) };
            foreach (var s in steps)
            {
                float r = s.Item2;
                Timers.Add(new WorldTimer(s.Item1, (w, t) => { if (w.Players != null) SwapRoom(LightTwin, true, r); }));
            }
        }

        private void Void(Entity by)
        {
            var parts = new[] { "NW", "NE", "SW", "SE", "rug", "centre" };
            var at = new[] { 2600, 5000, 7400, 9800, 12200, 14600 };
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                var edge = Edge(part);
                Timers.Add(new WorldTimer(at[i] - 2600, (w, t) =>
                {
                    if (w.Players == null) return;
                    foreach (var c in edge) SanctuaryBeams.Strike(w, c.Item1 + 0.5f, c.Item2 + 0.5f, by);
                    if (part == "centre")
                        w.Timers.Add(new WorldTimer(2600, (w2, t2) => { if (w2.Players != null) SanctuaryBeams.Strike(w2, OryxX, OryxY, by); }));
                }));
                Timers.Add(new WorldTimer(at[i], (w, t) =>
                {
                    if (w.Players == null) return;
                    foreach (var c in Part(part).ToList()) ToVoid(c.Item1, c.Item2);
                    if (part != "centre") return;
                    ushort ptype;
                    foreach (var planet in new[] { Tuple.Create("O3 Planet A", 0, -8), Tuple.Create("O3 Planet B", -8, 0), Tuple.Create("O3 Planet C", 8, 0), Tuple.Create("O3 Moon", 0, 8) })
                        if (Manager.GameData.IdToObjectType.TryGetValue(planet.Item1, out ptype))
                        {
                            var e = new Enemy(Manager, ptype);
                            e.Move(OryxX + planet.Item2, OryxY + planet.Item3);
                            w.EnterWorld(e);
                        }
                }));
            }
        }

        private IEnumerable<Tuple<int, int>> Part(string part)
        {
            for (int x = (int)OryxX - 22; x <= (int)OryxX + 22; x++)
                for (int y = (int)OryxY - 22; y <= (int)OryxY + 22; y++)
                    if (PartOf(x, y) == part) yield return Tuple.Create(x, y);
        }

        private string PartOf(int x, int y)
        {
            string id;
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || !Manager.GameData.TileTypeToId.TryGetValue(Map[x, y].TileId, out id)) return null;
            bool rug = id.StartsWith("O3 Sanctuary Rug"), floor = id.StartsWith("O3 Light Tile") || id.StartsWith("O3 Dark Tile");
            if (!rug && !floor) return null;
            float dx = x + 0.5f - OryxX, dy = y + 0.5f - OryxY;
            if (rug) return dx * dx + dy * dy <= 8.5f * 8.5f ? "centre" : "rug";
            return (dy < 0 ? "N" : "S") + (dx < 0 ? "W" : "E");
        }

        private List<Tuple<int, int>> Edge(string part)
        {
            var edge = new List<Tuple<int, int>>();
            foreach (var c in Part(part))
            {
                float dx = c.Item1 + 0.5f - OryxX, dy = c.Item2 + 0.5f - OryxY;
                if (dx * dx + dy * dy > 18.5f * 18.5f) continue;
                foreach (var n in new[] { Tuple.Create(1, 0), Tuple.Create(-1, 0), Tuple.Create(0, 1), Tuple.Create(0, -1) })
                {
                    string other = PartOf(c.Item1 + n.Item1, c.Item2 + n.Item2);
                    if (other != part && !(part == "rug" && other == "centre")) { edge.Add(c); break; }
                }
            }
            return edge;
        }

        private void ToVoid(int x, int y)
        {
            var g = Manager.GameData;
            string id;
            if (!g.TileTypeToId.TryGetValue(Map[x, y].TileId, out id)) return;
            int roll = rand.Next(100);
            string kind = roll < 38 ? "Black" : roll < 64 ? "Faint" : roll < 88 ? "Visible" : "Stars";
            ushort to;
            if (!g.IdToTileType.TryGetValue("O3 Cosmic " + kind + (id.EndsWith(" NW") ? " NW" : ""), out to)) return;
            var next = Map[x, y].Clone();
            next.TileId = to;
            Map[x, y] = next;
        }

        private void OryxDied()
        {
            oryxDead = true;
            var enemy = Oryx as Enemy;
            var top = enemy != null ? enemy.DamageCounter.GetPlayerData().OrderByDescending(d => d.Item2).FirstOrDefault() : null;
            var lines = new List<string>();
            if (top != null)
                lines.Add(string.Format("{0} has vanquished the Exalted Mad God with {1} ({2:0.00}%) damage!", top.Item1.Name, top.Item2,
                    100.0 * top.Item2 / enemy.MaxHP));
            lines.Add("THE REALMS ARE FOREVER MINE!");
            foreach (var line in lines)
                BroadcastPacket(new TextPacket { Name = "#Oryx the Mad God", ObjectId = -1, Stars = -1, BubbleTime = 0, Recipient = "", Text = line, CleanText = "" }, null);
            var portal = Entity.Resolve(Manager, "Portal to Nexus");
            portal.Move(oryxX, oryxY);
            EnterWorld(portal);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
