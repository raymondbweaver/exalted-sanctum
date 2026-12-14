using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class DavyJonesCommand : Command
    {
        public DavyJonesCommand() : base("davy", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var locker = int.TryParse((args ?? "").Trim(), out seed) ? new DavyJonesLocker(seed) : new DavyJonesLocker();
            CastleCommand.Go(player, player.Manager.AddWorld(locker));
            return true;
        }
    }

    internal class DavyJonesInfoCommand : Command
    {
        public DavyJonesInfoCommand() : base("davyinfo", 7) { }

        private static readonly System.Collections.Generic.KeyValuePair<string, string>[] HallKinds =
        {
            Kind("lil", "Lil' Ghost Pirate"), Kind("spirit", "Violent Spirit"), Kind("rat", "GhostShip Rat"), Kind("roger", "Ghost of Roger"),
            Kind("fish", "School of Ghostfish"), Kind("zjr", "Zombie Pirate Jr"), Kind("zsr", "Zombie Pirate Sr"), Kind("soul", "Lost Soul")
        };

        private static System.Collections.Generic.KeyValuePair<string, string> Kind(string k, string v) { return new System.Collections.Generic.KeyValuePair<string, string>(k, v); }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var locker = player.Owner as DavyJonesLocker;
            if (locker == null || locker.Layout == null)
            {
                player.SendError("Not in Davy Jones' Locker.");
                return false;
            }
            var s = locker.Layout;
            var b = new StringBuilder("DAVY");
            b.AppendFormat(" seed={0} rooms={1} halltiles={2} spawn={3},{4} boss={5},{6}", locker.Seed, s.Rooms.Count, s.HallTiles,
                s.SpawnX, s.SpawnY, s.BossX, s.BossY);
            b.Append(" keys=" + string.Join(";", Enumerable.Range(0, 4).Select(k => DavyJonesMapGenerator.Colours[k] + ":" + s.KeySpots[k][0] + "," + s.KeySpots[k][1])));
            b.Append(" held=" + new string(Enumerable.Range(0, 4).Where(k => locker.Held[k]).Select(k => DavyJonesMapGenerator.Colours[k]).ToArray()));
            b.AppendFormat(" doors={0} open={1} locks={2} treasures={3}", locker.Doors.Count, locker.Doors.Count(d => d.Open),
                locker.Doors.Count(d => d.Lock != null && d.Lock.Owner == locker), s.Treasures);
            var davy = locker.Davy;
            if (davy == null || davy.Owner != locker) b.Append(locker.DavyDead ? " davy=dead" : " davy=none");
            else
            {
                var e = davy as Enemy;
                b.AppendFormat(" davy={0},{1} style={2} size={3} invulnerable={4} invincible={5} hp={6}/{7}", (int)davy.X, (int)davy.Y,
                    davy.PresentationStyle ?? "", davy.Size, davy.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0,
                    davy.HasConditionEffect(ConditionEffects.Invincible) ? 1 : 0, e != null ? e.HP : 0, e != null ? e.MaxHP : 0);
            }
            int lit = locker.Enemies.Values.Count(x => x.ObjectDesc?.ObjectId == "Ghost Lanturn On");
            int unlit = locker.Enemies.Values.Count(x => x.ObjectDesc?.ObjectId == "Ghost Lanturn Off");
            int pirates = locker.Enemies.Values.Count(x => x.ObjectDesc?.ObjectId == "Ghost Pirate Sr");
            b.AppendFormat(" lit={0} unlit={1} pirates={2}", lit, unlit, pirates);
            int dormant = 0, awake = 0;
            foreach (var x in locker.Enemies.Values)
            {
                string n = x.ObjectDesc?.ObjectId;
                if (n != "Violent Spirit" && n != "Lil' Ghost Pirate") continue;
                if (x.Size == 0) dormant++;
                else awake++;
            }
            b.AppendFormat(" dormant={0} respawners={1}", dormant, awake);
            b.Append(" alive=" + string.Join(",", HallKinds.Select(k =>
            {
                var all = locker.Enemies.Values.Where(x => x.ObjectDesc?.ObjectId == k.Value).ToList();
                return k.Key + ":" + (k.Key == "lil" || k.Key == "spirit" ? all.Count(x => x.Size > 0) + "/" + all.Count(x => x.Size == 0) : all.Count.ToString());
            })));
            b.AppendFormat(" copies={0} lilwakes={1} spiritwakes={2} lilnearms={3} lilnear5ms={4}", locker.CopiesMade, locker.LilWakes, locker.SpiritWakes, locker.LilNearMs, locker.LilNear5Ms);
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "halls")
                player.SendInfo("HALLS " + string.Join(";", s.Halls.Select(h => string.Join(",", h))));
            if ((args ?? "").Trim() == "rooms")
                foreach (var d in locker.Doors)
                {
                    var r = d.Room;
                    var t = r.DoorTiles();
                    player.SendInfo(string.Format("ROOM {0} {1} door={2}:{3},{4}:{5},{6} lock={7},{8} mid={9},{10} open={11} key={12} treasure={13}",
                        r.Colour, r.Kind, r.Side, t[0][0], t[0][1], t[1][0], t[1][1], r.LockX, r.LockY, r.MidX, r.MidY, d.Open ? 1 : 0,
                        r.HasKey ? DavyJonesMapGenerator.Colours[r.Key].ToString() : "-", r.HasTreasure ? 1 : 0));
                }
            return true;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
