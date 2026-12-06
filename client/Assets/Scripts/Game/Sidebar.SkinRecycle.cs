using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int recycleSlot = -1;
        private int recycleItem;
        private Vector2 recycleAt;
        private bool recycleYes;

        private int SkinOf(ObjectInfo info)
        {
            var act = info.Activates.FirstOrDefault(a => a.Kind == "UnlockSkin");
            return act == null ? -1 : (int)act.Number("skinType", -1f);
        }

        private bool AsksSkinRecycle(int slot, Vector2 at)
        {
            ObjectInfo info;
            if (recycleYes || !data.Objects.TryGetValue(ItemAt(slot), out info)) { recycleYes = false; return false; }
            int skin = SkinOf(info);
            var owned = OwnedSkins != null ? OwnedSkins() : null;
            if (skin < 0 || owned == null) return false;
            if (!owned.Contains(skin)) { owned.Add(skin); return false; }
            if (ForgeRules.SkinCrystals(info.ItemTier, info.Soulbound) <= 0) return false;
            recycleSlot = slot; recycleItem = ItemAt(slot); recycleAt = at;
            AudioManager.Play("button_click");
            return true;
        }

        public void DrawSkinRecyclePopup()
        {
            if (recycleSlot < 0) return;
            if (ItemAt(recycleSlot) != recycleItem) { recycleSlot = -1; return; }
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { recycleSlot = -1; e.Use(); return; }
            ObjectInfo info;
            if (!data.Objects.TryGetValue(recycleItem, out info)) { recycleSlot = -1; return; }
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            KeyboardMouseInput.Dragging = true;
            float W = MenuUi.W, H = MenuUi.H;
            var r = new Rect(W / 2f - 200f, H / 2f - 137.5f, 400f, 275f);
            MenuUi.Popup(r, "Confirm replacement");
            var back = new Rect(r.center.x - 48f, r.center.y - 28f - 48f, 96f, 96f);
            MenuUi.Image(back, "character_characterBack");
            Icon(MenuUi.Px(back), recycleItem);
            int crystals = ForgeRules.SkinCrystals(info.ItemTier, info.Soulbound);
            MenuUi.Text(new Rect(r.x + 20f, back.yMax + 2f, r.width - 40f, 48f),
                "You already have this skin unlocked, would you like to turn this item into " + crystals + " Crystals of Fortune?", 18f,
                new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
            int slot = recycleSlot;
            if (MenuUi.Button(new Rect(r.center.x - 75f - 70f, r.yMax - 35f - 16f, 140f, 32f), "Yes", "button_primary"))
            {
                recycleSlot = -1;
                recycleYes = true;
                UseSlot(slot, recycleAt);
                recycleYes = false;
            }
            else if (MenuUi.Button(new Rect(r.center.x + 75f - 75f, r.yMax - 35f - 16f, 150f, 32f), "No", "button_secondary")) recycleSlot = -1;
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
