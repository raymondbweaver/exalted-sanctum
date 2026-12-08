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
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
