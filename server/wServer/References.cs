using wServer.realm.entities;

namespace wServer
{
    public static class References
    {
        public static bool NameIsServerEligible(this string name)
        {
            switch (name)
            {
                case "$Bledixon$":
                case "Quest":
                case "Thessal":
                case "Lunar":
                case "Jade":
                case "Jiz":
                case "Miniguy":
                case "AnfeLives":
                case "Heaven":
                case "Crisp":
                case "Antidote":
                case "Skilly":
                case "KinkyInky":
                case "ehide":
                case "JohnMH":
                    return true;
            }
            return false;
        }

        public static bool IsServerDev(this Player player)
        {
             return player.Client.Account.Rank == 7;
        }

        public static bool IsServerGM(this Player player)
        {
            return player.Client.Account.Rank > 5 && player.Client.Account.Rank < 8;
        }

        public static bool IsServerHighStaff(this Player player)
        {
            return player.Client.Account.Rank > 5 && player.Client.Account.Rank < 8;
        }

        public static bool IsServerEligible(this Player player)
        {
            return player.Client.Account.Rank > 5 && player.Client.Account.Rank < 8;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
