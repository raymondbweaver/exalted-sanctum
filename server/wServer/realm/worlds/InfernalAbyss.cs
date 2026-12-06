using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class InfernalAbyss : World
    {
        private readonly int mapSeed;

        public InfernalAbyss() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal InfernalAbyss(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Infernal Abyss of Demons";
            SetMusic("Belial");
            Background = 0;
            Difficulty = 6;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal InfernalAbyssMapGenerator.Summary Layout { get; private set; }
        internal bool Hardened { get; private set; }

        protected override void Init()
        {
            InfernalAbyssMapGenerator.Summary summary;
            var map = InfernalAbyssMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new InfernalAbyss());
        }

        private static readonly string[] Molten = { "Abyss Lava Clean", "Abyss Lava Path" };
        private static readonly string[] Runes = { "IAbyss Black Rune", "IAbyss Black Gem" };
        public const string Magma = "IAbyss Hardened Magma", RunesOut = "IAbyss Clean Dark Fort Tile";

        internal void Harden(int cx, int cy)
        {
            if (Hardened) return;
            Hardened = true;
            Timers.Add(new WorldTimer(200, (w, t) => { Wave(cx, cy, 10, 14); Unrune(cx, cy, 6); }));
            Timers.Add(new WorldTimer(600, (w, t) => Wave(cx, cy, 8, 9)));
            Timers.Add(new WorldTimer(1000, (w, t) => Wave(cx, cy, 0, 7)));
        }

        private void Wave(int cx, int cy, int from, int to)
        {
            for (int y = cy - to; y <= cy + to; y++)
                for (int x = cx - to; x <= cx + to; x++)
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) < from || !Inside(x, y)) continue;
                    if (Array.IndexOf(Molten, Ground(x, y)) >= 0) SetGround(x, y, Magma);
                }
        }

        private void Unrune(int cx, int cy, int reach)
        {
            for (int y = cy - reach; y <= cy + reach; y++)
                for (int x = cx - reach; x <= cx + reach; x++)
                    if (Inside(x, y) && Array.IndexOf(Runes, Ground(x, y)) >= 0) SetGround(x, y, RunesOut);
        }

        private bool Inside(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Map.Width && y < Map.Height;
        }

        internal string Ground(int x, int y)
        {
            string id;
            return Manager.GameData.TileTypeToId.TryGetValue(Map[x, y].TileId, out id) ? id : null;
        }

        private void SetGround(int x, int y, string ground)
        {
            var tile = Map[x, y].Clone();
            tile.TileId = Manager.GameData.IdToTileType[ground];
            Map[x, y] = tile;
        }

        internal SortedDictionary<string, int> Alive()
        {
            var alive = new SortedDictionary<string, int>();
            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.Class == "Wall") continue;
                string id = e.ObjectDesc.ObjectId;
                int n;
                alive.TryGetValue(id, out n);
                alive[id] = n + 1;
            }
            return alive;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
