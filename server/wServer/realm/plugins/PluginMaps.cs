using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.realm.plugins
{
    internal static class PluginMaps
    {
        internal const long MaxSquares = 8L * 1024 * 1024;

        internal static List<JmMap> Checked(XmlData data, JmCatalog catalog, PluginWorldDef def, Func<JmMap, List<string>> errors, out string why)
        {
            var maps = new List<JmMap>();
            long squares = 0;
            foreach (var map in PutTogether(def))
            {
                squares += (long)map.Width * map.Height;
                if (squares > MaxSquares) { why = "its maps are more than " + MaxSquares + " squares together"; return maps; }
                why = Outside(data, def, map);
                if (why != null) return maps;
                var open = JmMap.Parse(map.ToJson());
                foreach (var t in def.Tiles.Values) Lay(open, t.Area, t.States.Values.FirstOrDefault(s => Walkable(catalog, s)) ?? t.States[t.Start]);
                var found = errors(open);
                if (found.Count > 0) { why = string.Join("; ", found); return maps; }
                foreach (var t in def.Tiles.Values) Lay(map, t.Area, t.States[t.Start]);
                maps.Add(map);
            }
            why = null;
            return maps;
        }

        internal static IEnumerable<JmMap> PutTogether(PluginWorldDef def)
        {
            var chosen = new int[def.Pieces.Count];
            foreach (var text in def.Bases)
            {
                Array.Clear(chosen, 0, chosen.Length);
                do
                {
                    var map = JmMap.Parse(text);
                    for (int i = 0; i < chosen.Length; i++)
                    {
                        var piece = def.Pieces[i];
                        int version = piece.As == null ? chosen[i] : chosen[def.Pieces.FindIndex(p => p.Name == piece.As)];
                        LayPiece(map, JmMap.Parse(piece.Maps[version]), piece, def.Name);
                    }
                    yield return map;
                } while (Next(def, chosen));
            }
        }

        private static bool Next(PluginWorldDef def, int[] chosen)
        {
            for (int i = 0; i < chosen.Length; i++)
            {
                if (def.Pieces[i].As != null) continue;
                if (++chosen[i] < def.Pieces[i].Maps.Count) return true;
                chosen[i] = 0;
            }
            return false;
        }

        private static void LayPiece(JmMap map, JmMap piece, PluginPiece at, string world)
        {
            if (at.X + piece.Width > map.Width || at.Y + piece.Height > map.Height)
                throw new JmFormatException(world + ": the piece at " + at.X + "," + at.Y + " reaches past the map's edge");
            for (int y = 0; y < piece.Height; y++)
                for (int x = 0; x < piece.Width; x++)
                {
                    int from = piece.Index(x, y), to = map.Index(at.X + x, at.Y + y);
                    if (piece.Ground[from] == null && piece.Object[from] == null && piece.Region[from] == null) continue;
                    map.Ground[to] = piece.Ground[from];
                    map.Object[to] = piece.Object[from];
                    map.ObjectName[to] = piece.ObjectName[from];
                    map.Region[to] = piece.Region[from];
                }
        }

        internal static void Lay(JmMap map, PluginArea area, PluginTileState state)
        {
            for (int y = area.Y0; y <= area.Y1; y++)
                for (int x = area.X0; x <= area.X1; x++)
                {
                    int i = map.Index(x, y);
                    if (state.Ground != null) map.Ground[i] = state.Ground;
                    if (state.SetsObject) { map.Object[i] = state.Object; map.ObjectName[i] = null; }
                }
        }

        private static bool Walkable(JmCatalog catalog, PluginTileState s)
        {
            return (s.Ground == null || !catalog.Grounds[s.Ground].Blocks) && (s.Object == null || !catalog.Objects[s.Object].Blocks);
        }

        private static string Outside(XmlData data, PluginWorldDef def, JmMap map)
        {
            foreach (var a in def.Areas) if (!map.Contains(a.Value.X1, a.Value.Y1)) return "the area " + a.Key + " is not on the map";
            foreach (var s in def.Spots) if (!map.Contains((int)s.Value.X, (int)s.Value.Y)) return "the spot " + s.Key + " is not on the map";
            foreach (var s in def.Points) if (!map.Contains((int)s.Value.X, (int)s.Value.Y)) return "the point " + s.Key + " is not on the map";
            foreach (var d in def.Devices) if (!map.Contains((int)d.Value.At.X, (int)d.Value.At.Y)) return "the device " + d.Key + " is not on the map";
            foreach (var h in def.Hidden)
                foreach (int i in h.Value.On(map.Width))
                {
                    if (h.Value.Area != null ? !map.Contains(h.Value.Area.X1, h.Value.Area.Y1) : h.Value.Squares.Any(s => !map.Contains((int)s.X, (int)s.Y))) return "the visibility area " + h.Key + " is not all on the map";
                    if (h.Value.StartsHidden && map.Region[i] == "Spawn") return "the visibility area " + h.Key + " starts hidden and holds a Spawn square, where nobody could stand";
                }
            foreach (var a in def.Rules.SelectMany(r => r.Do).Where(a => a.Kind == PluginDo.Spawn || a.Kind == PluginDo.Move))
                if (!map.Contains((int)a.At.X, (int)a.At.Y)) return a.At.X + "," + a.At.Y + ", which a rule names, is not on the map";
            var owner = new Dictionary<int, string>();
            foreach (var t in def.Tiles)
            {
                if (!map.Contains(t.Value.Area.X1, t.Value.Area.Y1)) return "the tiles " + t.Key + " are not all on the map";
                for (int y = t.Value.Area.Y0; y <= t.Value.Area.Y1; y++)
                    for (int x = t.Value.Area.X0; x <= t.Value.Area.X1; x++)
                    {
                        int i = map.Index(x, y);
                        string other;
                        if (owner.TryGetValue(i, out other)) return "the square " + x + "," + y + " is in the tiles " + other + " and " + t.Key;
                        owner[i] = t.Key;
                        ushort type;
                        ObjectDesc desc;
                        if (map.Object[i] == null || !data.IdToObjectType.TryGetValue(map.Object[i], out type)) continue;
                        if (!data.ObjectDescs.TryGetValue(type, out desc) || !desc.Static || desc.Enemy)
                            return "the tiles " + t.Key + " hold \"" + map.Object[i] + "\" at " + x + "," + y + ", which moves or can be destroyed; a rule makes or removes that";
                    }
            }
            return null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
