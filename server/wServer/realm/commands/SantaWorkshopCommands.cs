using System;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;
using wServer.networking.handlers;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SantaWorkshopCommand : Command
    {
        public SantaWorkshopCommand() : base("santa", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 0 && words[0].StartsWith("key="))
            {
                string season = words[0].Substring(4);
                UsePortalPacketHandler.WinterSetting = season == "cfg" ? null : season;
                bool winter = UsePortalPacketHandler.SeasonRefusal(0x3cce, player.Manager) == null;
                player.SendInfo("SANTAKEY winter=" + (winter ? "on" : "off"));
                return true;
            }
            var w = player.Owner as SantaWorkshop;
            if (words.Length == 0)
            {
                CastleCommand.Go(player, player.Manager.AddWorld(new SantaWorkshop()));
                return true;
            }
            if (w == null)
            {
                player.SendError("Not in Santa's Workshop.");
                return false;
            }
            foreach (var word in words)
            {
                var kv = word.Split('=');
                if (kv.Length != 2) continue;
                if (kv[0] == "break")
                {
                    int room = Array.IndexOf(SantaWorkshop.RoomNames, kv[1]);
                    if (room < 0) continue;
                    foreach (var e in w.Enemies.Values.Where(e => SantaWorkshop.RoomOf(e.ObjectDesc.ObjectId) == room).ToList())
                        e.Damage(player, time, e.HP + 100000, true, false, null);
                }
                else if (kv[0] == "skip")
                {
                    int s;
                    if (int.TryParse(kv[1], out s)) w.Skip(s);
                }
            }
            player.SendInfo(w.Info());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
