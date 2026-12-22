using System;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const string PetTutorialKey = "petTutorialStep";
        internal const int PetTutorialIntro = 0, PetTutorialEgg = 1, PetTutorialFollow = 2, PetTutorialFood = 3, PetTutorialManage = 4,
            PetTutorialFuse = 5, PetTutorialDone = 6;
        private int petTutorialStep = -1;
        private int petTutorialEgg = -2, petTutorialFood = -2, petTutorialPet = -2;
        private static readonly Color PetTipGrey = new Color32(0xCC, 0xCC, 0xCC, 255);

        private const string PetTipIntro1 = "As you play, you will find <color=#ff8800>eggs</color> of different rarities. Here, you can hatch them to obtain <color=#ff8800>pets</color> with unique abilities that will help you on your adventure!";
        private const string PetTipIntro2 = "Your pet's abilities can be improved by leveling them up through <color=#ff8800>feeding them with selected food</color>!";
        private const string PetTipEgg = "Double click the <color=#ff8800>egg in your inventory</color> to hatch your first pet!";
        private const string PetTipFollow = "Approach your pets in the pet yard, and the <color=#ff8800>\"Follow\"</color> option will appear. This will make them stay by your side at all times so you can use their abilities!";
        private const string PetTipFood = "You can level up pets and make them stronger by <color=#ff8800>feeding</color> them items and specialized food.\n\nGo to the <color=#ff8800>Pet Yard Caretaker</color> to manage your pets and learn more.";
        private const string PetTipFeed = "Select the <color=#ff8800>food</color> to give it to your pet, then click the currency you want to use to feed it.\n\nEach food has a <color=#ff8800>feed power</color>: the higher it is, the more your pet will level up!";
        private const string PetTipFuse = "After leveling your pet to your desired level, you will be able to <color=#ff8800>fuse it</color> with another pet to obtain a new one.";

        private void SetPetTutorial(int step)
        {
            petTutorialStep = step;
            try { PlayerPrefs.SetInt(PetTutorialKey, step); PlayerPrefs.Save(); } catch (Exception) { }
        }

        private int TypeOfId(string id)
        {
            var o = data.Objects.Values.FirstOrDefault(x => x.Id == id);
            return o != null ? o.Type : -1;
        }

        private int HeldEggSlot(WorldObject me)
        {
            for (int s = 4; s < 20; s++)
            {
                ObjectInfo info;
                int t = SlotItem(me, s);
                if (t > 0 && data.Objects.TryGetValue(t, out info) && info.Activates.Any(a => a.Kind == "CreatePet")) return s;
            }
            return -1;
        }

        private int PetTutorialShowing(WorldObject me)
        {
            if (me == null || AreaName != "Pet Yard") return -1;
            if (petTutorialStep < 0) { int s0 = 0; try { s0 = PlayerPrefs.GetInt(PetTutorialKey, 0); } catch (Exception) { } petTutorialStep = s0; }
            if (hatched != null || PurchaseOpen) return -1;
            bool screen = petsOpen || wardrobeOpen || releaseOpen || evolved != null || yardInfoOpen || yardUpgradeOpen || yardLeaveOpen;
            switch (petTutorialStep)
            {
                case PetTutorialIntro: case PetTutorialFollow: case PetTutorialFood: return screen ? -1 : petTutorialStep;
                case PetTutorialEgg:
                    if (screen) return -1;
                    if (HeldEggSlot(me) < 0) { SetPetTutorial(PetTutorialFollow); return PetTutorialFollow; }
                    return PetTutorialEgg;
                case PetTutorialManage: return petsOpen && petTab == 0 && feedConfirm < 0 && !releaseOpen && !choosePetOpen ? PetTutorialManage : -1;
                case PetTutorialFuse: return petsOpen && feedConfirm < 0 && fuseConfirm < 0 && fuseWarning == null ? PetTutorialFuse : -1;
                default: return -1;
            }
        }

        private void PetTutorialHatched() { if (petTutorialStep == PetTutorialEgg) SetPetTutorial(PetTutorialFollow); }

        private void PetTutorialFed() { if (petTutorialStep == PetTutorialManage) SetPetTutorial(PetTutorialFuse); }

        private static Rect PetTipRect(int step)
        {
            float W = MenuUi.W, H = MenuUi.H;
            switch (step)
            {
                case PetTutorialIntro: return new Rect(W / 2f - 287.15f, H / 2f - 224.61f, 574.29f, 449.22f);
                case PetTutorialManage: return new Rect(W / 2f + 157f - 200f, H / 2f - 21f - 110f, 400f, 220f);
                case PetTutorialFuse: return new Rect(W / 2f + 157f - 200f, H / 2f - 1.28f - 90.28f, 400f, 180.56f);
                default: return new Rect(W - 200.24f - 235f - 220.68f, H - 167f - 114.55f, 441.35f, 229.09f);
            }
        }

        private EventType HoldUnderPetTutorial(WorldObject me, Event e)
        {
            int step = PetTutorialShowing(me);
            if (step < 0 || step == PetTutorialEgg) return EventType.Ignore;
            if (!(e.isMouse || e.isKey || e.type == EventType.ScrollWheel)) return EventType.Ignore;
            if (step == PetTutorialManage && !(e.isMouse && PetTipRect(step).Contains(MenuUi.Mouse))) return EventType.Ignore;
            var held = e.type;
            e.type = EventType.Ignore;
            return held;
        }

        private void DrawPetTutorial(WorldObject me, EventType held)
        {
            var e = Event.current;
            if (held != EventType.Ignore) e.type = held;
            int step = PetTutorialShowing(me);
            if (step < 0) return;
            if (petTutorialEgg == -2) { petTutorialEgg = TypeOfId("Common Feline Egg"); petTutorialFood = TypeOfId("Power Pizza"); petTutorialPet = TypeOfId("Black Cat Skin"); }
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            bool blocking = step != PetTutorialEgg && step != PetTutorialManage;
            if (blocking) KeyboardMouseInput.Dragging = true;
            var r = PetTipRect(step);
            bool ok = false;
            if (blocking && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return)) { ok = true; e.Use(); }
            switch (step)
            {
                case PetTutorialIntro: ok |= DrawPetTipIntro(r); break;
                case PetTutorialEgg: DrawPetTipEgg(me, r); break;
                case PetTutorialManage:
                    MenuUi.Fill(new Rect(0, 0, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0x40 / 255f));
                    var mb = MenuUi.Popup(r, "Pet Yard", false);
                    MenuUi.Text(new Rect(r.x + 20f, mb.y + 12f, r.width - 40f, 125f), PetTipFeed, 18f, PetTipGrey, TextAnchor.MiddleCenter, true, true);
                    if (e.isMouse && r.Contains(MenuUi.Mouse)) e.Use();
                    break;
                case PetTutorialFuse:
                    MenuUi.Fill(new Rect(0, 0, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0x40 / 255f));
                    MenuUi.Popup(r, "Pet Yard", false);
                    MenuUi.Text(new Rect(r.x + 20f, r.y + 44.06f, r.width - 40f, 82f), PetTipFuse, 18f, PetTipGrey, TextAnchor.MiddleCenter, true, true);
                    ok |= MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 27.4f - 16f, 180f, 32f), "OK", "button_secondary");
                    break;
                default:
                    PetTipPanelFade();
                    MenuUi.Popup(r, "Pet Yard", false);
                    float mid = r.y + 43f + (r.height - 43f) / 2f;
                    float th = Mathf.Max(64.21f, MenuUi.TextHeight(step == PetTutorialFollow ? PetTipFollow : PetTipFood, 18f, r.width - 40f, true));
                    MenuUi.Text(new Rect(r.x + 20f, mid - 26.4f - th / 2f, r.width - 40f, th), step == PetTutorialFollow ? PetTipFollow : PetTipFood, 18f, PetTipGrey, TextAnchor.MiddleCenter, true, true);
                    ok |= MenuUi.Button(new Rect(r.center.x - 0.32f - 90f, r.yMax - 42.6f - 16f, 180f, 32f), "OK", "button_secondary");
                    break;
            }
            if (ok)
            {
                if (step == PetTutorialIntro) SetPetTutorial(PetTutorialEgg);
                else if (step == PetTutorialFollow) SetPetTutorial(PetTutorialFood);
                else if (step == PetTutorialFood) SetPetTutorial(PetTutorialManage);
                else if (step == PetTutorialFuse) SetPetTutorial(PetTutorialDone);
            }
            if (blocking && (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ScrollWheel)) e.Use();
            GUI.matrix = saved;
        }

        private static void PetTipPanelFade()
        {
            MenuUi.Fill(new Rect(0, 0, MenuUi.W - 200.24f, MenuUi.H), new Color(0f, 0f, 0f, 100f / 255f));
        }

        private void DrawPetTipEgg(WorldObject me, Rect r)
        {
            PetTipPanelFade();
            var body = MenuUi.Popup(r, "Pet Yard", false);
            float mid = body.y + body.height / 2f;
            var slot = new Rect(r.center.x - 39.11f, mid - 46.87f - 38.13f, 78.22f, 76.26f);
            ForgeSliced(slot, "gui_inventory");
            int eggSlot = HeldEggSlot(me);
            int egg = eggSlot >= 0 ? SlotItem(me, eggSlot) : petTutorialEgg;
            if (egg > 0) Icon(MenuUi.Px(new Rect(slot.center.x - 24f, slot.center.y - 24f, 48f, 48f)), egg, null, -1, false);
            MenuUi.Text(new Rect(r.x + 20f, mid + 24.7f - 32.1f, r.width - 40f, 64.21f), PetTipEgg, 18f, PetTipGrey, TextAnchor.MiddleCenter, true, true);
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) SetPetTutorial(PetTutorialFollow);
        }

        private bool DrawPetTipIntro(Rect r)
        {
            MenuUi.Popup(r, "Pet Yard");
            PetTipBorderBox(new Rect(r.x + 20f, r.y + 89.8f - 39.7f, r.width - 40f, 79.4f), PetTipIntro1);
            float rowY = r.y + r.height / 2f - 63f;
            if (petTutorialEgg > 0) Icon(MenuUi.Px(new Rect(r.x + 198.6f - 16f, rowY - 16f, 32f, 32f)), petTutorialEgg, null, -1, false);
            ForgeImage(new Rect(r.center.x - 55.36f, rowY - 10.2f, 110.72f, 20.39f), "long_arrow");
            var cat = petTutorialPet > 0 ? SkinPicture(petTutorialPet) : null;
            if (cat != null) MenuUi.Picture(new Rect(r.x + 373.7f - 16f, rowY - 16f, 32f, 32f), cat);
            PetTipBorderBox(new Rect(r.x + 20f, r.y + 235.4f - 39.7f, r.width - 40f, 79.4f), PetTipIntro2);
            if (petTutorialFood > 0) Icon(MenuUi.Px(new Rect(r.x + 284.4f - 16f, r.y + r.height / 2f + 94.3f - 16f, 32f, 32f)), petTutorialFood, null, -1, false);
            ForgeImage(new Rect(r.center.x - 55.36f, r.y + r.height / 2f + 121.1f - 10.2f, 110.72f, 20.39f), "long_arrow");
            PetTipCard(new Vector2(r.x + 135.2f, r.y + 334.66f), cat, "Lvl. 0/50", "", 0f);
            PetTipCard(new Vector2(r.x + 470.75f, r.y + 334.63f), cat, "Lvl. 19/50", "+18", 19f / 50f);
            return MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 26.2f - 16f, 180f, 32f), "OK", "button_secondary");
        }

        private static void PetTipBorderBox(Rect b, string text)
        {
            ForgeSliced(b, "options_volume_slider", new Color32(0x1A, 0x1A, 0x1C, 255));
            ForgeImage(new Rect(b.x, b.y, 24f, 24f), "popup_deco");
            ForgeImage(new Rect(b.xMax - 24f, b.y, 24f, 24f), "popup_deco", null, false, true);
            ForgeImage(new Rect(b.x, b.yMax - 24f, 24f, 24f), "popup_deco");
            ForgeImage(new Rect(b.xMax - 24f, b.yMax - 24f, 24f, 24f), "popup_deco", null, false, true);
            MenuUi.Text(new Rect(b.x + 12f, b.y + 12f, b.width - 24f, b.height - 24f), text, 18f, PetTipGrey, TextAnchor.MiddleCenter, true, true);
        }

        private void PetTipCard(Vector2 c, Texture pet, string level, string plus, float fill)
        {
            const float k = 0.75f;
            var icon = new Rect(c.x - 95.3f * k - 54f * k, c.y - 4.25f * k - 54f * k, 108f * k, 108f * k);
            if (pet != null) MenuUi.Picture(icon, pet);
            float px = c.x - 95.3f * k;
            MenuUi.Text(new Rect(px - 91f * k, c.y + 52.1f * k, 182f * k, 16f * k), "Common", 16f * k, new Color32(0xB0, 0xB0, 0xB0, 255), TextAnchor.MiddleCenter);
            float fw = MenuUi.TextWidth("Feline", 18f * k) + 12f;
            var label = new Rect(px - fw / 2f, c.y + 77.1f * k - 9f * k, fw, 18f * k);
            ForgeSliced(label, "petLabel", new Color32(0xEC, 0x00, 0x8A, 255));
            MenuUi.Text(new Rect(label.x, label.y + 1f, label.width, label.height - 2f), "Feline", 18f * k, Color.white, TextAnchor.MiddleCenter);
            float gridLeft = c.x + 43f * k - 181f * k, gridTop = c.y - 64.2f * k;
            float boxX = gridLeft + (362f - 25f) * k / 2f - 60f * k;
            float y = gridTop + (121f - (29f + 28f + 28f + 2f * 6.17f)) * k / 2f;
            string[] names = { "Attack Far", "Decoy", "Savage" };
            Color[] colours = { new Color32(0xFD, 0x94, 0x26, 255), new Color32(0xA4, 0xA4, 0xA4, 255), new Color32(0x9C, 0x9C, 0x9C, 255) };
            for (int i = 0; i < 3; i++)
            {
                float h = (i == 0 ? 29f : 28f) * k;
                var row = new Rect(boxX, y, 120f * k, h);
                MenuUi.Text(new Rect(row.x, row.y + 4f * k, 200f * k, 18f * k), names[i], 16f * k, colours[i], TextAnchor.UpperLeft);
                var bar = new Rect(row.x, row.yMax - 3f * k - 8f * k, row.width, 8f * k);
                MenuUi.Fill(bar, new Color32(0x66, 0x66, 0x66, 255));
                if (i == 0)
                {
                    MenuUi.Text(new Rect(row.xMax - 200f * k, row.y + 4f * k, 200f * k, 18f * k), level, 16f * k, Color.white, TextAnchor.UpperRight);
                    if (plus != "") MenuUi.Text(new Rect(row.xMax + 0.3f * k, row.y + 4f * k, 50f * k, 18f * k), plus, 16f * k, new Color32(0x22, 0xA4, 0x16, 255), TextAnchor.UpperLeft);
                    if (fill > 0f) MenuUi.Fill(new Rect(bar.x, bar.y, bar.width * fill, bar.height), new Color32(0x67, 0xC4, 0x54, 255));
                }
                y += h + 6.17f * k;
            }
        }

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
