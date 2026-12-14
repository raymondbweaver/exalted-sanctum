using System;
using System.Globalization;
using System.Linq;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SpawnOriginCommand : Command
    {
        public SpawnOriginCommand() : base("spawnorigin", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float x, y, r;
            if (parts.Length != 3 || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                || !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out r))
            {
                player.SendError("Usage: /spawnorigin <x> <y> <r>");
                return false;
            }
            var found = player.Owner.Enemies.Values.Where(e => (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y) <= r * r).ToList();
            player.SendInfo("spawnorigin: " + found.Count + " within " + r.ToString(CultureInfo.InvariantCulture));
            foreach (var e in found)
            {
                var home = e.SpawnPoint;
                player.SendInfo(string.Format(CultureInfo.InvariantCulture, "spawnorigin: {0} {1} at {2:0.0},{3:0.0} from {4:0.0},{5:0.0}",
                    e.Id, e.ObjectDesc?.ObjectId, e.X, e.Y, home.X, home.Y));
            }
            return true;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
