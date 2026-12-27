using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color QuestBox = new Color32(0x1F, 0x1F, 0x1F, 255), QuestInfoBack = new Color32(0x2F, 0x2F, 0x2F, 255);
        private static readonly Color QuestTimerGrey = new Color32(0xB4, 0xB4, 0xB4, 255), QuestGold = new Color32(0xFF, 0xC0, 0x00, 255);
        private static readonly Color QuestPopupText = new Color32(0xCC, 0xCC, 0xCC, 255);

        private bool questsOpen, questEvents, questRedeemed;
        private QuestData[] quests = new QuestData[0];
        private string questPicked = "";
        private float questScroll, questsAt = -100f;
        private int questSeconds = -1;
        private int[] redeemedRewards = new int[0];
        private int questChoice, questChoiceSent;
        private string questMessage = "";
        private float questMessageAt = -100f;

        private static bool IsTinkerer(WorldObject o) { return o != null && o.Info != null && o.Info.Class == "QuestRewards"; }

        public void OnQuestFetch(QuestFetchResponsePacket p)
        {
            quests = p.Quests ?? new QuestData[0];
            questStorage = p.Storage ?? new int[0];
            questSeconds = p.SecondsToReset;
            questsAt = Time.unscaledTime;
            if (!quests.Any(q => q.Id == questPicked)) questPicked = Shown().Select(q => q.Id).FirstOrDefault() ?? "";
        }

        public void OnQuestRedeem(QuestRedeemResponsePacket p)
        {
            if (p.Ok)
            {
                var q = quests.FirstOrDefault(x => x.Id == questPicked);
                redeemedRewards = q == null ? new int[0] : q.ItemOfChoice ? new[] { questChoiceSent } : q.Rewards;
                questRedeemed = true;
                AudioManager.Play("button_click");
                return;
            }
            questMessage = string.IsNullOrEmpty(p.Message) ? "Refused" : p.Message;
            questMessageAt = Time.unscaledTime;
            AudioManager.Play("error");
        }

        private IEnumerable<QuestData> Shown()
        {
            return quests.Where(q => (q.Category == QuestData.Events) == questEvents);
        }

        private void DrawTinkererPanel(float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (InteractionPanel("The Tinkerer", "Daily Quests", Grey, mouse, e, "Open") == 0) OpenQuests();
        }

        private void OpenQuests()
        {
            questsOpen = true; questEvents = false; questRedeemed = false; questScroll = 0f;
            host.Send(new QuestFetchAskPacket());
        }

        internal bool QuestScreenOpen { get { return questsOpen; } }

        private int[] questStorage = new int[0];

        private int QuestSlotItem(WorldObject me, int s) { return s < 0 ? questStorage[-1 - s] : SlotItem(me, s); }

        private List<int> QuestSlots(WorldObject me, QuestData q)
        {
            var used = new List<int>();
            foreach (int t in q.Requirements)
            {
                int found = int.MaxValue;
                for (int k = 0; k < questStorage.Length && found == int.MaxValue; k++)
                    if (questStorage[k] == t && !used.Contains(-1 - k)) found = -1 - k;
                for (int s = 4; s < 12 + BackpackSize(me) && found == int.MaxValue; s++)
                    if (SlotItem(me, s) == t && !used.Contains(s)) found = s;
                if (found == int.MaxValue) return null;
                used.Add(found);
            }
            return used;
        }

        public void DrawDailyQuests(WorldObject me)
        {
            if (!questsOpen) return;
            if (me == null || AreaName != "Daily Quest Room") { questsOpen = questRedeemed = false; return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (questRedeemed) questRedeemed = false; else questsOpen = false;
                e.Use();
            }
            else
            {
                bool wasEnabled = GUI.enabled;
                GUI.enabled = !questRedeemed;
                int hover = DrawQuestScreen(me, e);
                GUI.enabled = wasEnabled;
                if (questRedeemed) hover = DrawRedeemPopup();
                if (questMessage != "" && Time.unscaledTime - questMessageAt < 4f)
                    MenuUi.Text(new Rect(0f, MenuUi.H - 30f, MenuUi.W, 22f), questMessage, 16f, new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter);
                if (hover > 0 && e.type == EventType.Repaint)
                {
                    float s = Scale;
                    GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
                    DrawItemTooltip(hover, null, MenuUi.Mouse * MenuUi.K / s, new GUIStyle(GUI.skin.label), false, new Rect(0, 0, UnityEngine.Screen.width / s, UnityEngine.Screen.height / s));
                    GUI.matrix = Matrix4x4.identity;
                }
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && questsOpen) e.Use();
            GUI.matrix = saved;
        }

        private int DrawQuestScreen(WorldObject me, Event e)
        {
            float W = MenuUi.W, H = MenuUi.H;
            int hover = 0;
            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            const string title = "The Tinkerer";
            MenuUi.Text(new Rect(80f, 41f - 17f, 500f, 34f), title, 40f, Color.white);
            var info = new Rect(80f + MenuUi.TextWidth(title, 40f) + 22.8f - 15f, 41f - 3.3f - 15f, 30f, 30f);
            ForgeImage(info, "icon_info");
            if (MenuUi.Over(info))
                MenuUi.Text(new Rect(info.xMax + 8f, info.y - 4f, 420f, 40f), "Bring quest items to the Tinkerer to receive special potions and chests. Marks dropped from Dungeon bosses are especially valuable to him.", 14f, MenuUi.Light, TextAnchor.UpperLeft, true);
            if (MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red")) { questsOpen = false; return 0; }

            DrawAlResources(me, W - 224.9f - 10f, 28f + 12f, 26f);
            var content = PetContent();
            var timer = new Rect(content.x, content.y, 300f, 38f);
            ForgeSliced(timer, "options_volume_slider", QuestBox);
            MenuUi.Text(new Rect(timer.x + 13.26f, timer.y, timer.width - 26f, timer.height),
                "Quests refresh in: <color=#ffffff>" + QuestTimeLeft() + "</color>", 17.5f, QuestTimerGrey, TextAnchor.MiddleLeft, false, true);

            var listBox = new Rect(content.x, content.y + 42f, 300f, content.height - 42f);
            ForgeSliced(listBox, "options_volume_slider", QuestBox);
            float tw = (listBox.width - 2f) / 2f;
            if (MenuUi.Tab(new Rect(listBox.x, listBox.y, tw, 32f), !questEvents, "Quests")) { questEvents = false; questScroll = 0f; questPicked = Shown().Select(q => q.Id).FirstOrDefault() ?? ""; }
            if (MenuUi.Tab(new Rect(listBox.x + tw + 2f, listBox.y, tw, 32f), questEvents, "Events")) { questEvents = true; questScroll = 0f; questPicked = Shown().Select(q => q.Id).FirstOrDefault() ?? ""; }
            var view = new Rect(listBox.x, listBox.y + 35f, listBox.width, listBox.height - 35f);
            ForgeSliced(view, "pet_collections_container");
            var shown = Shown().ToList();
            var rows = new Rect(view.x + 4f, view.y + 4f, view.width - 10f - 12f - 8f, view.height - 8f);
            float most = Mathf.Max(0f, shown.Count * 54f - 4f - rows.height);
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) questScroll = Mathf.Clamp(questScroll + e.delta.y * 20f, 0f, most);
            questScroll = Mathf.Clamp(questScroll, 0f, most);
            for (int i = 0; i < shown.Count; i++)
            {
                var q = shown[i];
                var r = new Rect(rows.x, rows.y + i * 54f - questScroll, rows.width, 50f);
                CutRow cut;
                if (!CutRowBegin(r, rows, e, out cut)) continue;
                bool picked = q.Id == questPicked;
                ForgeSliced(r, "dailyQuest_quest_grey");
                if (picked) ForgeSliced(r, questEvents ? "dailyQuest_quest_blue" : "dailyQuest_quest_yellow");
                else if (MenuUi.Over(r)) ForgeSliced(r, "dailyQuest_quest_grey_hover");
                string icon = q.Completed ? "dailyQuest_complete_icon" : QuestSlots(me, q) != null ? "dailyQuest_ready_icon" : "dailyQuest_available_icon";
                ForgeImage(new Rect(r.x + 12.1f, r.center.y - 11f, 22f, q.Completed ? 16f : 22f), icon, null, true);
                var name = new Rect(r.x + 24.18f + 43.67f - 2f, r.y, r.width - 87.34f, r.height);
                MenuUi.Text(name, q.Name, FitSize(q.Name, 20f, name.width), questEvents && !picked ? new Color32(0x1F, 0x94, 0xF2, 255) : Color.white);
                if (MenuUi.Clicked(r) && questPicked != q.Id) { questPicked = q.Id; questChoice = 0; }
                CutRowEnd(cut, e);
            }
            ForgeImage(new Rect(view.x + 3f, view.yMax - 16f, view.width - 13f, 16f), "scrollView_gradient_bottom");
            if (shown.Count == 0)
                MenuUi.Text(rows, questEvents ? "No events right now" : quests.Length == 0 ? "Asking the Tinkerer..." : "No quests today", 18f, MenuUi.Grey, TextAnchor.MiddleCenter, true);
            if (most > 0f) questScroll = DrawPetScrollbar("dailyquests.questScroll.211", new Rect(view.xMax - 5f - 16f + 5f, view.y + 24f, 6f, view.height - 48f), questScroll, most, rows.height);

            var infoBox = new Rect(content.x + 309f, content.y, content.width - 309f, content.height);
            ForgeSliced(infoBox, "options_volume_slider", QuestBox);
            var sec = new Rect(infoBox.x + 5f, infoBox.y + 5f, infoBox.width - 10f, infoBox.height - 10f);
            ForgeSliced(sec, "options_volume_slider", QuestInfoBack);
            var quest = quests.FirstOrDefault(q => q.Id == questPicked && (q.Category == QuestData.Events) == questEvents);
            if (quest == null)
            {
                MenuUi.Text(new Rect(sec.x + 16f, sec.center.y - 8f, sec.width - 32f, 16f), "Refresh in " + QuestTimeLeft(), 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
                return 0;
            }
            MenuUi.Text(new Rect(sec.x + 16f, sec.y + 18f, sec.width - 32f, 42f), quest.Name, FitSize(quest.Name, 42f, sec.width - 32f), QuestGold, TextAnchor.MiddleCenter);
            float dy = sec.y + 65f;
            ForgeImage(new Rect(sec.x + 16f, dy - 4.3f, sec.width / 2f - 36f, 8.67f), "line");
            ForgeImage(new Rect(sec.center.x + 20f, dy - 4.3f, sec.width / 2f - 36f, 8.67f), "line");
            ForgeImage(new Rect(sec.center.x - 15.3f, dy - 4.3f, 30.67f, 8.67f), "line_detail");
            MenuUi.Text(new Rect(sec.x + 16f, sec.y + 75f, sec.width - 32f, 48f), quest.Description, 24f, MenuUi.Grey, TextAnchor.MiddleCenter, true);

            var needs = new Rect(sec.center.x - 131f, sec.y + 180f - 67.5f, 262f, 135f);
            var carried = QuestSlots(me, quest);
            hover = QuestSlotFlow(needs, quest.Requirements, false) ?? hover;

            float mid = sec.center.y;
            var frame = new Rect(sec.x + 40f, mid + 16f, sec.width - 80f, 150f);
            ForgeSliced(frame, "dailyQuest_rewardsBorder");
            MenuUi.Fill(new Rect(sec.center.x - 60f, frame.y - 4f, 120f, 8f), QuestInfoBack);
            MenuUi.Text(new Rect(sec.x + 16f, mid + 16f - 12f, sec.width - 32f, 24f), "Rewards", 24f, Color.white, TextAnchor.MiddleCenter);
            if (quest.ItemOfChoice) MenuUi.Text(new Rect(sec.x + 16f, mid + 34f - 8f, sec.width - 32f, 16f), "Choose one of the following Items", 18f, QuestGold, TextAnchor.MiddleCenter);
            hover = QuestSlotFlow(new Rect(sec.center.x - 131f, frame.y + 20f, 262f, 130f), quest.Rewards, true, true,
                quest.ItemOfChoice && !quest.Completed ? questChoice : -1) ?? hover;

            var complete = new Rect(sec.center.x - 80f, sec.yMax - 32f - 16f, 160f, 32f);
            bool chosen = !quest.ItemOfChoice || quest.Rewards.Contains(questChoice);
            bool can = !quest.Completed && carried != null && chosen;
            if (MenuUi.Button(complete, quest.Completed ? "Completed" : "Complete", "button_primary", 18f, can))
            {
                questChoiceSent = quest.ItemOfChoice ? questChoice : 0;
                host.Send(new QuestRedeemPacket
                {
                    QuestId = quest.Id,
                    Item = questChoiceSent,
                    Slots = carried.Select(s => new ObjectSlot { ObjectId = s < 0 ? QuestRedeemPacket.StorageObjectId : me.Id, SlotId = (byte)(s < 0 ? -1 - s : s), ObjectType = unchecked((short)QuestSlotItem(me, s)) }).ToArray()
                });
            }
            if (!can && !quest.Completed && MenuUi.Over(complete))
                MenuUi.Text(new Rect(complete.x - 60f, complete.y - 22f, complete.width + 120f, 20f),
                    carried == null ? "You do not have the items this quest asks for." : "Choose one of the rewards.", 14f, MenuUi.Light, TextAnchor.MiddleCenter);
            return hover;
        }

        private int? QuestSlotFlow(Rect area, int[] items, bool rewards, bool middle = false, int choice = -1)
        {
            const float size = 48f, gap = 4f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((area.width + gap) / (size + gap)));
            int rowsN = (items.Length + cols - 1) / cols;
            float top = middle ? area.y + Mathf.Max(0f, (area.height - rowsN * (size + gap) + gap) / 2f) : area.y;
            int? over = null;
            for (int i = 0; i < items.Length; i++)
            {
                int row = i / cols, inRow = Mathf.Min(cols, items.Length - row * cols);
                float left = area.center.x - (inRow * (size + gap) - gap) / 2f;
                var r = new Rect(left + (i % cols) * (size + gap), top + row * (size + gap), size, size);
                ForgeSliced(r, "slot_rarity_1", choice >= 0 && items[i] == choice ? QuestGold : (Color?)null);
                if (choice >= 0 && MenuUi.Clicked(r)) { questChoice = items[i]; }
                Icon(MenuUi.Px(new Rect(r.x + 4f, r.y + 4f, 40f, 40f)), items[i]);
                ObjectInfo info;
                if (data.Objects.TryGetValue(items[i], out info))
                {
                    if (info.Tier >= 0) MenuUi.Text(new Rect(r.xMax - 34f, r.yMax - 16f, 32f, 14f), "T" + info.Tier, 14f, Color.white, TextAnchor.MiddleRight);
                    if (rewards && (info.Id ?? "").Contains("Quest Chest")) ForgeImage(new Rect(r.x + 3f, r.yMax - 20f, 18f, 18f), "icon_chest");
                }
                if (MenuUi.Over(r)) over = items[i];
            }
            return over;
        }

        private static float FitSize(string text, float size, float width)
        {
            while (size > 12f && MenuUi.TextWidth(text, size) > width) size -= 1f;
            return size;
        }

        private string QuestTimeLeft()
        {
            if (questSeconds < 0) return "...";
            int left = Mathf.Max(0, questSeconds - (int)(Time.unscaledTime - questsAt));
            return (left / 3600) + "h " + (left / 60 % 60) + "m " + (left % 60) + "s";
        }

        private int DrawRedeemPopup()
        {
            var r = new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 140f, 400f, 280f);
            MenuUi.Popup(r, "Quest Complete!");
            var box = new Rect(r.x + 20f, r.y + 43f + 72f - 58.62f, r.width - 40f, 117.24f);
            ForgeSliced(box, "options_volume_slider", new Color32(0x1A, 0x1A, 0x1C, 255));
            int hover = QuestSlotFlow(box, redeemedRewards, true, true) ?? 0;
            MenuUi.Text(new Rect(r.x + 20f, r.y + 43f + 154f - 22.5f, r.width - 40f, 45f), "Rewards are sent to the Gift Chest!", 18f, QuestPopupText, TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 35f - 16f, 180f, 32f), "OK")) questRedeemed = false;
            return hover;
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
