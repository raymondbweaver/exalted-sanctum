using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public Action OpenBattlePass;

        private static readonly Color32 ScYellow = new Color32(0xFA, 0xF2, 0x3D, 255), ScOrange = new Color32(0xFF, 0xAA, 0x00, 255), ScBar = new Color32(0xDD, 0xB3, 0x06, 255),
            ScBarBack = new Color32(0x53, 0x53, 0x53, 255), ScBack = new Color32(0x10, 0x08, 0x08, 0x80);

        private int cardBxp = -1;
        private PassDef cardPass;
        private string cardCount = "", cardNext = "";
        private float cardPart;

        private float DrawSeasonCard(string mapName, float y, Vector2 mouse)
        {
            if (!ShowsResources(mapName) || SeasonView.Season.Length == 0) return 0f;
            bool pass = SeasonView.PassOpen;
            var card = new Rect(11f, y - 2f, 220f, pass ? 63f : 20f);
            Fill(card, ScBack);
            HudArt.Text(new Rect(17.8f, y - 1f, 150f, 17f), SeasonView.Season, 15f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers, 10f);
            HudArt.Text(new Rect(152f, y - 1f, 70f, 17f), Sidebar.MissionTimeText(SeasonView.SeasonLeft), 15f, ScYellow, TextAnchor.MiddleRight, HudArt.Look.Numbers);
            if (!pass) return 22f;
            NoteCard();
            var row = new Rect(12f, y + 15.6f, 216f, 43.4f);
            if (SeasonView.AnyClaimable)
            {
                var c = Color.Lerp(ScYellow, Color.white, Mathf.PingPong(Time.unscaledTime * 2f, 1f));
                Fill(new Rect(row.x, row.y, row.width, 1.6f), c); Fill(new Rect(row.x, row.yMax - 1.6f, row.width, 1.6f), c);
                Fill(new Rect(row.x, row.y, 1.6f, row.height), c); Fill(new Rect(row.xMax - 1.6f, row.y, 1.6f, row.height), c);
            }
            HudArt.Text(new Rect(17.8f, y + 19f, 150f, 17f), SeasonView.PassName, 15f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers, 10f);
            HudArt.Text(new Rect(152f, y + 19f, 70f, 17f), Sidebar.MissionTimeText(SeasonView.PassLeft), 15f, ScOrange, TextAnchor.MiddleRight, HudArt.Look.Numbers);
            var bar = new Rect(17.8f, y + 38f, 205f, 16f);
            Fill(bar, ScBarBack);
            if (cardPart > 0f) Fill(new Rect(bar.x, bar.y, bar.width * cardPart, bar.height), ScBar);
            HudArt.Text(new Rect(bar.x + 4f, bar.y - 1f, 150f, bar.height), cardCount, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            HudArt.Text(new Rect(bar.xMax - 44f, bar.y - 1f, 40f, bar.height), cardNext, 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Numbers);
            if (row.Contains(mouse))
            {
                cardTip = true; cardTipAt = mouse;
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && OpenBattlePass != null) { OpenBattlePass(); Event.current.Use(); AudioManager.Click(); }
            }
            return 66f;
        }

        private bool cardTip;
        private Vector2 cardTipAt;

        private void DrawSeasonCardTip()
        {
            if (!cardTip) return;
            cardTip = false;
            var r = new Rect(cardTipAt.x + 10f, cardTipAt.y + 12f, 130f, 44f);
            Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color32(0x7B, 0x7C, 0x7D, 255));
            Fill(r, new Color32(0x22, 0x22, 0x24, 255));
            HudArt.Text(new Rect(r.x + 8f, r.y + 3f, r.width - 12f, 20f), "Battle Pass", 17f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(r.x + 8f, r.y + 22f, r.width - 12f, 18f), "Click to open!", 14f, new Color32(0xBC, 0xBC, 0xBC, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
        }

        private void NoteCard()
        {
            int bxp = SeasonView.Bxp;
            var pass = SeasonView.Pass;
            if (bxp == cardBxp && pass == cardPass) return;
            cardBxp = bxp; cardPass = pass;
            var next = pass.Next(bxp);
            if (next == null) { cardCount = bxp + " BXP"; cardNext = ""; cardPart = 1f; return; }
            int floor = pass.Floor(bxp);
            cardCount = bxp - floor + "/" + (next.Cost - floor);
            cardNext = next.Number.ToString();
            cardPart = (bxp - floor) / (float)Mathf.Max(1, next.Cost - floor);
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
