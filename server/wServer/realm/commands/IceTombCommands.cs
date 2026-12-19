using System;
using System.Globalization;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class IceTombCommand : Command
    {
        public IceTombCommand() : base("icetomb", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string a = (args ?? "").Trim();
            var words = a.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 0 && words[0] == "drop")
            {
                string season = words.Skip(1).Where(x => x.StartsWith("winter=")).Select(x => x.Substring(7)).FirstOrDefault() ?? "cfg";
                IceTombPortalDrop.WinterSetting = season == "cfg" ? null : season;
                IceTombPortalDrop.ForceNext = true;
                bool dropped = IceTombPortalDrop.Drop(player);
                bool winter = IceTombPortalDrop.Winter();
                IceTombPortalDrop.ForceNext = false;
                IceTombPortalDrop.WinterSetting = null;
                player.SendInfo("ICEDROP dropped=" + (dropped ? "yes" : "no") + " winter=" + (winter ? "on" : "off"));
                return true;
            }
            var w = player.Owner as IceTomb;
            if (words.Length == 0)
            {
                CastleCommand.Go(player, player.Manager.AddWorld(new IceTomb()));
                return true;
            }
            if (w == null)
            {
                player.SendError("Not in the Ice Tomb.");
                return false;
            }
            string extra = "";
            foreach (var word in words)
            {
                if (word == "activator")
                {
                    if (w.Activator is Enemy act && act.Owner == w) act.Damage(player, time, act.HP + 100000, true, false, null);
                }
                else if (word == "wake") w.Wake(time);
                else if (word.Contains("="))
                {
                    var kv = word.Split('=');
                    var who = kv[1].Split(':');
                    var e = Boss(w, who[0]) as Enemy;
                    if (e == null || e.Owner != w) continue;
                    double v = who.Length > 1 && double.TryParse(who[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
                    if (kv[0] == "hit") e.Damage(player, time, (int)v, true, false, null);
                    else if (kv[0] == "hp") { e.HP = Math.Max(1, (int)(e.MaxHP * v)); e.UpdateCount++; }
                    else if (kv[0] == "kill") { e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false); e.Damage(player, time, e.HP + 100000, true, false, null); }
                    else if (kv[0] == "fired") extra += " fired=" + string.Join(",", IceTombFight.Fired(e).Take(24));
                }
            }
            player.SendInfo(w.Info() + extra);
            return true;
        }

        private static Entity Boss(IceTomb w, string who)
        {
            switch (who)
            {
                case "polaris": return w.Bosses[0];
                case "glacius": return w.Bosses[1];
                case "frimar": return w.Bosses[2];
            }
            return null;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
