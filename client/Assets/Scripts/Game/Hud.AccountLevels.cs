using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public const string AccountClaimLine = "You have Account Level rewards to claim";
        private static readonly Color AccountClaimYellow = new Color32(0xFF, 0xC0, 0x00, 255);

        private int alxpFrame = -1, alxpAccount = -1, alxpEarnedSeen = -1;
        private static readonly List<KeyValuePair<float, long>> alxpSeen = new List<KeyValuePair<float, long>>();

        internal static int UnclaimedAccountLevels(WorldObject me)
        {
            int claimed;
            if (me == null || !me.Stats.TryGetValue(StatsType.AccountLevel, out claimed)) return 0;
            return Mathf.Max(0, Sidebar.AccountTrack.LevelFor(Stat(me, StatsType.AccountXp)) - claimed);
        }

        private void WatchAccountXp(WorldObject me)
        {
            if (me == null || Time.frameCount == alxpFrame) return;
            alxpFrame = Time.frameCount;
            int account = Stat(me, StatsType.AccountId);
            int xp;
            if (!me.Stats.TryGetValue(StatsType.AccountXp, out xp)) return;
            int earned = Sidebar.AccountTrack.LevelFor(xp);
            if (account != alxpAccount) { alxpAccount = account; alxpEarnedSeen = earned; alxpSeen.Clear(); }
            if (alxpSeen.Count == 0 || alxpSeen[alxpSeen.Count - 1].Value != xp)
            {
                alxpSeen.Add(new KeyValuePair<float, long>(Time.time, xp));
                while (alxpSeen.Count > 2 && alxpSeen[1].Key <= Time.time - 5f) alxpSeen.RemoveAt(0);
            }
            for (int level = alxpEarnedSeen + 1; level <= earned; level++) Notices.Add("Reached Account Level " + level, Notices.Kind.LevelUp);
            alxpEarnedSeen = earned;
        }

        internal static long AccountXpBefore(float now)
        {
            if (alxpSeen.Count == 0) return -1;
            long before = alxpSeen[0].Value;
            foreach (var p in alxpSeen) if (p.Key <= now - 5f) before = p.Value;
            return before;
        }

        private float DrawAccountLevelLines(WorldObject me, string mapName, float y)
        {
            WatchAccountXp(me);
            if (mapName != "Nexus" || UnclaimedAccountLevels(me) == 0) return y;
            HudArt.Text(new Rect(4, y + 2f, 300, 16), AccountClaimLine, 14f, AccountClaimYellow, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            return y + 20f;
        }

        private void DrawAccountBadge(Rect r, WorldObject me)
        {
            int n = UnclaimedAccountLevels(me);
            if (n <= 0) return;
            var b = new Rect(r.xMax - 12f, r.y - 4f, 16f, 16f);
            AtlasIconTinted(b, "circle", new Color32(0xF2, 0x6B, 0x1D, 255));
            HudArt.Text(b, n > 9 ? "9+" : n.ToString(), 11f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Numbers);
        }

        internal static void AccountLevelTip(WorldObject me, out string title, out string text)
        {
            var track = Sidebar.AccountTrack;
            long xp = Stat(me, StatsType.AccountXp), into, span;
            int level = track.LevelFor(xp);
            track.Progress(xp, out into, out span);
            title = "Account Level " + level;
            text = span > 0 ? into + "/" + span : "MAX ALXP";
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
