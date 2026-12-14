using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class WinterNexus : World
    {
        public const string MAP = "wServer.realm.worlds.winternexus.jm";
        public const string MUSIC = "Fountains_in_Winter";

        private readonly Dictionary<World, Portal> mirrors = new Dictionary<World, Portal>();
        private readonly Random rand = new Random();

        public WinterNexus()
        {
            Name = "Winter Nexus";
            Background = 2;
            Difficulty = 0;
            SetMusic(MUSIC);
            AllowNexus = true;
            PvP = false;
            SightRadius = ExtendedSightRadius;
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Manager == null || Map == null) return;
            if (time.tickCount % Manager.Logic.TicksFor(1000) == 0) MirrorRealmPortals();
        }

        private void MirrorRealmPortals()
        {
            var live = Manager.Monitor.portals;
            foreach (var gone in mirrors.Keys.Where(w => !live.ContainsKey(w)).ToList())
            {
                LeaveWorld(mirrors[gone]);
                mirrors.Remove(gone);
            }
            foreach (var pair in live)
            {
                Portal mine;
                if (!mirrors.TryGetValue(pair.Key, out mine))
                {
                    var spots = new List<IntPoint>();
                    for (int y = 0; y < Map.Height; y++)
                        for (int x = 0; x < Map.Width; x++)
                            if (Map[x, y].Region == TileRegion.Realm_Portals && !mirrors.Values.Any(p => (int) p.X == x && (int) p.Y == y))
                                spots.Add(new IntPoint(x, y));
                    if (spots.Count == 0) return;
                    var at = spots[rand.Next(spots.Count)];
                    mine = new Portal(Manager, pair.Value.ObjectType, null) { Size = 80, WorldInstance = pair.Key, Name = pair.Value.Name };
                    var realm = pair.Key as GameWorld;
                    if (realm != null && realm.OpenedAt > 0) mine.MarkOpened(DateTimeOffset.FromUnixTimeSeconds(realm.OpenedAt).UtcDateTime);
                    mine.Move(at.X + 0.5f, at.Y + 0.5f);
                    EnterWorld(mine);
                    mirrors[pair.Key] = mine;
                }
                if (mine.Name != pair.Value.Name) { mine.Name = pair.Value.Name; mine.UpdateCount++; }
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
