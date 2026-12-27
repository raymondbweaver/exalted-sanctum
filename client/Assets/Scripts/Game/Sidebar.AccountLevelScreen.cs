using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color AlCardDone = new Color32(0x26, 0x26, 0x26, 255), AlCardEdge = new Color32(0x35, 0x35, 0x35, 255),
            AlCard = new Color32(0x4C, 0x4C, 0x4C, 255), AlCardReady = new Color32(0xFF, 0xB4, 0x6D, 255), AlTrack = new Color32(0x52, 0x52, 0x52, 255),
            AlTrackFill = new Color32(0xF4, 0xAB, 0x06, 255), AlSlot = new Color32(0x33, 0x30, 0x31, 255), AlNext = new Color32(0xF5, 0xC4, 0x00, 255);
        private const float AlPitch = 115f, AlCardW = 107f, AlCardTop = 173f, AlCardH = 238f, AlTrackY = 436f;

        private bool accountLevelsOpen;
        private float alScroll, alScrollTo;
        private int alClaimTo;
        private int alAwaiting;
        private readonly Queue<KeyValuePair<int, string>> alClaimedPopups = new Queue<KeyValuePair<int, string>>();
        private bool alSkipPopups;

        private static AccountLevelTrack alTrack;
        internal static AccountLevelTrack AccountTrack
        {
            get
            {
                if (alTrack == null)
                {
                    try { alTrack = AccountLevelTrack.Parse(AssetFiles.ReadText("Data/exalt_account_levels.xml")); }
                    catch (System.Exception ex) { Debug.LogWarning("exalt_account_levels.xml: " + ex.Message); alTrack = AccountLevelTrack.Parse(null); }
                }
                return alTrack;
            }
        }

        internal bool AccountLevelsOpen { get { return accountLevelsOpen; } }

        public void OpenAccountLevels()
        {
            accountLevelsOpen = true;
            var me = host.Me;
            int first = Mathf.Max(1, Mathf.Min(AccountLevelOf(me) + 1, AccountTrack.MaxLevel));
            alScroll = alScrollTo = ClampAlScroll((first - 5) * AlPitch);
        }

        private static long AccountXpOf(WorldObject me) { return Stat(me, StatsType.AccountXp); }

        public void OnAccountLevelReward(AccountLevelRewardResultPacket p)
        {
            if (p.Level == alAwaiting) alAwaiting = 0;
            if (!p.Success) { alClaimTo = 0; AudioManager.Play("error"); return; }
            AudioManager.Play("button_click");
            if (!alSkipPopups) alClaimedPopups.Enqueue(new KeyValuePair<int, string>(p.Level, p.Rewards ?? ""));
            if (alClaimTo > p.Level) SendAccountClaim(p.Level + 1);
            else alClaimTo = 0;
        }

        private void SendAccountClaim(int level)
        {
            var tier = AccountTrack.Get(level);
            if (tier != null && tier.Choose) { alChoosing = level; alChosen = 0; alChoiceScroll = 0f; return; }
            SendAccountClaim(level, 0);
        }

        private void SendAccountClaim(int level, int chosen)
        {
            alAwaiting = level;
            host.Send(new ClaimAccountLevelRewardPacket { Indexes = AccountLevelTrack.Indexes(AccountTrack.Get(level), chosen), Level = level });
        }

        private void ClaimAccountUpTo(int level)
        {
            if (alAwaiting > 0 || alChoosing > 0) return;
            int next = AccountLevelOf(host.Me) + 1;
            if (level < next) return;
            alClaimTo = level; alSkipPopups = false; alClaimedPopups.Clear();
            SendAccountClaim(next);
        }

        public void DrawAccountLevels(WorldObject me)
        {
            if (!accountLevelsOpen) return;
            if (me == null) { accountLevelsOpen = false; return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && alClaimedPopups.Count == 0)
            {
                if (alChoosing > 0) StopAccountChoice(); else accountLevelsOpen = false;
                e.Use();
            }
            else
            {
                int hover = DrawAccountLevelScreen(me, e);
                if (alClaimedPopups.Count > 0) DrawAccountClaimedPopup(e);
                else if (alChoosing > 0) { hover = DrawAccountChoicePopup(e); if (hover > 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(hover); }
                else if (hover > 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(hover);
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && accountLevelsOpen) e.Use();
            GUI.matrix = saved;
        }

        private float ClampAlScroll(float s)
        {
            float view = MenuUi.W - 160f;
            return Mathf.Clamp(s, 0f, Mathf.Max(0f, AccountTrack.MaxLevel * AlPitch - view));
        }

        internal static string AlxpText(long v)
        {
            return v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
        }

        private int DrawAccountLevelScreen(WorldObject me, Event e)
        {
            float W = MenuUi.W, H = MenuUi.H;
            var track = AccountTrack;
            long alxp = AccountXpOf(me);
            int claimed = AccountLevelOf(me), earned = track.LevelFor(alxp);
            bool popup = alClaimedPopups.Count > 0 || alChoosing > 0;
            int hover = 0;
            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            const string title = "Account Levels";
            MenuUi.Text(new Rect(80f, 41f - 17f, 500f, 34f), title, 40f, Color.white);
            var info = new Rect(80f + MenuUi.TextWidth(title, 40f) + 17f - 12f, 41f + 1.4f - 12f, 24f, 24f);
            ForgeImage(info, "icon_info");
            MenuUi.Text(new Rect(80f, 63.9f - 17f, 300f, 34f), AlxpText(alxp) + " ALXP", 20f, Color.white);
            if (!popup && MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red")) { accountLevelsOpen = false; return 0; }
            else if (popup) MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red", 18f, false);
            DrawAlResources(me, W - 180f, 40f);

            var view = new Rect(80f, AlCardTop - 30f, W - 160f, AlTrackY + 30f - (AlCardTop - 30f));
            if (!popup && e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) alScrollTo = ClampAlScroll(alScrollTo + e.delta.y * 40f);
            alScrollTo = ClampAlScroll(alScrollTo);
            alScroll = Mathf.Abs(alScroll - alScrollTo) < 0.5f ? alScrollTo : Mathf.Lerp(alScroll, alScrollTo, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
            bool clip = e.type == EventType.Repaint;
            if (clip) BeginViewport(view);
            var mouse = MenuUi.Mouse;
            bool mouseIn = view.Contains(mouse) && !popup;
            float trackY = AlTrackY, left = view.x - alScroll;
            float total = track.MaxLevel * AlPitch;
            AlFill(new Rect(left, trackY - 4f, total, 8f), AlTrack);
            float fillTo = AlFillX(track, alxp);
            if (fillTo > 0f) AlFill(new Rect(left, trackY - 3f, fillTo, 6f), AlTrackFill);
            for (int level = 1; level <= track.MaxLevel; level++)
            {
                float x = left + (level - 1) * AlPitch;
                if (x + AlPitch < view.x || x > view.xMax) continue;
                var tier = track.Get(level);
                if (tier == null) continue;
                var card = new Rect(x + (AlPitch - AlCardW) / 2f, AlCardTop, AlCardW, AlCardH);
                bool done = level <= claimed, ready = !done && level <= earned, next = level == earned + 1;
                int got = DrawAlCard(card, tier, done, ready, next, alxp, mouse, mouseIn, me);
                if (got > 0) hover = got;
                if (ready && alAwaiting == 0 && !popup && mouseIn && AlClicked(new Rect(card.x + 8.45f, card.yMax - 16.9f - 13f, card.width - 16.9f, 26f), mouse, e))
                    ClaimAccountUpTo(level);
                float big = level % 10 == 0 ? 19f : 15f;
                var mark = new Rect(x + AlPitch / 2f - big, trackY - big, big * 2f, big * 2f);
                AlImage(mark, level <= earned ? "campaign_tierIcon" : "campaign_tierIcon_locked");
                AlText(mark, level.ToString(), 14f, Color.white, TextAnchor.MiddleCenter);
                AlText(new Rect(x, trackY + 13f, AlPitch, 14f), AccountLevelTrack.ShortAlxp(tier.Alxp) + " ALXP", 10f, Color.white, TextAnchor.MiddleCenter);
            }
            if (clip) GUI.EndClip();

            float page = Mathf.Max(AlPitch, Mathf.Floor((W - 160f) / AlPitch) * AlPitch);
            var prev = new Rect(48f - 16f, 351.5f - 18f, 32f, 36f);
            var nxt = new Rect(W - 48f - 16f, 351.5f - 18f, 32f, 36f);
            if (AlArrow(prev, false, !popup && alScrollTo > 0f)) alScrollTo = ClampAlScroll(Mathf.Ceil(alScrollTo / AlPitch) * AlPitch - page);
            if (AlArrow(nxt, true, !popup && alScrollTo < ClampAlScroll(float.MaxValue))) alScrollTo = ClampAlScroll(Mathf.Floor(alScrollTo / AlPitch) * AlPitch + page);

            var all = new Rect(W / 2f - 80f, 514.4f - 16f, 160f, 32f);
            bool any = earned > claimed;
            if (MenuUi.Button(all, "Click to Claim All", "button_primary", 16f, any && alAwaiting == 0 && !popup)) ClaimAccountUpTo(earned);
            return hover;
        }

        private static void DrawAlResources(WorldObject me, float right, float cy, float size = 24f)
        {
            string gold = UiNumbers.Of(Stat(me, StatsType.Credits)), fame = UiNumbers.Of(Stat(me, StatsType.CurrentFame));
            float gw = MenuUi.TextWidth(gold, size), fw = MenuUi.TextWidth(fame, size);
            ForgeImage(new Rect(right - 22f, cy - 11f, 22f, 22f), "gold_icon");
            MenuUi.Text(new Rect(right - 24f - gw, cy - 12f, gw + 2f, 24f), gold, size, Color.white);
            float fr = right - 24f - gw - 16f;
            ForgeImage(new Rect(fr - 22f, cy - 11f, 22f, 22f), "fame_icon");
            MenuUi.Text(new Rect(fr - 24f - fw, cy - 12f, fw + 2f, 24f), fame, size, Color.white);
        }

        private static float AlFillX(AccountLevelTrack track, long alxp)
        {
            int level = track.LevelFor(alxp);
            long into, span;
            track.Progress(alxp, out into, out span);
            float at = level <= 0 ? 0f : (level - 1) * AlPitch + AlPitch / 2f;
            if (span <= 0) return level <= 0 ? 0f : track.MaxLevel * AlPitch;
            float to = level * AlPitch + AlPitch / 2f;
            return Mathf.Lerp(at, to, Mathf.Clamp01((float)into / span));
        }

        private int DrawAlCard(Rect card, AccountLevelTrack.Tier tier, bool done, bool ready, bool next, long alxp, Vector2 mouse, bool mouseIn, WorldObject me)
        {
            int hover = 0;
            if (tier.Level % 10 == 0) DrawAlTenth(card, done);
            AlFill(card, ready ? AlCardReady : AlCardEdge);
            AlFill(new Rect(card.x + 2f, card.y + 2f, card.width - 4f, card.height - 4f), done ? AlCardDone : AlCard);
            bool two = MenuUi.TextWidth(tier.Name, 12f) > card.width - 8f;
            AlText(new Rect(card.x + 4f, card.y + 4f, card.width - 8f, two ? 30f : 20f), tier.Name, 12f, Color.white, TextAnchor.MiddleCenter, true);
            float top = card.y + (two ? 55f : 46f);
            if (tier.Choose)
            {
                AlText(new Rect(card.x + 4f, card.y + (two ? 32f : 22f), card.width - 8f, 15f), "one of below:", 11f, Color.white, TextAnchor.MiddleCenter);
                top += 14f;
            }
            int unlock = AlUnlockPicture(tier.Level);
            ObjectInfo opens;
            var open = new Rect(card.center.x - 18f, top - 18f, 36f, 36f);
            if (tier.Level == AccountLevels.Enchanter)
            {
                var blue = sheets.Get("enchantments16x16", 29);
                if (blue != null) GuiBatch.DrawTexture(MenuUi.Px(open), blue.texture, ScaleMode.ScaleToFit);
                top += 46f;
            }
            else if (unlock > 0 && data.Objects.TryGetValue(unlock, out opens))
            {
                AlPicture(open, opens);
                top += 46f;
            }
            int n = Mathf.Min(tier.Rewards.Length, 8);
            for (int i = 0; i < n; i++)
            {
                int row = i / 2, inRow = tier.Choose ? 2 : Mathf.Min(2, n - row * 2);
                float cx = card.center.x + (inRow == 1 ? 0f : (i % 2 == 0 ? -25f : 25f));
                var slot = new Rect(cx - 22f, top + row * 46f - 22f, 44f, 44f);
                int item = DrawAlReward(slot, tier.Rewards[i], me);
                if (item > 0 && mouseIn && slot.Contains(mouse)) hover = item;
            }
            if (ready)
            {
                var b = new Rect(card.x + 8.45f, card.yMax - 16.9f - 13f, card.width - 16.9f, 26f);
                bool over = mouseIn && b.Contains(mouse);
                AlFill(b, over ? new Color32(0x66, 0x7A, 0x33, 255) : new Color32(0x54, 0x66, 0x29, 255));
                AlText(b, "Click to Claim", 14f, Color.white, TextAnchor.MiddleCenter);
            }
            else if (next)
            {
                long into, span;
                AccountTrack.Progress(alxp, out into, out span);
                AlText(new Rect(card.x - 20f, card.y - 26f, card.width + 20f, 22f), "Next Reward!", 16f, AlNext, TextAnchor.MiddleRight);
                AlText(new Rect(card.x, card.yMax - 30f, card.width, 22f), into + "/" + span, 15f, Color.white, TextAnchor.MiddleCenter);
            }
            return hover;
        }

        private int DrawAlReward(Rect slot, string reward, WorldObject me)
        {
            AlFill(slot, AlSlot);
            if (AccountLevelTrack.IsItem(reward))
            {
                ObjectInfo info;
                if (!data.ObjectsById.TryGetValue(AccountLevelTrack.ItemName(reward), out info)) return 0;
                float inset = slot.width / 11f;
                AlPicture(new Rect(slot.x + inset, slot.y + inset, slot.width - inset * 2f, slot.height - inset * 2f), info);
                AlText(new Rect(slot.x, slot.yMax - 15f, slot.width, 14f), "x1", 11f, Color.white, TextAnchor.MiddleCenter);
                return info.Type;
            }
            if (reward.StartsWith("boost_exp:") || reward.StartsWith("boost_loot:"))
            {
                bool xp = reward.StartsWith("boost_exp:");
                AlText(new Rect(slot.x - 4f, slot.y + 6f, slot.width + 8f, 24f), xp ? "XP" : "DLB", 22f, new Color32(0x8D, 0xF0, 0x20, 255), TextAnchor.MiddleCenter);
                AlText(new Rect(slot.x, slot.yMax - 16f, slot.width, 14f), reward.Substring(reward.IndexOf(':') + 1) + "%", 11f, Color.white, TextAnchor.MiddleCenter);
                return 0;
            }
            if (AccountLevelTrack.IsFame(reward))
            {
                AlImage(new Rect(slot.x + 6f, slot.y + 4f, 32f, 32f), "fame_icon");
                AlText(new Rect(slot.x, slot.yMax - 15f, slot.width, 14f), reward.Substring(5), 11f, Color.white, TextAnchor.MiddleCenter);
                return 0;
            }
            var start = AlStartItem(reward, me);
            if (start != null)
            {
                AlPicture(new Rect(slot.x + 6f, slot.y + 6f, 32f, 32f), start);
                AlImage(new Rect(slot.x + 1f, slot.y + 1f, 13.2f, 13.2f), "button_add_icon");
                return start.Type;
            }
            AlText(slot, AccountLevelTrack.RewardName(reward), 9f, Color.white, TextAnchor.MiddleCenter, true);
            return 0;
        }

        private ObjectInfo AlStartItem(string reward, WorldObject me)
        {
            if (!reward.StartsWith("char_start_with:")) return null;
            var p = reward.Split(':');
            if (p.Length < 4) return null;
            ObjectInfo info;
            if (data.ObjectsById.TryGetValue(p[3], out info)) return info;
            int slot, tier;
            if (p[3].Length < 2 || p[3][0] != 'T' || !int.TryParse(p[3].Substring(1), out tier) || !int.TryParse(p[2], out slot)) return null;
            if (me == null || me.Info == null || slot >= me.Info.SlotTypes.Length) return null;
            int type = me.Info.SlotTypes[slot];
            foreach (var o in data.Objects.Values)
                if (o.SlotType == type && o.Tier == tier && o.Texture.IsValid) return o;
            return null;
        }

        private void DrawAccountClaimedPopup(Event e)
        {
            float W = MenuUi.W, H = MenuUi.H;
            int level = alClaimedPopups.Peek().Key;
            string gave = alClaimedPopups.Peek().Value;
            var tier = AccountTrack.Get(level);
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
            var r = new Rect(W / 2f - 250f, H / 2f - 140f, 500f, 280f);
            MenuUi.Popup(r, "Account Level rewards claimed");
            string line = tier != null ? tier.Desc : "";
            MenuUi.Text(new Rect(r.x + 20f, r.y + 142f, 460f, 80f), line, 18f, Color.white, TextAnchor.MiddleCenter, true);
            var rewards = gave.Length == 0 ? new string[0] : gave.Split(',');
            float side = Mathf.Min(68f, 440f / Mathf.Max(1, rewards.Length) - 6f);
            for (int i = 0; i < rewards.Length; i++)
                DrawAlReward(new Rect(r.center.x - (rewards.Length * (side + 6f) - 6f) / 2f + i * (side + 6f), r.y + 86f - side / 2f, side, side), rewards[i], host.Me);
            var ok = new Rect(r.center.x - 60f, r.yMax - 35f - 16f, 120f, 32f);
            if (alClaimedPopups.Count > 1)
            {
                ok.x = r.x + 60f;
                var skip = new Rect(r.x + 250f - 15.4f, r.yMax - 35f - 10f, 200f, 20f);
                alSkipPopups = MenuUi.Toggle(skip, alSkipPopups, "Skip remaining popups", 16f);
            }
            if (MenuUi.Button(ok, "OK"))
            {
                alClaimedPopups.Dequeue();
                if (alSkipPopups) alClaimedPopups.Clear();
            }
        }

        private static void AlFill(Rect r, Color c) { MenuUi.Fill(r, c); }
        private static void AlText(Rect r, string text, float size, Color c, TextAnchor a, bool wrap = false) { MenuUi.Text(r, text, size, c, a, wrap); }
        private static void AlImage(Rect r, string name) { ForgeImage(r, name, null, true); }
        private void AlPicture(Rect r, ObjectInfo info)
        {
            var sp = sheets.Picture(info);
            if (StyledItemPicture(MenuUi.Px(r), info, sp)) return;
            if (sp != null) GuiBatch.DrawTexture(MenuUi.Px(r), sp.texture, ScaleMode.ScaleToFit);
        }

        private static bool AlClicked(Rect r, Vector2 mouse, Event e)
        {
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(mouse)) return false;
            AudioManager.Click();
            return true;
        }

        private static bool AlArrow(Rect r, bool right, bool enabled)
        {
            bool hit = MenuUi.Button(r, "", "button_secondary", 18f, enabled);
            MenuUi.Image(new Rect(r.center.x - 4.8f, r.center.y - 8.4f, 9.6f, 16.8f), "options_arrow", enabled ? Color.white : new Color(1f, 1f, 1f, 0.4f), false, right);
            return hit;
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
