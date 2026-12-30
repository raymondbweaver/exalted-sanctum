using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color BpClaimed = new Color32(0x0B, 0x46, 0x02, 255), BpClaimedEdge = new Color32(0x0F, 0x5F, 0x05, 255), BpOpen = new Color32(0x4B, 0x46, 0x01, 255),
            BpOpenEdge = new Color32(0x68, 0x62, 0x03, 255), BpGrey = new Color32(0x4E, 0x4E, 0x4E, 255), BpGreyEdge = new Color32(0x6D, 0x6D, 0x6D, 255), BpFree = new Color32(0x0C, 0xCA, 0x03, 255),
            BpDone = new Color32(0xF6, 0xAA, 0x09, 255), BpLeft = new Color32(0x53, 0x53, 0x53, 255), BpSun = new Color32(0xF8, 0xEC, 0x0B, 255), BpSunGrey = new Color32(0x98, 0x98, 0x98, 255),
            BpSeason = new Color32(0xE0, 0xD7, 0x93, 255), BpTime = new Color32(0xFF, 0xAA, 0x00, 255), BpBack = new Color32(0x1C, 0x14, 0x26, 255), BpLines = new Color32(0xB4, 0xB4, 0xB4, 255);
        private const float BpCardW = 107f, BpCardH = 120f, BpStep = 115.7f, BpEdge = 81f, BpCardY = 348f, BpBarY = 485f;
        private static readonly float[] BpSunRows = { 8.5f, 8.5f, 6.5f, 5.5f, 4.5f, 4.5f, 2.5f, 1f, 1f };

        private struct BpCard { public PassMilestone Milestone; public PassReward Reward; }

        private bool battlePass;
        private float bpScroll;
        private PassDef bpCardsOf;
        private readonly List<BpCard> bpCards = new List<BpCard>();
        private List<PassMilestone> bpAsked;
        private float bpAskedAt;
        private List<PassReward> bpWon;

        internal bool BattlePassOpen { get { return battlePass; } }

        internal void OpenBattlePass()
        {
            if (!SeasonView.PassOpen) return;
            battlePass = true;
            missionBrowser = false;
            BpFill();
            int at = bpCards.FindIndex(c => SeasonView.Claimable(c.Milestone));
            if (at < 0) at = bpCards.FindIndex(c => SeasonView.Bxp < c.Milestone.Cost);
            if (at < 0) at = bpCards.Count - 1;
            bpScroll = at - BpShown() / 2f + 0.5f;
        }

        private static float BpShown() { return (MenuUi.W - 2f * BpEdge) / BpStep; }

        private void BpFill()
        {
            if (bpCardsOf == SeasonView.Pass) return;
            bpCardsOf = SeasonView.Pass;
            bpCards.Clear();
            foreach (var m in bpCardsOf.Milestones)
            {
                if (m.Rewards.Count == 0) bpCards.Add(new BpCard { Milestone = m });
                foreach (var r in m.Rewards) bpCards.Add(new BpCard { Milestone = m, Reward = r });
            }
        }

        public void OnClaimPassResult(ClaimPassResultPacket p)
        {
            var asked = bpAsked;
            bpAsked = null;
            if (!p.Success) { AudioManager.Play("error"); return; }
            if (asked == null || asked.Count == 0) return;
            AudioManager.Play("button_click");
            bpWon = asked.SelectMany(m => m.Rewards).ToList();
        }

        private void BpClaim(List<PassMilestone> milestones, byte wire)
        {
            if (milestones.Count == 0 || bpAsked != null && Time.unscaledTime - bpAskedAt < 5f) return;
            bpAsked = milestones;
            bpAskedAt = Time.unscaledTime;
            host.Send(new ClaimPassPacket { Pass = SeasonView.Pass.Id, Milestone = wire });
        }

        public void DrawBattlePassScreens(WorldObject me)
        {
            if (!battlePass && bpWon == null) return;
            if (me == null || !SeasonView.PassOpen) { battlePass = false; bpWon = null; return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (bpWon != null) bpWon = null; else battlePass = false;
                e.Use();
            }
            else
            {
                bool popup = bpWon != null;
                if (battlePass) DrawBattlePass(me, e, popup);
                if (popup) DrawMilestoneClaimed();
            }
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
            GUI.matrix = saved;
        }

        private void DrawBattlePass(WorldObject me, Event e, bool popup)
        {
            float W = MenuUi.W, H = MenuUi.H, right = W - BpEdge;
            var pass = SeasonView.Pass;
            BpFill();
            MenuUi.Fill(new Rect(0, 0, W, H), BpBack);
            DrawBpFrame(W, H);
            MenuUi.Text(new Rect(BpEdge, 20f, 420f, 34f), SeasonView.PassName, 32f, Color.white);
            MenuUi.Text(new Rect(BpEdge, 52f, 420f, 26f), SeasonView.Season, 24f, BpSeason);
            const string ends = "Ends in ";
            MenuUi.Text(new Rect(BpEdge, 81f, 200f, 26f), ends, 24f, new Color32(0xC8, 0xC0, 0xC0, 255));
            MenuUi.Text(new Rect(BpEdge + MenuUi.TextWidth(ends + ".", 24f), 81f, 200f, 26f), MissionTimeText(SeasonView.PassLeft), 24f, BpTime);
            var missions = new Rect(BpEdge + 1f, 111f, 175f, 58f);
            MenuUi.Fill(new Rect(missions.x, missions.y + 3f, missions.width, missions.height), new Color32(0x1A, 0x1A, 0x1A, 255));
            MenuUi.Fill(missions, !popup && MenuUi.Over(missions) ? BpGreyEdge : BpGrey);
            MenuUi.Text(new Rect(missions.x, missions.y, missions.width - 20f, missions.height), "Missions", 22f, Color.white, TextAnchor.MiddleCenter);
            if (!popup && MenuUi.Clicked(missions)) { AudioManager.Click(); battlePass = false; OpenMissionBrowser(); return; }
            BpArrow(new Vector2(missions.xMax - 30f, missions.center.y), 1, 8f, Color.white);

            var close = new Rect(right - 100f, 24f, 100f, 33f);
            DrawAlResources(me, close.x - 14f, close.center.y, 22f);
            if (MenuUi.Button(close, "Close", "button_red", 18f, !popup)) { battlePass = false; return; }
            int reached = pass.Reached(SeasonView.Bxp);
            MenuUi.Text(new Rect(right - 300f, 192f, 300f, 26f), pass.Percent(SeasonView.Bxp) + "% completed", 24f, Color.white, TextAnchor.MiddleRight);
            MenuUi.Text(new Rect(right - 300f, 221f, 300f, 18f), reached + "/" + pass.Total + " Rewards unlocked", 16f, Color.white, TextAnchor.MiddleRight);

            float shown = BpShown(), most = Mathf.Max(0f, bpCards.Count + 1 - shown);
            var view = new Rect(BpEdge, BpCardY - 2f, right - BpEdge, BpBarY + 34f - BpCardY);
            var mouse = popup ? new Vector2(-9999f, -9999f) : MenuUi.Mouse;
            if (!popup && e.type == EventType.ScrollWheel) bpScroll += e.delta.y > 0 ? 1f : -1f;
            if (BpArrowButton(new Rect(BpEdge - 48f, 384f, 32f, 34f), -1, !popup && bpScroll > 0f)) bpScroll -= Mathf.Floor(shown);
            if (BpArrowButton(new Rect(right + 16f, 384f, 32f, 34f), 1, !popup && bpScroll < most)) bpScroll += Mathf.Floor(shown);
            bpScroll = Mathf.Clamp(bpScroll, 0f, most);

            PassReward hover = null;
            PassMilestone claim = null;
            int first = Mathf.Max(0, (int)bpScroll), last = Mathf.Min(bpCards.Count, first + (int)shown + 2);
            BeginViewport(view);
            BpBar(view);
            for (int i = first; i <= last; i++)
            {
                var card = new Rect(BpEdge + (i - bpScroll) * BpStep, BpCardY, BpCardW, BpCardH);
                if (i == bpCards.Count) { DrawBpRest(card, pass); break; }
                var c = bpCards[i];
                bool over = card.Contains(mouse) && view.Contains(mouse);
                if (over) hover = c.Reward;
                bool clicked = DrawBpCard(card, c, over, e);
                if (clicked) claim = c.Milestone;
                bool lastOf = i + 1 == bpCards.Count || bpCards[i + 1].Milestone != c.Milestone;
                if (c.Milestone.Number > 0 && lastOf) DrawBpMarker(card.center.x, c.Milestone);
            }
            GUI.EndClip();
            if (claim != null) { AudioManager.Click(); BpClaim(new List<PassMilestone> { claim }, claim.Wire); }

            var all = new Rect(W / 2f - 80.5f, 511f, 161f, 29f);
            if (MenuUi.Button(all, "Claim All", "button_primary", 18f, !popup && SeasonView.AnyClaimable))
                BpClaim(pass.Milestones.Where(SeasonView.Claimable).ToList(), ClaimPassPacket.All);
            MenuUi.Text(new Rect(right - 300f, 517f, 300f, 20f), "BXP obtained: " + SeasonView.Bxp, 17f, Color.white, TextAnchor.MiddleRight);
            ObjectInfo info;
            if (hover != null && e.type == EventType.Repaint && hover.Item.Length > 0 && data.ObjectsById.TryGetValue(hover.Item, out info)) DrawScreenItemTooltip(info.Type);
        }

        private static void DrawBpFrame(float W, float H)
        {
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? 9f : W - 12f, inner = side == 0 ? 14f : W - 26f;
                MenuUi.Fill(new Rect(x, 40f, 3f, H - 80f), BpLines);
                MenuUi.Fill(new Rect(inner, 11f, 12f, 3f), BpLines);
                MenuUi.Fill(new Rect(inner, H - 14f, 12f, 3f), BpLines);
                MenuUi.Fill(new Rect(x, 20f, 3f, 12f), BpLines);
                MenuUi.Fill(new Rect(x, H - 32f, 3f, 12f), BpLines);
            }
        }

        private static void BpArrow(Vector2 at, int way, float size, Color c)
        {
            for (int i = 0; i < 4; i++)
            {
                float w = size / 4f, h = size * 2f * (4 - i) / 4f;
                float x = way > 0 ? at.x - size / 2f + i * w : at.x + size / 2f - (i + 1) * w;
                MenuUi.Fill(new Rect(x, at.y - h / 2f, w, h), c);
            }
        }

        private static bool BpArrowButton(Rect r, int way, bool enabled)
        {
            bool hit = MenuUi.Button(r, "", "button_secondary", 18f, enabled);
            BpArrow(r.center, way, 9f, enabled ? Color.white : new Color(1f, 1f, 1f, 0.4f));
            return hit;
        }

        private void BpBar(Rect view)
        {
            var bar = new Rect(view.x, BpBarY - 2.5f, view.width, 5f);
            MenuUi.Fill(bar, BpLeft);
            int bxp = SeasonView.Bxp;
            float x = 0f;
            int cost = 0;
            for (int i = 0; i < bpCards.Count; i++)
            {
                var m = bpCards[i].Milestone;
                if (m.Number == 0) { x = i + 1f; continue; }
                if (bxp >= m.Cost) { x = i + 0.5f; cost = m.Cost; if (i == bpCards.Count - 1) x = i + 1f; continue; }
                x += (i + 0.5f - x) * (bxp - cost) / Mathf.Max(1, m.Cost - cost);
                break;
            }
            float end = Mathf.Min(bar.xMax, BpEdge + (x - bpScroll) * BpStep - (BpStep - BpCardW) / 2f);
            if (end > bar.x) MenuUi.Fill(new Rect(bar.x, bar.y, end - bar.x, bar.height), BpDone);
        }

        private static void DrawBpMarker(float x, PassMilestone m)
        {
            bool done = SeasonView.Bxp >= m.Cost;
            const float px = 1.27f;
            var c = done ? BpSun : BpSunGrey;
            for (int i = 0; i < BpSunRows.Length; i++)
            {
                float w = BpSunRows[i] * 2f * px;
                MenuUi.Fill(new Rect(x - w / 2f, BpBarY - (i + 0.5f) * px, w, px), c);
                if (i > 0) MenuUi.Fill(new Rect(x - w / 2f, BpBarY + (i - 0.5f) * px, w, px), c);
            }
            var text = new Rect(x - 20f, BpBarY - 9f, 40f, 18f);
            string number = m.Number.ToString();
            MenuUi.Text(new Rect(text.x + 1f, text.y + 1f, text.width, text.height), number, 16f, new Color(0f, 0f, 0f, 0.7f), TextAnchor.MiddleCenter);
            MenuUi.Text(text, number, 16f, Color.white, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(x - 50f, BpBarY + 13f, 100f, 14f), m.Cost + " BXP", 11f, Color.white, TextAnchor.MiddleCenter);
        }

        private bool DrawBpCard(Rect r, BpCard c, bool over, Event e)
        {
            bool claimed = SeasonView.Claimed.Contains(c.Milestone.Number), open = SeasonView.Claimable(c.Milestone);
            MenuUi.Fill(r, claimed ? BpClaimedEdge : open ? BpOpenEdge : BpGreyEdge);
            MenuUi.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), claimed ? BpClaimed : open ? BpOpen : BpGrey);
            var picture = new Rect(r.center.x - 20f, r.y + 38f, 40f, 40f);
            ObjectInfo info = null;
            if (c.Reward == null)
                MenuUi.Text(new Rect(r.x + 8f, r.y + 14f, r.width - 16f, 70f), "Reward not known yet", 14f, MsLabel, TextAnchor.MiddleCenter, true);
            else if (c.Reward.Gold > 0)
            {
                ForgeImage(new Rect(picture.x + 3f, picture.y, 34f, 34f), "gold_icon");
                MenuUi.Text(new Rect(r.x, picture.y + 30f, r.width, 16f), c.Reward.Gold.ToString(), 14f, Color.white, TextAnchor.MiddleCenter);
            }
            else
            {
                if (data.ObjectsById.TryGetValue(c.Reward.Item, out info)) AlPicture(picture, info);
                MenuUi.Text(new Rect(r.x, r.y + 26f, r.width - 25f, 16f), "x" + c.Reward.Amount, 14f, Color.white, TextAnchor.MiddleRight);
            }
            var foot = new Rect(r.x + 3f, r.yMax - 24f, r.width - 6f, 21f);
            if (open)
            {
                bool hot = over && foot.Contains(MenuUi.Mouse);
                MenuUi.Sliced(foot, "button_primary");
                if (hot) MenuUi.Sliced(foot, "button_hover");
                MenuUi.Text(foot, "Claim", 15f, Color.white, TextAnchor.MiddleCenter);
                if (hot && MenuUi.Clicked(foot)) return true;
            }
            else if (!claimed && c.Reward != null)
            {
                MenuUi.Fill(foot, BpFree);
                MenuUi.Text(foot, "FREE", 15f, Color.white, TextAnchor.MiddleCenter);
            }
            return false;
        }

        private static void DrawBpRest(Rect r, PassDef pass)
        {
            int known = pass.Milestones.Count == 0 ? 0 : pass.Milestones[pass.Milestones.Count - 1].Number;
            if (known >= pass.Total) return;
            MenuUi.Fill(r, BpGreyEdge);
            MenuUi.Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), BpGrey);
            MenuUi.Text(new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - 12f), known + 1 + " to " + pass.Total + "\nnot known yet", 14f, MsLabel, TextAnchor.MiddleCenter, true);
        }

        private void DrawMilestoneClaimed()
        {
            float W = MenuUi.W, H = MenuUi.H;
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.85f));
            const float slot = 62f;
            int n = bpWon.Count, columns = Mathf.Min(8, n), rows = (n + columns - 1) / columns;
            float top = H / 2f - rows * (slot + 8f) / 2f;
            MenuUi.Text(new Rect(0f, top - 62f, W, 36f), "Milestone claimed", 32f, Color.white, TextAnchor.MiddleCenter);
            for (int i = 0; i < n; i++)
            {
                int row = i / columns, inRow = row == rows - 1 ? n - row * columns : columns;
                var r = new Rect(W / 2f - inRow * (slot + 8f) / 2f + 4f + i % columns * (slot + 8f), top + row * (slot + 8f), slot, slot);
                MenuUi.Fill(r, BpGrey);
                MenuUi.Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), MsSlot);
                var reward = bpWon[i];
                ObjectInfo info;
                if (reward.Gold > 0) ForgeImage(new Rect(r.center.x - 15f, r.y + 10f, 30f, 30f), "gold_icon");
                else if (data.ObjectsById.TryGetValue(reward.Item, out info)) AlPicture(new Rect(r.center.x - 18f, r.y + 8f, 36f, 36f), info);
                MenuUi.Text(new Rect(r.x, r.yMax - 19f, r.width - 6f, 14f), reward.Gold > 0 ? reward.Gold.ToString() : "x" + reward.Amount, 13f, Color.white, TextAnchor.MiddleRight);
            }
            if (bpWon.Any(r => r.Item.Length > 0))
                MenuUi.Text(new Rect(0f, top + rows * (slot + 8f) + 14f, W, 22f), "Items are sent to the Gift Chest!", 18f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Button(new Rect(W - 60f, 20f, 34f, 34f), "X", "button_red", 20f)) bpWon = null;
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
