using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class LoginDayCommand : Command
    {
        public LoginDayCommand() : base("loginday", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.AddLoginDay();
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
