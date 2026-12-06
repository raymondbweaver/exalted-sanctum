using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Dictionary<string, Color32> PetFamilyColours = new Dictionary<string, Color32>
        {
            { "Aquatic", new Color32(43, 108, 237, 255) }, { "Automaton", new Color32(87, 80, 78, 255) }, { "Avian", new Color32(240, 117, 129, 255) },
            { "Canine", new Color32(231, 128, 61, 255) }, { "Exotic", new Color32(221, 11, 139, 255) }, { "Farm", new Color32(101, 62, 34, 255) },
            { "Feline", new Color32(212, 138, 63, 255) }, { "Humanoid", new Color32(192, 116, 176, 255) }, { "Insect", new Color32(33, 255, 105, 255) },
            { "Penguin", new Color32(182, 182, 182, 255) }, { "Reptile", new Color32(15, 220, 78, 255) }, { "Spooky", new Color32(151, 26, 233, 255) },
            { "Woodland", new Color32(118, 36, 30, 255) }, { "? ? ? ?", new Color32(238, 30, 55, 255) },
        };
        private static readonly Color PetStylePill = new Color32(221, 11, 139, 255);
        private static readonly Color PetStyleSection = new Color32(0x37, 0x37, 0x37, 255), PetStyleHead = new Color32(0x5A, 0x5A, 0x5A, 255);
        private static readonly Color PetTipBody = new Color32(44, 44, 44, 255), PetDivineTitle = new Color32(253, 213, 63, 255);
        private static readonly Color PetCommonly = new Color32(153, 236, 8, 255), PetNot = new Color32(238, 30, 55, 255);

        private static Color FamilyColour(string family)
        {
            Color32 c;
            return PetFamilyColours.TryGetValue(family ?? "", out c) ? (Color)c : (Color)new Color32(120, 120, 120, 255);
        }

        private static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        private int wardrobeTab;
        private int petStyleCategory;
        private string petStyleSearch = "";
        private int petStylePicked;
        private float petStyleScroll, chooseScroll;
        private readonly Dictionary<Texture, Texture2D> greyPictures = new Dictionary<Texture, Texture2D>();

        private static readonly string[] PetStyleCategories = { "All", "Other", "Pulse", "Inner Glow", "Pulse Glow", "Hologram", "Scroller", "Flipbook" };
        private static readonly string[] PetStyleSections = { "", "Other", "Pulse", "InnerGlow", "PulseGlow", "Hologram", "Scroller", "Flipbook" };
        private static string StyleSectionOf(ArcaneStyles.Style s)
        {
            int i = Array.IndexOf(ArcaneStyles.Categories, s.Category);
            return i == 1 ? "Pulse" : i == 2 ? "InnerGlow" : i == 3 ? "PulseGlow" : i == 4 ? "Hologram" : i == 5 ? "Flipbook" : i == 6 ? "Scroller" : "Other";
        }

        private const int PetStyleRemoverStone = 0x3153, PetStoneIcon = 0xBBC;

        private List<ObjectInfo> wardrobeSkins;
        private List<ObjectInfo> WardrobeSkins()
        {
            if (wardrobeSkins == null)
                wardrobeSkins = data.Objects.Values.Where(o => o.Class == "PetSkin").OrderBy(o => Array.IndexOf(PetFamilies, o.Family ?? "") < 0 ? 99 : Array.IndexOf(PetFamilies, o.Family ?? ""))
                    .ThenBy(o => SkinRarityIndex(o)).ThenBy(o => o.Type).ToList();
            return wardrobeSkins;
        }

        private static int SkinRarityIndex(ObjectInfo o) { int i = Array.IndexOf(PetRarities, o.Rarity ?? ""); return i < 0 ? 0 : i; }
        private bool OwnsSkin(WorldObject me, int skin) { return ownedSkins.Contains(skin) || YardPets(me).Any(o => Stat(o, StatsType.PetSkin) == skin); }
        private bool SkinWorn(WorldObject me, int skin) { return YardPets(me).Any(o => Stat(o, StatsType.PetSkin) == skin); }

        private Dictionary<string, ObjectInfo> formBySkin;
        private int SkinObtain(ObjectInfo skin)
        {
            if (formBySkin == null)
            {
                formBySkin = new Dictionary<string, ObjectInfo>();
                foreach (var o in data.Objects.Values)
                    if (o.Class == "Pet" && !string.IsNullOrEmpty(o.DefaultSkin) && !formBySkin.ContainsKey(o.DefaultSkin)) formBySkin[o.DefaultSkin] = o;
            }
            ObjectInfo form;
            return formBySkin.TryGetValue(skin.Id, out form) ? form.PetObtain : 2;
        }

        private static string SkinName(ObjectInfo o) { return !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id; }

        private Texture GreyPicture(Texture t)
        {
            if (t == null) return null;
            Texture2D g;
            if (greyPictures.TryGetValue(t, out g)) return g ?? t;
            g = null;
            var src = t as Texture2D;
            try
            {
                if (src != null)
                {
                    var px = src.GetPixels();
                    for (int i = 0; i < px.Length; i++) { float l = px[i].r * 0.299f + px[i].g * 0.587f + px[i].b * 0.114f; px[i] = new Color(l, l, l, px[i].a); }
                    g = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    g.SetPixels(px);
                    g.Apply(false, false);
                }
            }
            catch (UnityException) { g = null; }
            greyPictures[t] = g;
            return g ?? t;
        }

        private static void PetPill(Rect r, string text, Color colour, float size = 15f)
        {
            ForgeSliced(r, "petLabel", colour);
            MenuUi.Text(new Rect(r.x, r.y - 1f, r.width, r.height), text, size, Color.white, TextAnchor.MiddleCenter);
        }

        private static string FamilyLabel(string family) { return family == "? ? ? ?" ? "? ? ? ?" : string.IsNullOrEmpty(family) ? "Other" : family; }

        private bool PetPriceButton(Rect r, int price, bool fame, bool enabled)
        {
            bool hit = MenuUi.Button(r, "", "button_buy", 18f, enabled);
            string s = price.ToString("N0");
            float tw = MenuUi.TextWidth(s, 18f);
            float x = r.center.x - (tw + 24f) / 2f;
            MenuUi.Text(new Rect(x, r.y - 1f, tw, r.height), s, 18f, Color.white);
            ForgeImage(new Rect(x + tw + 3f, r.center.y - 10f, 20f, 20f), fame ? "fame_icon" : "gold_icon", enabled ? (Color?)null : new Color(1f, 1f, 1f, 0.5f));
            return hit;
        }

        private void PetAbilityRows(WorldObject pet, float x, float y, float w, float pitch, float size = 15f)
        {
            int rarity = PetRarityOf(pet), cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel)), open = PetAbilitiesOpen(rarity);
            for (int k = 0; k < 3; k++)
            {
                var row = new Rect(x, y + k * pitch, w, 18f);
                bool on = k < open;
                MenuUi.Text(new Rect(row.x, row.y, w * 0.65f, 18f), AbilityName(pet, k), size, on ? PetAbilityName : (Color)new Color32(0x5D, 0x5D, 0x5D, 255));
                var bar = new Rect(row.x, row.yMax + 1f, w, 6.7f);
                MenuUi.Fill(bar, on ? PetBarBack : (Color)new Color32(0x44, 0x44, 0x44, 255));
                if (!on) continue;
                int level = Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k));
                MenuUi.Text(row, level >= cap ? "Lvl Max" : "Lvl " + level + "/" + cap, size, Color.white, TextAnchor.MiddleRight);
                if (level >= cap) MenuUi.Fill(bar, PetBarMax);
                else MenuUi.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(level / (float)cap), bar.height), PetBarFill);
            }
        }

        private void PetSkinTip(ObjectInfo skin, WorldObject pet, Vector2 m)
        {
            const float w = 246f, head = 38f;
            int obtain = SkinObtain(skin);
            string word = obtain == 0 ? "commonly" : obtain == 1 ? "rarely" : "not";
            string colour = ColorUtility.ToHtmlStringRGB(obtain == 0 ? PetCommonly : obtain == 1 ? (Color)MenuUi.Light : PetNot);
            float bodyH = 10f + 67f + 4f + 16f + 2f + 15f + 8f + 34f + (pet != null ? 12f + 3 * 28f : 0f);
            var r = new Rect(Mathf.Clamp(m.x + 16f, 4f, MenuUi.W - w - 4f), Mathf.Clamp(m.y - 40f, 4f, MenuUi.H - head - bodyH - 4f), w, head + bodyH);
            MenuUi.Fill(r, PetTipBody);
            MenuUi.Fill(new Rect(r.x, r.y, w, head), PetHead);
            ForgeSliced(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), "tooltip_normal");
            int rarity = SkinRarityIndex(skin);
            MenuUi.Text(new Rect(r.x + 10f, r.y, w - 20f, head), pet != null ? PetName(pet) : SkinName(skin), 20f, rarity >= 4 ? PetDivineTitle : Color.white, TextAnchor.MiddleCenter);
            float y = r.y + head + 10f;
            var pic = pet != null ? PetPicture(pet) : SkinPicture(skin.Type);
            if (pic != null) MenuUi.Picture(new Rect(r.center.x - 33.5f, y, 67f, 67f), pic);
            y += 71f;
            MenuUi.Text(new Rect(r.x, y, w, 16f), pet != null ? PetRarities[PetRarityOf(pet)] : skin.Rarity ?? "", 13f, PetRarityText, TextAnchor.MiddleCenter);
            y += 18f;
            string fam = pet != null ? PetFamilyOf(pet) : skin.Family;
            PetPill(new Rect(r.center.x - 58f, y, 116f, 15f), FamilyLabel(fam), FamilyColour(fam), 13f);
            y += 23f;
            MenuUi.Text(new Rect(r.x + 16f, y, w - 32f, 30f), "Can <color=#" + colour + ">" + word + "</color> be obtained through hatching or fusion.", 12f, MenuUi.Grey, TextAnchor.UpperLeft, true, true);
            PetTipForCheck = (pet != null ? PetName(pet) : SkinName(skin)) + " / " + word;
            if (pet == null) return;
            y += 38f;
            MenuUi.Fill(new Rect(r.x + 14f, y, w - 28f, 1.5f), new Color32(0x55, 0x55, 0x55, 255));
            PetAbilityRows(pet, r.x + 16f, y + 10f, w - 32f, 28f, 13f);
        }

        private void DrawWardrobe(WorldObject me, Event e)
        {
            if (PetScreenFrame(me, "Pet Wardrobe")) { wardrobeOpen = false; return; }
            var pet = PetById(me, petSelected);
            if (pet == null) { pet = FollowingPet(me) ?? YardPets(me).FirstOrDefault(); if (pet != null) petSelected = PetId(pet); }
            float W = MenuUi.W;
            const float lx = 22f, lw = 288f;

            var current = new Rect(lx, 70f, lw, 256.4f);
            PetSection(current, 58.5f, null);
            MenuUi.Text(new Rect(lx, 79f, lw, 16f), "Selected Pet:", 14f, Color.white, TextAnchor.MiddleCenter);
            if (pet != null)
            {
                MenuUi.Text(new Rect(lx + 20f, 92f, lw - 40f, 28f), PetName(pet), 24f, PetNameColour(PetRarityOf(pet)), TextAnchor.MiddleCenter);
                var pic = PetPicture(pet);
                var at = new Rect(84.6f - 40f, 203f - 40f, 80f, 80f);
                var style = PetStylePreview() ?? (wardrobeTab == 1 && petStylePicked < 0 ? null : data.ArcaneStyles.Find(Stat(pet, StatsType.ArcaneStyle)));
                if (pic != null)
                {
                    var sp = PetSprite(pet);
                    if (style != null && sp != null) StylePicture(at, sp, style, Color.white, false);
                    else MenuUi.Picture(at, pic);
                }
                PetAbilityRows(pet, 144f, 156f, 157f, 34.7f);
                MenuUi.Text(new Rect(lx, 259f, 122f, 16f), PetRarities[PetRarityOf(pet)], 14f, PetRarityText, TextAnchor.MiddleCenter);
                PetPill(new Rect(84.6f - 58.5f, 277.7f, 117f, 14.6f), FamilyLabel(PetFamilyOf(pet)), FamilyColour(PetFamilyOf(pet)), 14f);
                WardrobeCardForCheck = PetName(pet) + " / " + PetRarities[PetRarityOf(pet)] + " / " + FamilyLabel(PetFamilyOf(pet));
            }
            else MenuUi.Text(new Rect(lx, 150f, lw, 100f), "No pets in your yard", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(lx, 305f, lw, 18f), "Click to switch Pet", 15f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(new Rect(lx, 128.5f, lw, current.yMax - 128.5f))) { choosePetOpen = true; chooseScroll = 0f; AudioManager.Play("button_click"); }

            var chosen = new Rect(lx, 334.4f, lw, 215f);
            PetSection(chosen, 58.6f, null);
            if (wardrobeTab == 0) DrawPickedSkin(me, pet, chosen);
            else DrawPickedStyle(chosen, pet);

            float rx = 321.7f, rw = W - 24.6f - rx, tw = (rw - 6f) / 2f;
            if (WardrobeTabButton(new Rect(rx, 71f, tw, 35.6f), wardrobeTab == 0, "Skin Collection")) wardrobeTab = 0;
            if (WardrobeTabButton(new Rect(rx + tw + 6f, 71f, tw, 35.6f), wardrobeTab == 1, "Arcane Styles")) wardrobeTab = 1;
            var area = new Rect(rx, 110f, rw, 437.5f);
            if (wardrobeTab == 0) DrawSkinCollection(me, area, e);
            else DrawPetStyles(area, e);
        }

        private static bool WardrobeTabButton(Rect r, bool on, string label)
        {
            MenuUi.Fill(r, on ? new Color32(0x4A, 0x4A, 0x4A, 255) : new Color32(0x30, 0x30, 0x30, 255));
            MenuUi.Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), on ? new Color32(0x3A, 0x3A, 0x3A, 255) : new Color32(0x26, 0x26, 0x26, 255));
            MenuUi.Text(new Rect(r.x + 18f, r.y, r.width - 36f, r.height), label, 18f, on ? Color.white : MenuUi.Grey);
            return !on && MenuUi.Clicked(r);
        }

        private Sprite PetSprite(WorldObject pet)
        {
            ObjectInfo skin;
            int s = Stat(pet, StatsType.PetSkin);
            return world.PictureOfInfo(s > 0 && data.Objects.TryGetValue(s, out skin) ? skin : pet.Info);
        }

        private void DrawPickedSkin(WorldObject me, WorldObject pet, Rect box)
        {
            ObjectInfo skin;
            if (skinPicked <= 0 || !data.Objects.TryGetValue(skinPicked, out skin)) return;
            MenuUi.Text(new Rect(box.x + 20f, box.y + 6f, box.width - 40f, 34f), SkinName(skin), 24f, Color.white, TextAnchor.MiddleCenter);
            var pic = SkinPicture(skin.Type);
            if (pic != null) MenuUi.Picture(new Rect(box.x + 76f - 33.5f, box.y + 115.6f - 33.5f, 67f, 67f), pic);
            MenuUi.Text(new Rect(box.x + 16f, box.y + 157f, 120f, 15f), skin.Rarity ?? "", 13f, PetRarityText, TextAnchor.MiddleCenter);
            PetPill(new Rect(box.x + 76f - 58.5f, box.y + 174.3f, 117f, 14.6f), FamilyLabel(skin.Family), FamilyColour(skin.Family), 14f);
            bool wearing = pet != null && Stat(pet, StatsType.PetSkin) == skin.Type;
            if (pet == null || wearing) return;
            bool family = (skin.Family ?? "") != PetFamilyOf(pet), can = OwnsSkin(me, skin.Type);
            MenuUi.Text(new Rect(box.x + 140f, box.y + 86f, 117f, 18f), family ? "Change Family" : "Change Skin", 15f, Color.white, TextAnchor.MiddleCenter);
            int gold = PetRules.ReskinCost(!family, false), fame = PetRules.ReskinCost(!family, true);
            if (PetPriceButton(new Rect(box.x + 162.5f, box.y + 109.6f, 78.5f, 27.5f), gold, false, can && Stat(me, StatsType.Credits) >= gold)) AskReskin(pet, skin, gold, 0, PetRules.PayGold);
            if (PetPriceButton(new Rect(box.x + 162.5f, box.y + 146.6f, 78.5f, 28.5f), fame, true, can && Stat(me, StatsType.CurrentFame) >= fame)) AskReskin(pet, skin, 0, fame, PetRules.PayFame);
            if (!can) MenuUi.Text(new Rect(box.x + 140f, box.y + 180f, 125f, 30f), "Not in your wardrobe", 12f, MenuUi.Grey, TextAnchor.UpperCenter, true);
        }

        private void AskReskin(WorldObject pet, ObjectInfo skin, int gold, int fame, byte payment)
        {
            var old = PetSprite(pet);
            var pic = SkinPicture(skin.Type);
            int type = skin.Type;
            AskPurchase(new PurchaseAsk
            {
                Old = r => { if (old != null) WardPicture(r, old, 5f); }, New = r => { if (pic != null) MenuUi.Picture(r, pic); },
                Name = SkinName(skin), Gold = gold, Fame = fame, What = "pet skin 0x" + type.ToString("x"),
                Send = () => { SendReskin(pet, type, payment); skinPicked = 0; }
            });
        }

        private void SendReskin(WorldObject pet, int skin, byte payment)
        {
            host.Send(new ReskinPetPacket { PetId = PetId(pet), SkinType = skin, PaymentTransType = payment });
            AudioManager.Play("button_click");
        }

        private void DrawSkinCollection(WorldObject me, Rect r, Event e)
        {
            var col = new Rect(r.x + 2.6f, r.y + 2f, 61f, r.height - 2f);
            MenuUi.Fill(col, new Color32(0x2A, 0x2A, 0x2A, 255));
            string rarityTip = DrawSkinRarityFilter(col);
            var all = new Rect(col.x + 2f, r.y + 74f, 57f, 19f);
            ForgeSliced(all, skinFamily < 0 ? "button_secondary" : "slot_off");
            MenuUi.Text(all, "All", 14f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(all)) { skinFamily = -1; skinScroll = 0f; }
            for (int f = 0; f < PetFamilies.Length; f++)
            {
                var b = new Rect(col.x + 4f + (f % 2) * 30f, r.y + 96.5f + (f / 2) * 31f, 25f, 25f);
                MenuUi.Fill(b, skinFamily == f ? new Color32(0x55, 0x55, 0x55, 255) : new Color32(0x21, 0x21, 0x21, 255));
                ForgeImage(new Rect(b.x + 3.5f, b.y + 3.5f, 18f, 18f), PetFamilies[f] == "? ? ? ?" ? "icon_pet_----" : "icon_pet_" + PetFamilies[f].ToLowerInvariant(), FamilyColour(PetFamilies[f]));
                if (MenuUi.Clicked(b)) { skinFamily = skinFamily == f ? -1 : f; skinScroll = 0f; }
            }
            var tick = new Rect(col.center.x - 10f, r.y + 325f, 20f, 20f);
            ForgeSliced(tick, "toggle_bg");
            if (skinOwnedOnly) ForgeImage(new Rect(tick.center.x - 12.9f, tick.center.y - 12.9f, 25.8f, 25.8f), "check", new Color32(0xB0, 0xCA, 0x3A, 255));
            MenuUi.Text(new Rect(col.x, tick.yMax + 2f, col.width, 30f), "Owned\nonly", 13f, Color.white, TextAnchor.UpperCenter);
            if (MenuUi.Clicked(new Rect(col.x, tick.y, col.width, 50f))) { skinOwnedOnly = !skinOwnedOnly; skinScroll = 0f; }
            var skins = WardrobeSkins();
            int owned = skins.Count(o => OwnsSkin(me, o.Type));
            MenuUi.Text(new Rect(col.x - 4f, r.y + 392f, col.width + 8f, 18f), owned + "/" + skins.Count, 15f, Color.white, TextAnchor.MiddleCenter);
            SkinCountForCheck = owned + "/" + skins.Count;

            var view = new Rect(r.x + 70f, r.y + 2f, r.width - 70f - 26f, r.height - 2f);
            const float pitch = 48.3f, cell = 41.3f, headH = 32.6f, gap = 13f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((view.width - 20f) / pitch));
            float left = view.x + (view.width - (cols - 1) * pitch - cell) / 2f;
            var lines = new List<KeyValuePair<string, List<ObjectInfo>>>();
            foreach (var g in skins.Where(o => (skinFamily < 0 || (o.Family ?? "") == PetFamilies[skinFamily]) && (!skinOwnedOnly || OwnsSkin(me, o.Type))
                && (skinRarity == 0 || (o.Rarity ?? "") == SkinRarityFilters[skinRarity])).GroupBy(o => o.Family ?? ""))
                lines.Add(new KeyValuePair<string, List<ObjectInfo>>(g.Key, g.ToList()));
            Func<int, float> height = n => headH + Mathf.Ceil(n / (float)cols) * pitch + 6f;
            float total = lines.Sum(l => height(l.Value.Count) + gap);
            float most = Mathf.Max(0f, total - view.height);
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) skinScroll = Mathf.Clamp(skinScroll + e.delta.y * 30f, 0f, most);
            skinScroll = Mathf.Clamp(skinScroll, 0f, most);
            float y = view.y - skinScroll;
            ObjectInfo hover = null;
            Vector2 hoverAt = Vector2.zero;
            SkinSectionsForCheck = "";
            foreach (var line in lines)
            {
                float h = height(line.Value.Count);
                var sec = new Rect(view.x, y, view.width, h);
                Color fc = FamilyColour(line.Key);
                var shown = Clip(sec, view);
                if (shown.height > 0f) MenuUi.Fill(shown, Shade(fc, 0.17f));
                var band = Clip(new Rect(sec.x, sec.y, sec.width, headH - 6f), view);
                if (band.height > 0f) MenuUi.Fill(band, Shade(fc, 0.23f));
                var pill = new Rect(sec.center.x - 51.5f, sec.y + 3f, 103f, 20f);
                if (pill.y >= view.y && pill.yMax <= view.yMax) PetPill(pill, FamilyLabel(line.Key), fc, 15f);
                if (sec.yMax > view.y && sec.y < view.yMax) SkinSectionsForCheck += (SkinSectionsForCheck == "" ? "" : ", ") + FamilyLabel(line.Key);
                for (int i = 0; i < line.Value.Count; i++)
                {
                    var o = line.Value[i];
                    var c = new Rect(left + (i % cols) * pitch, y + headH + (i / cols) * pitch, cell, cell);
                    if (c.y < view.y || c.yMax > view.yMax) continue;
                    bool mine = OwnsSkin(me, o.Type), worn = SkinWorn(me, o.Type), picked = o.Type == skinPicked;
                    MenuUi.Fill(c, worn ? (Color)new Color32(0x6B, 0x55, 0x1E, 255) : mine ? new Color(73f / 255f, 73f / 255f, 73f / 255f, 0.42f) : new Color(48f / 255f, 48f / 255f, 48f / 255f, 0.26f));
                    if (worn) PetFrame(c, new Color32(0xE8, 0xB5, 0x2E, 255));
                    if (picked) PetFrame(c, Color.white);
                    var pic = SkinPicture(o.Type);
                    if (pic != null) MenuUi.Picture(new Rect(c.x + 3f, c.y + 3f, cell - 6f, cell - 6f), mine ? pic : GreyPicture(pic));
                    if (MenuUi.Over(c) && view.Contains(MenuUi.Mouse)) { hover = o; hoverAt = MenuUi.Mouse; }
                    if (MenuUi.Clicked(c) && view.Contains(MenuUi.Mouse)) skinPicked = o.Type;
                }
                y += h + gap;
            }
            if (lines.Count == 0) MenuUi.Text(view, "No skins", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            DrawPetScrollbar(new Rect(r.xMax - 14f, view.y + 12f, 8f, view.height - 24f), skinScroll, Mathf.Max(1f, most), view.height);
            if (rarityTip != null) SkinRarityTip(rarityTip);
            else if (hover != null) PetSkinTip(hover, null, hoverAt);
        }

        private static readonly string[] SkinRarityFilters = { "All", "Common", "Rare", "Divine" };
        private static readonly string[] SkinRarityIcons = { null, "icon_rarity_basic", "icon_rarity_greater", "icon_rarity_superior" };
        private static readonly Color32[] SkinRarityTints = { new Color32(255, 255, 255, 255), new Color32(0x62, 0x62, 0x62, 255), new Color32(0xA6, 0x9E, 0x9A, 255), new Color32(0xCF, 0xA5, 0x4F, 255) };
        private int skinRarity;
        private Vector2 skinRarityTipAt;

        private static Rect SkinRarityToggle(Rect col, int i)
        {
            float left = col.center.x - 30.26f + 1f, top = col.y + 2.56f;
            return new Rect(left + (i % 2) * 31f, top + (i / 2) * 28f, 27f, 24f);
        }

        private string DrawSkinRarityFilter(Rect col)
        {
            string tip = null;
            for (int i = 0; i < SkinRarityFilters.Length; i++)
            {
                var t = SkinRarityToggle(col, i);
                MenuUi.Sliced(t, "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
                if (i == skinRarity) MenuUi.Sliced(t, "options_field_02");
                if (SkinRarityIcons[i] == null) MenuUi.Text(t, SkinRarityFilters[i], 14f, Color.white, TextAnchor.MiddleCenter);
                else ForgeImage(new Rect(t.center.x - 10f, t.center.y - 10f, 20f, 20f), SkinRarityIcons[i], SkinRarityTints[i]);
                if (i > 0 && MenuUi.Over(t)) { tip = SkinRarityFilters[i]; skinRarityTipAt = MenuUi.Mouse; }
                if (i != skinRarity && MenuUi.Clicked(t)) { skinRarity = i; skinScroll = 0f; }
            }
            return tip;
        }

        private void SkinRarityTip(string title)
        {
            float w = MenuUi.TextWidth(title, 18f) + 32f;
            var box = new Rect(skinRarityTipAt.x + 12f, skinRarityTipAt.y + 12f, w, 40f);
            MenuUi.Fill(new Rect(box.x - 2f, box.y - 2f, box.width + 4f, box.height + 4f), new Color32(0x11, 0x11, 0x11, 255));
            MenuUi.Fill(box, new Color32(0x22, 0x22, 0x24, 255));
            MenuUi.Text(new Rect(box.x + 16f, box.y + 10f, w - 32f, 22f), title, 18f, Color.white);
        }

        private static Rect Clip(Rect r, Rect view) { return Rect.MinMaxRect(r.x, Mathf.Max(r.y, view.y), r.xMax, Mathf.Min(r.yMax, view.yMax)); }

        private ArcaneStyles.Style PetStylePreview()
        {
            return wardrobeTab == 1 && petStylePicked > 0 ? data.ArcaneStyles.Find(petStylePicked) : null;
        }

        private Sprite PetStoneSprite() { return sheets.Get(StyleSheet, PetStoneIcon); }

        private void DrawPetStyles(Rect r, Event e)
        {
            var col = new Rect(r.x + 2.6f, r.y + 2f, 61f, r.height - 2f);
            MenuUi.Fill(col, new Color32(0x2A, 0x2A, 0x2A, 255));
            for (int i = 0; i < PetStyleCategories.Length; i++)
            {
                var b = new Rect(col.x + 2f, r.y + 3f + i * 24f, 57f, 20f);
                if (i == petStyleCategory) MenuUi.Fill(b, new Color32(0x55, 0x55, 0x55, 255));
                MenuUi.Text(b, PetStyleCategories[i], PetStyleCategories[i].Length > 8 ? 10f : 13f, Color.white, TextAnchor.MiddleCenter);
                if (MenuUi.Clicked(b)) { petStyleCategory = i; petStyleScroll = 0f; }
            }
            var bar = new Rect(r.x + 72f, r.y + 4.5f, r.width - 72f - 26f, 25.5f);
            MenuUi.Fill(bar, new Color32(0x22, 0x22, 0x22, 255));
            ForgeImage(new Rect(bar.x + 6f, bar.center.y - 7f, 14f, 14f), "icon_search");
            petStyleSearch = MenuUi.Field(new Rect(bar.x + 18f, bar.y - 2f, bar.width - 40f, bar.height + 4f), petStyleSearch, "Type to search", "petStyleSearch", false, 40, 13f);
            if (GUI.GetNameOfFocusedControl() == "petStyleSearch") KeyboardMouseInput.Typing = true;
            var x = new Rect(bar.xMax - 20f, bar.y + 4f, 16f, 16f);
            MenuUi.Text(x, "x", 15f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(x)) petStyleSearch = "";

            string q = (petStyleSearch ?? "").Trim();
            var view = new Rect(r.x + 70f, bar.yMax + 8f, r.width - 70f - 26f, r.yMax - bar.yMax - 8f);
            const float pitch = 48.3f, cell = 41.3f, headH = 32.6f, gap = 13f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((view.width - 20f) / pitch));
            float left = view.x + (view.width - (cols - 1) * pitch - cell) / 2f;
            var lines = new List<KeyValuePair<string, List<int>>>();
            for (int s = 1; s < PetStyleSections.Length; s++)
            {
                if (petStyleCategory != 0 && petStyleCategory != s) continue;
                var ids = s == 1
                    ? (q == "" || "Arcane Style Remover".IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ? new List<int> { -1 } : new List<int>())
                    : data.ArcaneStyles.All.Where(st => StyleSectionOf(st) == PetStyleSections[s] && (q == "" || (st.Name + " Stone").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)).Select(st => st.Id).ToList();
                if (ids.Count > 0) lines.Add(new KeyValuePair<string, List<int>>(PetStyleSections[s], ids));
            }
            Func<int, float> height = n => headH + Mathf.Ceil(n / (float)cols) * pitch + 6f;
            float most = Mathf.Max(0f, lines.Sum(l => height(l.Value.Count) + gap) - view.height);
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) petStyleScroll = Mathf.Clamp(petStyleScroll + e.delta.y * 30f, 0f, most);
            petStyleScroll = Mathf.Clamp(petStyleScroll, 0f, most);
            float y = view.y - petStyleScroll;
            var stone = PetStoneSprite();
            ObjectInfo remover;
            data.Objects.TryGetValue(PetStyleRemoverStone, out remover);
            PetStyleCountForCheck = lines.Sum(l => l.Value.Count);
            string hoverName = null;
            foreach (var line in lines)
            {
                float h = height(line.Value.Count);
                var sec = new Rect(view.x, y, view.width, h);
                var shown = Clip(sec, view);
                if (shown.height > 0f) MenuUi.Fill(shown, PetStyleSection);
                var pill = new Rect(sec.center.x - 51.5f, sec.y + 3f, 103f, 20f);
                if (pill.y >= view.y && pill.yMax <= view.yMax) PetPill(pill, line.Key, PetStyleHead, 15f);
                for (int i = 0; i < line.Value.Count; i++)
                {
                    int id = line.Value[i];
                    var c = new Rect(left + (i % cols) * pitch, y + headH + (i / cols) * pitch, cell, cell);
                    if (c.y < view.y || c.yMax > view.yMax) continue;
                    MenuUi.Fill(c, new Color(48f / 255f, 48f / 255f, 48f / 255f, 0.5f));
                    if (id == petStylePicked) PetFrame(c, Color.white);
                    var inner = new Rect(c.x + 4f, c.y + 4f, cell - 8f, cell - 8f);
                    if (id < 0)
                    {
                        var sp = remover != null ? sheets.Picture(remover) : null;
                        if (sp != null) MenuUi.Picture(inner, sp.texture);
                    }
                    else if (stone != null) StylePicture(inner, stone, data.ArcaneStyles.Find(id), Color.white, false);
                    bool over = MenuUi.Over(c) && view.Contains(MenuUi.Mouse);
                    if (over) hoverName = id < 0 ? "Arcane Style Remover" : data.ArcaneStyles.Find(id).Name + " Stone";
                    if (over && MenuUi.Clicked(c)) petStylePicked = id;
                }
                y += h + gap;
            }
            if (lines.Count == 0) MenuUi.Text(view, "No styles found", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            DrawPetScrollbar(new Rect(r.xMax - 14f, view.y + 12f, 8f, view.height - 24f), petStyleScroll, Mathf.Max(1f, most), view.height);
            if (hoverName != null)
            {
                float tw = MenuUi.TextWidth(hoverName, 15f) + 24f;
                var m = MenuUi.Mouse;
                var tip = new Rect(Mathf.Min(m.x + 14f, MenuUi.W - tw - 4f), m.y + 14f, tw, 26f);
                MenuUi.Fill(tip, PetHead);
                ForgeSliced(new Rect(tip.x - 3f, tip.y - 3f, tip.width + 6f, tip.height + 6f), "tooltip_normal");
                MenuUi.Text(tip, hoverName, 15f, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void DrawPickedStyle(Rect box, WorldObject pet)
        {
            if (petStylePicked == 0) return;
            var st = petStylePicked > 0 ? data.ArcaneStyles.Find(petStylePicked) : null;
            string name = st != null ? st.Name + " Stone" : "Arcane Style Remover";
            MenuUi.Text(new Rect(box.x + 14f, box.y + 4f, box.width - 28f, 50f), name, name.Length > 22 ? 18f : 22f, Color.white, TextAnchor.MiddleCenter, true);
            var at = new Rect(box.x + 76f - 33.5f, box.y + 115.6f - 33.5f, 67f, 67f);
            var stone = PetStoneSprite();
            if (st != null && stone != null) StylePicture(at, stone, st, Color.white, false);
            ObjectInfo remover;
            if (st == null && data.Objects.TryGetValue(PetStyleRemoverStone, out remover) && sheets.Picture(remover) != null) MenuUi.Picture(at, sheets.Picture(remover).texture);
            PetPill(new Rect(box.x + 76f - 58.5f, box.y + 174.3f, 117f, 14.6f), st != null ? StyleSectionOf(st) : "Other", PetStylePill, 14f);
            int worn = pet != null ? Stat(pet, StatsType.ArcaneStyle) : 0;
            bool wearing = st != null ? worn == st.Id : worn == 0;
            if (MenuUi.Button(new Rect(box.x + 140f, box.y + 96f, 130f, 32f), "Set Style for Pet", "button_primary", 15f, pet != null && !wearing))
            {
                host.Send(new PetUpgradeRequestPacket { PetTransType = PetRules.SetStyle, PidOne = PetId(pet), PidTwo = st != null ? st.Id : 0, PaymentTransType = PetRules.PayGold });
                petStylePicked = 0;
            }
            if (wearing && pet != null) MenuUi.Text(new Rect(box.x + 140f, box.y + 132f, 130f, 18f), st != null ? "Worn" : "No style worn", 13f, MenuUi.Grey, TextAnchor.MiddleCenter);
        }

        private void DrawChoosePet(WorldObject me)
        {
            var pets = YardPets(me);
            var r = new Rect(MenuUi.W / 2f - 247.5f, 152f, 495f, 293f);
            MenuUi.Popup(r, "Choose a Pet");
            if (MenuUi.Button(new Rect(r.xMax - 33f, r.y + 6f, 27.33f, 30f), "X", "button_red", 18f)) { choosePetOpen = false; return; }
            var view = new Rect(r.x + 22f, r.y + 54f, r.width - 44f, r.height - 70f);
            const float pitch = 48.3f, cell = 42.6f;
            int cols = 9;
            int rows = (pets.Count + cols - 1) / cols;
            float most = Mathf.Max(0f, rows * pitch - view.height);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) chooseScroll = Mathf.Clamp(chooseScroll + e.delta.y * 20f, 0f, most);
            chooseScroll = Mathf.Clamp(chooseScroll, 0f, most);
            WorldObject hover = null;
            for (int i = 0; i < pets.Count; i++)
            {
                var c = new Rect(view.x + (i % cols) * pitch, view.y + (i / cols) * pitch - chooseScroll, cell, cell);
                if (c.y < view.y - 0.5f || c.yMax > view.yMax + 0.5f) continue;
                PetSlot(c, pets[i], PetId(pets[i]) == petSelected);
                if (PetId(pets[i]) == favoritePet) ForgeImage(new Rect(c.xMax - 18f, c.yMax - 18f, 16f, 16f), "character_classRank_star", Color.white, true);
                if (MenuUi.Over(c)) hover = pets[i];
                if (MenuUi.Clicked(c)) { petSelected = PetId(pets[i]); choosePetOpen = false; skinPicked = 0; }
            }
            ChoosePetForCheck = pets.Count + " pets, " + cols + " a row";
            if (pets.Count == 0) MenuUi.Text(view, "No pets in your yard", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (most > 0f) DrawPetScrollbar(new Rect(r.xMax - 16f, view.y, 6f, view.height), chooseScroll, most, view.height);
            if (hover != null) PetTipAt(hover, MenuUi.Mouse);
        }

        private void PetTipAt(WorldObject pet, Vector2 at)
        {
            ObjectInfo skin;
            if (!data.Objects.TryGetValue(Stat(pet, StatsType.PetSkin), out skin)) skin = pet.Info;
            PetSkinTip(skin, pet, at);
        }

        internal string WardrobeCardForCheck = "", SkinCountForCheck = "", SkinSectionsForCheck = "", PetTipForCheck = "", ChoosePetForCheck = "";
        internal int PetStyleCountForCheck;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
