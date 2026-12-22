using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly string[] PetFamilies = { "Aquatic", "Automaton", "Avian", "Canine", "Exotic", "Farm", "Feline", "Humanoid",
            "Insect", "Penguin", "Reptile", "Spooky", "Woodland", "? ? ? ?" };
        private static readonly Color PetHead = new Color32(0x22, 0x22, 0x24, 255), PetPanelBack = new Color32(0x2D, 0x2D, 0x2D, 255);
        private static readonly Color PetRarityText = new Color32(0xB0, 0xB0, 0xB0, 255), PetAbilityName = new Color32(0xFD, 0x94, 0x26, 255);
        private static readonly Color PetBarBack = new Color32(0x66, 0x66, 0x66, 255), PetBarFill = new Color32(0xFF, 0x95, 0x00, 255);
        private static readonly Color PetPlus = new Color32(0x22, 0xA4, 0x16, 255);

        private static readonly Color PetBarMax = new Color32(0x5C, 0xB8, 0x4A, 255);

        private bool petsOpen, wardrobeOpen, releaseOpen, choosePetOpen, yardUpgradeOpen, yardLeaveOpen;
        private int petSelected, petTab, fusePick;
        private readonly List<int> feedPicked = new List<int>();
        private string petSearch = "";
        private float petScroll, feedScroll, fuseScroll, skinScroll;
        private int yardRarity;
        private int caretakerId;
        private readonly HashSet<int> ownedSkins = new HashSet<int>();
        private int skinPicked, skinFamily = -1;
        private bool skinOwnedOnly;
        private EvolvedPetPacket evolved;
        private float evolvedAt;
        private string petMessage = "";
        private bool petMessageOk;
        private float petMessageAt = -100f;

        public void OnPetYardUpdate(PetYardUpdatePacket p)
        {
            yardRarity = Mathf.Clamp(p.Type - 1, 0, PetRarities.Length - 1);
            ownedSkins.Clear();
            foreach (int s in p.OwnedSkins ?? new int[0]) ownedSkins.Add(s);
            favoritePet = p.Favorite;
        }

        private int favoritePet;

        public void OnDeletePet(DeletePetPacket p)
        {
            if (petSelected == p.PetId) petSelected = 0;
            if (fusePick == p.PetId) fusePick = 0;
            if (ActivePetId == p.PetId) ActivePetId = 0;
            releaseOpen = false;
        }

        public void OnPetUpgradeResult(PetUpgradeResultPacket p)
        {
            if ((p.PetTransType == PetRules.Reskin || p.PetTransType == PetRules.AddInvSlot) && PurchaseAnswered(p.Success) && p.Success) { AudioManager.Play("button_click"); return; }
            if (p.PetTransType == PetRules.UpgradeYard && p.Success) { yardUpgradeOpen = false; yardLeaveOpen = true; AudioManager.Play("button_click"); return; }
            petMessage = !string.IsNullOrEmpty(p.Message) ? p.Message
                : p.Success ? (p.PetTransType == PetRules.Fuse ? "You have successfully fused your pet" : "Done") : "Refused";
            petMessageOk = p.Success;
            petMessageAt = Time.unscaledTime;
            AudioManager.Play(p.Success ? "button_click" : "error");
        }

        public void OnNewAbility(NewAbilityPacket p)
        {
            string name;
            petMessage = "New ability: " + (data.PetAbilities.TryGetValue(p.Type, out name) ? name : "?");
            petMessageOk = true;
            petMessageAt = Time.unscaledTime;
        }

        public void OnEvolvedPet(EvolvedPetPacket p)
        {
            evolved = p;
            evolvedAt = Time.unscaledTime;
            fusePick = 0;
            ownedSkins.Add(p.FinalSkin);
        }

        private static int PetId(WorldObject o) { return Stat(o, StatsType.PetInstanceId); }
        private static int PetRarityOf(WorldObject o) { return Mathf.Clamp(Stat(o, StatsType.PetRarity), 0, PetRarities.Length - 1); }
        private string PetName(WorldObject o) { return !string.IsNullOrEmpty(o.Name) ? o.Name : o.Info.Id; }
        private static string PetFamilyOf(WorldObject o) { return o.Info.Family ?? ""; }
        private static int PetAbilitiesOpen(int rarity) { return PetRules.Unlocked(rarity); }

        private List<WorldObject> YardPets(WorldObject me)
        {
            var seen = new HashSet<int>();
            var pets = new List<WorldObject>();
            foreach (var o in world.Objects)
            {
                if (!IsPet(o)) continue;
                int id = PetId(o), owner = Stat(o, StatsType.PetOwner);
                if (id <= 0 || (owner > 0 && owner != me.Id) || !seen.Add(id)) continue;
                pets.Add(o);
            }
            return pets.OrderByDescending(PetRarityOf).ThenBy(PetFamilyOf).ThenBy(PetName).ThenBy(PetId).ToList();
        }

        private WorldObject PetById(WorldObject me, int id) { return id <= 0 ? null : YardPets(me).FirstOrDefault(o => PetId(o) == id); }

        private WorldObject FollowingPet(WorldObject me)
        {
            WorldObject owned = null;
            foreach (var o in world.Objects)
            {
                if (!IsPet(o)) continue;
                if (ActivePetId > 0 && PetId(o) == ActivePetId) return o;
                if (owned == null && Stat(o, StatsType.PetOwner) == me.Id) owned = o;
            }
            return owned;
        }

        private Texture PetPicture(WorldObject pet)
        {
            ObjectInfo skin;
            int s = Stat(pet, StatsType.PetSkin);
            var info = s > 0 && data.Objects.TryGetValue(s, out skin) ? skin : pet.Info;
            var sp = world.PictureOfInfo(info);
            return sp != null ? sp.texture : null;
        }

        private Texture SkinPicture(int skin)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(skin, out info)) return null;
            var sp = world.PictureOfInfo(info);
            return sp != null ? sp.texture : null;
        }

        private string AbilityName(WorldObject pet, int k)
        {
            string name;
            int type = Stat(pet, (StatsType)((int)StatsType.PetAbilityType1 + k));
            return data.PetAbilities.TryGetValue(type, out name) ? name : "";
        }

        private static string PetSlotSprite(int rarity) { return rarity >= 4 ? "slot_rarity_3" : rarity >= 2 ? "slot_rarity_2" : "slot_rarity_1"; }

        private void OpenPets(WorldObject pet, int caretaker = 0)
        {
            petsOpen = true; wardrobeOpen = false; caretakerId = caretaker;
            petSelected = pet != null ? PetId(pet) : 0;
            petTab = 0; fusePick = 0; feedPicked.Clear(); petScroll = feedScroll = fuseScroll = 0f;
        }

        private void OpenWardrobe(WorldObject pet)
        {
            wardrobeOpen = true; petsOpen = false;
            petSelected = pet != null ? PetId(pet) : ActivePetId;
            skinPicked = 0; skinScroll = 0f;
        }

        private bool PetScreenFrame(WorldObject me, string title)
        {
            float W = MenuUi.W, H = MenuUi.H;
            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            PetTitle(new Rect(80f, 41f - 17f, 500f, 34f), title);
            var x = new Rect(W - 97f - 17f, 41f - 17f, 34f, 34f);
            var plus = new Rect(x.x - 33f - 24f, 40f - 13f, 24f, 26f);
            PetGoldButtonForCheck = plus;
            float right = plus.x - 11f;
            PetCurrencyForCheck = "";
            right = PetCurrency(right, Stat(me, StatsType.Credits), "gold_icon");
            PetCurrency(right - 14f, Stat(me, StatsType.CurrentFame), "fame_icon");
            ForgeSliced(plus, "button_primary");
            if (MenuUi.Over(plus)) ForgeSliced(plus, "button_hover");
            ForgeImage(new Rect(plus.center.x - 8f, plus.center.y - 1f - 8f, 16f, 16f), "button_add_icon");
            if (MenuUi.Clicked(plus))
            {
                AudioManager.Click();
                OpenGoldShop?.Invoke();
            }
            return MenuUi.Button(x, "X", "button_red", 18f);
        }

        internal System.Action OpenGoldShop;
        internal Rect PetGoldButtonForCheck;

        private float PetCurrency(float right, int amount, string icon)
        {
            string s = amount.ToString("N0", CultureInfo.InvariantCulture);
            float tw = MenuUi.TextWidth(s, 20f);
            var ir = new Rect(right - 24f, 40f - 12f, 24f, 24f);
            ForgeImage(ir, icon);
            var tr = new Rect(ir.x - 2f - tw, 40f - 12f + 1f, tw, 24f);
            MenuUi.Text(tr, s, 20f, Color.white);
            PetCurrencyForCheck = s + " " + Mathf.RoundToInt(tr.x) + "-" + Mathf.RoundToInt(tr.xMax) + " " + icon + " " + Mathf.RoundToInt(ir.x) + "-" + Mathf.RoundToInt(ir.xMax)
                + (PetCurrencyForCheck == "" ? "" : ", " + PetCurrencyForCheck);
            return tr.x;
        }
        internal string PetCurrencyForCheck = "";

        private const char EnDash = (char)0x2013;
        internal string PetTitleForCheck = "";
        internal string EvolvedLayoutForCheck = "";
        internal Rect PetTitleDashForCheck;

        private float PetTitle(Rect r, string title, bool draw = true)
        {
            const float size = 34f;
            float x = r.x, gap = 0.46f * size, dw = 0.59f * size, th = 0.074f * size;
            var parts = title.Split(EnDash);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (i > 0)
                {
                    var dash = new Rect(x + gap, r.center.y + 0.03f * size - th / 2f, dw, th);
                    if (draw) { MenuUi.Fill(dash, Color.white); PetTitleDashForCheck = dash; }
                    x = dash.xMax + gap;
                }
                float w = MenuUi.TextWidth(part, size);
                if (draw) MenuUi.Text(new Rect(x, r.y, w + 4f, r.height), part, size, Color.white);
                x += w;
            }
            if (draw) PetTitleForCheck = title;
            return x - r.x;
        }

        private static void PetSection(Rect r, float headH, string head)
        {
            MenuUi.Fill(r, PetHead);
            MenuUi.Fill(new Rect(r.x, r.y + headH, r.width, r.height - headH), new Color32(0x26, 0x26, 0x28, 255));
            ForgeSliced(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), "tooltip_normal");
            ForgeImage(new Rect(r.x + 22.5f - 8f, r.y + 22.5f - 8f, 16f, 16f), "gui_deco");
            ForgeImage(new Rect(r.xMax - 22.5f - 8f, r.y + 22.5f - 8f, 16f, 16f), "gui_deco", null, false, true);
            if (!string.IsNullOrEmpty(head)) MenuUi.Text(new Rect(r.x + 36f, r.y, r.width - 72f, headH), head, 24f, Color.white, TextAnchor.MiddleCenter);
        }

        private void PetSlot(Rect r, WorldObject pet, bool selected, bool dim = false)
        {
            ForgeSliced(r, PetSlotSprite(PetRarityOf(pet)), dim ? new Color(1f, 1f, 1f, 0.35f) : (Color?)null);
            if (petScreenMe != null && Stat(pet, StatsType.PetOwner) == petScreenMe.Id) ForgeSliced(r, "slot_equipped");
            var pic = PetPicture(pet);
            if (pic != null) MenuUi.Picture(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), pic, dim ? new Color(1f, 1f, 1f, 0.35f) : (Color?)null);
            if (selected) PetFrame(r, Color.white);
        }

        private WorldObject petScreenMe;

        private static void PetFrame(Rect r, Color c)
        {
            MenuUi.Fill(new Rect(r.x, r.y, r.width, 2f), c);
            MenuUi.Fill(new Rect(r.x, r.yMax - 2f, r.width, 2f), c);
            MenuUi.Fill(new Rect(r.x, r.y, 2f, r.height), c);
            MenuUi.Fill(new Rect(r.xMax - 2f, r.y, 2f, r.height), c);
        }

        private static void PetFamilyLabel(Rect r, string family)
        {
            PetPill(r, FamilyLabel(family), FamilyColour(family), 16f);
        }

        private void PetCard(Vector2 c, WorldObject pet, int[] feedPowers)
        {
            int rarity = PetRarityOf(pet), cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel));
            int[] levels = new int[3], points = new int[3], newLevels = new int[3], newPoints = new int[3];
            for (int k = 0; k < 3; k++)
            {
                levels[k] = Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k));
                points[k] = Stat(pet, (StatsType)((int)StatsType.PetAbilityPoints1 + k));
            }
            bool preview = feedPowers != null && feedPowers.Length > 0;
            if (preview) PetRules.FeedPreview(rarity, cap, levels, points, feedPowers, newLevels, newPoints);
            var icon = new Rect(c.x - 95.3f - 54f, c.y - 4.25f - 54f, 108f, 108f);
            PetCardIconForCheck = icon;

            var pic = PetPicture(pet);
            if (pic != null) MenuUi.Picture(new Rect(icon.x + 6f, icon.y + 6f, 96f, 96f), pic);
            MenuUi.Text(new Rect(icon.center.x - 91f, c.y + 52.1f, 182f, 16f), PetRarities[rarity], 16f, PetRarityText, TextAnchor.MiddleCenter);
            PetFamilyLabel(new Rect(icon.center.x - 58f, c.y + 77.1f - 9f, 116f, 18f), PetFamilyOf(pet));
            float gw = 157.27f, gx = c.x + 43f - gw / 2f;
            for (int k = 0; k < 3; k++)
            {
                var row = new Rect(gx, c.y - 64.2f + k * (29f + 6.17f), gw, 29f);
                bool open = k < PetAbilitiesOpen(rarity);
                string name = AbilityName(pet, k);
                MenuUi.Text(new Rect(row.x, row.y, row.width * 0.62f, 18f), name, 16f, open ? PetAbilityName : MenuUi.Grey);
                var bar = new Rect(row.x, row.yMax - 8f - 3f, row.width, 8f);
                MenuUi.Fill(bar, PetBarBack);
                if (!open) continue;
                float shown = ShownAbility(PetId(pet), k, levels[k] >= cap ? cap : levels[k] + (float)PetRules.LevelProgress(levels[k], cap, points[k]));
                int level = Mathf.Min(cap, Mathf.FloorToInt(shown + 1e-4f));
                string lvl = level >= cap ? "Lvl Max" : "Lvl " + level + "/" + cap;
                int plus = preview ? newLevels[k] - levels[k] : 0;
                if (plus > 0)
                {
                    float pw = MenuUi.TextWidth("+" + plus, 16f);
                    MenuUi.Text(new Rect(row.xMax - pw, row.y, pw, 18f), "+" + plus, 16f, PetPlus, TextAnchor.MiddleRight);
                    MenuUi.Text(new Rect(row.x, row.y, row.width - pw - 6f, 18f), lvl, 16f, Color.white, TextAnchor.MiddleRight);
                }
                else MenuUi.Text(new Rect(row.x, row.y, row.width, 18f), lvl, 16f, Color.white, TextAnchor.MiddleRight);
                if (level >= cap) { MenuUi.Fill(bar, PetBarMax); continue; }
                if (preview && newPoints[k] > points[k])
                {
                    float to = newLevels[k] >= cap ? 1f : (float)PetRules.LevelProgress(newLevels[k], cap, newPoints[k]);
                    MenuUi.Fill(new Rect(bar.x, bar.y, bar.width * to, bar.height), PetBarMax);
                }
                MenuUi.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(shown - level), bar.height), PetBarFill);
            }
        }

        private readonly Dictionary<long, Vector3> abilityRise = new Dictionary<long, Vector3>();
        private const float AbilityRiseSeconds = 1f;

        private float ShownAbility(int petId, int k, float target)
        {
            long key = petId * 4L + k;
            Vector3 a;
            float now = Time.unscaledTime;
            if (!abilityRise.TryGetValue(key, out a)) { abilityRise[key] = new Vector3(target, target, now - AbilityRiseSeconds); return target; }
            float t = Mathf.Clamp01((now - a.z) / AbilityRiseSeconds), at = Mathf.Lerp(a.x, a.y, t);
            if (!Mathf.Approximately(a.y, target))
            {
                a = target > at ? new Vector3(at, target, now) : new Vector3(target, target, now - AbilityRiseSeconds);
                abilityRise[key] = a;
                t = Mathf.Clamp01((now - a.z) / AbilityRiseSeconds); at = Mathf.Lerp(a.x, a.y, t);
            }
            return at;
        }

        private static Rect PetContent()
        {
            float W = MenuUi.W, H = MenuUi.H;
            float cw = W - 160f, ch = 0.88f * H - 50f;
            return new Rect((W - cw) / 2f, H - (0.44f * H + 25f) - ch / 2f, cw, ch);
        }

        public void DrawPetScreens(WorldObject me)
        {
            var held = HoldUnderPetTutorial(me, Event.current);
            DrawPetScreensBody(me);
            DrawPetTutorial(me, held);
        }

        private void DrawPetScreensBody(WorldObject me)
        {
            if (!petsOpen && !wardrobeOpen && !releaseOpen && evolved == null && !yardInfoOpen && !yardUpgradeOpen && !yardLeaveOpen) return;
            if (me == null || AreaName != "Pet Yard") { petsOpen = wardrobeOpen = releaseOpen = choosePetOpen = yardUpgradeOpen = yardLeaveOpen = yardInfoOpen = false; evolved = null; fuseWarning = null; feedConfirm = fuseConfirm = -1; return; }
            var e = Event.current;
            petScreenMe = me;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            bool modal = releaseOpen || choosePetOpen || yardUpgradeOpen || yardLeaveOpen || evolved != null || fuseWarning != null || feedConfirm >= 0 || fuseConfirm >= 0;
            var held = HoldUnderPurchase(e);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (evolved != null) evolved = null;
                else if (yardInfoOpen) yardInfoOpen = false;
                else if (fuseWarning != null) fuseWarning = null;
                else if (feedConfirm >= 0) feedConfirm = -1;
                else if (fuseConfirm >= 0) fuseConfirm = -1;
                else if (releaseOpen || choosePetOpen || yardUpgradeOpen || yardLeaveOpen) releaseOpen = choosePetOpen = yardUpgradeOpen = yardLeaveOpen = false;
                else petsOpen = wardrobeOpen = false;
                e.Use();
            }
            else
            {
                bool wasEnabled = GUI.enabled;
                GUI.enabled = !modal;
                if (petsOpen) DrawPetsScreen(me, e);
                else if (wardrobeOpen) DrawWardrobe(me, e);
                GUI.enabled = wasEnabled;
                if (releaseOpen) DrawReleasePopup(me);
                if (choosePetOpen) DrawChoosePet(me);
                if (yardUpgradeOpen) DrawYardUpgrade(me);
                if (yardLeaveOpen) DrawYardLeave();
                if (fuseWarning != null) DrawFuseWarning(me);
                if (feedConfirm >= 0) DrawFeedConfirm(me);
                if (fuseConfirm >= 0) DrawFuseConfirm(me);
                if (evolved != null) DrawEvolvedPopup();
                if (yardInfoOpen) DrawYardInfo();
                if (petMessage != "" && Time.unscaledTime - petMessageAt < 4f && (petsOpen || wardrobeOpen))
                    MenuUi.Text(new Rect(0f, MenuUi.H - 30f, MenuUi.W, 22f), petMessage, 16f, petMessageOk ? new Color32(0x91, 0xFF, 0x00, 255) : new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter);
            }
            DrawPurchase(me, e, held);
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && (petsOpen || wardrobeOpen || releaseOpen || evolved != null || yardInfoOpen || yardUpgradeOpen || yardLeaveOpen)) e.Use();
            GUI.matrix = saved;
        }

        private void DrawPetsScreen(WorldObject me, Event e)
        {
            var pets = YardPets(me);
            var pet = pets.FirstOrDefault(o => PetId(o) == petSelected);
            if (pet == null && pets.Count > 0) { pet = pets[0]; petSelected = PetId(pet); }
            string title = "Pet Yard " + EnDash + " " + PetRarities[yardRarity];
            if (PetScreenFrame(me, title)) { petsOpen = false; return; }
            if (yardRarity < PetRarities.Length - 1)
            {
                var up = new Rect(80f + PetTitle(new Rect(80f, 24f, 500f, 34f), title, false) + 24.5f - 16f, 41f + 2.76f - 16f, 32f, 32f);
                if (MenuUi.Button(up, "", "button_primary")) { petsOpen = false; yardUpgradeOpen = true; }
                ForgeImage(new Rect(up.center.x - 8f, up.center.y - 8f, 16f, 16f), "button_upgrade_icon", null, true);
            }

            var content = PetContent();
            float split = content.x + 0.43f * content.width;
            var listHead = new Rect(content.x, content.y, split - content.x, 0.07f * content.height);
            var listView = new Rect(content.x, listHead.yMax, listHead.width, content.height - listHead.height);
            DrawPetList(me, pets, listHead, listView, e);

            var sel = new Rect(content.x + 0.44f * content.width, content.y, content.xMax - content.x - 0.44f * content.width, content.height);
            float headH = 0.14f * sel.height;
            var act = new Rect(sel.x + 8f, content.y + 0.61f * content.height + 40.22f, sel.width - 16f, 0.39f * content.height - 48.22f);
            if (pet == null)
            {
                PetSection(sel, headH, "Select a Pet");
                return;
            }
            PetSection(sel, headH, "");
            MenuUi.Text(new Rect(sel.x + 36f, sel.y + 0.22f * headH, sel.width - 72f, 0.44f * headH), "Selected Pet: <color=#" + ColorUtility.ToHtmlStringRGB(PetNameColour(PetRarityOf(pet))) + ">" + PetName(pet) + "</color>", 27f, Color.white, TextAnchor.MiddleCenter, false, true);
            PetCard(new Vector2(sel.center.x, sel.center.y - 71.7f), pet, petTab == 0 ? FeedPowers(me) : null);
            var rel = new Rect(sel.x + 22f, sel.y + headH + 6.1f, 22f, 22f);
            bool follows = Stat(pet, StatsType.PetOwner) == me.Id;
            if (!follows && MenuUi.Clicked(rel)) { releaseOpen = true; AudioManager.Play("button_click"); }
            ForgeImage(new Rect(rel.x + 1f, rel.y + 1f, 20f, 20f), "icon_remove", follows ? new Color(1f, 1f, 1f, 0.35f) : MenuUi.Over(rel) ? Color.white : new Color(0.85f, 0.85f, 0.85f));
            var star = new Rect(rel.xMax + 4f, rel.y, 22f, 22f);
            PetControlsForCheck = new[] { rel, star };
            bool favorite = PetId(pet) == favoritePet;
            ForgeImage(new Rect(star.center.x - 9f, star.center.y - 9f, 18f, 18f), "character_classRank_star", favorite ? Color.white : (Color)new Color32(0x17, 0x0A, 0x01, 255), true);
            if (!favorite) ForgeImage(new Rect(star.center.x - 6f, star.center.y - 6f, 12f, 12f), "character_classQuest_starOff", MenuUi.Over(star) ? Color.white : new Color(0.8f, 0.8f, 0.8f), true);
            if (MenuUi.Clicked(star))
            {
                host.Send(new ActivePetUpdateRequestPacket { CommandType = ActivePetUpdateRequestPacket.Favorite, InstanceId = PetId(pet) });
            }
            if (MenuUi.Over(rel)) MenuUi.Text(new Rect(rel.xMax + 4f, rel.y, 220f, 22f), follows ? "Unfollow it to release it" : "Release", 16f, Color.white);
            else if (MenuUi.Over(star) || favoriteTipForCheck) PetFavoriteTip(star);

            const float tabGap = 4f;
            float tw = (act.width - 2f * tabGap) / 3f;
            if (MenuUi.Tab(new Rect(act.x, act.y - 32f, tw, 32f), petTab == 0, "Feed")) { petTab = 0; fusePick = 0; }
            if (MenuUi.Tab(new Rect(act.x + tw + tabGap, act.y - 32f, tw, 32f), petTab == 1, "Fuse")) { petTab = 1; feedPicked.Clear(); }
            if (MenuUi.Tab(new Rect(act.x + 2f * (tw + tabGap), act.y - 32f, tw, 32f), petTab == 2, "Equipment")) { petTab = 2; feedPicked.Clear(); fusePick = 0; }
            TabRectsForCheck = new[] { new Rect(act.x, act.y - 32f, tw, 32f), new Rect(act.x + tw + tabGap, act.y - 32f, tw, 32f), new Rect(act.x + 2f * (tw + tabGap), act.y - 32f, tw, 32f) };
            MenuUi.Fill(act, PetHead);
            if (petTab == 0) DrawFeedTab(me, pet, act, e);
            else if (petTab == 1) DrawFuseTab(me, pet, pets, act, e);
            else DrawEquipmentTab(me, pet, act);
        }

        private bool favoriteTipForCheck;
        internal Rect[] PetControlsForCheck = new Rect[0];
        internal Rect PetCardIconForCheck;

        private static void PetFavoriteTip(Rect star)
        {
            const string tip = "Mark as favorite.\nIt will follow any new character you create.";
            float w = MenuUi.TextWidth("It will follow any new character you create.", 16f) + 32f;
            var r = new Rect(star.xMax + 6f, star.y - 52f, w, 50f);
            MenuUi.Fill(r, new Color32(0x10, 0x10, 0x10, 245));
            ForgeSliced(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), "tooltip_normal");
            MenuUi.Text(new Rect(r.x + 16f, r.y + 4f, w - 24f, r.height - 8f), tip, 16f, Color.white, TextAnchor.MiddleLeft, true);
        }

        private void DrawPetList(WorldObject me, List<WorldObject> pets, Rect head, Rect view, Event e)
        {
            ForgeSliced(head, "pet_collectionsHead");
            MenuUi.Text(head, "Pets", 20f, Color.white, TextAnchor.MiddleCenter);
            var bar = new Rect(view.x + 4f, view.y + 4f, view.width - 8f, 25f);
            MenuUi.Fill(bar, new Color32(0x22, 0x22, 0x22, 255));
            ForgeImage(new Rect(bar.x + 6f, bar.center.y - 7f, 14f, 14f), "icon_search");
            petSearch = MenuUi.Field(new Rect(bar.x + 18f, bar.y - 2f, bar.width - 40f, bar.height + 4f), petSearch, "Type to search", "petSearch", false, 32, 13f);
            if (GUI.GetNameOfFocusedControl() == "petSearch") KeyboardMouseInput.Typing = true;
            var clear = new Rect(bar.xMax - 20f, bar.y + 4f, 16f, 16f);
            MenuUi.Text(clear, "x", 15f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(clear)) petSearch = "";
            string find = petSearch.Trim();
            var shown = pets.Where(o => find.Length == 0 || PetName(o).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0
                || PetFamilyOf(o).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            var grid = new Rect(view.x + 8f, bar.yMax + 12f, view.width - 30f, view.yMax - bar.yMax - 16f);
            const float cell = 48.3f, size = 42.5f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((grid.width + cell - size) / cell));
            PetGridForCheck = cols + " a row";
            int rows = (shown.Count + cols - 1) / cols;
            float most = Mathf.Max(0f, rows * cell - grid.height);
            if (e.type == EventType.ScrollWheel && grid.Contains(MenuUi.Mouse)) petScroll = Mathf.Clamp(petScroll + e.delta.y * 20f, 0f, most);
            petScroll = Mathf.Clamp(petScroll, 0f, most);
            for (int i = 0; i < shown.Count; i++)
            {
                var r = new Rect(grid.x + (i % cols) * cell, grid.y + (i / cols) * cell - petScroll, size, size);
                CutRow cut;
                if (!CutRowBegin(r, grid, e, out cut)) continue;
                PetSlot(r, shown[i], PetId(shown[i]) == petSelected);

                if (PetId(shown[i]) == favoritePet) ForgeImage(new Rect(r.xMax - 18f, r.yMax - 18f, 16f, 16f), "character_classRank_star", Color.white, true);
                if (MenuUi.Clicked(r)) { petSelected = PetId(shown[i]); feedPicked.Clear(); fusePick = 0; }
                CutRowEnd(cut, e);
            }
            if (shown.Count == 0) MenuUi.Text(grid, pets.Count == 0 ? "No pets in your yard" : "No pets found", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (most > 0f) petScroll = DrawPetScrollbar("petyard.petScroll.562", new Rect(view.xMax - 12f, grid.y, 6f, grid.height), petScroll, most, grid.height);
        }

        internal string PetGridForCheck = "";

        private static float DrawPetScrollbar(string key, Rect track, float at, float most, float shown)
        {
            float h = Mathf.Max(20f, track.height * shown / (shown + most));
            at = ScrollDrag.Update(key, track, ScrollDrag.Handle(track, h, at, most, true), at, most, shown, true, MenuUi.Mouse);
            MenuUi.Fill(track, new Color32(0x1F, 0x1F, 0x1F, 255));
            MenuUi.Fill(ScrollDrag.Handle(track, h, at, most, true), new Color32(0x7B, 0x7C, 0x7D, 255));
            return at;
        }

        private List<int> FeedSlots(WorldObject me)
        {
            var slots = new List<int>();
            for (int s = 4; s < 12 + BackpackSize(me); s++)
                if (ItemFeedPower(SlotItem(me, s)) > 0) slots.Add(s);
            return slots;
        }

        private int ItemFeedPower(int item)
        {
            ItemExtraInfo x;
            return !Empty(item) && data.ItemExtras.TryGetValue(item, out x) ? x.FeedPower : 0;
        }

        private int FeedTotal(WorldObject me) { return feedPicked.Sum(s => ItemFeedPower(SlotItem(me, s))); }

        private int feedHover = -1;

        private int[] FeedPowers(WorldObject me)
        {
            var slots = new List<int>(feedPicked);
            if (feedHover >= 0 && !slots.Contains(feedHover) && slots.Count < PetRules.MaxFeedItems) slots.Add(feedHover);
            return slots.Select(s => ItemFeedPower(SlotItem(me, s))).Where(p => p > 0).ToArray();
        }

        private void DrawFeedTab(WorldObject me, WorldObject pet, Rect act, Event e)
        {
            feedPicked.RemoveAll(s => ItemFeedPower(SlotItem(me, s)) <= 0);
            int rarity = PetRarityOf(pet), cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel));
            bool maxed = Enumerable.Range(0, PetAbilitiesOpen(rarity)).All(k => Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k)) >= cap);
            string call = maxed ? "Fully Maxed" : feedPicked.Count == 0 ? "Select Items to Feed" : "Feed Power:\n" + FeedTotal(me);
            MenuUi.Text(new Rect(act.x + 6f, act.y + 8f, 110f, 48f), call, 16f, Color.white, TextAnchor.UpperCenter, true);
            feedHover = -1;
            int fame = feedPicked.Count * PetRules.FeedCost(rarity, true), gold = feedPicked.Count * PetRules.FeedCost(rarity, false);
            bool can = !maxed && feedPicked.Count > 0;
            if (can)
            {
                if (PetPriceButton(PriceButtonRect(act, 0), gold, false, Stat(me, StatsType.Credits) >= gold)) { feedConfirm = PetRules.PayGold; AudioManager.Play("button_click"); }
                if (PetPriceButton(PriceButtonRect(act, 1), fame, true, Stat(me, StatsType.CurrentFame) >= fame)) { feedConfirm = PetRules.PayFame; AudioManager.Play("button_click"); }
            }

            DrawFoodList(me, new Rect(act.x + 123.38f, act.y + 9.95f, act.width - 135.74f, 118.71f), e);
        }

        private const float FoodStep = 48f, FoodSize = 41.7f;

        private void DrawFoodList(WorldObject me, Rect food, Event e)
        {
            MenuUi.Sliced(food, "side_list_back");
            var slots = FeedSlots(me);
            int cols = (slots.Count + 1) / 2;
            float total = cols == 0 ? 0f : 16f + cols * FoodStep - 4f + 8f, most = Mathf.Max(0f, total - food.width);
            if (e.type == EventType.ScrollWheel && food.Contains(MenuUi.Mouse)) feedScroll += e.delta.y * 20f;
            var track = new Rect(food.x + 5f, food.yMax - 10f, food.width - 10f, 5f);
            float hw = most > 0f ? Mathf.Max(20f, track.width * food.width / total) : 0f;
            feedScroll = Mathf.Clamp(feedScroll, 0f, most);
            feedScroll = ScrollDrag.Update("petyard.feed", track, ScrollDrag.Handle(track, hw, feedScroll, most, false), feedScroll, most, food.width, false, MenuUi.Mouse);

            var view = new Rect(food.x, food.y, food.width, food.height - 2f);
            FeedGridForCheck = string.Join(" ", slots.Select(s => ItemFeedPower(SlotItem(me, s)).ToString()).ToArray());
            FeedSlotsForCheck = string.Join(",", slots.Select(s => s.ToString()).ToArray());
            for (int i = 0; i < slots.Count; i++)
            {
                var r = new Rect(food.x + 16f + 1.15f + (i / 2) * FoodStep - feedScroll, food.y + 8f + 1.15f + (i % 2) * FoodStep, FoodSize, FoodSize);
                if (r.xMax <= view.x || r.x >= view.xMax) continue;
                bool cut = r.x < view.x || r.xMax > view.xMax, off = cut && !view.Contains(MenuUi.Mouse);
                if (cut && e.type == EventType.Repaint) BeginViewport(view);
                DrawFoodCell(me, slots[i], r, off);
                if (cut && e.type == EventType.Repaint) GUI.EndClip();
            }
            ForgeImage(new Rect(view.x, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_left");
            ForgeImage(new Rect(view.xMax - 16f, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_right");
            if (most > 0f) MenuUi.Fill(ScrollDrag.Handle(track, hw, feedScroll, most, false), new Color32(0x66, 0x66, 0x66, 255));
        }

        private void DrawFoodCell(WorldObject me, int s, Rect r, bool off)
        {
            int item = SlotItem(me, s), power = ItemFeedPower(item);
            bool picked = feedPicked.Contains(s);
            ForgeSliced(r, picked ? "slot_rarity_selected" : "slot_off");
            Icon(MenuUi.Px(new Rect(r.x + 5f, r.y + 1f, 32f, 32f)), item);
            MenuUi.Fill(new Rect(r.x + 3f, r.yMax - 13f, r.width - 6f, 11f), new Color(0.15f, 0.15f, 0.15f, 0.85f));
            MenuUi.Text(new Rect(r.x, r.yMax - 14f, r.width, 13f), power.ToString(), 12f, picked ? PetPlus : Color.white, TextAnchor.MiddleCenter);
            if (off) return;
            if (MenuUi.Over(r)) feedHover = s;
            if (MenuUi.Clicked(r))
            {
                if (picked) feedPicked.Remove(s);
                else if (feedPicked.Count < PetRules.MaxFeedItems) feedPicked.Add(s);
            }
        }

        internal string FeedGridForCheck = "", FeedSlotsForCheck = "";

        private static Rect PriceButtonRect(Rect act, int k)
        {
            return new Rect(act.x + 11f, act.yMax - 84f + k * 40f, 100f, 32f);
        }

        internal Rect[] TabRectsForCheck = new Rect[0];

        private int feedConfirm = -1;

        private void DrawFeedConfirm(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null || feedPicked.Count == 0 || !petsOpen || petTab != 0) { feedConfirm = -1; return; }
            var r = new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 150f, 350f, 300f);
            MenuUi.Popup(r, "Confirm Feed");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) { feedConfirm = -1; return; }
            var box = new Rect(r.center.x - 137.18f, r.y + 57.5f, 274.35f, 115.8f);
            ForgeSliced(box, "side_list_back");
            for (int i = 0; i < feedPicked.Count; i++)
            {
                var c = new Rect(box.x + 8f + (i / 2) * 48f, box.y + 8f + (i % 2) * 48f, 44f, 44f);
                if (c.xMax > box.xMax - 4f) break;
                ForgeSliced(c, "slot_off");
                Icon(MenuUi.Px(new Rect(c.x + 6f, c.y + 6f, 32f, 32f)), SlotItem(me, feedPicked[i]));
            }
            var grey = new Color32(0xCC, 0xCC, 0xCC, 255);
            MenuUi.Text(new Rect(r.center.x - 149.74f, r.y + 43f + 124.1f, 299.48f, 64.66f), "The selected items will disappear in order to feed the selected Pet.", 18f, grey, TextAnchor.MiddleCenter, true);
            MenuUi.Text(new Rect(r.center.x - 149.74f, r.y + 43f + 155.2f, 299.48f, 64.66f), "Feed Power: " + FeedTotal(me).ToString(CultureInfo.InvariantCulture), 18f, grey, TextAnchor.MiddleCenter);
            bool fame = feedConfirm == PetRules.PayFame;
            int price = feedPicked.Count * PetRules.FeedCost(PetRarityOf(pet), fame);
            bool afford = Stat(me, fame ? StatsType.CurrentFame : StatsType.Credits) >= price;
            if (PetPriceButton(new Rect(r.center.x - 75f, r.yMax - 36f - 16f, 150f, 32f), price, fame, afford))
            {
                byte pay = (byte)feedConfirm;
                feedConfirm = -1;
                SendFeed(me, pet, pay);
            }
        }

        private void SendFeed(WorldObject me, WorldObject pet, byte payment)
        {
            var slots = feedPicked.Select(s => new ObjectSlot { ObjectId = me.Id, SlotId = (byte)s, ObjectType = unchecked((short)SlotItem(me, s)) }).ToArray();
            host.Send(new PetUpgradeRequestPacket
            {
                PetTransType = PetRules.Feed, PidOne = PetId(pet), PidTwo = 0, ObjectId = caretakerId, PaymentTransType = payment, Items = slots
            });
            feedPicked.Clear();
            PetTutorialFed();
            AudioManager.Play("button_click");
        }

        private void DrawFuseTab(WorldObject me, WorldObject pet, List<WorldObject> pets, Rect act, Event e)
        {
            int rarity = PetRarityOf(pet);
            bool top = rarity >= PetRarities.Length - 1;
            var mates = pets.Where(o => PetId(o) != PetId(pet) && PetRarityOf(o) == rarity && PetFamilyOf(o) == PetFamilyOf(pet)).ToList();
            if (!mates.Any(o => PetId(o) == fusePick)) fusePick = 0;
            if (fusePick != 0 && !top)
            {
                int s = FuseStrength(pet, mates.First(o => PetId(o) == fusePick));
                MenuUi.Text(new Rect(act.x + 6f, act.y + 8f, 110f, 48f), PetRules.FusionStrengths[s] + " Fusion", 16f, FusionColors[s], TextAnchor.UpperCenter, true);
            }
            else MenuUi.Text(new Rect(act.x + 6f, act.y + 8f, 110f, 48f), top ? "This pet is at its highest Rarity" : "Select a Pet to Fuse", 16f, Color.white, TextAnchor.UpperCenter, true);
            int fame = top ? 0 : PetRules.FuseCost(rarity, true), gold = top ? 0 : PetRules.FuseCost(rarity, false);
            bool can = !top && fusePick != 0;
            if (can)
            {
                if (PetPriceButton(PriceButtonRect(act, 0), gold, false, Stat(me, StatsType.Credits) >= gold)) { fuseConfirm = PetRules.PayGold; AudioManager.Play("button_click"); }
                if (PetPriceButton(PriceButtonRect(act, 1), fame, true, Stat(me, StatsType.CurrentFame) >= fame)) { fuseConfirm = PetRules.PayFame; AudioManager.Play("button_click"); }
            }

            var list = new Rect(act.x + 123.38f, act.y + 9.95f, act.width - 135.74f, 118.71f);
            MenuUi.Sliced(list, "side_list_back");
            if (top || mates.Count == 0) return;
            int cols = (mates.Count + 1) / 2;
            float total = 16f + cols * FoodStep - 4f + 8f, most = Mathf.Max(0f, total - list.width);
            if (e.type == EventType.ScrollWheel && list.Contains(MenuUi.Mouse)) fuseScroll += e.delta.y * 20f;
            var track = new Rect(list.x + 5f, list.yMax - 10f, list.width - 10f, 5f);
            float hw = most > 0f ? Mathf.Max(20f, track.width * list.width / total) : 0f;
            fuseScroll = Mathf.Clamp(fuseScroll, 0f, most);
            fuseScroll = ScrollDrag.Update("petyard.fuse", track, ScrollDrag.Handle(track, hw, fuseScroll, most, false), fuseScroll, most, list.width, false, MenuUi.Mouse);
            var view = new Rect(list.x, list.y, list.width, list.height - 2f);
            for (int i = 0; i < mates.Count; i++)
            {
                var r = new Rect(list.x + 16f + (i / 2) * FoodStep - fuseScroll, list.y + 8f + (i % 2) * FoodStep, 44f, 44f);
                if (r.xMax <= view.x || r.x >= view.xMax) continue;
                bool cut = r.x < view.x || r.xMax > view.xMax, off = cut && !view.Contains(MenuUi.Mouse);
                if (cut && e.type == EventType.Repaint) BeginViewport(view);
                int id = PetId(mates[i]);
                PetSlot(r, mates[i], id == fusePick);
                if (cut && e.type == EventType.Repaint) GUI.EndClip();
                if (off) continue;
                if (MenuUi.Clicked(r)) fusePick = fusePick == id ? 0 : id;
                if (MenuUi.Over(r)) MenuUi.Text(new Rect(list.x, list.yMax + 2f, list.width, 16f), PetName(mates[i]), 14f, Color.white, TextAnchor.MiddleCenter);
            }
            ForgeImage(new Rect(view.x, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_left");
            ForgeImage(new Rect(view.xMax - 16f, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_right");
            if (most > 0f) MenuUi.Fill(ScrollDrag.Handle(track, hw, fuseScroll, most, false), new Color32(0x66, 0x66, 0x66, 255));
        }

        private static readonly Color[] FusionColors = { new Color32(0xE8, 0x1D, 0x1D, 255), new Color32(0xFF, 0x95, 0x00, 255), new Color32(0xF2, 0xD4, 0x2A, 255),
            new Color32(0xB4, 0xE0, 0x3C, 255), new Color32(0x6E, 0xE0, 0x3C, 255), new Color32(0x5C, 0xB8, 0x4A, 255) };

        private static int FuseStrength(WorldObject a, WorldObject b)
        {
            Func<WorldObject, int[]> levels = o => new[] { Stat(o, StatsType.PetAbilityLevel1), Stat(o, StatsType.PetAbilityLevel2), Stat(o, StatsType.PetAbilityLevel3) };
            return PetRules.FusionStrength(PetRarityOf(a), levels(a), levels(b));
        }

        private string fuseWarning;
        private byte fuseWarnPay;

        private void AskFuse(WorldObject me, WorldObject pet, byte payment)
        {
            var other = PetById(me, fusePick);
            var lines = new List<string>();
            if (other != null && FuseStrength(pet, other) < PetRules.FusionStrengths.Length - 1) lines.Add("Merging unmaxed pets will result in limited abilities.");
            if (Stat(pet, StatsType.ArcaneStyle) > 0 || (other != null && Stat(other, StatsType.ArcaneStyle) > 0))
                lines.Add("Fusing pets will remove all Arcane Styles applied to both pets. You will need to re-apply Arcane Styles once the fusion is completed.");
            if (PetInvSlots(pet) > 0 || (other != null && PetInvSlots(other) > 0))
                lines.Add("Evolved Pet will keep the higher number of inventory slots of the two fused pets. Sacrificed Pet's items will be moved to your Gift Chest together with an inventory expander equal to inventory slots lost.");
            if (lines.Count == 0) { SendFuse(me, pet, payment); return; }
            lines.Add("Do you wish to proceed?");
            fuseWarning = string.Join("\n\n", lines);
            fuseWarnPay = payment;
            AudioManager.Play("button_click");
        }

        private void DrawFuseWarning(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null || fusePick == 0) { fuseWarning = null; return; }
            float th = MenuUi.TextHeight(fuseWarning, 18f, 360f);
            float h = Mathf.Max(270f, 43f + th + 35f + 16f + 20f);
            var r = new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - h / 2f, 400f, h);
            MenuUi.Popup(r, "Warning");
            MenuUi.Text(new Rect(r.x + 20f, r.y + 43f, 360f, Mathf.Max(162.89f, th)), fuseWarning, 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 75f - 70f, r.yMax - 35f - 16f, 140f, 32f), "Reject", "button_red")) fuseWarning = null;
            else if (MenuUi.Button(new Rect(r.center.x + 75f - 70f, r.yMax - 35f - 16f, 140f, 32f), "Accept", "button_primary")) { fuseWarning = null; SendFuse(me, pet, fuseWarnPay); }
        }

        private int fuseConfirm = -1;

        private void DrawFuseConfirm(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null || fusePick == 0 || !petsOpen || petTab != 1) { fuseConfirm = -1; return; }
            var r = new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 92.17f, 350f, 184.33f);
            MenuUi.Popup(r, "Confirm Fuse");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) { fuseConfirm = -1; return; }
            MenuUi.Text(new Rect(r.center.x - 149.74f, r.y + 43f + 13f, 299.48f, 64.66f), "The Pet selected for fusing will be destroyed during Fusion. Are you sure?",
                18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
            bool fame = fuseConfirm == PetRules.PayFame;
            int price = PetRules.FuseCost(PetRarityOf(pet), fame);
            bool afford = Stat(me, fame ? StatsType.CurrentFame : StatsType.Credits) >= price;
            if (PetPriceButton(new Rect(r.center.x - 75f, r.yMax - 36f - 16f, 150f, 32f), price, fame, afford))
            {
                byte pay = (byte)fuseConfirm;
                fuseConfirm = -1;
                AskFuse(me, pet, pay);
            }
        }

        private void SendFuse(WorldObject me, WorldObject pet, byte payment)
        {
            host.Send(new PetUpgradeRequestPacket
            {
                PetTransType = PetRules.Fuse, PidOne = PetId(pet), PidTwo = fusePick, ObjectId = caretakerId, PaymentTransType = payment
            });
            AudioManager.Play("button_click");
        }

        private void DrawReleasePopup(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null) { releaseOpen = false; return; }
            var r = new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 140f, 400f, 280f);
            var body = MenuUi.Popup(r, "Release " + PetName(pet));
            var slot = new Rect(r.center.x - 32f, body.y + 12f, 64f, 64f);
            PetSlot(slot, pet, false);
            MenuUi.Text(new Rect(r.x + 30f, slot.yMax + 4f, r.width - 60f, 22f), PetName(pet), 20f, Color.white, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(r.x + 40f, slot.yMax + 28f, r.width - 80f, 60f),
                "Are you really sure you want to release your Pet?\nOnce released, you will not be able to get it back." +
                (PetInvSlots(pet) > 0 ? "\nAll the Pet's inventory slots (and items in these slots) will be lost." : ""), 15f, MenuUi.Light, TextAnchor.UpperCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 150f, r.yMax - 48f, 140f, 32f), "Release", "button_red"))
            {
                host.Send(new ActivePetUpdateRequestPacket { CommandType = ActivePetUpdateRequestPacket.Release, InstanceId = PetId(pet) });
                releaseOpen = false;
            }
            if (MenuUi.Button(new Rect(r.center.x + 10f, r.yMax - 48f, 140f, 32f), "Cancel", "button_secondary")) releaseOpen = false;
        }

        private void DrawYardUpgrade(WorldObject me)
        {
            if (yardRarity >= PetRarities.Length - 1) { yardUpgradeOpen = false; return; }
            var r = new Rect(MenuUi.W / 2f - 165f, MenuUi.H / 2f - 190f, 330f, 380f);
            MenuUi.Popup(r, "Upgrade Pet Yard");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) { yardUpgradeOpen = false; return; }
            MenuUi.Image(new Rect(r.center.x - 125f, r.y + 50f, 250f, 160f), "petYard_" + PetRarities[yardRarity + 1]);
            MenuUi.Text(new Rect(r.x + 20f, r.y + 222f, r.width - 40f, 48f), "Upgrading your yard allows you to fuse\npets up to", 18f, Color.white, TextAnchor.UpperCenter, true);
            var box = new Rect(r.x + 20f, r.y + 276f, r.width - 40f, 33f);
            MenuUi.Fill(box, new Color32(0x3B, 0x3B, 0x3D, 255));
            MenuUi.Text(box, PetRarities[yardRarity + 1], 18f, Color.white, TextAnchor.MiddleCenter);
            int type = yardRarity + 2;
            int gold = PetRules.YardUpgradeCost(type, false), fame = PetRules.YardUpgradeCost(type, true);
            if (YardPriceButton(new Rect(r.x + 37f, r.y + 331f, 121f, 32f), gold, false)) BuyYardUpgrade(PetRules.PayGold);
            if (YardPriceButton(new Rect(r.xMax - 37f - 121f, r.y + 331f, 121f, 32f), fame, true)) BuyYardUpgrade(PetRules.PayFame);
        }

        private void BuyYardUpgrade(byte payment)
        {
            host.Send(new PetUpgradeRequestPacket { PetTransType = PetRules.UpgradeYard, ObjectId = caretakerId, PaymentTransType = payment });
            yardUpgradeOpen = false;
        }

        private bool YardPriceButton(Rect r, int price, bool fame)
        {
            bool hit = MenuUi.Button(r, "", "button_buy");
            string s = price.ToString("N0", CultureInfo.InvariantCulture);
            float tw = MenuUi.TextWidth(s, 16f);
            float x = r.center.x - (tw + 24f) / 2f;
            MenuUi.Text(new Rect(x, r.y - 1f, tw, r.height), s, 16f, Color.white);
            ForgeImage(new Rect(x + tw + 4f, r.center.y - 10f, 20f, 20f), fame ? "fame_icon" : "gold_icon");
            return hit;
        }

        private void DrawYardLeave()
        {
            var r = new Rect(MenuUi.W / 2f - 190f, MenuUi.H / 2f - 100f, 380f, 200f);
            MenuUi.Popup(r, "");
            MenuUi.Text(new Rect(r.x, r.y + 8f, r.width, 32f), "Please leave the pet yard", 30f, Color.white, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(r.x + 20f, r.y + 56f, r.width - 40f, 100f),
                "The Caretaker needs a minute\nto upgrade your yard.\n\nPlease leave so we can begin construction!", 18f, Color.white, TextAnchor.UpperCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 145f, r.yMax - 48f, 140f, 30f), "Leave", "button_primary")) { yardLeaveOpen = false; host.Send(new EscapePacket()); }
            if (MenuUi.Button(new Rect(r.center.x + 5f, r.yMax - 48f, 140f, 30f), "Stay", "button_secondary")) yardLeaveOpen = false;
        }

        private void DrawEvolvedPopup()
        {
            var r = new Rect(MenuUi.W / 2f - 220f, MenuUi.H / 2f - 160f, 440f, 320f);
            MenuUi.Popup(r, "Your pet is evolving!");
            float t = Time.unscaledTime - evolvedAt;
            bool after = t >= EggShakeSeconds;
            var pic = SkinPicture(after ? evolved.FinalSkin : evolved.InitialSkin);
            float shake = after ? 0f : Mathf.Sin(t * 40f) * 6f * (t / EggShakeSeconds);
            float size = after ? 144f : 96f;
            if (pic != null) MenuUi.Picture(new Rect(r.center.x - size / 2f + shake, r.center.y - size / 2f, size, size), pic);
            ObjectInfo skin;
            var name = new Rect(r.x + 16f, r.center.y - 84f - 16f, r.width - 32f, 32f);
            var ok = new Rect(r.center.x - 90f, r.yMax - 40f - 16f, 180f, 32f);
            EvolvedLayoutForCheck = r.width + "x" + r.height + " pet " + size + " name " + Mathf.Round(r.center.y - name.center.y) + " up ok " + ok.width + "x" + ok.height + " " + Mathf.Round(r.yMax - ok.center.y) + " up";
            if (after && data.Objects.TryGetValue(evolved.FinalSkin, out skin))
                MenuUi.Text(name, !string.IsNullOrEmpty(skin.DisplayId) ? skin.DisplayId : skin.Id, 32f, Color.white, TextAnchor.MiddleCenter);
            if (after && MenuUi.Button(ok, "OK", "button_secondary")) evolved = null;
        }

        private void DrawPetBox(WorldObject me, GUIStyle text)
        {
            var pet = FollowingPet(me);
            float w = 250f;
            var head = new Rect(AttrBox.xMax - w, AttrBox.y, w, 46f);
            if (pet == null)
            {
                const string tip = "Hatching a pet egg will provide you with a loyal pet that will follow you into battle.";
                var size = Hud.InfoTipSize("Pet", tip, w);
                Hud.InfoTip(new Vector2(AttrBox.xMax - size.x, AttrBox.y), "Pet", tip, w);
                NoPetTipForCheck = size;
                return;
            }
            int rarity = PetRarityOf(pet), cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel)), open = PetAbilitiesOpen(rarity);
            var all = new Rect(head.x, head.y, w, 72f + open * 31f + 6f);
            TooltipFrame(all);
            Fill(new Rect(all.x, all.y, w, 34f), PetHead);
            HudArt.Text(new Rect(all.x + 16f, all.y + 1f, w - 32f, 32f), "Pet", 22f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            Fill(new Rect(all.x, all.y + 34f, w, all.height - 34f), PetPanelBack);
            HudArt.Text(new Rect(all.x + 16f, all.y + 42f, w - 32f, 18f), "Click to get an Overview!", 16f, new Color32(0x5D, 0x5D, 0x5D, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            PetBoxForCheck = "";
            for (int k = 0; k < open; k++)
            {
                var row = new Rect(all.x + 16f, all.y + 72f + k * 31f, w - 32f, 18f);
                int level = Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k));
                string lvl = level >= cap ? "Lvl Max" : "Lvl " + level + "/" + cap;
                HudArt.Text(new Rect(row.x, row.y, 150f, 18f), AbilityName(pet, k), 16f, PetAbilityName, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
                HudArt.Text(row, lvl, 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Plain);
                var bar = new Rect(row.x, row.yMax + 1f, row.width, 7f);
                Fill(bar, PetBarBack);
                if (level >= cap) Fill(bar, PetBarMax);
                else if (level > 0) Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(level / (float)cap), bar.height), PetBarFill);
                PetBoxForCheck += (k > 0 ? ", " : "") + AbilityName(pet, k) + " " + lvl;
            }
        }

        internal string PetBoxForCheck = "";
        internal Vector2 NoPetTipForCheck;

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
