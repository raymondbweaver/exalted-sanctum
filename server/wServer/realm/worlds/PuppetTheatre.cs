using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class PuppetTheatre : World
    {
        private readonly int mapSeed;

        public PuppetTheatre() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal PuppetTheatre(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Puppet Master's Theatre";
            SetMusic("Marionette");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal PuppetTheatreMapGenerator.Summary Layout { get; private set; }
        internal int Seed { get { return mapSeed; } }
        internal bool PuppetMasterDead { get; private set; }
        internal int OryxPuppetsDead { get; private set; }

        protected override void Init()
        {
            PuppetTheatreMapGenerator.Summary summary;
            var map = PuppetTheatreMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new PuppetTheatre());
        }

        private static readonly string[] Helpers = { "Puppet Wizard 2", "Puppet Knight 2", "Puppet Priest", "Puppet Priest 2", "False Puppet Master" };

        internal void PuppetMasterDied(Entity host)
        {
            if (PuppetMasterDead) return;
            PuppetMasterDead = true;
            Add("Realm Portal", Layout.BossX + 0.5f, Layout.BossY + 5.5f);
            RemoveAll(Helpers);
        }

        internal void OryxPuppetDied(Entity host)
        {
            OryxPuppetsDead++;
            foreach (var e in new List<Entity>(Enemies.Values))
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Mini Guardian Element" && e.Dist(host) < 12) LeaveWorld(e);
        }

        private void RemoveAll(string[] names)
        {
            var set = new HashSet<string>(names);
            foreach (var e in new List<Entity>(Enemies.Values))
                if (e.ObjectDesc != null && set.Contains(e.ObjectDesc.ObjectId)) LeaveWorld(e);
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
