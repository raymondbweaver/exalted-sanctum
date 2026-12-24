using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public abstract class OryxRoomWorld : World
    {
        protected float roomX, roomY;
        protected static Random rand { get { return wServer.logic.Behavior.Random; } }

        public bool RoomLight { get; protected set; }

        public bool RoomVoid { get; protected set; }

        protected string LightTwin(string id)
        {
            var g = Manager.GameData;
            string light = id.Replace("O3 Dark ", "O3 Light ");
            if (light == id || g.IdToTileType.ContainsKey(light) || g.IdToObjectType.ContainsKey(light)) return light;
            if (light.EndsWith(" NW") && g.IdToTileType.ContainsKey(light.Substring(0, light.Length - 3))) return light.Substring(0, light.Length - 3);
            return light.StartsWith("O3 Light Tile") ? "O3 Light Tile" : light;
        }

        protected void SwapRoom(Func<string, string> map, bool live, float radius = float.MaxValue)
        {
            var g = Manager.GameData;
            var walls = new List<Tuple<int, int, ushort>>();
            for (int x = (int)roomX - 22; x <= (int)roomX + 22; x++)
                for (int y = (int)roomY - 22; y <= (int)roomY + 22; y++)
                {
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                    float dx = x + 0.5f - roomX, dy = y + 0.5f - roomY;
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
            if (live) RoomLight = true;
            if (walls.Count > 0)
                Timers.Add(new WorldTimer(400, (w, t) => { if (w.Players != null) foreach (var c in walls) PutObject(c.Item1, c.Item2, c.Item3); }));
        }

        protected void PutObject(int x, int y, ushort type)
        {
            var next = Map[x, y].Clone();
            next.ObjType = type;
            next.ObjId = GetNextEntityId();
            next.ObjectDesc = Manager.GameData.ObjectDescs[type];
            Map[x, y] = next;
        }

        protected void Void(Entity by)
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
                        w.Timers.Add(new WorldTimer(2600, (w2, t2) => { if (w2.Players != null) SanctuaryBeams.Strike(w2, roomX, roomY, by); }));
                }));
                Timers.Add(new WorldTimer(at[i], (w, t) =>
                {
                    if (w.Players == null) return;
                    foreach (var c in Part(part).ToList()) ToVoid(c.Item1, c.Item2);
                    if (part == "centre")
                    {
                        RoomVoid = true;
                        ushort ptype;
                        foreach (var planet in new[] { Tuple.Create("O3 Planet A", 0, -8), Tuple.Create("O3 Planet B", -8, 0), Tuple.Create("O3 Planet C", 8, 0), Tuple.Create("O3 Moon", 0, 8) })
                            if (Manager.GameData.IdToObjectType.TryGetValue(planet.Item1, out ptype))
                            {
                                var e = new Enemy(Manager, ptype);
                                e.Move(roomX + planet.Item2, roomY + planet.Item3);
                                w.EnterWorld(e);
                            }
                    }
                }));
            }
        }

        protected IEnumerable<Tuple<int, int>> Part(string part)
        {
            for (int x = (int)roomX - 22; x <= (int)roomX + 22; x++)
                for (int y = (int)roomY - 22; y <= (int)roomY + 22; y++)
                    if (PartOf(x, y) == part) yield return Tuple.Create(x, y);
        }

        protected string PartOf(int x, int y)
        {
            string id;
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || !Manager.GameData.TileTypeToId.TryGetValue(Map[x, y].TileId, out id)) return null;
            bool rug = id.StartsWith("O3 Sanctuary Rug"), floor = id.StartsWith("O3 Light Tile") || id.StartsWith("O3 Dark Tile");
            if (!rug && !floor) return null;
            float dx = x + 0.5f - roomX, dy = y + 0.5f - roomY;
            if (rug) return dx * dx + dy * dy <= 8.5f * 8.5f ? "centre" : "rug";
            return (dy < 0 ? "N" : "S") + (dx < 0 ? "W" : "E");
        }

        protected List<Tuple<int, int>> Edge(string part)
        {
            var edge = new List<Tuple<int, int>>();
            foreach (var c in Part(part))
            {
                float dx = c.Item1 + 0.5f - roomX, dy = c.Item2 + 0.5f - roomY;
                if (dx * dx + dy * dy > 18.5f * 18.5f) continue;
                foreach (var n in new[] { Tuple.Create(1, 0), Tuple.Create(-1, 0), Tuple.Create(0, 1), Tuple.Create(0, -1) })
                {
                    string other = PartOf(c.Item1 + n.Item1, c.Item2 + n.Item2);
                    if (other != part && !(part == "rug" && other == "centre")) { edge.Add(c); break; }
                }
            }
            return edge;
        }

        protected void ToVoid(int x, int y)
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

        protected void LightUp()
        {
            var steps = new[] { Tuple.Create(200, 8.9f), Tuple.Create(600, 11.4f), Tuple.Create(1000, 13.6f), Tuple.Create(1400, float.MaxValue) };
            foreach (var s in steps)
            {
                float r = s.Item2;
                Timers.Add(new WorldTimer(s.Item1, (w, t) => { if (w.Players != null) SwapRoom(LightTwin, true, r); }));
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
