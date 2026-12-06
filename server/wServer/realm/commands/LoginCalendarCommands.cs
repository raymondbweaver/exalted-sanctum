using wServer.realm.entities;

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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
