using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly string[] PetRarities = { "Common", "Uncommon", "Rare", "Legendary", "Divine" };
        private const float EggShakeSeconds = 1.4f;

        public int ActivePetId;
        private HatchPetPacket hatched;
        private float hatchedAt;

        private static bool IsPet(WorldObject o) { return o != null && o.Info != null && o.Info.Class == "Pet"; }

        private void DrawPetPanel(WorldObject me, WorldObject pet, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            int rarity = Mathf.Clamp(Stat(pet, StatsType.PetRarity), 0, PetRarities.Length - 1);
            string name = !string.IsNullOrEmpty(pet.Name) ? pet.Name : pet.Info.Id;
            var pic = PetPicture(pet);
            if (pic != null) GuiBatch.DrawTexture(new Rect(18, y + 2, 40, 40), pic, ScaleMode.ScaleToFit);
            HudArt.Draw(new Rect(53.5f, y + 32.5f, 11f, 11f), "icon_info");
            petPortrait = new Rect(8f, y, 76f, 44f);
            petPortraitFrame = Time.frameCount;
            HudArt.Text(new Rect(64, y + 4, 128, 22), name, 18f, PetNameColour(rarity), TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            HudArt.Text(new Rect(64, y + 25, 128, 16), PetRarities[rarity], 16f, new Color32(0x5D, 0x5D, 0x5D, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            PetPanelForCheck = name + " / " + PetRarities[rarity] + (pic != null ? " / picture" : " / no picture");
            int id = Stat(pet, StatsType.PetInstanceId), owner = Stat(pet, StatsType.PetOwner);
            bool mine = owner == me.Id || (owner <= 0 && AreaName == "Pet Yard");
            if (!mine) return;
            bool following = owner == me.Id;
            if (InteractionButton(new Rect(16f, Height - 10f - 32f, 168f, 32f), following ? "Unfollow" : "Follow", mouse, e))
                host.Send(new ActivePetUpdateRequestPacket
                {
                    CommandType = following ? ActivePetUpdateRequestPacket.Unfollow : ActivePetUpdateRequestPacket.Follow, InstanceId = id
                });
        }

        private Rect petPortrait;
        private int petPortraitFrame = -1;

        private bool PetPortraitHovered(Vector2 mouse)
        {
            return petPortraitFrame == Time.frameCount && IsPet(interactive) && petPortrait.Contains(mouse);
        }

        private void DrawPetHoverCard(WorldObject pet, Vector2 mouse)
        {
            Vector2 at = (Vector2)GUI.matrix.MultiplyPoint3x4(mouse) / MenuUi.K;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;

            const float w = 250f, h = 343.44f;
            var r = new Rect(Mathf.Clamp(at.x - 10f - w, 7f, MenuUi.W - w - 7f), Mathf.Clamp(at.y - 10f - h, 4f, MenuUi.H - h - 11f), w, h);
            var header = new Rect(r.x + 2f, r.y + 2f, 246f, 59.44f);
            var info = new Rect(header.x, header.yMax, 246f, 170f);
            var grid = new Rect(info.x, info.yMax, 246f, 110f);
            ForgeSliced(new Rect(r.x - 7f, r.y - 4f, w + 14f, h + 15f), "tooltip_shadow");
            MenuUi.Fill(r, PetCardHead);
            MenuUi.Fill(info, PetCardBody);
            MenuUi.Fill(grid, PetCardBody);
            ForgeImage(new Rect(header.x + 14.5f, header.y + 14.5f, 16f, 16f), "gui_deco");
            ForgeImage(new Rect(header.xMax - 30.5f, header.y + 14.5f, 16f, 16f), "gui_deco", null, false, true);

            int rarity = PetRarityOf(pet);
            string name = PetName(pet), family = PetFamilyOf(pet);
            float size = 30f;
            while (size > 16f && MenuUi.TextWidth(name, size) > header.width - 40f) size -= 1f;
            MenuUi.Text(new Rect(header.x + 20f, header.y + 13f, header.width - 40f, 32f), name, size, rarity >= 4 ? PetDivineTitle : PetNameColour(rarity), TextAnchor.MiddleCenter);
            var pic = PetPicture(pet);
            if (pic != null) MenuUi.Picture(new Rect(info.center.x - 48f, info.y - 11.4f, 96f, 96f), pic);
            MenuUi.Text(new Rect(info.x, info.y + 84f, info.width, 16f), PetRarities[rarity], 16f, PetRarityText, TextAnchor.MiddleCenter);
            PetPill(new Rect(info.center.x - 58.67f, info.y + 99.77f, 117.33f, 18.67f), FamilyLabel(family), FamilyColour(family), 18f);

            ObjectInfo skin;
            if (!data.Objects.TryGetValue(Stat(pet, StatsType.PetSkin), out skin)) skin = pet.Info;
            int obtain = SkinObtain(skin);
            string word = obtain == 0 ? "commonly" : obtain == 1 ? "rarely" : "not";
            string colour = ColorUtility.ToHtmlStringRGB(obtain == 0 ? PetCommonly : obtain == 1 ? (Color)MenuUi.Light : PetNot);
            MenuUi.Text(new Rect(info.center.x - 105f, info.y + 127f, 210f, 36f), "Can <color=#" + colour + ">" + word + "</color> be obtained through hatching or fusion.", 16f, PetCardNote, TextAnchor.MiddleCenter, true, true);
            MenuUi.Fill(new Rect(info.center.x - 110f, info.y + 167.2f, 220f, 2f), PetCardDivider);

            int cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel)), open = PetAbilitiesOpen(rarity);
            string rows = "";
            for (int k = 0; k < 3; k++)
            {
                var slot = new Rect(grid.x + 15f, grid.y + 13f + k * 28f, 216f, 28f);
                bool on = k < open;
                string ability = AbilityName(pet, k);
                int level = Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k));
                string says = !on ? "" : level >= cap ? "Lvl Max" : "Lvl " + level + "/" + cap;
                MenuUi.Text(new Rect(slot.x, slot.y + 4f, 150f, 18f), ability, 16f, on ? PetAbilityName : PetCardNote, TextAnchor.MiddleLeft);
                MenuUi.Text(new Rect(slot.xMax - 100f, slot.y + 4f, 100f, 18f), says, 16f, Color.white, TextAnchor.MiddleRight);
                var bar = new Rect(slot.x, slot.yMax - 11f, slot.width, 8f);
                MenuUi.Fill(bar, PetBarBack);
                if (on) MenuUi.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(level / (float)cap), bar.height), PetBarFill);
                rows += (k == 0 ? "" : ", ") + ability + " " + (on ? says : "locked");
            }
            ForgeSliced(new Rect(r.x - 3f, r.y - 3f, w + 6f, h + 6f), "tooltip_normal");
            PetCardForCheck = name + " / " + PetRarities[rarity] + " / " + FamilyLabel(family) + " / " + word + " / " + rows;
            PetCardRectForCheck = r;
            GUI.matrix = saved;
        }

        private static readonly Color PetCardHead = new Color32(0x22, 0x22, 0x24, 255), PetCardBody = new Color32(0x2D, 0x2D, 0x2D, 255);
        private static readonly Color PetCardNote = new Color32(0x5D, 0x5D, 0x5D, 255), PetCardDivider = new Color32(0x1F, 0x1F, 0x1F, 255);

        internal string PetCardForCheck = "";
        internal Rect PetCardRectForCheck;
        internal Rect PetPortraitForCheck { get { return petPortrait; } }

        private static readonly Color PetNameBlue = new Color32(0x2E, 0x78, 0xFE, 255);
        private static Color PetNameColour(int rarity) { return rarity == 0 ? Color.white : PetNameBlue; }

        internal string PetPanelForCheck = "";

        public void OnHatchPet(HatchPetPacket p)
        {
            hatched = p;
            hatchedAt = Time.unscaledTime;
            ownedSkins.Add(p.PetSkin);
            AudioManager.Play("button_click");
        }

        public void DrawHatchPopup()
        {
            if (hatched == null) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return)) { hatched = null; e.Use(); return; }
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;

            var r = new Rect(MenuUi.W / 2f - 250f, MenuUi.H / 2f - 180f, 500f, 360f);
            MenuUi.Popup(r, "Pet hatching!");
            float t = Time.unscaledTime - hatchedAt;
            var c = r.center;
            if (t < EggShakeSeconds)
            {
                ObjectInfo egg;
                float shake = Mathf.Sin(t * 40f) * 6f * (t / EggShakeSeconds);
                if (data.Objects.TryGetValue(hatched.ItemType, out egg))
                {
                    var sp = world.PictureOfInfo(egg);
                    if (sp != null) MenuUi.Picture(new Rect(c.x - 48f + shake, c.y + 44f - 96f, 96f, 96f), sp.texture);
                }
            }
            else
            {
                ObjectInfo skin;
                if (data.Objects.TryGetValue(hatched.PetSkin, out skin))
                {
                    var sp = world.PictureOfInfo(skin);
                    if (sp != null) MenuUi.Picture(new Rect(c.x - 48f, c.y - 4f - 48f, 96f, 96f), sp.texture);
                }
                MenuUi.Text(new Rect(r.x + 16f, c.y - 88f - 16f, r.width - 32f, 32f), hatched.PetName, 32f, Color.white, TextAnchor.MiddleCenter);
                MenuUi.Text(new Rect(c.x - 200f, c.y + 80f - 30f, 400f, 60f), "New Pet Skin added to your Wardrobe!", 24f, Color.white, TextAnchor.MiddleCenter, true);
                if (MenuUi.Button(new Rect(c.x - 90f, r.yMax - 40f - 16f, 180f, 32f), "Send to yard")) hatched = null;
            }
            if (e.type == EventType.MouseDown && r.Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
