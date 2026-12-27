using System;
using System.Collections.Generic;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        private static readonly Dictionary<string, WmapTerrain> exaltTerrains = new Dictionary<string, WmapTerrain>
        {
            { "Beach", WmapTerrain.RealmBeach }, { "UndeadForest", WmapTerrain.RealmUndeadForest }, { "Forest", WmapTerrain.RealmLowForest },
            { "Plains", WmapTerrain.RealmMidPlains }, { "Nature", WmapTerrain.RealmNatureRuins }, { "MidDesert", WmapTerrain.RealmDesert },
            { "HighDesert", WmapTerrain.RealmHighDesert }, { "HigherForest", WmapTerrain.RealmHighForest }, { "HigherPlains", WmapTerrain.RealmHighPlains },
            { "HauntedHallows", WmapTerrain.RealmHauntedHallows }, { "DeadChurch", WmapTerrain.RealmDeadChurch }, { "Abandoned", WmapTerrain.RealmAbandonedCity },
            { "SpriteForest", WmapTerrain.RealmSpriteForest }, { "CoralReefs", WmapTerrain.RealmCoralReefs }, { "ShipWreck", WmapTerrain.RealmShipwreckCove },
            { "RisenHell", WmapTerrain.RealmRisenHell }, { "SanguineForest", WmapTerrain.RealmSanguineForest }, { "Carboniferous", WmapTerrain.RealmCarboniferous },
            { "RunicTundra", WmapTerrain.RealmRunicTundra }, { "DeepSea", WmapTerrain.RealmDeepSeaAbyss }, { "FloralEscape", WmapTerrain.RealmFloralEscape },
        };

        private static readonly HashSet<string> winterOnce = new HashSet<string> { "RSM Snowman Body Generator",
            "Permafrost Lord Oryxmas Spawner 30RS", "Permafrost Lord Oryxmas Spawner 60RS" };

        private static WmapTerrain SpawnerTerrain(ObjectDesc d) { return winterOnce.Contains(d.ObjectId) ? WmapTerrain.RealmEternalFrost : exaltTerrains[d.Terrain]; }

        private sealed class Squares
        {
            private const int Bits = 12, Size = 1 << Bits;
            private readonly List<int[]> blocks = new List<int[]>();
            public int Count { get; private set; }
            public void Add(int x, int y)
            {
                if ((Count & (Size - 1)) == 0) blocks.Add(new int[Size]);
                blocks[Count >> Bits][Count & (Size - 1)] = y << 16 | x;
                Count++;
            }
            public IntPoint this[int i] { get { int at = blocks[i >> Bits][i & (Size - 1)]; return new IntPoint(at & 0xffff, at >> 16); } }
        }

        private static bool LordFits(World world, ObjectDesc d, IntPoint at)
        {
            return !d.ObjectId.StartsWith("Permafrost Lord ", StringComparison.Ordinal) || Fits(world, Footprints(world), at.X - 2, at.Y - 2, at.X + 2, at.Y + 2);
        }

        private static bool CrossFits(World world, ObjectDesc d, IntPoint at)
        {
            if (!d.ObjectId.StartsWith("Interregnum Spawner ", StringComparison.Ordinal)) return true;
            foreach (IntPoint p in Oryx.InterregnumCross)
            {
                int x = at.X + p.X, y = at.Y + p.Y;
                if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height || world.Map[x, y].ObjType != 0 || !world.IsPassable(x, y)) return false;
            }
            return true;
        }

        private static void EventSpawners(World world)
        {
            var kinds = new List<ObjectDesc>();
            bool winter = (world as GameWorld)?.Winter == true;
            foreach (ObjectDesc d in world.Manager.GameData.ObjectDescs.Values)
                if (d.Enemy && d.Terrain != null && d.PerRealmMax != null && d.ObjectId != null && d.ObjectId.Contains(" Spawner") &&
                    exaltTerrains.ContainsKey(d.Terrain))
                    kinds.Add(d);
                else if (winter && d.PerRealmMax != null && d.ObjectId != null && winterOnce.Contains(d.ObjectId))
                    kinds.Add(d);
            if (kinds.Count == 0) return;
            var ground = new Dictionary<WmapTerrain, Squares>();
            foreach (ObjectDesc d in kinds) ground[SpawnerTerrain(d)] = new Squares();
            for (int y = 0; y < world.Map.Height; y++)
                for (int x = 0; x < world.Map.Width; x++)
                {
                    WmapTile tile = world.Map[x, y];
                    Squares list;
                    if (tile.Terrain == WmapTerrain.None || tile.ObjType != 0 || !ground.TryGetValue(tile.Terrain, out list) || !world.IsPassable(x, y) || NoSpawn(world, x, y)) continue;
                    list.Add(x, y);
                }
            var rand = wServer.logic.Behavior.Random;
            int placed = 0;
            foreach (ObjectDesc d in kinds)
            {
                Squares list;
                if (!ground.TryGetValue(SpawnerTerrain(d), out list) || list.Count == 0) continue;
                for (int i = 0; i < d.PerRealmMax.Value; i++)
                {
                    IntPoint at = list[rand.Next(list.Count)];
                    for (int k = 0; k < 100 && (InBeaconArea(at.X, at.Y) || !LordFits(world, d, at) || !CrossFits(world, d, at)); k++) at = list[rand.Next(list.Count)];
                    Entity entity = Entity.Resolve(world.Manager, d.ObjectType);
                    entity.Move(at.X + 0.5f, at.Y + 0.5f);
                    var enemy = entity as Enemy;
                    if (enemy != null) enemy.Terrain = WmapTerrain.None;
                    world.EnterWorld(entity);
                    placed++;
                }
            }
            log.InfoFormat("Realm event spawners: {0} placed, {1} kinds", placed, kinds.Count);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
