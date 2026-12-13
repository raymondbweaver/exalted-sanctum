using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly string[] PotionStats = { "Attack", "Defense", "Speed", "Dexterity", "Vitality", "Wisdom", "Life", "Mana" };
        private static readonly int[] PotionNormal = { 0xa1f, 0xa20, 0xa21, 0xa4c, 0xa34, 0xa35, 0xae9, 0xaea };
        private static readonly int[] PotionGreater = { 0x2368, 0x2369, 0x236a, 0x236d, 0x236b, 0x236c, 0x236e, 0x236f };
        private static readonly StatsType[] PotionStatTypes = { StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity,
            StatsType.Vitality, StatsType.Wisdom, StatsType.MaximumHP, StatsType.MaximumMP };
        private static readonly StatsType[] PotionStatBonuses = { StatsType.AttackBonus, StatsType.DefenseBonus, StatsType.SpeedBonus,
            StatsType.DexterityBonus, StatsType.VitalityBonus, StatsType.WisdomBonus, StatsType.HPBoost, StatsType.MPBoost };
        private static readonly int[] PotionMaxIndex = { 2, 3, 4, 5, 6, 7, 0, 1 };

        private static readonly Rect PotionWindow = new Rect(-267.41f, 38f, 263.41f, 500.2f);
        private static readonly Rect PotionList = new Rect(PotionWindow.x + 8f, PotionWindow.y + 49.01f, PotionWindow.width - 16f, PotionWindow.height - 56.21f);
        private const float PotionCellW = 118f, PotionCellH = 72f, PotionGapX = 8f, PotionGapY = 26f, PotionSlotSize = 54f;
        private const string PotionInfo = "Store your stat potions here to free up inventory space. You can also use them directly from this rack to further improve your stats.";
        private static readonly Color PotionButtonText = new Color32(0xA0, 0xC8, 0x38, 255);
        private static readonly Color PotionCountGrey = new Color32(0xC5, 0xC5, 0xC5, 255);
        private static readonly Color PotionTipYellow = new Color32(0xFF, 0xFF, 0x8F, 255);
        private static readonly Color PotionTipGrey = new Color32(0x7B, 0x7C, 0x7D, 255);
        private const float PotionDepositGap = 0.3f;

        private int potionId = -1;
        private int[] potionItems = new int[0];
        private readonly Rect[] potionRects = new Rect[16];
        private Rect potionDepositAll;
        private readonly Queue<int> potionDeposits = new Queue<int>();
        private float potionNextDeposit;
        private int potionNext = -1, potionCost = -1;
        private bool potionUpgradeOpen;

        public void SetPotions(PotionContentPacket p)
        {
            potionId = p.ObjectId;
            potionItems = p.Items ?? new int[0];
            potionNext = p.NextMax;
            potionCost = p.UpgradeCost;
            if (potionCost < 0) potionUpgradeOpen = false;
        }

        public bool PotionOpen { get { return interactive != null && interactive.Id == potionId && interactive.Info != null && interactive.Info.Class == "PremiumVaultContainer"; } }

        private static int PotionStatOf(int item)
        {
            for (int s = 0; s < PotionNormal.Length; s++) if (PotionNormal[s] == item || PotionGreater[s] == item) return s;
            return -1;
        }

        private int PotionCount(int type) { int n = 0; foreach (int t in potionItems) if (t == type) n++; return n; }
        private int PotionUsed() { int used = 0; foreach (int t in potionItems) if (!Empty(t)) used++; return used; }
        private int PotionSlotWith(int type) { for (int n = 0; n < potionItems.Length; n++) if (potionItems[n] == type) return n; return -1; }
        private int FreePotionSlot() { for (int n = 0; n < potionItems.Length; n++) if (Empty(potionItems[n])) return n; return -1; }

        private static int PotionStatLeft(WorldObject me, int s)
        {
            if (me == null || me.Info == null || me.Info.MaxStats == null || PotionMaxIndex[s] >= me.Info.MaxStats.Length) return -1;
            int max = me.Info.MaxStats[PotionMaxIndex[s]];
            if (max <= 0) return -1;
            return Mathf.Max(0, max - (Stat(me, PotionStatTypes[s]) - Stat(me, PotionStatBonuses[s])));
        }

        private ObjectSlot PotionRef(int n) { return new ObjectSlot { ObjectId = potionId, SlotId = (byte)n, ObjectType = (short)(n < potionItems.Length ? potionItems[n] : -1) }; }

        private bool DepositPotion(Vector2 myPos, int slot)
        {
            int type = ItemAt(slot);
            if (!IsCarried(slot) || PotionStatOf(type) < 0) { AudioManager.Play("error"); return false; }
            int n = FreePotionSlot();
            if (n < 0) { AudioManager.Play("error"); return false; }
            if (!SwapAllowed()) return false;
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = MakeSlot(slot), To = PotionRef(n) });
            ForgetUse(slot, -1);
            SetSlotItem(slot, -1);
            potionItems[n] = type;
            AudioManager.Play("inventory_move_item");
            return true;
        }

        private void TakePotion(WorldObject me, Vector2 myPos, int type)
        {
            int from = PotionSlotWith(type), to = FreeCarriedSlot(me);
            if (from < 0 || to < 0) { AudioManager.Play("error"); return; }
            if (!SwapAllowed()) return;
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = PotionRef(from), To = MakeSlot(to) });
            potionItems[from] = -1;
            SetSlotItem(to, type);
            AudioManager.Play("inventory_move_item");
        }

        private bool StorePotionOnClick(Vector2 myPos, int slot)
        {
            if (!PotionOpen || !IsCarried(slot) || PotionStatOf(ItemAt(slot)) < 0) return false;
            DepositPotion(myPos, slot);
            return true;
        }

        private void DepositAllPotions()
        {
            potionDeposits.Clear();
            for (int slot = 4; slot < PackFirst + PackMax; slot++)
                if (IsCarried(slot) && PotionStatOf(ItemAt(slot)) >= 0) potionDeposits.Enqueue(slot);
            potionNextDeposit = 0f;
        }

        private void TickPotionDeposits(Vector2 myPos)
        {
            if (!PotionOpen) { potionDeposits.Clear(); return; }
            if (potionDeposits.Count == 0 || Time.unscaledTime < potionNextDeposit) return;
            int slot = potionDeposits.Dequeue();
            if (PotionStatOf(ItemAt(slot)) < 0) return;
            if (!DepositPotion(myPos, slot)) { potionDeposits.Clear(); return; }
            potionNextDeposit = Time.unscaledTime + PotionDepositGap;
        }

        private void DrawPotionPanel(float y, Vector2 mouse, Event e)
        {
            HudArt.Text(new Rect(6, y + 14f, 188, 26), "Potion Rack", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (potionCost < 0)
            {
                HudArt.Text(new Rect(6, y + 50f, 188, 22), "Fully Maxed", 20f, new Color32(0x14, 0xF8, 0x0C, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
                return;
            }
            var b = new Rect(12f, y + 48f, 176f, 30f);
            HudArt.Sliced(b, "button_buy", b.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            string label = "Upgrade " + potionCost;
            float tw = HudArt.Width(label, 18f), x = b.center.x - (tw + 26f) / 2f;
            HudArt.Text(new Rect(x, b.y, tw + 2f, b.height - 2f), label, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Draw(new Rect(x + tw + 4f, b.center.y - 11f, 22f, 22f), "gold_icon");
            if (TakePanelKey()) { potionUpgradeOpen = true; AudioManager.Play("button_click"); }
            else if (e.type == EventType.MouseDown && e.button == 0 && b.Contains(mouse)) { potionUpgradeOpen = true; AudioManager.Play("button_click"); e.Use(); }
        }

        private void DrawPotionUpgradePopup(Vector2 mouse, Event e)
        {
            var p = UpgradePopup;
            HudArt.Sliced(new Rect(p.x + 2f, p.y + 2f, p.width - 4f, 42f), "popup_back_top");
            HudArt.Sliced(new Rect(p.x, p.y + 43f, p.width, p.height - 43f), "popup_back_bottom");
            HudArt.Text(new Rect(p.x, p.y + 8f, p.width, 32f), "Upgrade Potions", 32f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 20f);
            HudArt.Text(new Rect(p.x + 20f, p.y + 100f, p.width - 40f, 40f), "Upgrade your Potions Storage to store more potions", 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            var row = new Rect(p.x + 20f, p.y + p.height / 2f + 9.2f - 16f + 40f, p.width - 40f, 32f);
            HudArt.Sliced(row, "attributes_stats_list");
            HudArt.Text(new Rect(row.center.x - 12f - 90f, row.y + 3f, 90f, 25f), potionItems.Length.ToString(), 24f, new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleRight, HudArt.Look.Plain);
            HudArt.Text(new Rect(row.center.x - 6f, row.y + 13f, 12f, 6f), ">", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(row.center.x + 12f, row.y + 3f, 90f, 25f), potionNext.ToString(), 20f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);

            var buy = new Rect(p.center.x - 60f, p.yMax - 35f - 16f, 120f, 32f);
            HudArt.Sliced(buy, "button_buy", buy.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            HudArt.Text(new Rect(buy.x - 10f, buy.y, buy.width, buy.height), potionCost.ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Draw(new Rect(buy.center.x + 14f, buy.y + 4f, 24f, 24f), "gold_icon");
            var close = new Rect(p.xMax - 22f - 14f, p.y + 22f - 15f, 27.33f, 30f);
            HudArt.Sliced(close, "button_red");
            HudArt.Text(close, "X", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            if (e.type != EventType.MouseDown || e.button != 0 || !p.Contains(mouse)) return;
            if (buy.Contains(mouse)) { host.Send(new BuyPacket { ObjectId = potionId }); potionUpgradeOpen = false; AudioManager.Play("button_click"); }
            else if (close.Contains(mouse)) { potionUpgradeOpen = false; AudioManager.Click(); }
            e.Use();
        }

        private int PotionAmount(int type)
        {
            ObjectInfo o;
            if (!data.Objects.TryGetValue(type, out o)) return 0;
            foreach (var a in o.Activates) if (a.Kind == "IncrementStat") return (int)a.Number("amount");
            return 0;
        }

        private List<int> MaxOutPicks(int s, int need)
        {
            var kinds = new List<int[]>();
            foreach (int type in new[] { PotionNormal[s], PotionGreater[s] }) kinds.Add(new[] { type, PotionAmount(type), PotionCount(type) });
            if (kinds[1][1] < kinds[0][1]) kinds.Reverse();
            var picks = new List<int>();
            while (need > 0)
            {
                int[] k = kinds[0][2] > 0 ? kinds[0] : kinds[1][2] > 0 ? kinds[1] : null;
                if (k == null || k[1] <= 0) break;
                need -= k[1]; k[2]--; picks.Add(k[0]);
            }
            while (need < 0 && picks.Count > 0)
            {
                int[] k = kinds[0][0] == picks[0] ? kinds[0] : kinds[1];
                if (k[1] + need > 0) break;
                need += k[1]; k[2]++; picks.RemoveAt(0);
            }
            return picks;
        }

        private void MaxOutPotion(WorldObject me, Vector2 myPos, int s)
        {
            int need = PotionStatLeft(me, s);
            var picks = need > 0 ? MaxOutPicks(s, need) : new List<int>();
            if (picks.Count == 0)
            {
                if (need >= 0) Notices.Add(PotionStats[s] + (need == 0 ? " not consumed. Already at Max." : " not consumed. Not enough in storage."), Notices.Kind.Error);
                AudioManager.Play("error");
                return;
            }
            var taken = new HashSet<int>();
            foreach (int type in picks)
            {
                int n = -1;
                for (int i = 0; i < potionItems.Length && n < 0; i++) if (potionItems[i] == type && !taken.Contains(i)) n = i;
                if (n < 0) break;
                taken.Add(n);
                host.Send(new UseItemPacket { Time = host.NowMs, Slot = PotionRef(n), Position = new Position(myPos.x, myPos.y) });
            }
        }

        private bool DropOnPotionWindow(WorldObject me, Vector2 myPos, Vector2 mouse, int dragged)
        {
            if (!PotionOpen || !PotionWindow.Contains(mouse)) return false;
            DepositPotion(myPos, dragged);
            return true;
        }

        private static Rect PotionCell(int s)
        {
            return new Rect(PotionList.x + 4f + (s % 2) * (PotionCellW + PotionGapX), PotionList.y + 10f + (s / 2) * (PotionCellH + PotionGapY), PotionCellW, PotionCellH);
        }

        private static Rect PotionTitleRect { get { float tw = HudArt.Width("Potion Rack", 24f); return new Rect(PotionWindow.center.x - tw / 2f, PotionWindow.y + 7f, tw, 36f); } }
        private static Rect PotionInfoRect { get { var t = PotionTitleRect; return new Rect(t.xMax + 17.4f - 12f, t.center.y - 2.4f - 0.72f - 12f, 24f, 24f); } }

        private void DrawPotionWindow(WorldObject me, Vector2 myPos, Vector2 mouse, Event e, GUIStyle text)
        {
            TickPotionDeposits(myPos);
            Event top = e; Vector2 topMouse = mouse;
            if (potionUpgradeOpen) { e = IdleEvent; mouse = new Vector2(-9999f, -9999f); }
            var w = PotionWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(PotionTitleRect, "Potion Rack", 24f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            var info = PotionInfoRect;
            HudArt.Draw(info, "icon_info");
            var list = PotionList;
            HudArt.Sliced(list, "gui_container");

            int hover = -1;
            for (int s = 0; s < PotionStats.Length; s++)
            {
                var cell = PotionCell(s);
                HudArt.Text(new Rect(cell.x + 2.1f, cell.y + 1.9f - 2f, 72f, 20f), PotionStats[s], 20.5f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                var max = new Rect(cell.xMax - 23.8f - 17.8f, cell.y + 7f - 9.9f, 35.65f, 19.75f);
                HudArt.Sliced(max, "button_primary");
                HudArt.Text(new Rect(max.x, max.y - 1f, max.width, max.height), "Max", 18f, PotionButtonText, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                if (e.type == EventType.MouseDown && e.button == 0 && max.Contains(mouse) && dragSlot < 0 && dragQuick < 0)
                {
                    MaxOutPotion(me, myPos, s);
                    e.Use();
                }
                for (int g = 0; g < 2; g++)
                {
                    int type = g == 0 ? PotionNormal[s] : PotionGreater[s], count = PotionCount(type);
                    var slot = new Rect(cell.x + (g == 0 ? 2.12f : 58f), cell.y + 18.33f, PotionSlotSize, PotionSlotSize);
                    potionRects[s * 2 + g] = slot;
                    HudArt.Sliced(slot, "slot_rarity_1");
                    Icon(new Rect(slot.center.x - 24f, slot.center.y - 24f, 48f, 48f), type);
                    HudArt.Text(new Rect(slot.x + 4f, slot.yMax - 8f - 7f, slot.width - 8f, 14f), count.ToString(), 14.55f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Numbers);
                    if (slot.Contains(mouse)) hover = s * 2 + g;
                    if (e.type == EventType.MouseDown && e.button == 0 && slot.Contains(mouse) && dragSlot < 0 && dragQuick < 0)
                    {
                        if (count > 0) TakePotion(me, myPos, type);
                        else AudioManager.Play("error");
                        e.Use();
                    }
                }
            }

            HudArt.Text(new Rect(list.center.x - 80f, list.y + 379.6f, 160f, 32f), PotionUsed() + " / " + potionItems.Length, 22f, PotionCountGrey, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            potionDepositAll = new Rect(list.center.x + 2.03f - 54.87f, list.yMax - 18.5f - 13.02f, 109.74f, 26.04f);
            bool over = potionDepositAll.Contains(mouse);
            HudArt.Sliced(potionDepositAll, over ? "button_hover" : "button_primary");
            HudArt.Text(new Rect(potionDepositAll.x, potionDepositAll.y - 1f, potionDepositAll.width, potionDepositAll.height), "Deposit All", 18f,
                over ? new Color(0.12f, 0.12f, 0.12f) : PotionButtonText, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (e.type == EventType.MouseDown && e.button == 0 && over) { DepositAllPotions(); AudioManager.Click(); e.Use(); }

            if (potionUpgradeOpen) { DrawPotionUpgradePopup(topMouse, top); KeyboardMouseInput.Dragging = true; return; }
            if (dragSlot >= 0 || dragQuick >= 0) return;
            if (hover >= 0) DrawPotionTip(me, hover / 2, hover % 2 == 1, mouse);
            else if (info.Contains(mouse)) DrawVaultTip(PotionInfo, mouse, 260f);
        }

        private struct TipRun { public string Text; public Color Color; }

        private static List<List<TipRun>> WrapRuns(List<TipRun> runs, float size, float width)
        {
            var lines = new List<List<TipRun>> { new List<TipRun>() };
            float x = 0f, space = HudArt.Width(" ", size);
            foreach (var run in runs)
                foreach (var word in run.Text.Split(' '))
                {
                    if (word.Length == 0) continue;
                    float ww = HudArt.Width(word, size);
                    if (x > 0f && x + space + ww > width) { lines.Add(new List<TipRun>()); x = 0f; }
                    lines[lines.Count - 1].Add(new TipRun { Text = (x > 0f ? " " : "") + word, Color = run.Color });
                    x += (x > 0f ? space : 0f) + ww;
                }
            return lines;
        }

        private static void DrawRunLine(float x, float y, float h, List<TipRun> line, float size)
        {
            foreach (var r in line)
            {
                float rw = HudArt.Width(r.Text, size);
                HudArt.Text(new Rect(x, y, rw + 4f, h), r.Text, size, r.Color, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                x += rw;
            }
        }

        private void DrawPotionTip(WorldObject me, int s, bool greater, Vector2 mouse)
        {
            int type = greater ? PotionGreater[s] : PotionNormal[s];
            ObjectInfo o;
            if (!data.Objects.TryGetValue(type, out o)) return;
            const float W = 332f, inner = 299.29f;
            string name = !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id;
            var desc = WrapRuns(new List<TipRun> { new TipRun { Text = o.Description.Replace("\n", " "), Color = PotionTipGrey } }, 16f, inner);
            string effect = null;
            foreach (var a in o.Activates) if (a.Kind == "IncrementStat") effect = ActivateLine(a);
            int left = PotionStatLeft(me, s);
            var foot = left == 0
                ? new List<TipRun> { new TipRun { Text = "This stat is", Color = PotionTipGrey }, new TipRun { Text = "maxed out", Color = PotionTipYellow }, new TipRun { Text = "on this character", Color = PotionTipGrey } }
                : left > 0 ? new List<TipRun> { new TipRun { Text = "You need", Color = PotionTipGrey }, new TipRun { Text = left.ToString(), Color = PotionTipYellow },
                    new TipRun { Text = "more " + PotionStats[s] + " points to maximize " + PotionStats[s] + ".", Color = PotionTipGrey } } : null;
            var footLines = foot == null ? null : WrapRuns(foot, 18f, W - 3f - 30f);
            int dungeons = o.CommonDungeons.Length;

            const float headerH = 41.8f + 8f, lineH = 20f;
            float commonH = dungeons == 0 ? 0f : DungeonLabelGap + DungeonLabelStep + dungeons * (4f + DungeonRowH);
            float contentH = 8f + desc.Count * lineH + (effect != null ? 4f + 2f + 8f + lineH : 0f) + commonH + 4f;
            float footH = footLines == null ? 0f : Mathf.Max(36f, 6f + footLines.Count * 22f);
            float h = headerH + contentH + footH;
            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 8f;
            var r = new Rect(mouse.x - 15f - W, mouse.y - 15f - h, W, h);
            r.x = Mathf.Clamp(r.x, minX, Mathf.Max(minX, Width - W - 8f));
            r.y = Mathf.Clamp(r.y, 8f, Mathf.Max(8f, Height - h - 8f));
            float x = r.x + 3f;
            Fill(new Rect(x, r.y, W - 3f, headerH), new Color32(0x22, 0x22, 0x24, 255));
            Icon(new Rect(x + 36.1f - 20f, r.y + 24.6f - 20f, 40f, 40f), type);
            HudArt.Text(new Rect(x + 66.9f, r.y + 11.9f - 4f, 195f, 32f), name, 22f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 14f);
            HudArt.Text(new Rect(x + W - 3f - 252.8f, r.y + 3.4f, 244.18f, 18f), PotionCount(type) + " in vault", 16f, PotionTipYellow, TextAnchor.MiddleRight, HudArt.Look.Plain);

            float y = r.y + headerH;
            Fill(new Rect(x, y, W - 3f, contentH), new Color32(0x2D, 0x2D, 0x2D, 255));
            y += 8f;
            foreach (var l in desc) { DrawRunLine(x + 16f, y, lineH, l, 16f); y += lineH; }
            if (effect != null)
            {
                y += 4f;
                Fill(new Rect(x + 16f, y, inner, 2f), new Color32(0x1F, 0x1F, 0x1F, 255));
                y += 2f + 8f;
                HudArt.Text(new Rect(x + 16f, y, inner, lineH), effect, 16f, PotionTipYellow, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                y += lineH;
            }
            if (dungeons > 0)
            {
                y += DungeonLabelGap;
                HudArt.Text(new Rect(x + 16f, y, inner, lineH), "Commonly found in:", 16f, PotionTipYellow, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                y += DungeonLabelStep;
                for (int i = 0; i < dungeons; i++)
                {
                    y += 4f;
                    DrawDungeonRow(new Rect(x + 16f, y, inner, DungeonRowH), o.CommonDungeons[i], i < o.CommonDungeonDiffs.Length ? o.CommonDungeonDiffs[i] : "");
                    y += DungeonRowH;
                }
            }
            if (footLines != null)
            {
                y = r.y + headerH + contentH;
                Fill(new Rect(x, y, W - 3f, footH), new Color32(0x22, 0x22, 0x24, 255));
                for (int i = 0; i < footLines.Count; i++) DrawRunLine(x + 16f, y + 4f + i * 22f, 26f, footLines[i], 18f);
            }
            TooltipFrame(new Rect(x, r.y, W - 3f, h));
        }

        private const float DungeonRowH = 28f;
        private const float DungeonLabelGap = 5.5f, DungeonLabelStep = 17.5f;
        private Dictionary<string, int> portalByDungeon;

        private int PortalOf(string dungeon)
        {
            if (portalByDungeon == null)
            {
                portalByDungeon = new Dictionary<string, int>();
                foreach (var kv in data.Objects)
                    if (kv.Value.Class == "Portal" && kv.Value.DungeonName.Length > 0 && !portalByDungeon.ContainsKey(kv.Value.DungeonName))
                        portalByDungeon[kv.Value.DungeonName] = kv.Key;
            }
            int t;
            return portalByDungeon.TryGetValue(dungeon, out t) ? t : -1;
        }

        private void DrawDungeonRow(Rect row, string dungeon, string diff)
        {
            Fill(row, new Color32(0x26, 0x26, 0x26, 255));
            int portal = PortalOf(dungeon);
            if (portal >= 0) Icon(new Rect(row.x + 15.4f - 12f, row.center.y - 12f, 24f, 24f), portal);
            HudArt.Text(new Rect(row.x + 35.4f, row.y, 210f, row.height), dungeon, 16f, PotionTipYellow, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            float d;
            if (float.TryParse(diff, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d))
                diff = d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            HudArt.Draw(new Rect(row.x + 254f, row.center.y - 4.67f, 8f, 9.33f), "difficulty_filled");
            HudArt.Text(new Rect(row.x + 266f, row.y, row.width - 266f, row.height), diff, 16f, new Color32(0xB3, 0xB3, 0xB3, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
