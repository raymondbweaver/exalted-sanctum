using System;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class PetSetCommand : Command
    {
        public PetSetCommand() : base("petset", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var done = words.Length == 0 ? null : player.AdminPet(words);
            if (done == null)
            {
                player.SendHelp("Usage: /petset level <1-100>, /petset rarity <0-4>, /petset ability <1-3> <name, e.g. Heal>, /petset yard <1-5>, /petset hurt <HP and MP to lose>, /petset values (the following pet's ability numbers at its levels), /petset stasis <seconds>");
                return false;
            }
            player.SendInfo(done);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
