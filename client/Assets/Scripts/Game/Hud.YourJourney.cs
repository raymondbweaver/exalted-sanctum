using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public enum Journey { CompleteMission = 5, PutItemInVault = 7, CompleteTinkererQuest = 10, OpenEnchanter = 30 }

        private static readonly KeyValuePair<Journey, string>[] JourneySteps =
        {
            new KeyValuePair<Journey, string>(Journey.CompleteTinkererQuest, "Complete a <color=#ff8800>Daily Quest</color> for the <color=#ff8800>Tinkerer</color>"),
            new KeyValuePair<Journey, string>(Journey.CompleteMission, "Complete and claim a <color=#ff8800>Mission</color>"),
            new KeyValuePair<Journey, string>(Journey.PutItemInVault, "Save any item in the <color=#ff8800>Vault Chest</color>"),
            new KeyValuePair<Journey, string>(Journey.OpenEnchanter, "Go to the <color=#ff8800>Enchanter</color> in the Vault"),
        };
        public const string LevelStepLine = "Reach <color=#A862F4>Level 20</color> and become stronger.";
        private const int JourneyRows = 5;

        private static int journeyAccount = -1;
        private static int vaultSeenId = -1, vaultSeenCount = -1;
        private bool journeyClosed;
        private readonly List<string> journeyLines = new List<string>();

        private static string JourneyKey(int account, Journey j) { return "TutJourneySave." + account + "." + (int)j; }

        public static bool JourneyDoneFor(int account, Journey j) { return account >= 0 && PlayerPrefs.GetInt(JourneyKey(account, j), 0) == 1; }

        public static void JourneyDone(Journey j)
        {
            if (journeyAccount < 0 || JourneyDoneFor(journeyAccount, j)) return;
            PlayerPrefs.SetInt(JourneyKey(journeyAccount, j), 1);
            PlayerPrefs.Save();
        }

        public static void JourneyReset(int account)
        {
            foreach (var s in JourneySteps) PlayerPrefs.DeleteKey(JourneyKey(account, s.Key));
        }

        public static void JourneySaw(ServerPacket p)
        {
            var qr = p as QuestRedeemResponsePacket;
            if (qr != null && qr.Ok) { JourneyDone(Journey.CompleteTinkererQuest); return; }
            var mr = p as ClaimMissionResultPacket;
            if (mr != null && mr.Success) { JourneyDone(Journey.CompleteMission); return; }
            var vc = p as VaultContentPacket;
            if (vc == null) return;
            int n = 0;
            if (vc.Items != null) foreach (var i in vc.Items) if (i >= 0) n++;
            if (vc.ObjectId == vaultSeenId && n > vaultSeenCount) JourneyDone(Journey.PutItemInVault);
            vaultSeenId = vc.ObjectId; vaultSeenCount = n;
        }

        private List<string> JourneyLines(int account, int level)
        {
            journeyLines.Clear();
            if (level > 0 && level < 20) journeyLines.Add(LevelStepLine);
            foreach (var s in JourneySteps)
                if (journeyLines.Count < JourneyRows && account >= 0 && !JourneyDoneFor(account, s.Key)) journeyLines.Add(s.Value);
            return journeyLines;
        }

        private bool HasJourney(WorldObject me, int level)
        {
            journeyAccount = me != null ? Stat(me, StatsType.AccountId) : -1;
            return JourneyLines(journeyAccount, level).Count > 0;
        }

        private float DrawJourney(float y, int level, Vector2 vm)
        {
            var lines = journeyLines;
            HudArt.Sliced(new Rect(4f, y, 220f, 2f), "tooltip_separateLine", new Color32(0x7B, 0x7C, 0x7D, 255));
            var button = new Rect(-2f, y + 1.4f, 28f, 28f);
            var arrowArt = HudArt.Texture("quests_arrow_bordered");
            if (arrowArt != null) GuiBatch.DrawTextureWithTexCoords(new Rect(button.center.x - 18f, button.center.y - 18f, 36, 36), arrowArt, journeyClosed ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 1f, -1f, -1f));
            HudArt.Text(new Rect(26.1f, y + 5.4f, 195.1f, 24f), "Your Journey", 20f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            if (button.Contains(vm) && Event.current.type == EventType.MouseDown && Event.current.button == 0) { journeyClosed = !journeyClosed; Event.current.Use(); }
            if (journeyClosed) return y + 31.8f;
            float row = y + 31.8f;
            foreach (var line in lines)
            {
                HudArt.Sliced(new Rect(10f, row - 1f, 18f, 18f), "quests_checkbox");
                HudArt.Text(new Rect(34f, row - 2.5f, 300f, 21f), line, 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
                row += 24f;
            }
            return row - 6f;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
