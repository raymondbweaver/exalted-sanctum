using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class HighTechTerrorCommand : Command
    {
        public HighTechTerrorCommand() : base("htt", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            if (args.Length == 0)
            {
                CastleCommand.Go(player, player.Manager.AddWorld(new HighTechTerror()));
                return true;
            }
            var w = player.Owner as HighTechTerror;
            if (w == null)
            {
                player.SendError("Not in a High Tech Terror.");
                return false;
            }
            if (args == "info")
            {
                var counts = w.Enemies.Values.Cast<Entity>().Concat(w.StaticObjects.Values)
                    .Where(e => e.ObjectDesc != null && (e.ObjectDesc.ObjectId.StartsWith("HTT ") || e.ObjectDesc.ObjectId == "F.E.R.A.L."))
                    .GroupBy(e => e.ObjectDesc.ObjectId).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count());
                player.SendInfo("htt: " + string.Join(", ", counts));
                return true;
            }
            foreach (var word in args.Split(' '))
            {
                if (word == "state") continue;
                if (word == "wake") { w.Wake(time.tickTimes); continue; }
                var kv = word.Split('=');
                if (kv.Length != 2 || (kv[0] != "hit" && kv[0] != "kill"))
                {
                    player.SendError("Usage: /htt [info | state | wake | hit=WHO:N | kill=WHO]");
                    return false;
                }
                string who = kv[1];
                int amount = 0;
                if (kv[0] == "hit")
                {
                    int c = who.LastIndexOf(':');
                    if (c < 0 || !int.TryParse(who.Substring(c + 1), out amount)) { player.SendError("hit=WHO:N"); return false; }
                    who = who.Substring(0, c);
                }
                var targets = Find(w, who).OfType<Enemy>().Where(e => e.Owner == w).ToList();
                if (targets.Count == 0) { player.SendError("No " + who + " here."); return false; }
                foreach (var e in targets)
                    e.Damage(player, time, kv[0] == "kill" ? e.HP + 100000 : amount, true, false, null);
                w.Step(time);
            }
            player.SendInfo(w.Info());
            return true;
        }

        private static IEnumerable<Entity> Find(HighTechTerror w, string who)
        {
            if (who == "boss") return new[] { w.Boss };
            if (who == "middle") return new[] { w.MiddleSwitch };
            if (who == "aegis") return w.Aegis.Where(a => a != null && !a.HasConditionEffect(ConditionEffects.Invulnerable)).Take(1);
            if (who == "defend") return w.Enemies.Values.Where(e => e.ObjectDesc.ObjectId.EndsWith(" Defend"));
            if (who.StartsWith("switch:"))
            {
                string way = who.Substring(7);
                int i = System.Array.FindIndex(HighTechTerror.Vats, v => v.Way == way);
                return i < 0 ? new Entity[0] : new[] { w.Switches[i] };
            }
            return new Entity[0];
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
