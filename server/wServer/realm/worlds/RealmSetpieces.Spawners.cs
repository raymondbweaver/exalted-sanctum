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

        private static readonly HashSet<string> winterOnce = new HashSet<string> { "RSM Snowman Body Generator" };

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
            var ground = new Dictionary<WmapTerrain, List<IntPoint>>();
            for (int y = 0; y < world.Map.Height; y++)
                for (int x = 0; x < world.Map.Width; x++)
                {
                    WmapTile tile = world.Map[x, y];
                    if (tile.Terrain == WmapTerrain.None || tile.ObjType != 0 || !world.IsPassable(x, y) || NoSpawn(world, x, y)) continue;
                    List<IntPoint> list;
                    if (!ground.TryGetValue(tile.Terrain, out list)) ground[tile.Terrain] = list = new List<IntPoint>();
                    list.Add(new IntPoint(x, y));
                }
            var rand = wServer.logic.Behavior.Random;
            int placed = 0;
            foreach (ObjectDesc d in kinds)
            {
                List<IntPoint> list;
                WmapTerrain terrain = winterOnce.Contains(d.ObjectId) ? WmapTerrain.RealmEternalFrost : exaltTerrains[d.Terrain];
                if (!ground.TryGetValue(terrain, out list) || list.Count == 0) continue;
                for (int i = 0; i < d.PerRealmMax.Value; i++)
                {
                    IntPoint at = list[rand.Next(list.Count)];
                    for (int k = 0; k < 100 && InBeaconArea(at.X, at.Y); k++) at = list[rand.Next(list.Count)];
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
// Last modified by raymond at 3:30 PM EST December 21st, 2026
