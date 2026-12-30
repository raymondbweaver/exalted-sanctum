using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class SeasonView
    {
        private static SeasonStatePacket state = new SeasonStatePacket();
        private static float at;
        private static SeasonTable table;

        internal static HashSet<int> Claimed { get; private set; } = new HashSet<int>();
        internal static PassDef Pass { get; private set; }

        internal static string Season { get { return SeasonLeft > 0 ? state.Season : ""; } }
        internal static string PassName { get { return state.PassName; } }
        internal static int Bxp { get { return state.Bxp; } }
        internal static long SeasonLeft { get { return Left(state.SeasonSeconds); } }
        internal static long PassLeft { get { return Left(state.PassSeconds); } }

        internal static bool PassOpen { get { return Pass != null && PassLeft > 0; } }

        private static long Left(int seconds) { return seconds <= 0 ? 0 : (long)Mathf.Max(0f, seconds - (Time.realtimeSinceStartup - at)); }

        internal static void On(SeasonStatePacket p)
        {
            state = p;
            at = Time.realtimeSinceStartup;
            Claimed = p.ClaimedNumbers();
            Pass = Table.Pass(p.Pass);
        }

        private static SeasonTable Table
        {
            get
            {
                if (table == null)
                {
                    try { table = SeasonTable.ParseText(AssetFiles.ReadText("Data/exalt_seasons.xml")); }
                    catch (System.Exception ex) { Debug.LogWarning("exalt_seasons.xml: " + ex.Message); table = new SeasonTable(); }
                }
                return table;
            }
        }

        internal static bool Claimable(PassMilestone m) { return PassOpen && Pass.Claimable(m, Bxp, Claimed); }
        internal static bool AnyClaimable { get { return PassOpen && Pass.Milestones.Any(Claimable); } }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
