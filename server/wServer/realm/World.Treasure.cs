using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm
{
    public partial class World
    {
        private const string Revealer = "Treasure Revealer";
        private const int RevealerGoneMs = 200;

        private static readonly HashSet<string> treasures = new HashSet<string>
        {
            "Oryx Puppet", "Snakepit Button", "Ruins Lamp", "Lair Spectral Skeleton", "Abyss Idol", "DS Master Rat", "Sunken Treasure",
            "3D Mimic Spawner", "Woodland Swarm Tree", "pD Infested Chest", "Inactive Sarcophagus", "SulfW Warped Ent"
        };

        private readonly Dictionary<int, Entity> revealers = new Dictionary<int, Entity>();

        private void RevealTreasure(Entity entity)
        {
            if (entity.ObjectDesc == null || !treasures.Contains(entity.ObjectDesc.ObjectId)) return;
            if (!Modifiers.Has("FOOUNDTREASURE") && !Modifiers.Has("FOOUNDTREASURE_2")) return;
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(Revealer, out type)) return;
            var e = Entity.Resolve(Manager, type);
            e.Move(entity.X, entity.Y);
            EnterWorld(e);
            seenEverywhere.Add(e);
            revealers[entity.Id] = e;
        }

        private void HideTreasure(Entity entity)
        {
            Entity e;
            if (revealers.Count == 0 || !revealers.Remove(entity.Id, out e)) return;
            Timers.Add(new WorldTimer(RevealerGoneMs, (w, t) => w.LeaveWorld(e)));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
