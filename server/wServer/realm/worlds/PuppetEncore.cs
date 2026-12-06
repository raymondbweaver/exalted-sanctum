using System.Collections.Generic;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class PuppetEncore : World
    {
        public const string MAP = "wServer.realm.worlds.puppetencore.jm";

        internal const float BossX = 16f, BossY = 16f;

        public PuppetEncore()
        {
            Name = "Puppet Master's Encore";
            Background = 0;
            AllowTeleport = false;
            SightRadius = 15;
            SetRemovalMS(60 * 1000);
        }

        internal bool PuppetMasterDead { get; private set; }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Add("Puppet Master v2", BossX, BossY);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new PuppetEncore());
        }

        private static readonly HashSet<string> Helpers = new HashSet<string>
        {
            "HomingFire", "Huntress Trap", "Puppet Clone", "Encore Huntress Statue", "Encore Trickster Statue", "Confuse Puppet Statue",
            "Bleed Puppet Statue", "Encore Huntress", "Encore Trickster", "Confuse Puppet", "Bleed Puppet"
        };

        internal void PuppetMasterDied(Entity host)
        {
            if (PuppetMasterDead) return;
            PuppetMasterDead = true;
            Add("Realm Portal", BossX, BossY + 2f);
            foreach (var e in new List<Entity>(Enemies.Values))
                if (e != host && e.ObjectDesc != null && Helpers.Contains(e.ObjectDesc.ObjectId)) LeaveWorld(e);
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
