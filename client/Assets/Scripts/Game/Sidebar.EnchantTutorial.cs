using System.Text.RegularExpressions;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const string TutStep1 = "Welcome to the <color=#ff8800>Enchanter</color>!<br>Here you will be able reroll enchantments on your equipment in exchange for dusts and artifacts.";
        private const string TutStep2 = "Select a <color=#3287FF>rare</color> weapon.";
        private const string TutStep3 = "Click the Enchant button to reroll enchantments.<br><br><sprite=\"symbols\" index=0> Dust will be consumed.";
        private const string TutLock = "If there's an enchantment you really like,<br>you can <sprite=\"symbols\" index=3> <color=#ff8800>lock it</color> so that when you reroll, it will stay.<br><br>You can use <color=#ff8800>artifacts</color> to increase your chances of getting an enchantment of the type you prefer!";

        private int enchantTut;
        private float enchantTutAt = -1f;
        private Rect enchantTutRow, enchantTutButton;

        private void MaybeStartEnchantTutorial(EnchantStatePacket p)
        {
            if (!enchantOpen || p.TutorialDone || enchantTut != 0) return;
            var me = host.Me;
            bool free = false;
            for (int s = 4; s < 12 && me != null; s++) free |= Empty(SlotItem(me, s));
            if (!free) { enchantError = "Inventory Full"; return; }
            host.Send(new EnchantRequestPacket { Mode = EnchantRules.Tutorial });
            enchantTut = 1;
            enchantTutAt = -1f;
        }

        private int EnchantTutorialSlot(WorldObject me)
        {
            ObjectInfo info;
            for (int s = 0; s < 12 + BackpackSize(me); s++)
            {
                var d = DataAt(me, s);
                if (d != null && d.Rarity == data.Enchant.Settings.TutorialRarity && data.Objects.TryGetValue(SlotItem(me, s), out info)
                    && info.Id == data.Enchant.Settings.TutorialItem) return s;
            }
            return -1;
        }

        private static string TutText(string s)
        {
            return Regex.Replace(s.Replace("<br>", "\n"), "<sprite[^>]*>", "").Trim();
        }

        private bool EnchantTutorialInput(WorldObject me, float W, float H, Vector2 mouse)
        {
            var e = Event.current;
            if (enchantTut == 0 || (e.type != EventType.MouseDown && e.type != EventType.MouseUp && e.type != EventType.ScrollWheel)) return false;
            if (enchantTut == 1 || enchantTut == 4)
            {
                if (e.type == EventType.MouseDown && TutPopupButton(W, H).Contains(mouse))
                {
                    AudioManager.Play("button_click");
                    if (enchantTut == 1) { enchantTut = 2; enchantTutAt = Time.realtimeSinceStartup + 0.5f; }
                    else enchantTut = 0;
                }
                e.Use();
                return true;
            }
            var target = enchantTut == 2 ? enchantTutRow : enchantTutButton;
            if (enchantTut == 2 && Time.realtimeSinceStartup < enchantTutAt) { e.Use(); return true; }
            if (target.width > 0f && target.Contains(mouse)) return false;
            e.Use();
            return true;
        }

        private static Rect TutPopupButton(float W, float H) { return new Rect(W / 2f - 60f, H / 2f + 70f, 120f, 40f); }

        private void DrawEnchantTutorial(WorldObject me, float W, float H)
        {
            if (enchantTut == 0) return;
            var dim = new Color(0f, 0f, 0f, 0.6f);
            if (enchantTut == 1 || enchantTut == 4)
            {
                MenuUi.Fill(new Rect(0, 0, W, H), dim);
                var box = new Rect(W / 2f - 260f, H / 2f - 110f, 520f, 240f);
                ForgeSliced(box, "pet_collections_container");
                MenuUi.Text(new Rect(box.x + 24f, box.y + 20f, box.width - 48f, 140f), TutText(enchantTut == 1 ? TutStep1 : TutLock), 18f, Color.white, TextAnchor.MiddleCenter, true, true);
                var ok = TutPopupButton(W, H);
                ForgeSliced(ok, "button_primary");
                MenuUi.Text(ok, "OK", 18f, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            if (enchantTut == 2)
            {
                int slot = EnchantTutorialSlot(me);
                if (Time.realtimeSinceStartup < enchantTutAt) { MenuUi.Fill(new Rect(0, 0, W, H), dim); return; }
                if (slot < 0) { enchantTut = 0; return; }
                if (enchantPick == slot) { enchantTut = 3; return; }
            }
            var target = enchantTut == 2 ? enchantTutRow : enchantTutButton;
            if (target.width <= 0f) { MenuUi.Fill(new Rect(0, 0, W, H), dim); return; }
            MenuUi.Fill(new Rect(0, 0, W, target.y), dim);
            MenuUi.Fill(new Rect(0, target.yMax, W, H - target.yMax), dim);
            MenuUi.Fill(new Rect(0, target.y, target.x, target.height), dim);
            MenuUi.Fill(new Rect(target.xMax, target.y, W - target.xMax, target.height), dim);
            MenuUi.Fill(new Rect(target.x - 2f, target.y - 2f, target.width + 4f, 2f), new Color32(0xFF, 0x88, 0x00, 255));
            MenuUi.Fill(new Rect(target.x - 2f, target.yMax, target.width + 4f, 2f), new Color32(0xFF, 0x88, 0x00, 255));
            MenuUi.Fill(new Rect(target.x - 2f, target.y, 2f, target.height), new Color32(0xFF, 0x88, 0x00, 255));
            MenuUi.Fill(new Rect(target.xMax, target.y, 2f, target.height), new Color32(0xFF, 0x88, 0x00, 255));
            string text = TutText(enchantTut == 2 ? TutStep2 : TutStep3);
            float tw = 360f, th = MenuUi.TextHeight(text, 18f, tw - 24f, true) + 24f;
            float tx = enchantTut == 2 ? Mathf.Min(W - tw - 10f, target.xMax + 16f) : Mathf.Clamp(target.center.x - tw / 2f, 10f, W - tw - 10f);
            float ty = enchantTut == 2 ? target.center.y - th / 2f : target.y - th - 16f;
            var tip = new Rect(tx, ty, tw, th);
            ForgeSliced(tip, "pet_collections_container");
            MenuUi.Text(new Rect(tip.x + 12f, tip.y + 12f, tip.width - 24f, tip.height - 24f), text, 18f, Color.white, TextAnchor.MiddleCenter, true, true);
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
