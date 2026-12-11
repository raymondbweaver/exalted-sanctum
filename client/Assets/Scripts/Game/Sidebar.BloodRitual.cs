using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color RitualOk = new Color(0.655f, 0.753f, 0.216f);
        private static readonly Color RitualColumn = new Color32(0x90, 0x90, 0x90, 255);

        private const string RitualTitle = "Priest of the Blood Ritual";
        private bool ritualOpen;
        private int ritualPage = 1;

        private static bool AtRitual(WorldObject o) { return o != null && o.Info != null && o.Info.Class == "BloodRitualSwitcher"; }

        private void DrawRitualPanel(WorldObject me, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (AccountLocked(AccountLevels.Crucible, AccountLevels.CrucibleLocked, RitualTitle)) return;
            HudArt.Text(new Rect(6, y + 4, 188, 30), RitualTitle, 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            if (ExaltButton(new Rect(12, y + 44, 176, 30), "View Blood Ritual", "button_primary", mouse, e)) OpenRitual(me);
        }

        private void OpenRitual(WorldObject me)
        {
            int level = Stat(me, StatsType.BloodRitual);
            ritualPage = BloodRitual.Valid(level) ? level : 1;
            ritualOpen = true;
        }

        public void DrawRitualPopup(WorldObject me)
        {
            if (!ritualOpen) return;
            if (me == null || !AtRitual(interactive)) { ritualOpen = false; return; }
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { ritualOpen = false; e.Use(); return; }
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            int level = Stat(me, StatsType.BloodRitual);

            var r = new Rect(MenuUi.W / 2f - 360f, MenuUi.H / 2f - 240.66f, 720f, 481.31f);
            MenuUi.Popup(r, "Blood Ritual");

            var cols = new Rect(r.center.x - 0.78f - 336.56f, r.center.y + 11.2f - 167.27f, 673.12f, 334.54f);
            float cw = (cols.width - 16f) / 3f;
            var defs = new Rect(cols.x, cols.y, cw, cols.height);
            var mods = new Rect(cols.x + cw + 8f, cols.y, cw, cols.height);
            var rewards = new Rect(cols.x + 2f * (cw + 8f), cols.y, cw, cols.height);
            foreach (var c in new[] { defs, mods, rewards }) MenuUi.Sliced(c, "options_field_01", RitualColumn);

            int small = Mathf.RoundToInt(22f * 0.8f * MenuUi.K);
            MenuUi.Text(new Rect(defs.x + 9f, defs.y + 8.84f, defs.width - 18f, defs.height - 17.68f),
                "<color=#8FCF45>WHAT IS THE BLOOD RITUAL</color>\n<size=" + small + ">The blood ritual is sacrificing your Maximum HP for Attack Power or sacrificing Attack Power for Maximum HP.\n\n"
                + "At certain thresholds by sacrificing greater maximum HP you will receive a damage boost.</size>", 22f, Color.white, TextAnchor.UpperLeft, true, true);

            MenuUi.Text(new Rect(mods.x + 9f, mods.center.y - 139.66f - 18.61f, mods.width - 18f, 37.22f), "MODIFIERS", 22f, new Color32(0x2C, 0x9A, 0xF1, 255), TextAnchor.MiddleCenter);
            var lines = BloodRitual.Lines(ritualPage);
            var list = new Rect(mods.x + 9f, mods.y + 46f + 16f, 200.04f, 26f * lines.Length);
            for (int i = 0; i < lines.Length; i++) MenuUi.Text(new Rect(list.x, list.y + 26f * i, list.width, 26f), lines[i], 22f, Color.white);
            if (ritualPage == level)
            {
                var tag = new Rect(list.center.x - 8.3f - 28.8f, list.yMax + 13.3f - 7.65f, 57.6f, 15.3f);
                MenuUi.Sliced(tag, "attributes_stats_list_button_white", new Color32(0xDC, 0x85, 0x15, 255));
                MenuUi.Text(tag, "CURRENT", 12f, Color.white, TextAnchor.MiddleCenter);
            }
            float dotsW = BloodRitual.Levels * 8f + (BloodRitual.Levels - 1) * 2f;
            var dots = new Rect(mods.center.x - dotsW / 2f, mods.yMax - 30.5f - 12f, dotsW, 24f);
            for (int i = 1; i <= BloodRitual.Levels; i++)
                MenuUi.Image(new Rect(dots.x + (i - 1) * 10f, dots.center.y - 4f, 8f, 8f), "circle8", new Color(1f, 1f, 1f, i == ritualPage ? 0.749f : 0.349f));
            var left = new Rect(dots.x - 32f - 18f, dots.center.y - 24f, 36f, 48f);
            var right = new Rect(dots.xMax + 32f - 18f, dots.center.y - 24f, 36f, 48f);
            if (RitualArrow(left, false, ritualPage > 1)) ritualPage--;
            if (RitualArrow(right, true, ritualPage < BloodRitual.Levels)) ritualPage++;

            MenuUi.Text(new Rect(rewards.x + 9f, rewards.center.y - 139.66f - 18.61f, rewards.width - 18f, 37.22f), "BLOOD RITUAL REWARDS", 22f, new Color32(0xFF, 0xF5, 0x47, 255), TextAnchor.MiddleCenter, false, false);
            MenuUi.Text(new Rect(rewards.x + 9.6f, rewards.y + 27.73f + 18.49f, rewards.width - 18f, rewards.height - 55.45f),
                "By performing a Blood Ritual you will get increased loot drop chance.", 19f, Color.white, TextAnchor.UpperLeft, true);

            if (MenuUi.Button(new Rect(r.center.x - 114.9f - 45f, r.yMax - 35f - 16f, 90f, 32f), "Cancel", "button_secondary")) ritualOpen = false;
            var proceed = new Rect(r.center.x + 53.04f - 112.95f, r.yMax - 35f - 16f, 225.89f, 32f);
            bool leave = level > 0;
            MenuUi.Sliced(proceed, "button_hover", RitualOk);
            MenuUi.Text(new Rect(proceed.x, proceed.y - 1f, proceed.width, proceed.height), leave ? "Disable challenge" : "Take on challenge", 18f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(proceed))
            {
                host.Send(new ActivateCruciblePacket { CrucibleId = BloodRitual.Id(leave ? level : ritualPage), Activate = !leave });
                AudioManager.Play("button_click");
                ritualOpen = false;
            }
            if (e.type == EventType.MouseDown && r.Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

        private static bool RitualArrow(Rect r, bool right, bool enabled)
        {
            bool hit = MenuUi.Button(r, "", "button_secondary", 18f, enabled);
            MenuUi.Image(new Rect(r.center.x - 6f, r.center.y - 10.5f, 12f, 21f), "options_arrow", enabled ? Color.white : new Color(1f, 1f, 1f, 0.4f), false, right);
            return hit;
        }

    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
