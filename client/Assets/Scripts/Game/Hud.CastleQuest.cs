using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public const string CastleQuestLine = "Defeat <color=#00FF00>Oryx the Mad God</color> in his castle.";
        public const string CastleQuestDoneLine = "<color=#A7A7A7>Defeat Oryx the Mad God in his castle.</color>";
        private const string OryxName = "Oryx the Mad God";
        private string lastRealm;
        private bool castleDone, inCastle;
        public string CastleLineShown = "";

        public static bool IsCastle(string mapName) { return mapName == "Oryx's Castle" || mapName == "Oryx's Chamber"; }

        public void OnVictory(string boss, string mapName)
        {
            if (IsCastle(mapName) && boss == OryxName) castleDone = true;
        }

        private bool CastleState(string mapName, bool realm)
        {
            if (realm) lastRealm = mapName;
            bool castle = IsCastle(mapName);
            if (castle && !inCastle) castleDone = false;
            inCastle = castle;
            return castle;
        }

        private float DrawCastleLines(float y)
        {
            if (!string.IsNullOrEmpty(lastRealm))
            {
                if (realmLineFor != lastRealm) { realmLineFor = lastRealm; realmLine = "Free \"" + lastRealm + "\" from Oryx's Minions!"; }
                HudArt.Text(new Rect(4, y + 12f, 300, 14), realmLine, 14f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Numbers);
                y += 18f;
            }
            else y += 4f;
            y += 2f + 6f;
            string line = castleDone ? CastleQuestDoneLine : CastleQuestLine;
            var box = new Rect(10, y - 1f, 18, 18);
            if (castleDone) AtlasSliced(box, "quests_checkbox_done", Color.white);
            else HudArt.Sliced(box, "quests_checkbox");
            HudArt.Text(new Rect(34, y - 2.5f, 300, 21), line, 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            if (Event.current.type == EventType.Repaint) CastleLineShown = line;
            return y + 16f;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
