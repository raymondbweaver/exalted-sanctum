using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private Dictionary<int, int[]> createExaltLevels = new Dictionary<int, int[]>(), createExaltDone = new Dictionary<int, int[]>();
        private bool createExaltFetching;
        private float createExaltAt = -100f;
        private bool createUpgrades = true;

        private static readonly string[] ExaltShort = { "HP", "MP", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };
        private static readonly Color32 ExaltBlue = new Color32(0x00, 0x95, 0xFF, 255);

        private void RefreshCreateExaltations()
        {
            if (createExaltFetching || Time.unscaledTime - createExaltAt < 10f) return;
            createExaltFetching = true; createExaltAt = Time.unscaledTime;
            var done = new Dictionary<int, int[]>();
            CallApi((api, guid, pw) => api.GetExaltationLevels(guid, pw, done), (result, error) =>
            {
                createExaltFetching = false;
                if (error == null && result != null) { createExaltLevels = (Dictionary<int, int[]>)result; createExaltDone = done; }
            });
        }

        private int[] CreateLevels(ObjectInfo cls) { int[] l; return createExaltLevels.TryGetValue(cls.Type, out l) ? l : new int[Exaltation.StatCount]; }
        private int[] CreateCompletions(ObjectInfo cls) { int[] c; return createExaltDone.TryGetValue(cls.Type, out c) ? c : new int[Exaltation.StatCount]; }

        private int CreateGroupLevel(ObjectInfo sel, int at)
        {
            if (sel.SlotTypes.Length <= at) return 0;
            var group = new List<int[]>();
            foreach (var c in data.PlayableClasses()) if (c.SlotTypes.Length > at && c.SlotTypes[at] == sel.SlotTypes[at]) group.Add(CreateLevels(c));
            return Exaltation.GroupLevel(group);
        }

        private void DrawUpgradesToggle(Rect v)
        {
            if (CreateToggle(new Vector2(v.center.x - 121.8f, v.center.y - 49.9f), "Upgrades", ref createUpgrades)) upgradesTipAt = MenuUi.Mouse;
        }

        private static bool CreateToggle(Vector2 c, string title, ref bool on)
        {
            var hit = new Rect(c.x - 75f, c.y - 33.95f, 150f, 67.9f);
            var back = new Rect(c.x - 57.33f, c.y + 12.1f - 15f, 114.67f, 30f);
            MenuUi.Text(new Rect(c.x - 100f, c.y - 25.3f - 22.5f, 200f, 45f), title, 24f, Color.white, TextAnchor.LowerCenter);
            var sp = ExaltedSanctum.UI.UiAtlas.Get(on ? "options_on" : "options_off");
            if (sp != null)
            {
                var t = sp.texture; var tr = sp.textureRect;
                GuiBatch.DrawTextureWithTexCoords(MenuUi.Px(back), t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
            }
            if (on) MenuUi.Text(new Rect(back.center.x + 28f - 16f, back.center.y - 12f, 32f, 24f), "ON", 24f, Color.white, TextAnchor.MiddleCenter);
            else MenuUi.Text(new Rect(back.center.x - 25f - 16f, back.center.y - 12f, 32f, 24f), "OFF", 24f, new Color32(0x52, 0x15, 0x15, 255), TextAnchor.MiddleCenter);
            if (GUI.enabled && MenuUi.Clicked(hit)) on = !on;
            return GUI.enabled && MenuUi.Over(hit);
        }

        private Vector2? upgradesTipAt;
        private int createExaltTip = -1;
        private Vector2 createExaltTipAt;

        private void DrawCreateExaltTip(ObjectInfo sel)
        {
            int tip = createExaltTip;
            createExaltTip = -1;
            if (tip < 0 || sel == null) return;
            sidebar.MenuExaltTip(sel, createExaltLevels, CreateLevels(sel), CreateCompletions(sel), CreateGroupLevel(sel, 2), CreateGroupLevel(sel, 0), tip < 4 ? tip : -1, tip - 4, createExaltTipAt);
        }

        private void DrawUpgradesTip()
        {
            var at = upgradesTipAt;
            upgradesTipAt = null;
            if (at.HasValue)
                Sidebar.MenuInfoTip(at.Value, "Upgrades from Account Levels",
                    "As you progress through Account Levels you're rewarded new character bonuses such as better start equipment. They are only applied if this toggle is ON.");
        }

        private string NextExaltationText(ObjectInfo sel)
        {
            var table = data.Exaltations;
            int[] levels = CreateLevels(sel), done = CreateCompletions(sel);
            int stat = Exaltation.NextStat(levels, done, table);
            var s = stat >= 0 ? table.Stats[stat] : null;
            if (stat < 0) return "You completed all challenges and have <color=#0095ff>Exalted " + sel.Id + "</color>!";
            if (s == null || s.Dungeons.Count == 0) return "";
            int left = System.Math.Max(1, table.Needed(levels[stat] + 1) - done[stat]);
            return "<color=#0095FF>Next Exaltation:</color>\n" + string.Format("Complete <color=#ffffff>{0}</color> more {1} to permanently increase <color=#ffbf00>{2} by {3}</color>",
                left, s.Dungeons[0].Name, s.Id, s.Bonus);
        }

        private void DrawCreateExaltations(Rect r, ObjectInfo sel)
        {
            RefreshCreateExaltations();
            MenuUi.Sliced(r, "options_volume_slider", new Color32(0x2F, 0x2F, 0x2F, 255));
            MenuUi.Sliced(new Rect(r.x, r.y, r.width, 24f), "background_element_top", new Color32(0x3B, 0x3B, 0x3B, 255));
            MenuUi.Text(new Rect(r.x + 8f, r.y + 4f, 124f, 16f), "Exaltations", 18f, Color.white);
            int[] levels = CreateLevels(sel);
            int sum = 0; foreach (var l in levels) sum += l;
            int most = Exaltation.StatCount * data.Exaltations.MaxLevel;
            MenuUi.Text(new Rect(r.x + 132f, r.y + 4f, r.width - 140f, 16f), "<color=#0095ff>" + sum + "</color>/" + most, 18f, Color.white, TextAnchor.MiddleRight, false, true);

            float ox = r.center.x - 110f, oy = r.y + 60.3f - 28f;
            int armorSlot = sel.SlotTypes.Length > 2 ? sel.SlotTypes[2] : 0, weaponSlot = sel.SlotTypes.Length > 0 ? sel.SlotTypes[0] : 0;
            var grey = new Color32(0x92, 0x92, 0x92, 255);
            MenuUi.Text(new Rect(ox, oy, 95f, 14f), sel.Id, 14f, grey, TextAnchor.MiddleLeft);
            MenuUi.Text(new Rect(ox + 114f, oy, 52f, 14f), Exaltation.ArmorGroup(armorSlot), 14f, grey, TextAnchor.MiddleLeft);
            MenuUi.Text(new Rect(ox + 176f, oy, 52f, 14f), Exaltation.WeaponGroup(weaponSlot), 14f, grey, TextAnchor.MiddleLeft);
            int armor = CreateGroupLevel(sel, 2), weapon = CreateGroupLevel(sel, 0), all = Exaltation.AllStats(levels);
            string[] bonus = { "+" + Exaltation.XpPercent(levels) + "%", "+" + (Exaltation.DamagePerMille(levels) - 1000) / 10f + "%",
                               armor > 0 ? "-" + armor * Exaltation.InCombatMsPerLevel / 1000f + "s" : "0s", "+" + weapon * Exaltation.LootPercentPerLevel + "%" };
            string[] kind = { "XP", "DMG", "IC", "DR" };
            float[] at = { 0f, 52f, 114f, 176f };
            float[] progress = { Mathf.Min(4f, sum / 8f) / 4f, Mathf.Min(4, all) / 4f, armor / 5f, weapon / 5f };
            foreach (var d in new[] { 104f, 166f }) MenuUi.Fill(new Rect(ox + d, oy + 12.45f, 2f, 44f), new Color32(0x46, 0x46, 0x46, 255));
            for (int i = 0; i < 4; i++)
            {
                var m = new Rect(ox + at[i], oy + 12.45f, 44f, 44f);
                string frame = i < 2 ? "radialProgress_4" : "radialProgress_5";
                HudArt.Draw(MenuUi.Px(m), frame);
                MenuUi.Fill(new Rect(m.x + 6f, m.y + 6f, 32f, 32f), new Color32(0x18, 0x18, 0x18, 255));
                var fill = Event.current.type == EventType.Repaint ? sidebar.ExaltRingFill(frame, progress[i]) : null;
                if (fill != null) { var old = GUI.color; GUI.color = ExaltBlue; GuiBatch.DrawTexture(MenuUi.Px(m), fill); GUI.color = old; }
                if (GUI.enabled && MenuUi.Over(m)) { createExaltTip = i; createExaltTipAt = MenuUi.Mouse; }
                MenuUi.Text(new Rect(m.x, m.center.y - 2f - 7f, m.width, 14f), bonus[i], 14f, Color.white, TextAnchor.MiddleCenter);
                MenuUi.Text(new Rect(m.x, m.center.y + 8f - 7f, m.width, 14f), kind[i], 12f, new Color32(0xFF, 0xBF, 0x00, 255), TextAnchor.MiddleCenter);
            }

            float gx = r.center.x - 112.5f, gy = r.y + 100f + (160f - 4f - 144f) / 2f;
            for (int i = 0; i < Exaltation.StatCount; i++)
            {
                int stat = Exaltation.PanelOrder[i];
                var cell = new Rect(gx + (i % 2) * 115f, gy + (i / 2) * 38f, 110f, 30f);
                MenuUi.Sliced(cell, "tooltip_character_statFrame");
                if (GUI.enabled && MenuUi.Over(cell)) { createExaltTip = 4 + stat; createExaltTipAt = MenuUi.Mouse; }
                MenuUi.Text(new Rect(cell.x, cell.center.y - 12f - 7f, cell.width, 14f), ExaltShort[stat], 14f, new Color32(0x99, 0x99, 0x99, 255), TextAnchor.MiddleCenter);
                MenuUi.Text(new Rect(cell.x, cell.center.y + 3.5f - 11.5f, cell.width, 23f), levels[stat] + "/" + data.Exaltations.MaxLevel, 18f, Color.white, TextAnchor.MiddleCenter);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
