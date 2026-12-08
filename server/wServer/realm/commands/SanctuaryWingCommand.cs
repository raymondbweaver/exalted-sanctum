using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SanctuaryWingCommand : Command
    {
        public SanctuaryWingCommand() : base("wing", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as OryxSanctuary;
            if (w == null)
            {
                player.SendError("Only in Oryx's Sanctuary");
                return false;
            }
            int room;
            if (int.TryParse((args ?? "").Trim(), out room) && room >= 1 && room <= 3)
                player.SendInfo("wing: room " + room + ", " + w.ClearRoom(room, player, time) + " killed");
            player.SendInfo("wing: " + string.Join("; ", Enumerable.Range(1, 3).Select(r =>
                w.Wing == "east" && r != 2 ? "room " + r + " " + w.RoomLeft(r) + " left, " + (w.RoomOpen(r) ? "cleared" : "no gate") :
                "room " + r + " " + w.RoomLeft(r) + " left, gate " + (w.RoomOpen(r) ? "open" : "shut") +
                (w.Wing == "south" ? " at y " + OryxSanctuary.SouthGateRows[r - 1] : w.Wing == "north" ? " at y " + OryxSanctuary.NorthGateRows[r - 1] :
                    w.Wing == "east" ? " at y " + OryxSanctuary.EastGateRow : " at x " + OryxSanctuary.GateColumns[r - 1]))) + " (" + w.Wing + " wing)");
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
