using System.Diagnostics;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public static class PosLog
    {

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Tick(NewTickPacket t)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Update(UpdatePacket u)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Goto(GotoPacket g)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
