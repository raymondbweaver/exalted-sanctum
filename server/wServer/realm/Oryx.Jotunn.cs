using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.setpieces;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public const string Jotunn = "Jotunn";
        public const double JotunnMark = 0.75;
        private const string JotunnSpawner = "Jotunn Spawner";
        private bool jotunnPassed, jotunnDue;

        public const string RealmPresent = "Oryxmas Realm Present";
        public const int PresentsAfterMs = 10 * 60 * 1000;
        public const int PresentsPerBiome = 3;
        private static readonly WmapTerrain[] AdeptBiomes =
        {
            WmapTerrain.RealmHauntedHallows, WmapTerrain.RealmDeadChurch, WmapTerrain.RealmAbandonedCity, WmapTerrain.RealmSpriteForest,
            WmapTerrain.RealmCoralReefs, WmapTerrain.RealmShipwreckCove, WmapTerrain.RealmRisenHell,
        };
        private long firstTick = -1;
        private int presentsLaid = -1;

        private static Encounter JotunnEncounter()
        {
            return new Encounter { Name = Jotunn, SetPiece = new JotunnSetPiece(), Biome = WmapTerrain.RealmRunicTundra, MaxPerRealm = 1, EventOnly = true };
        }

        private IntPoint? JotunnSpot(Encounter evt)
        {
            if (evt.Name != Jotunn) return null;
            Enemy spawner = world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == JotunnSpawner);
            if (spawner == null) return null;
            int half = (evt.SetPiece.Size - 1) / 2;
            return new IntPoint((int)spawner.X - half, (int)spawner.Y - half);
        }

        private void JotunnTick(RealmTime time)
        {
            if (firstTick < 0) firstTick = time.tickCount;
            if (presentsLaid < 0 && time.tickCount - firstTick >= world.Manager.Logic.TicksFor(PresentsAfterMs)) LayPresents();
            if (!jotunnPassed && Score >= ScoreGoal * JotunnMark)
            {
                jotunnPassed = true;
                jotunnDue = true;
            }
            if (!jotunnDue || time.tickCount % world.Manager.Logic.TicksFor(1000) != 0) return;
            Encounter j = events.Find(e => e.Name == Jotunn);
            if (j == null || j.Spawned >= j.MaxPerRealm) { jotunnDue = false; return; }
            if (SpawnEvent(j) != null) jotunnDue = false;
        }

        public int LayPresents()
        {
            presentsLaid = 0;
            ushort type;
            if (!world.Manager.GameData.IdToObjectType.TryGetValue(RealmPresent, out type)) return 0;
            var ground = new Dictionary<WmapTerrain, List<IntPoint>>();
            foreach (WmapTerrain b in AdeptBiomes) ground[b] = new List<IntPoint>();
            for (int y = 0; y < world.Map.Height; y++)
                for (int x = 0; x < world.Map.Width; x++)
                {
                    WmapTile tile = world.Map[x, y];
                    List<IntPoint> list;
                    if (tile.ObjType == 0 && ground.TryGetValue(tile.Terrain, out list) && world.IsPassable(x, y) && !RealmSetpieces.InBeaconArea(x, y))
                        list.Add(new IntPoint(x, y));
                }
            foreach (var kv in ground)
                for (int i = 0; i < PresentsPerBiome && kv.Value.Count > 0; i++)
                {
                    IntPoint at = kv.Value[rand.Next(kv.Value.Count)];
                    Entity present = Entity.Resolve(world.Manager, type);
                    present.Move(at.X + 0.5f, at.Y + 0.5f);
                    var enemy = present as Enemy;
                    if (enemy != null) enemy.Terrain = WmapTerrain.None;
                    world.EnterWorld(present);
                    world.SeenEverywhere.Add(present);
                    presentsLaid++;
                }
            log.InfoFormat("Oryx laid {0} Oryxmas Realm Presents in realm {1}", presentsLaid, world.Id);
            return presentsLaid;
        }

        public List<string> JotunnLines()
        {
            Encounter j = events.Find(e => e.Name == Jotunn);
            Enemy spawner = world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == JotunnSpawner);
            int presents = world.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == RealmPresent);
            return new List<string>
            {
                string.Format("Jotunn: realm {0}; offered {1}; spawned {2} of {3}; mark passed {4}; spawner {5}; score {6} of {7}",
                    world.Winter ? "winter" : "not winter", j != null ? "yes" : "no", j != null ? j.Spawned : 0, j != null ? j.MaxPerRealm : 0,
                    jotunnPassed ? "yes" : "no", spawner != null ? string.Format("{0:0.0},{1:0.0}", spawner.X, spawner.Y) : "none", Score, ScoreGoal),
                string.Format("Presents: laid {0}; standing {1}; seen everywhere {2}", presentsLaid, presents,
                    world.SeenEverywhere.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == RealmPresent)),
            };
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
