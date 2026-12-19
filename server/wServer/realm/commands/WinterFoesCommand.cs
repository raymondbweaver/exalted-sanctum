using wServer.logic.behaviors;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class WinterFoesCommand : Command
    {
        public WinterFoesCommand() : base("winterfoes", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Trim().Split(' ');
            if (words[0] == "arm")
            {
                string season = words.Length > 1 && words[1].StartsWith("winter=") ? words[1].Substring(7) : "cfg";
                IceTombPortalDrop.WinterSetting = season == "cfg" ? null : season;
                IceTombPortalDrop.ForceNext = true;
            }
            else if (words[0] == "disarm")
            {
                IceTombPortalDrop.WinterSetting = null;
                IceTombPortalDrop.ForceNext = false;
            }
            else
            {
                player.SendError("Usage: /winterfoes arm winter=on|off|cfg, /winterfoes disarm");
                return false;
            }
            player.SendInfo("WINTERFOES armed=" + (IceTombPortalDrop.ForceNext ? "yes" : "no") + " winter=" +
                (IceTombPortalDrop.Winter() ? "on" : "off"));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
