using System;
using System.IO;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class DeadwaterDocks : World
    {
        private readonly int mapSeed;

        public DeadwaterDocks() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal DeadwaterDocks(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Deadwater Docks";
            SetMusic("The_Hempen_Jig");
            Background = 0;
            Difficulty = 5;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        internal int MapSeed { get { return mapSeed; } }
        internal int JonCannonKind;
        internal DeadwaterDocksMapGenerator.Summary Layout { get; private set; }

        internal bool CannonAngle(int x, int y, out double angle)
        {
            angle = 0;
            return Layout != null && Layout.CannonAngles.TryGetValue(DeadwaterDocksMapGenerator.Summary.Key(x, y), out angle);
        }

        protected override void Init()
        {
            DeadwaterDocksMapGenerator.Summary summary;
            var map = DeadwaterDocksMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            bool rave = Modifiers.Has("CRABRAVE") || Modifiers.Has("CRABRAVE_1");
            for (int i = 0; i < (rave ? CrabRaveCrabs : 1); i++)
            {
                var spot = GetRandomTile(TileRegion.Enemy);
                if (spot.X == 0 && spot.Y == 0) return;
                var crab = Entity.Resolve(Manager, rave ? "DWD Mini Krabs" : "DWD Mr Krabs");
                crab.Move(spot.X + 0.5f, spot.Y + 0.5f);
                EnterWorld(crab);
            }
        }

        public const int CrabRaveCrabs = 6;

        public override void LeaveWorld(Entity entity)
        {
            var barrel = entity as StaticObject;
            bool blows = barrel != null && barrel.HP <= 0 && barrel.ObjectDesc?.ObjectId == "DWD Barrel Explosive";
            float x = entity.X, y = entity.Y;
            base.LeaveWorld(entity);
            if (!blows) return;
            var blast = Entity.Resolve(Manager, "DWD Barrel Explosion");
            blast.Move(x, y);
            EnterWorld(blast);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new DeadwaterDocks());
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
