using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class PuppetEncore : DungeonWorld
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
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
