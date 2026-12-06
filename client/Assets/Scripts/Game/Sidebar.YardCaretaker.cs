using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool yardInfoOpen;
        private const int YardUpgrader5 = 0x1941;

        private static readonly string[,] YardTips =
        {
            { "Pets", "Pet", "Hatching a pet egg will provide you with a loyal pet that will follow you into battle." },
            { "Feeding", "Feeding", "Feed items from your inventory to your pets to make them stronger!" },
            { "Fusing", "Fusing", "With some of the technology we stole from the Mad Lab, we can fuse pets together to unlock new abilities, achieve higher max stats, and get your pets to evolve into stronger and more beautiful creatures! Fusing two pets from a given rarity level will produce a pet at a higher rarity level. You can fuse any two pets that are the same family and rarity at any time. However, pets will only have the highest possible ability levels if you fuse them after they have been fed enough items to reach their max ability levels." },
            { "Upgrade", "Upgrade", "You must upgrade your Pet Yard to fuse higher level rarity pets." },
            { "Wardrobe", "Wardrobe", "Change the appearance of your pets by accessing the computer terminal right over there.You can unlock pet skins in your wardrobe through hatching and fusing your pets.  Alternatively, you can also find pet skin unlocker items around the Realm and use them while in your Vault to collect more pet skins!" },
        };

        private static bool IsYardConsole(WorldObject o) { return o != null && o.Info != null && o.Info.Class == "PetUpgrader"; }

        private void DrawCaretakerPanel(WorldObject me, WorldObject caretaker, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            int hit = InteractionPanel("Yard Caretaker", null, Color.white, mouse, e, "Show Tips", "Manage Pets");
            if (hit == 0) yardInfoOpen = true;
            else if (hit == 1) OpenPets(FollowingPet(me), caretaker.Id);
        }

        private void DrawYardConsolePanel(WorldObject me, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (InteractionPanel("Console", null, Color.white, mouse, e, "Wardrobe") == 0) OpenWardrobe(FollowingPet(me));
        }

        private void DrawYardInfo()
        {
            var r = new Rect(MenuUi.W / 2f - 230f, MenuUi.H / 2f - 185f, 460f, 370f);
            MenuUi.Popup(r, "Yard Caretaker");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) { yardInfoOpen = false; return; }
            float cx = r.center.x;
            var box = new Rect(cx - 162f - 40f, r.y + 100f - 40f, 80f, 80f);
            MenuUi.Fill(box, new Color32(0x22, 0x21, 0x24, 255));
            ObjectInfo keeper;
            if (data.Objects.TryGetValue(YardUpgrader5, out keeper))
            {
                var sp = world.PictureOfInfo(keeper);
                if (sp != null) MenuUi.Picture(new Rect(box.x + 4f, box.y + 4f, 72f, 72f), sp.texture);
            }
            MenuUi.Text(new Rect(cx + 50f - 150f, r.y + 70.95f - 16f, 300f, 32f), "Welcome to your Pet Yard!", 20f, Color.white);
            MenuUi.Text(new Rect(cx + 50f - 150f, r.y + 125f - 39f, 300f, 78f),
                "Here you can hatch new pet eggs, feed items to strengthen your pets, and fuse two of your pets to take them to the next stage in their evolution! Enjoy your stay!",
                14f, Color.white, TextAnchor.UpperLeft, true);
            int hover = -1;
            var at = MenuUi.Mouse;
            for (int i = 0; i < YardTips.GetLength(0); i++)
            {
                var b = new Rect(cx - 100f, r.y + 170f + i * 36f, 200f, 32f);
                ForgeSliced(b, "character_charSelect");
                MenuUi.Text(new Rect(b.x, b.y - 2f, b.width, b.height), YardTips[i, 0], 22f, Color.white, TextAnchor.MiddleCenter);
                if (MenuUi.Over(b)) hover = i;
            }
            if (hover < 0 && yardTipShown >= 0) { hover = yardTipShown; at = new Vector2(cx + 40f, r.y + 186f + hover * 36f); }
            if (hover >= 0) YardTipBox(YardTips[hover, 1], YardTips[hover, 2], at);
        }

        private int yardTipShown = -1;

        private static void YardTipBox(string head, string body, Vector2 m)
        {
            const float w = 260f, headH = 34f;
            float bodyH = MenuUi.TextHeight(body, 14f, w - 32f) + 16f;
            var r = new Rect(Mathf.Clamp(m.x - w + 60f, 4f, MenuUi.W - w - 4f), Mathf.Clamp(m.y - headH - bodyH - 8f, 4f, MenuUi.H - headH - bodyH - 4f), w, headH + bodyH);
            MenuUi.Fill(r, PetPanelBack);
            MenuUi.Fill(new Rect(r.x, r.y, w, headH), PetHead);
            ForgeSliced(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), "tooltip_normal");
            MenuUi.Text(new Rect(r.x + 16f, r.y, w - 32f, headH), head, 16f, Color.white);
            MenuUi.Text(new Rect(r.x + 16f, r.y + headH + 8f, w - 32f, bodyH - 16f), body, 14f, MenuUi.Grey, TextAnchor.UpperLeft, true);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
