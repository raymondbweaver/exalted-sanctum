using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
#pragma warning disable 0649
        private sealed class BossPieceTable
        {
            public string[] floors;
            public List<KindCount> counts;
            public List<Prefab> pieces;
            public List<Fight> fights;
        }
#pragma warning restore 0649

        private static BossPieceTable LoadBossPieces(string mapName)
        {
            string path = Path.Combine(MapStore.Folder, Path.GetFileNameWithoutExtension(mapName) + ".bosspieces.json");
            return File.Exists(path) ? JsonConvert.DeserializeObject<BossPieceTable>(File.ReadAllText(path), SharedRows.Settings()) : null;
        }

        private static void AddBossPieces(PrefabTable t, string mapName)
        {
            BossPieceTable b = LoadBossPieces(mapName);
            if (b == null) return;
            t.pieces = (t.pieces ?? new List<Prefab>()).Concat(b.pieces ?? new List<Prefab>()).ToList();
            t.floors = (t.floors ?? new string[0]).Union(b.floors ?? new string[0]).ToArray();
            t.counts = (t.counts ?? new List<KindCount>()).Concat(b.counts ?? new List<KindCount>()).ToList();
        }

        private static void AddBossFights(Table t, string mapName)
        {
            BossPieceTable b = LoadBossPieces(mapName);
            if (b?.fights == null) return;
            if (t.fights == null) t.fights = new List<Fight>();
            t.fights.AddRange(b.fights);
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
