using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const string ForgeObject = "Blacksmith";
        private static readonly string[] ForgeTabs = { "All", "UT", "ST", "Tiered", "Misc" };
        private static readonly int[] ForgeTabKinds = { -1, 0, 1, 3, 2 };
        private static readonly string[] MaterialSprites = { "material_common", "material_rare", "material_legendary", "material_mythical" };
        private static readonly Color ForgeBack = new Color32(0x2D, 0x2D, 0x2D, 255);
        private static readonly Color ReqEnough = new Color32(0x91, 0xFF, 0x00, 255), ReqShort = new Color32(0xCF, 0x24, 0x3E, 255), ReqNone = new Color32(0x4D, 0x4D, 0x4D, 255);
        private static readonly Color ForgeError = new Color32(0xCF, 0x24, 0x3E, 255);
        private static readonly Color ForgeNameOff = new Color32(0x80, 0x80, 0x80, 255), ForgeNeedText = new Color32(0xF7, 0xC6, 0x08, 255);
        private static readonly Color FilterHeader = new Color32(0xC8, 0xC8, 0xC8, 255);
        private const float ForgeRowH = 40f, ForgeRowGap = 4f, ForgeDetailsTop = 37f, ForgeDetailsMin = 102.21f, ForgeSlot = 46f, ForgeCell = 49f;
        private const float ForgeCountLine = 18f, ForgeDetailsCol = 88f, ForgeDetailsLine = 40f;
        private static readonly string[] DismantleGroups = { "Mythical", "Legendary", "Rare", "Common", "Other" };
        private static readonly string[] DismantleBars = { "forge_mythical_container", "forge_legendary_container", "forge_rare_container", "forge_common_container", "divider" };
        private static readonly Color[] DismantleBarText = { new Color32(0x0E, 0x8C, 0xF8, 255), new Color32(0xEB, 0x07, 0x3B, 255), new Color32(0xE5, 0xD5, 0x44, 255),
            new Color32(0xCA, 0xD0, 0xD8, 255), Color.white };
        private const int ForgeVaultKey = 1000;
        private const string DismantleInfo = "Forge materials are obtained by breaking down other items, with better quality items giving more quantity and rarer types. Higher rarity UTs often also require specific dungeon marks to forge.";
        private static readonly string[] ForgeClasses = { "Rogue", "Archer", "Wizard", "Priest", "Warrior", "Knight", "Paladin", "Assassin", "Necromancer",
            "Huntress", "Mystic", "Trickster", "Sorcerer", "Ninja", "Samurai", "Bard", "Summoner", "Kensei", "Druid" };
        private static readonly int[] ForgeClassIcons = { 768, 775, 782, 784, 797, 798, 799, 800, 801, 802, 803, 804, 805, 806, 785, 796, 817, 818, 819 };
        private static readonly string[] ForgeKindIcons = { "icon_filter_weapons", "icon_filter_abilities", "icon_filter_armor", "icon_filter_accessory", "icon_filter_consumables" };
        private static readonly string[] ForgeKindNames = { "Weapons", "Abilities", "Armor", "Accessories", "Consumables" };

        private bool forgeOpen;
        private int forgeTab, forgeRecipe = -1;
        private float forgeScroll, dismantleScroll;
        private int forgeDragBar;
        private float forgeDragFrom, forgeDragScroll;
        private bool forgeSortDesc = true, forgeEquippable, forgeAvailable, forgeInventoryShut, forgeSearching;
        private int forgeClass = -1;
        private readonly bool[] forgeKinds = new bool[5];
        private string forgeSearch = "";
        private string forgeTip;
        private int forgeTipKey = -1;
        private readonly HashSet<int> forgePicked = new HashSet<int>();
        private ForgeStatePacket forgeState;
        private readonly HashSet<int> forgeBlueprints = new HashSet<int>();
        private bool forgeListCame;

        private void BlueprintNotice(int type)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(type, out info)) return;
            Notices.Blueprint(!string.IsNullOrEmpty(info.DisplayId) ? info.DisplayId : info.Id, world != null ? world.PictureOfInfo(info) : null);
        }
        private string forgeMessage = "";
        private bool forgeMessageOk;
        private float forgeMessageAt = -100f;
        private ObjectSlot[] forgeOffers = new ObjectSlot[0];
        private List<ForgeRecipe> forgeOffered = new List<ForgeRecipe>();
        private List<int> forgeOfferedTypes = new List<int>();
        private int forgeMinRarity;
        private int[] forgeHave = new int[ForgeRules.Materials], forgeCaps = new int[ForgeRules.Materials];
        private int forgeFire;
        private const string ForgeSeenKey = "forgeSeenBlueprints";
        private readonly HashSet<int> forgeNew = new HashSet<int>();
        private HashSet<int> forgeSeen;
        private Dictionary<string, int> forgeLabelIcons;

        private static bool AtForge(WorldObject o) { return o != null && o.Info != null && o.Info.Id == ForgeObject; }

        private static void ForgeSliced(Rect r, string name, Color? tint = null, bool flipX = false)
        {
            if (MenuUi.Tex(name) != null) MenuUi.Sliced(r, name, tint, flipX);
            else if (ExaltedSanctum.UI.UiAtlas.Get(name) != null) AtlasDraw(r, name, tint ?? Color.white, true);
            else if (HudArt.Texture(name) != null) InCanvasUnits(() => HudArt.Sliced(r, name, tint ?? Color.white));
        }

        private static void ForgeImage(Rect r, string name, Color? tint = null, bool preserveAspect = false, bool flipX = false)
        {
            if (MenuUi.Tex(name) != null) MenuUi.Image(r, name, tint, preserveAspect, flipX);
            else if (HudArt.Texture(name) != null) HudArt.Draw(MenuUi.Px(r), name, tint ?? Color.white);
            else AtlasDraw(r, name, tint ?? Color.white, false);
        }

        private static void ForgeTurned(Rect r, float angle, Action draw)
        {
            var m = GUI.matrix;
            if (angle != 0f) GUIUtility.RotateAroundPivot(angle, MenuUi.Px(r).center);
            draw();
            GUI.matrix = m;
        }

        private static void AtlasDraw(Rect r, string name, Color tint, bool sliced)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture;
            var tr = sp.textureRect;
            float k = 100f / sp.pixelsPerUnit;
            var b = sliced ? sp.border : Vector4.zero;
            float sx = Mathf.Min(1f, r.width / Mathf.Max(0.001f, (b.x + b.z) * k)), sy = Mathf.Min(1f, r.height / Mathf.Max(0.001f, (b.y + b.w) * k));
            float[] xs = { r.x, r.x + b.x * k * sx, r.xMax - b.z * k * sx, r.xMax }, ys = { r.y, r.y + b.w * k * sy, r.yMax - b.y * k * sy, r.yMax };
            float[] us = { tr.x, tr.x + b.x, tr.xMax - b.z, tr.xMax }, vs = { tr.yMax, tr.yMax - b.w, tr.y + b.y, tr.y };
            var old = GUI.color; GUI.color = old * tint;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var dest = MenuUi.Px(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]));
                    if (dest.width <= 0f || dest.height <= 0f || us[i + 1] <= us[i] || vs[j] <= vs[j + 1]) continue;
                    GuiBatch.DrawTextureWithTexCoords(dest, t, new Rect(us[i] / t.width, vs[j + 1] / t.height, (us[i + 1] - us[i]) / t.width, (vs[j] - vs[j + 1]) / t.height));
                }
            GUI.color = old;
        }

        private static void InCanvasUnits(Action draw)
        {
            var saved = GUI.matrix;
            GUI.matrix = saved * Matrix4x4.Scale(new Vector3(MenuUi.K, MenuUi.K, 1f));
            draw();
            GUI.matrix = saved;
        }

        private static void BeginViewport(Rect r) { var p = MenuUi.Px(r); GUI.BeginClip(p, -p.position, Vector2.zero, false); }

        private struct CutRow { public bool Clip; public EventType Held; }

        private static bool CutRowBegin(Rect r, Rect view, Event e, out CutRow c)
        {
            c = new CutRow { Held = EventType.Ignore };
            if (r.yMax <= view.y || r.y >= view.yMax) return false;
            if (r.y >= view.y - 0.5f && r.yMax <= view.yMax + 0.5f) return true;
            if (!view.Contains(MenuUi.Mouse)) { MenuUi.MouseCut = true; if (e.isMouse) { c.Held = e.type; e.type = EventType.Ignore; } }
            if (e.type == EventType.Repaint) { BeginViewport(view); c.Clip = true; }
            return true;
        }

        private static void CutRowEnd(CutRow c, Event e)
        {
            if (c.Clip) GUI.EndClip();
            if (c.Held != EventType.Ignore) e.type = c.Held;
            MenuUi.MouseCut = false;
        }

        public void SetForgeState(ForgeStatePacket p) { forgeState = p; }

        public void SetForgeBlueprints(ForgeUnlockedBlueprintsPacket p)
        {
            if (forgeListCame)
                foreach (int t in p.Types)
                    if (!forgeBlueprints.Contains(t)) BlueprintNotice(t);
            forgeListCame = true;
            forgeBlueprints.Clear();
            foreach (int t in p.Types) forgeBlueprints.Add(t);
            if (forgeSeen == null)
            {
                string saved = null;
                try { saved = PlayerPrefs.GetString(ForgeSeenKey, null); } catch (Exception) { }
                forgeSeen = saved == null ? new HashSet<int>(forgeBlueprints)
                    : new HashSet<int>(saved.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => ForgeRules.Int(s, -1)));
                if (saved == null) SaveForgeSeen();
            }
            forgeNew.Clear();
            foreach (int t in forgeBlueprints) if (!forgeSeen.Contains(t)) forgeNew.Add(t);
        }

        private void SaveForgeSeen()
        {
            try { PlayerPrefs.SetString(ForgeSeenKey, string.Join(",", forgeSeen.OrderBy(t => t).Select(t => t.ToString()).ToArray())); PlayerPrefs.Save(); }
            catch (Exception) { }
        }

        private void SeeForgeRecipes(IEnumerable<int> types)
        {
            if (forgeSeen == null) return;
            bool any = false;
            foreach (int t in types.ToArray()) { any |= forgeSeen.Add(t); forgeNew.Remove(t); }
            if (any) SaveForgeSeen();
        }

        public void SetForgeResult(ForgeResultPacket p)
        {
            forgeMessage = p.Message;
            forgeMessageOk = p.Success;
            forgeMessageAt = Time.realtimeSinceStartup;
            AudioManager.Play(p.Success ? "item_forge/forge_success" : "error");
            if (p.Success) forgePicked.Clear();
            if (p.Success && forgeOpen && p.Results.Length > 0) ShowForgeSuccess((ushort)p.Results[0].ObjectType);
        }

        private void DrawForgePanel(float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (AccountLocked(AccountLevels.Forge, AccountLevels.ForgeLocked, "Blacksmith")) return;
            if (InteractionPanel("Blacksmith", null, Color.white, mouse, e, "Open") == 0) OpenForge();
        }

        private void OpenForge()
        {
            host.Send(new ForgeRequestPacket { Mode = ForgeRequestPacket.Open });
            forgeOpen = true;
            forgePicked.Clear();
            forgeMessage = "";
            forgeConfirm = 0;
            forgeSuccessItem = -1;
            StartForgeTutorial();
        }

        private void CloseForge()
        {
            SeeForgeRecipes(forgeBlueprints);
            forgeOpen = false;
            forgeConfirm = 0;
            forgeSuccessItem = -1;
            forgeDragBar = 0;
            if (forgeSearching) StopForgeSearch();
        }

        private void StopForgeSearch() { forgeSearching = false; KeyboardMouseInput.Typing = false; }

        private string ItemName(int type)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(type, out info)) return "0x" + type.ToString("x");
            return string.IsNullOrEmpty(info.DisplayId) ? info.Id : info.DisplayId;
        }

        private string[] LabelsOf(int type) { ObjectInfo info; return data.Objects.TryGetValue(type, out info) ? info.Labels : new string[0]; }

        private static string ForgeDescription(ForgeRecipe r) { return Regex.Replace(r.Description ?? "", @"(\s+or)?\s*\[sprite=[^\]]*\]", "").Trim(); }

        private static string LabelText(string label)
        {
            return string.Join(" ", label.Split('_').Where(w => w.Length > 0)
                .Select(w => Regex.IsMatch(w, @"^T\d+$") ? w : w.Substring(0, 1) + w.Substring(1).ToLowerInvariant()).ToArray());
        }

        private string LabelSprite(string label, out string tier)
        {
            tier = null;
            var m = Regex.Match(label, @"^(T\d+|ST)_(WEAPON|ABILITY|ARMOR|RING)$");
            if (m.Success)
            {
                tier = m.Groups[1].Value;
                return ForgeKindIcons[Array.IndexOf(new[] { "WEAPON", "ABILITY", "ARMOR", "RING" }, m.Groups[2].Value)];
            }
            if (forgeLabelIcons == null)
            {
                var counts = new Dictionary<string, Dictionary<int, int>>();
                foreach (var x in data.ItemExtras)
                {
                    ObjectInfo o;
                    if (x.Value.CollectionIcon < 0 || !data.Objects.TryGetValue(x.Key, out o)) continue;
                    foreach (var l in o.Labels)
                    {
                        if (!l.StartsWith("ORG_") && l != "REALMWHITE") continue;
                        Dictionary<int, int> c;
                        if (!counts.TryGetValue(l, out c)) counts[l] = c = new Dictionary<int, int>();
                        int n; c.TryGetValue(x.Value.CollectionIcon, out n); c[x.Value.CollectionIcon] = n + 1;
                    }
                }
                forgeLabelIcons = counts.ToDictionary(c => c.Key, c => c.Value.OrderByDescending(kv => kv.Value).First().Key);
            }
            int icon;
            return forgeLabelIcons.TryGetValue(label, out icon) && HudArt.Texture("CollectionIcon_" + icon) != null ? "CollectionIcon_" + icon : null;
        }

        private float DrawLabelIcons(ForgeLabelNeed need, float x, float cy, float size, bool draw = true)
        {
            var sprites = new List<KeyValuePair<string, string>>();
            foreach (var l in need.AnyOf)
            {
                string tier, sprite = LabelSprite(l, out tier);
                if (sprite == null) return -1f;
                sprites.Add(new KeyValuePair<string, string>(sprite, tier));
            }
            if (draw)
                for (int i = 0; i < sprites.Count; i++)
                {
                    var r = new Rect(x + i * (size + 2f), cy - size / 2f, size, size);
                    ForgeImage(r, sprites[i].Key);
                    if (sprites[i].Value != null) MenuUi.Text(new Rect(r.xMax - 24f, r.yMax - 9f, 24f, 12f), sprites[i].Value, 12f, Color.white, TextAnchor.MiddleRight);
                }
            return sprites.Count * (size + 2f) - 2f;
        }

        private List<ForgeRecipe> ForgeList(WorldObject me)
        {
            int kind = ForgeTabKinds[forgeTab];
            string find = forgeSearch.Trim();
            var list = data.Forge.Values.Where(r => r.CanCraft && (!r.Blueprint || forgeBlueprints.Contains(r.Type)) && (kind < 0 || r.Tab == kind) && data.Objects.ContainsKey(r.Type)
                && r.Items.All(i => data.Objects.ContainsKey(i.Key))
                && (find.Length == 0 || ItemName(r.Type).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0) && ForgeFiltersTake(r, me));
            var sorted = forgeSortDesc ? list.OrderByDescending(r => r.Forgefire) : list.OrderBy(r => r.Forgefire);
            return sorted.ThenBy(r => ItemName(r.Type), StringComparer.OrdinalIgnoreCase).ToList();
        }

        private bool ForgeFiltersTake(ForgeRecipe r, WorldObject me)
        {
            var info = data.Objects[r.Type];
            if (forgeClass >= 0)
            {
                ObjectInfo c;
                if (!data.Objects.TryGetValue(forgeClass, out c) || Array.IndexOf(c.SlotTypes, info.SlotType) < 0) return false;
            }
            if (forgeKinds.Any(k => k))
            {
                int k = VaultKind(info);
                if (k > 4 || !forgeKinds[k]) return false;
            }
            if (forgeEquippable && (me == null || me.Info == null || info.Consumable || Array.IndexOf(me.Info.SlotTypes, info.SlotType) < 0)) return false;
            if (forgeAvailable && r.RequiredCount > 0 && !HasIngredient(r, me)) return false;
            return true;
        }

        private bool HasIngredient(ForgeRecipe r, WorldObject me)
        {
            if (me == null) return false;
            var keys = Enumerable.Range(0, 12 + BackpackSize(me)).Concat(Enumerable.Range(ForgeVaultKey, VaultSlotCount));
            foreach (int k in keys)
            {
                int item = ForgeKeyItem(me, k);
                if (Empty(item)) continue;
                if (r.Items.Any(i => i.Key == item)) return true;
                var labels = LabelsOf(item);
                if (r.Labels.Any(l => l.Matches(labels))) return true;
            }
            return false;
        }

        private int ForgeKeyItem(WorldObject me, int key) { return key >= ForgeVaultKey ? VaultItemAt(key - ForgeVaultKey) : SlotItem(me, key); }
        private ItemDataInfo ForgeKeyData(WorldObject me, int key) { return key >= ForgeVaultKey ? VaultData(key - ForgeVaultKey) : DataAt(me, key); }

        private bool Dismantlable(int item, ForgeRecipe recipe)
        {
            ForgeRecipe r;
            if (Empty(item) || !data.Forge.TryGetValue(item, out r) || !r.CanDismantle) return false;
            return recipe == null || recipe.Hide.Length == 0 || !LabelsOf(item).Any(l => Array.IndexOf(recipe.Hide, l) >= 0);
        }

        private List<int> DismantleSlots(WorldObject me, ForgeRecipe recipe)
        {
            var slots = new List<int>();
            for (int s = 4; s < 12 + BackpackSize(me); s++) if (Dismantlable(SlotItem(me, s), recipe)) slots.Add(s);
            return slots;
        }

        private List<int> DismantleVaultKeys(ForgeRecipe recipe)
        {
            var keys = new List<int>();
            for (int n = 0; n < VaultSlotCount; n++) if (Dismantlable(VaultItemAt(n), recipe)) keys.Add(ForgeVaultKey + n);
            return keys;
        }

        private int DismantleGroup(int item)
        {
            ForgeRecipe r;
            if (data.Forge.TryGetValue(item, out r))
                for (int m = ForgeRules.Materials - 1; m >= 0; m--) if (r.Gives[m] > 0) return ForgeRules.Materials - 1 - m;
            return DismantleGroups.Length - 1;
        }

        private ObjectSlot[] Picked(WorldObject me)
        {
            return forgePicked.Where(k => !Empty(ForgeKeyItem(me, k))).OrderBy(k => k)
                .Select(k => k >= ForgeVaultKey ? VaultForgeSlot(k - ForgeVaultKey)
                    : new ObjectSlot { ObjectId = me.Id, SlotId = (byte)k, ObjectType = unchecked((short)SlotItem(me, k)) }).ToArray();
        }

        private ForgeOutcome CraftOutcome(ForgeRecipe recipe)
        {
            return ForgeRules.Craft(recipe, !recipe.Blueprint || forgeBlueprints.Contains(recipe.Type), forgeOffered, forgeOfferedTypes, LabelsOf, forgeHave, forgeCaps, forgeFire);
        }

        private string ForgeReason(ForgeRecipe r, ForgeOutcome outcome)
        {
            if (outcome.Ok || r.Items.Length == 0 || outcome.Error != string.Format(ForgeRules.CountFormat, r.RequiredCount)) return outcome.Error;
            bool itemsThere = r.Items.All(it => forgeOfferedTypes.Count(t => t == it.Key) >= it.Value);
            return itemsThere ? outcome.Error : ForgeRules.NeedItems;
        }

        private int ForgeGets(int m) { return forgeHave[m] + forgeOffered.Where(f => f != null).Sum(f => f.Gives[m]); }

        public void DrawForgePopup(WorldObject me)
        {
            if (!forgeOpen) return;
            if (me == null || !AtForge(interactive)) { CloseForge(); return; }
            DrawForgeOpen(me);
        }

        private void DrawForgeOpen(WorldObject me)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (forgeSuccessItem >= 0) forgeSuccessItem = -1;
                else if (forgeConfirm != 0) forgeConfirm = 0;
                else if (forgeTutorial >= 0) EndForgeTutorial();
                else if (forgeSearching) StopForgeSearch();
                else CloseForge();
                e.Use();
                return;
            }
            if (e.rawType == EventType.MouseUp) forgeDragBar = 0;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            float W = MenuUi.W, H = MenuUi.H;
            var mouse = MenuUi.Mouse;
            forgePicked.RemoveWhere(k => Empty(ForgeKeyItem(me, k)));
            ForgeRecipe recipe = null;
            if (forgeRecipe >= 0) data.Forge.TryGetValue(forgeRecipe, out recipe);
            forgeOffers = Picked(me);
            forgeOffered = forgeOffers.Select(o => { ForgeRecipe f; return data.Forge.TryGetValue((ushort)o.ObjectType, out f) ? f : null; }).ToList();
            forgeOfferedTypes = forgeOffers.Select(o => (int)(ushort)o.ObjectType).ToList();
            var rarities = forgePicked.Where(k => data.Enchant.Slots.ContainsKey(ForgeKeyItem(me, k))).Select(k => { var d = ForgeKeyData(me, k); return d == null ? 0 : d.Rarity; }).ToList();
            forgeMinRarity = rarities.Count == 0 ? 0 : Mathf.Clamp(rarities.Min(), 0, EnchantRules.MaxSlots);
            forgeHave = forgeState == null ? new int[ForgeRules.Materials] : forgeState.Materials;
            forgeCaps = forgeState == null ? (int[])data.ForgeSettings.Caps.Clone() : forgeState.Caps;
            forgeFire = forgeState == null ? 0 : forgeState.Forgefire;
            forgeTip = null;
            forgeTipKey = -1;

            if (e.type != EventType.Repaint && e.type != EventType.Layout) DrawForgeOverlays(me, recipe, W, H, false);
            if (forgeSearching && ForgeTakesInput && e.type == EventType.KeyDown)
            {
                string was = forgeSearch;
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { StopForgeSearch(); e.Use(); }
                else TypeInto(e, ref forgeSearch, 30, null, false);
                if (forgeSearch != was) forgeScroll = 0f;
            }

            MenuUi.Fill(new Rect(0, 0, W, H), ForgeBack);
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            MenuUi.Text(new Rect(80f, 41f - 17f, 400f, 34f), "Blacksmith", 40f, Color.white);
            if (MenuUi.Button(new Rect(W - 130f - 50f, 41f - 16f, 100f, 32f), "Close", "button_red")) CloseForge();
            string fire = forgeState == null ? "..." : forgeState.Forgefire + "/" + forgeState.ForgefireMax;
            float fireRight = W - 180f - 340f + 308f;
            MenuUi.Text(new Rect(fireRight - 200f, 40f - 12f, 200f, 24f), fire, 26f, Color.white, TextAnchor.MiddleRight);
            ForgeImage(new Rect(fireRight + 32f - 40f + 2f, 40f - 20f - 1f, 40f, 40f), "fireforge-points");

            float cl = 143.25f / 2f + 34.95f, cw = W - 143.25f, ch = 0.88f * H - 33.41f, ct = H - (0.44f * H + 16.7f) - ch / 2f;
            var content = new Rect(cl, ct, cw, ch);
            float split = content.x + 0.57f * content.width, headH = 0.07f * content.height;
            var forgeHead = new Rect(content.x, content.y, split - content.x - 1f, headH);
            var forgeView = new Rect(content.x, content.y + headH, split - content.x - 1f, content.height - headH);
            var dismHead = new Rect(split + 5.22f, content.y, content.xMax - split - 5.22f, headH);
            var dismView = new Rect(dismHead.x, content.y + headH, dismHead.width, 0.70f * content.height);
            float infoH = Mathf.Max(100f, 0.93f * content.height - 354.13f);
            var dismInfo = new Rect(dismHead.x, content.yMax - infoH, dismHead.width, infoH);

            DrawForgeFilters(me, new Rect(forgeView.x - 70f, forgeView.y - 35.21f, 64f, forgeView.height + 35.21f), mouse, e);
            DrawForgeList(me, recipe, forgeHead, forgeView, mouse, e);
            DrawDismantle(me, recipe, dismHead, dismView, dismInfo, mouse, e);
            ForgeListsFadeIn(forgeView, dismView);

            if (forgeMessage != "" && Time.realtimeSinceStartup - forgeMessageAt < 4f)
                MenuUi.Text(new Rect(forgeView.x, content.yMax + 4f, forgeView.width, 22f), forgeMessage, 16f, forgeMessageOk ? ReqEnough : new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter);
            if (forgeTip != null && e.type == EventType.Repaint) DrawForgeTip(forgeTip, mouse, W, H);
            else if (forgeTipKey >= 0 && e.type == EventType.Repaint)
                DrawScreenItemTooltip(ForgeKeyItem(me, forgeTipKey), ForgeKeyData(me, forgeTipKey));
            if (e.type == EventType.Repaint) DrawForgeOverlays(me, recipe, W, H, true);
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(mouse)) e.Use();
            GUI.matrix = saved;
        }

        private void DrawForgeFilters(WorldObject me, Rect col, Vector2 mouse, Event e)
        {
            var greyBack = new Color32(0x42, 0x42, 0x42, 0xCC);
            ForgeSliced(new Rect(col.x, col.y, col.width, col.height - 40f), "background_element_top", greyBack);
            ForgeSliced(new Rect(col.x, col.yMax - 40f, col.width, 40f), "background_element_bottom", greyBack);
            float x = col.x, y = col.y;

            for (int i = 0; i < 2; i++)
            {
                var r = new Rect(x + 3.8f + i * 31.2f, y + 2.2f, 27f, 24f);
                bool on = forgeSortDesc == (i == 1);
                ForgeFilterBack(r, on);
                ForgeImage(new Rect(r.center.x + 9.31f - 27.92f, r.center.y - 13.96f, 27.92f, 27.92f), "fireforge-points");
                ForgeTurned(new Rect(r.xMax - 9.03f - 4.73f, r.center.y - 4.73f, 9.46f, 9.46f), i == 0 ? 90f : -90f,
                    () => ForgeImage(new Rect(r.xMax - 9.03f - 4.73f, r.center.y - 4.73f, 9.46f, 9.46f), "options_arrow"));
                if (r.Contains(mouse)) forgeTip = i == 0 ? "Forgefire: lowest first" : "Forgefire: highest first";
                if (ForgeTakesInput && MenuUi.Clicked(r)) { forgeSortDesc = i == 1; forgeScroll = 0f; }
            }
            MenuUi.Fill(new Rect(x + 4f, y + 30.8f - 1f, col.width - 8f, 2f), new Color32(0x56, 0x56, 0x56, 255));
            MenuUi.Text(new Rect(x, y + 37.69f - 12f, col.width, 24.11f), "Character Class", 10f, FilterHeader, TextAnchor.MiddleCenter);

            var all = new Rect(x + 2.15f, y + 41.62f, 60f, 24f);
            ForgeFilterBack(new Rect(all.x, all.y + 2f, all.width, all.height - 4f), forgeClass < 0);
            MenuUi.Text(all, "All", 18f, Color.white, TextAnchor.MiddleCenter);
            if (ForgeTakesInput && MenuUi.Clicked(all)) { forgeClass = -1; forgeScroll = 0f; }
            int n = 0;
            for (int i = 0; i < ForgeClasses.Length; i++)
            {
                ObjectInfo c;
                if (!data.ObjectsById.TryGetValue(ForgeClasses[i], out c)) continue;
                int type = c.Type;
                var r = new Rect(x + 3.8f + (n % 2) * 31.2f, all.yMax + 2f + (n / 2) * 21.4f, 27f, 19.6f);
                n++;
                ForgeFilterBack(r, forgeClass == type);
                ForgeImage(new Rect(r.center.x - 8f, r.center.y - 8f, 16f, 16f), "classIcon_" + ForgeClassIcons[i], null, true);
                if (r.Contains(mouse)) forgeTip = string.IsNullOrEmpty(c.DisplayId) ? c.Id : c.DisplayId;
                if (ForgeTakesInput && MenuUi.Clicked(r)) { forgeClass = forgeClass == type ? -1 : type; forgeScroll = 0f; }
            }
            MenuUi.Fill(new Rect(x + 4f, y + 284.2f - 1f, col.width - 8f, 2f), new Color32(0x56, 0x56, 0x56, 255));
            MenuUi.Text(new Rect(x + 2f, y + 291.8f - 12f, col.width - 4f, 24.11f), "Item Type", 10f, FilterHeader, TextAnchor.MiddleCenter);

            for (int k = 0; k < ForgeKindIcons.Length; k++)
            {
                var r = new Rect(col.center.x - 29.52f + (k % 2) * 30.5f, y + 296.32f + (k / 2) * 26f, 28.5f, 24f);
                ForgeFilterBack(r, forgeKinds[k]);
                ForgeImage(new Rect(r.center.x - 10f, r.center.y - 10f, 20f, 20f), ForgeKindIcons[k], null, true);
                if (r.Contains(mouse)) forgeTip = ForgeKindNames[k];
                if (ForgeTakesInput && MenuUi.Clicked(r)) { forgeKinds[k] = !forgeKinds[k]; forgeScroll = 0f; }
            }
            MenuUi.Fill(new Rect(x + 4f, y + 377.52f - 1f, col.width - 8f, 2f), new Color32(0x56, 0x56, 0x56, 255));

            forgeEquippable = ForgeFilterToggle(new Rect(col.center.x - 10f, y + 394.02f - 10f, 20f, 20f), forgeEquippable, "Equippable only",
                "Only display items equippable by current character.", mouse);
            forgeAvailable = ForgeFilterToggle(new Rect(col.center.x - 10f, y + 449.42f - 10f, 20f, 20f), forgeAvailable, "Available only",
                "Only display items for which you have at least one ingredient or that don't require ingredients. Doesn't count dusts or forgefire.", mouse);
        }

        private static void ForgeFilterBack(Rect r, bool on)
        {
            ForgeSliced(r, "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
            if (on) ForgeSliced(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), "options_field_02");
        }

        private bool ForgeFilterToggle(Rect box, bool on, string label, string tip, Vector2 mouse)
        {
            var hit = new Rect(box.x - 20f, box.y, box.width + 40f, 52f);
            ForgeSliced(box, "toggle_bg", hit.Contains(mouse) ? new Color32(0xC9, 0xC9, 0xC9, 255) : Color.white);
            if (on) ForgeImage(new Rect(box.center.x + 0.9f - 12.9f, box.center.y - 2.9f - 12.9f, 25.8f, 25.8f), "check", new Color32(0xB0, 0xCA, 0x3A, 255));
            MenuUi.Text(new Rect(box.center.x - 29.08f, box.yMax + 2f, 58.16f, 28f), label, 13.28f, Color.white, TextAnchor.UpperCenter, true);
            if (hit.Contains(mouse)) forgeTip = tip;
            if (ForgeTakesInput && MenuUi.Clicked(hit)) { on = !on; forgeScroll = 0f; }
            return on;
        }

        private void DrawForgeList(WorldObject me, ForgeRecipe recipe, Rect head, Rect view, Vector2 mouse, Event e)
        {
            ForgeSliced(head, "pet_collectionsHead");
            var sort = new Rect(head.x + 6f, head.center.y - 14f, head.width - 12f, 28f);
            ForgeSliced(sort, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            MenuUi.Text(new Rect(sort.x + 10f, sort.y, 52f, sort.height), "Forge", 18f, Color.white);
            float tx = sort.x + 57.72f, tw = (sort.width - 57.72f) / ForgeTabs.Length;
            for (int t = 0; t < ForgeTabs.Length; t++)
            {
                var r = new Rect(tx + t * tw, sort.y + 2f, tw, sort.height - 4f);
                string sprite = t == 0 ? "options_field_02_left" : t == ForgeTabs.Length - 1 ? "options_field_02_right" : "options_field_02_center";
                ForgeSliced(r, sprite, new Color32(0x66, 0x66, 0x66, 255));
                if (t == forgeTab) ForgeSliced(new Rect(r.x + 1.5f, r.y + 2f, r.width - 3f, r.height - 4f), "options_field_02");
                MenuUi.Text(r, ForgeTabs[t], 16f, t == forgeTab ? Color.black : Color.white, TextAnchor.MiddleCenter);
                if (ForgeTakesInput && MenuUi.Clicked(r)) { forgeTab = t; forgeScroll = 0f; }
            }

            ForgeSliced(view, "pet_collections_container");
            var stored = new Rect(view.x + 8f, view.y + 10f, view.width - 13.2f, 22.18f);
            ForgeSliced(stored, "attributes_stats_list");
            float qx = stored.x + 5f, qw = (stored.width - 9.46f) / ForgeRules.Materials;
            for (int m = ForgeRules.Materials - 1, k = 0; m >= 0; m--, k++)
            {
                string have = forgeHave[m] + "/" + forgeCaps[m];
                float size = m == 3 ? 22f : 24f, w = MenuUi.TextWidth(have, 16f), left = qx + k * qw + (qw - w - 2f - size) / 2f;
                MenuUi.Text(new Rect(left, stored.y, w + 1f, stored.height), have, 16f, Color.white);
                var icon = new Rect(left + w + 2f, stored.center.y - size / 2f, size, size);
                ForgeImage(icon, MaterialSprites[m]);
                if (new Rect(qx + k * qw, stored.y, qw, stored.height).Contains(mouse))
                    forgeTip = forgeHave[m] + " / " + forgeCaps[m] + " " + ForgeRules.Names[m] + " Material Storage";
            }

            DrawForgeSearch(new Rect(view.x + 8f, view.y + 34.8f, view.width - 13f, 26f), mouse, e);

            var list = ForgeList(me);
            var vp = new Rect(view.x, view.y + 61.64f, view.width - 10f, view.height - 61.64f);
            var bar = new Rect(view.xMax - 5f - 16f, view.y + 81.38f, 16f, view.height - 105.38f);
            float rx = vp.x + 6f, rw = bar.x - 6f - rx;
            bool shown = recipe != null && list.Contains(recipe);
            var outcome = shown ? CraftOutcome(recipe) : null;
            float detailsH = shown ? ForgeDetailsHeight(recipe, outcome, rw + 9.46f) : 0f;
            float total = 4f + list.Count * (ForgeRowH + ForgeRowGap) + (shown ? detailsH - (ForgeRowH - ForgeDetailsTop) : 0f);
            if (ForgeTakesInput && e.type == EventType.ScrollWheel && vp.Contains(mouse)) { forgeScroll += e.delta.y * 20f; e.Use(); }
            forgeScroll = ForgeScrollbar(bar, forgeScroll, total, vp.height, 1, mouse, e);
            if (list.Count == 0)
            {
                string none = forgeSearch.Trim().Length > 0 ? "No Items with \"" + forgeSearch.Trim() + "\" found" : "No recipes here yet: use a blueprint to learn one.";
                MenuUi.Text(new Rect(vp.x + 10f, vp.y + 10f, vp.width - 30f, 40f), none, 16f, MenuUi.Grey, TextAnchor.MiddleCenter, true);
            }
            BeginViewport(vp);
            float y = vp.y + 4f - forgeScroll;
            foreach (var r in list)
            {
                bool sel = r == recipe;
                float h = sel ? ForgeDetailsTop + detailsH : ForgeRowH;
                if (y + h > vp.y && y < vp.yMax)
                {
                    var row = new Rect(rx, y, rw, ForgeRowH);
                    DrawForgeRow(r, row, sel, sel ? outcome : null, vp, mouse, e);
                    if (sel) DrawForgeDetails(r, outcome, new Rect(row.x - 4.73f, row.y + ForgeDetailsTop, row.width + 9.46f, detailsH));
                }
                y += h + ForgeRowGap;
            }
            GUI.EndClip();
            ForgeImage(new Rect(vp.x + 2f, vp.yMax - 16.09f, vp.width - 4f, 16.09f), "scrollView_gradient_bottom");
        }

        private void DrawForgeSearch(Rect s, Vector2 mouse, Event e)
        {
            ForgeSliced(s, "attributes_stats_list");
            ForgeSliced(new Rect(s.x + 3f, s.y + 3f, s.width - 6f, s.height - 6f), "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
            var button = new Rect(s.x + 4.44f + 12f - 11f, s.center.y - 11f, 22f, 22f);
            ForgeImage(new Rect(button.center.x - 11f, button.center.y - 11f, 22f, 22f), "icon_search");
            var text = new Rect(s.x + 37f, s.y, s.width - 65f, s.height);
            bool none = forgeSearch.Length == 0;
            MenuUi.Text(text, none && !forgeSearching ? "Search" : forgeSearching ? WithCaret(forgeSearch) : forgeSearch, 16f,
                none && !forgeSearching ? new Color(1f, 1f, 1f, 0x7E / 255f) : Color.white);
            var cancel = new Rect(s.xMax - 3f - 22f, s.center.y - 10f, 20f, 20f);
            ForgeImage(cancel, "icon_decline");
            if (!ForgeTakesInput) return;
            if (MenuUi.Clicked(cancel)) { forgeSearch = ""; forgeScroll = 0f; StopForgeSearch(); AudioManager.Play("button_click"); }
            else if (MenuUi.Clicked(s)) { forgeSearching = true; KeyboardMouseInput.Typing = true; }
            else if (forgeSearching && e.type == EventType.MouseDown) StopForgeSearch();
        }

        private void DrawForgeRow(ForgeRecipe r, Rect row, bool sel, ForgeOutcome outcome, Rect vp, Vector2 mouse, Event e)
        {
            ForgeSliced(row, "characters_list_inactive");
            if (sel) ForgeSliced(row, "forge_list_selected");
            Icon(MenuUi.Px(new Rect(row.x + 4f, row.center.y - 16f, 32f, 32f)), r.Type, null, -1, false);
            if (forgeNew.Contains(r.Type))
            {
                var badge = new Rect(row.x + 20f - 16.5f, row.y + 30f - 8f, 33f, 16f);
                if (ExaltedSanctum.UI.UiAtlas.Get("chat_Normal") != null) ForgeSliced(badge, "chat_Normal", new Color32(0x00, 0x3D, 0xE8, 255));
                else MenuUi.Fill(badge, new Color32(0x00, 0x3D, 0xE8, 255));
                MenuUi.Text(new Rect(badge.x, badge.y - 1f, badge.width, badge.height), "New!", 14f, Color.white, TextAnchor.MiddleCenter);
            }
            var can = outcome ?? CraftOutcome(r);
            if (sel) MenuUi.Text(new Rect(row.x + 48f, row.center.y - 10.5f, row.width - 172f, 21f), ItemName(r.Type), 20f, can.Ok ? Color.white : ForgeNameOff);
            else
            {
                MenuUi.Text(new Rect(row.x + 48f, row.y + 3.5f, row.width - 107f, 21f), ItemName(r.Type), 20f, can.Ok ? Color.white : ForgeNameOff);
                DrawCostBar(r, row.x + 48f, row.y + 28f, row.xMax - 124f);
            }

            var button = new Rect(row.xMax - 120f, row.center.y - 16f, 104f, 32f);
            var info = new Rect(row.xMax - 58f - 23.5f, row.center.y - 12f, 47f, 24f);
            string cost = r.Forgefire.ToString();
            bool live = ForgeTakesInput && vp.Contains(mouse);
            if (sel)
            {
                bool ok = outcome != null && outcome.Ok;
                ForgeSliced(button, "button_buy", ok ? Color.white : new Color(0.78f, 0.78f, 0.78f, 0.5f));
                if (ok && button.Contains(mouse)) ForgeSliced(button, "button_hover");
                float textBottom = button.yMax - 4f;
                if (ok)
                {
                    float max = Mathf.Max(1f, forgeState != null ? forgeState.ForgefireMax : data.ForgeSettings.ForgefireMax);
                    var battery = new Rect(button.x + 5f, button.center.y + 5f - 3f, button.width - 10f, 6f);
                    MenuUi.Fill(battery, new Color32(0x00, 0x30, 0x59, 255));
                    float blink = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.realtimeSinceStartup * 3f));
                    MenuUi.Fill(new Rect(battery.x, battery.y, battery.width * Mathf.Clamp01(forgeFire / max), battery.height), new Color(0x2D / 255f, 0xEA / 255f, 1f, blink));
                    MenuUi.Fill(new Rect(battery.x, battery.y, battery.width * Mathf.Clamp01((forgeFire - r.Forgefire) / max), battery.height), new Color32(0x00, 0x87, 0xFF, 255));
                    textBottom = battery.y;
                }
                float costLeft = info.x + 36f - MenuUi.TextWidth(cost, 16f), tw = MenuUi.TextWidth("Forge", 16f);
                MenuUi.Text(new Rect(costLeft - 5f - tw, button.y - 1f, tw + 1f, textBottom - button.y + 1f), "Forge", 16f, Color.white);
                MenuUi.Text(new Rect(info.x, button.y - 1f, 36f, textBottom - button.y + 1f), cost, 16f, forgeFire < r.Forgefire ? ReqShort : Color.white, TextAnchor.MiddleRight);
                if (ok && live && MenuUi.Clicked(button)) { AudioManager.Click(); AskForge(true); return; }
            }
            else MenuUi.Text(new Rect(info.x - 20f, info.y, 62f, 24f), cost, 18f, forgeFire < r.Forgefire ? ReqShort : Color.white, TextAnchor.MiddleRight);
            ForgeImage(new Rect(info.x + 54f - 16f, info.center.y - 16f, 32f, 32f), "fireforge-points");
            if (live && row.Contains(mouse) && !(sel && button.Contains(mouse)) && MenuUi.Clicked(row))
            {
                forgeRecipe = sel ? -1 : r.Type;
                if (!sel) SeeForgeRecipes(new[] { r.Type });
                if (!sel && forgeTutorial == 1) forgeTutorial = 2;
            }
        }

        private const int ForgeCostBarLimit = 8;

        private void DrawCostBar(ForgeRecipe r, float x, float cy, float right)
        {
            int shown = 0;
            for (int m = ForgeRules.Materials - 1; m >= 0; m--)
            {
                if (r.Costs[m] <= 0) continue;
                string s = r.Costs[m].ToString();
                float w = MenuUi.TextWidth(s, 16f), size = m == 3 ? 22f : 24f;
                if (x + w + size > right) { MenuUi.Text(new Rect(x, cy - 9f, 14f, 18f), "...", 18f, Color.white); return; }
                MenuUi.Text(new Rect(x, cy - 9f, w + 1f, 18f), s, 16f, ForgeGets(m) >= r.Costs[m] ? ReqEnough : ReqShort);
                ForgeImage(new Rect(x + w, cy - size / 2f, size, size), MaterialSprites[m]);
                x += w + size + 4f;
                shown++;
            }
            foreach (var it in r.Items)
            {
                if (shown >= ForgeCostBarLimit) break;
                string s = it.Value.ToString();
                float w = MenuUi.TextWidth(s, 18f);
                if (x + w + 18f > right) { MenuUi.Text(new Rect(x, cy - 9f, 14f, 18f), "...", 18f, Color.white); return; }
                MenuUi.Text(new Rect(x, cy - 9f, w + 1f, 18f), s, 18f, forgeOfferedTypes.Count(t => t == it.Key) >= it.Value ? ReqEnough : ReqShort);
                Icon(MenuUi.Px(new Rect(x + w, cy - 10f, 20f, 20f)), it.Key, null, -1, false, 12f * MenuUi.K);
                x += w + 24f;
                shown++;
            }
            if (ForgeCostBarMore(r)) MenuUi.Text(new Rect(x, cy - 9f, 14f, 18f), "...", 18f, Color.white);
        }

        private static bool ForgeCostBarMore(ForgeRecipe r) { return r.Labels.Length > 0 || r.Costs.Count(c => c > 0) + r.Items.Length >= ForgeCostBarLimit; }

        private int ForgeDetailsColumns(ForgeRecipe r) { return r.Costs.Count(c => c > 0) + r.Labels.Length + r.Items.Length; }

        private int ForgeDetailsLines(ForgeRecipe r, float width)
        {
            int perLine = Mathf.Max(1, Mathf.FloorToInt((width - 16f) / ForgeDetailsCol));
            return Mathf.Max(1, Mathf.CeilToInt(ForgeDetailsColumns(r) / (float)perLine));
        }

        private float ForgeDetailsHeight(ForgeRecipe r, ForgeOutcome outcome, float width)
        {
            string need = ForgeDescription(r);
            float h = (outcome.Ok ? 10f : 25f) + ForgeDetailsLines(r, width) * ForgeDetailsLine + (forgeMinRarity > 0 ? 20f : 0f)
                - 4f + (need != "" ? MenuUi.TextHeight(need, 14f, width - 80f) : 0f) + 8f;
            return Mathf.Max(ForgeDetailsMin, h);
        }

        private void DrawForgeDetails(ForgeRecipe r, ForgeOutcome outcome, Rect panel)
        {
            ForgeSliced(panel, "forge_details_panel");
            float y = panel.y + 10f;
            if (!outcome.Ok)
            {
                MenuUi.Text(new Rect(panel.x + 8f, panel.y + 5f, panel.width - 16f, 16f), ForgeReason(r, outcome), 14f, ForgeError, TextAnchor.MiddleCenter);
                y = panel.y + 25f;
            }
            var cols = new List<Action<Rect>>();
            for (int m = ForgeRules.Materials - 1; m >= 0; m--)
            {
                if (r.Costs[m] <= 0) continue;
                int mm = m;
                cols.Add(c =>
                {
                    string s = r.Costs[mm].ToString();
                    float w = MenuUi.TextWidth(s, 16f), left = c.center.x - (w + 24f) / 2f;
                    MenuUi.Text(new Rect(left, c.y, w + 1f, 18f), s, 16f, ForgeGets(mm) >= r.Costs[mm] ? ReqEnough : ReqShort);
                    ForgeImage(new Rect(left + w, c.y + 9f - 12f, 24f, 24f), MaterialSprites[mm]);
                    ForgeColumnName(c, ForgeRules.Names[mm]);
                });
            }
            foreach (var l in r.Labels)
            {
                var need = l;
                cols.Add(c =>
                {
                    int have = forgeOfferedTypes.Count(t => need.Matches(LabelsOf(t)));
                    string s = need.Amount.ToString();
                    float w = MenuUi.TextWidth(s, 16f), iw = DrawLabelIcons(need, 0f, 0f, 20f, false);
                    if (iw < 0f) MenuUi.Text(new Rect(c.x, c.y, c.width, 18f), s, 16f, have >= need.Amount ? ReqEnough : ReqShort, TextAnchor.MiddleCenter);
                    else
                    {
                        float left = c.center.x - (w + 4f + iw) / 2f;
                        MenuUi.Text(new Rect(left, c.y, w + 1f, 18f), s, 16f, have >= need.Amount ? ReqEnough : ReqShort);
                        DrawLabelIcons(need, left + w + 4f, c.y + 9f, 20f);
                    }
                    ForgeColumnName(c, string.Join(" or ", need.AnyOf.Select(LabelText).ToArray()));
                });
            }
            foreach (var it in r.Items)
            {
                var need = it;
                cols.Add(c =>
                {
                    int have = forgeOfferedTypes.Count(t => t == need.Key);
                    string s = need.Value.ToString();
                    float w = MenuUi.TextWidth(s, 16f), left = c.center.x - (w + 24f) / 2f;
                    MenuUi.Text(new Rect(left, c.y, w + 1f, 18f), s, 16f, have >= need.Value ? ReqEnough : ReqShort);
                    Icon(MenuUi.Px(new Rect(left + w + 4f, c.y - 1f, 20f, 20f)), need.Key, null, -1, false, 12f * MenuUi.K);
                    ForgeColumnName(c, ItemName(need.Key));
                });
            }
            int perLine = Mathf.Max(1, Mathf.FloorToInt((panel.width - 16f) / ForgeDetailsCol));
            for (int i = 0; i < cols.Count; i++)
            {
                int line = i / perLine, inLine = Mathf.Min(perLine, cols.Count - line * perLine);
                float cx = panel.center.x - inLine * ForgeDetailsCol / 2f + (i % perLine) * ForgeDetailsCol;
                cols[i](new Rect(cx, y + line * ForgeDetailsLine, ForgeDetailsCol, ForgeDetailsLine));
            }
            if (cols.Count == 0) MenuUi.Text(new Rect(panel.x, y, panel.width, 18f), "No materials", 14f, MenuUi.Grey, TextAnchor.MiddleCenter);
            y += ForgeDetailsLines(r, panel.width) * ForgeDetailsLine - 4f;
            EnchantSlotsDef madeSlots;
            if (forgeMinRarity > 0 && data.Enchant.Slots.TryGetValue(r.Type, out madeSlots))
            {
                bool exact = forgeMinRarity >= EnchantRules.MaxSlots || madeSlots.SlotChance[forgeMinRarity] * madeSlots.ForgeSlotMod <= 0f;
                MenuUi.Text(new Rect(panel.x + 20f, y, panel.width - 40f, 18f), "Will produce item of rarity " + EnchantRules.Rarities[forgeMinRarity] + (exact ? "" : " or higher"),
                    14f, RarityColor(forgeMinRarity), TextAnchor.UpperCenter);
                y += 20f;
            }
            string text = ForgeDescription(r);
            if (text != "") MenuUi.Text(new Rect(panel.x + 40f, y, panel.width - 80f, panel.yMax - y), text, 14f, ForgeNeedText, TextAnchor.UpperCenter, true);
            ForgeImage(new Rect(panel.x + 22f - 15.67f, panel.yMax - 22f - 15.67f, 31.33f, 31.33f), "gui_deco");
            ForgeImage(new Rect(panel.xMax - 22f - 15.67f, panel.yMax - 22f - 15.67f, 31.33f, 31.33f), "gui_deco", null, false, true);
        }

        private static void ForgeColumnName(Rect c, string name)
        {
            float size = 16f, room = c.width - 16f;
            while (size > 8f && MenuUi.TextWidth(name, size) > room) size -= 0.5f;
            MenuUi.Text(new Rect(c.x, c.y + 17f, c.width, 16f), name, size, Color.white, TextAnchor.MiddleCenter);
        }
        private float ForgeScrollbar(Rect track, float scroll, float total, float view, int id, Vector2 mouse, Event e)
        {
            float max = Mathf.Max(0f, total - view);
            ForgeSliced(track, "attributes_stats_list_dynamic", new Color32(0x32, 0x32, 0x32, 255));
            var up = new Rect(track.center.x - 8f, track.y - 10f - 8f, 16f, 16f);
            var down = new Rect(track.center.x - 8f, track.yMax + 10f - 8f, 16f, 16f);
            ForgeImage(up, "scroll_up");
            ForgeImage(down, "scroll_down");
            float hh = Mathf.Max(20f, track.height * Mathf.Min(1f, view / Mathf.Max(1f, total)));
            var handle = new Rect(track.x, track.y + (track.height - hh) * (max > 0f ? Mathf.Clamp01(scroll / max) : 0f), track.width, hh);
            ForgeSliced(handle, "attributes_stats_list_dynamic", new Color32(0xB3, 0xB3, 0xB3, 255));
            if (!ForgeTakesInput) return Mathf.Clamp(scroll, 0f, max);
            if (MenuUi.Clicked(up)) scroll -= ForgeRowH;
            else if (MenuUi.Clicked(down)) scroll += ForgeRowH;
            else if (max > 0f && e.type == EventType.MouseDown && e.button == 0 && track.Contains(mouse))
            {
                if (!handle.Contains(mouse)) scroll = (mouse.y - track.y - hh / 2f) / Mathf.Max(1f, track.height - hh) * max;
                forgeDragBar = id; forgeDragFrom = mouse.y; forgeDragScroll = scroll;
                e.Use();
            }
            else if (forgeDragBar == id && e.type == EventType.MouseDrag)
            {
                scroll = forgeDragScroll + (mouse.y - forgeDragFrom) / Mathf.Max(1f, track.height - hh) * max;
                e.Use();
            }
            return Mathf.Clamp(scroll, 0f, max);
        }

        private sealed class DismantleLine { public bool Divider; public int Group = -1; public List<int> Keys; public float Gap, H; }

        private List<DismantleLine> DismantleLines(WorldObject me, ForgeRecipe recipe, int perRow)
        {
            var lines = new List<DismantleLine>();
            Action<List<int>> rows = keys =>
            {
                for (int i = 0; i < keys.Count; i += perRow)
                {
                    var row = keys.Skip(i).Take(perRow).ToList();
                    lines.Add(new DismantleLine { Keys = row, Gap = 3f, H = row.Max(k => DismantleCellH(me, k)) });
                }
            };
            var carried = DismantleSlots(me, recipe);
            lines.Add(new DismantleLine { Divider = true, H = 16f });
            if (!forgeInventoryShut) rows(carried);
            var all = carried.Concat(DismantleVaultKeys(recipe)).ToList();
            for (int g = 0; g < DismantleGroups.Length; g++)
            {
                var keys = all.Where(k => DismantleGroup(ForgeKeyItem(me, k)) == g).ToList();
                if (keys.Count == 0) continue;
                lines.Add(new DismantleLine { Group = g, Gap = 9f, H = 16f });
                rows(keys);
            }
            return lines;
        }

        private int[] DismantleCounts(int item)
        {
            ForgeRecipe r;
            if (!data.Forge.TryGetValue(item, out r)) return new int[0];
            return Enumerable.Range(0, ForgeRules.Materials).Reverse().Where(m => r.Gives[m] > 0).Take(2).ToArray();
        }

        private float DismantleCellH(WorldObject me, int key)
        {
            int n = DismantleCounts(ForgeKeyItem(me, key)).Length;
            return ForgeSlot + (n > 0 ? 4f + n * ForgeCountLine : 0f);
        }

        private void DrawDismantle(WorldObject me, ForgeRecipe recipe, Rect head, Rect view, Rect info, Vector2 mouse, Event e)
        {
            ForgeSliced(head, "pet_collectionsHead");
            MenuUi.Text(new Rect(head.x + 12f, head.y, head.width - 24f, head.height), "Dismantle", 24f, Color.white);
            var infoIcon = new Rect(head.x + 12f + MenuUi.TextWidth("Dismantle", 24f) + 9f, head.center.y - 11f, 22f, 22f);
            ForgeImage(infoIcon, "icon_info");
            if (ForgeTakesInput && infoIcon.Contains(mouse)) forgeTip = DismantleInfo;

            ForgeSliced(view, "pet_collections_container");
            var vp = new Rect(view.x, view.y, view.width - 10f, view.height);
            var bar = new Rect(view.xMax - 5f - 16f, view.y + 24f, 16f, view.height - 48f);
            float gx = vp.x + 5f, gw = bar.x - 4f - gx;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((gw + ForgeCell - ForgeSlot) / ForgeCell));
            var lines = DismantleLines(me, recipe, perRow);
            float total = 5f + lines.Sum(l => l.Gap + l.H) + 6f;
            if (ForgeTakesInput && e.type == EventType.ScrollWheel && vp.Contains(mouse)) { dismantleScroll += e.delta.y * 20f; e.Use(); }
            dismantleScroll = ForgeScrollbar(bar, dismantleScroll, total, vp.height, 2, mouse, e);
            bool live = ForgeTakesInput && vp.Contains(mouse);
            BeginViewport(vp);
            float y = vp.y + 5f - dismantleScroll;
            var divider = new Rect(gx, y, gw, 16f);
            bool any = false;
            foreach (var l in lines)
            {
                y += l.Gap;
                var r = new Rect(gx, y, gw, l.H);
                bool seen = r.yMax >= vp.y && r.y <= vp.yMax;
                if (l.Divider)
                {
                    divider = r;
                    ForgeSliced(r, "divider");
                    MenuUi.Text(new Rect(r.x, r.y - 1f, r.width, r.height), "In Inventory", 14f, Color.white, TextAnchor.MiddleCenter);
                    if (live && MenuUi.Clicked(r)) forgeInventoryShut = !forgeInventoryShut;
                }
                else if (l.Group >= 0)
                {
                    any = true;
                    if (seen)
                    {
                        ForgeSliced(r, DismantleBars[l.Group]);
                        MenuUi.Text(new Rect(r.x, r.y - 1f, r.width, r.height), DismantleGroups[l.Group], 14f, DismantleBarText[l.Group], TextAnchor.MiddleCenter);
                    }
                }
                else if (seen)
                    for (int i = 0; i < l.Keys.Count; i++)
                        DrawDismantleCell(me, l.Keys[i], new Rect(gx + i * ForgeCell, y, ForgeSlot, DismantleCellH(me, l.Keys[i])), live, mouse);
                y += l.H;
            }
            GUI.EndClip();
            var arrow = new Rect(divider.xMax - 14.56f - 14.56f, divider.center.y - 14.56f, 29.11f, 29.11f);
            if (!any)
            {
                var none = new Rect(view.x + 10f, view.center.y - 18f, view.width - 40f, 36f);
                ForgeSliced(none, "options_field_02", new Color32(0x5B, 0x5B, 0x5B, 255));
                MenuUi.Text(none, ForgeRules.NothingToDismantle, 18f, Color.white, TextAnchor.MiddleCenter);
            }
            ForgeImage(new Rect(vp.x + 2f, vp.yMax - 16f, vp.width - 4f, 16f), "scrollView_gradient_bottom");
            DrawDismantleInfo(info, mouse);
        }

        private void DrawDismantleCell(WorldObject me, int key, Rect r, bool live, Vector2 mouse)
        {
            bool picked = forgePicked.Contains(key);
            ForgeSliced(r, picked ? "slot_rarity_selected" : "slot_rarity_1");
            int item = ForgeKeyItem(me, key);
            Icon(MenuUi.Px(new Rect(r.x, r.y, ForgeSlot, ForgeSlot)), item, ForgeKeyData(me, key), -1, false);
            if (key < ForgeVaultKey) ForgeImage(new Rect(r.x + 32f, r.y + 3.5f, 14f, 14f), "icon_inventory");
            ForgeRecipe f;
            if (data.Forge.TryGetValue(item, out f))
            {
                var counts = DismantleCounts(item);
                for (int i = 0; i < counts.Length; i++)
                {
                    float cy = r.y + ForgeSlot + 10.8f + i * 17.1f;
                    string n = f.Gives[counts[i]].ToString();
                    float w = MenuUi.TextWidth(n, 16f);
                    MenuUi.Text(new Rect(r.x + 4f, cy - 9f, w + 1f, 18f), n, 16f, Color.white);
                    ForgeImage(new Rect(r.x + 4f + w + 1f, cy - 10f, 20f, 20f), MaterialSprites[counts[i]]);
                }
            }
            if (live && r.Contains(mouse)) forgeTipKey = key;
            if (live && MenuUi.Clicked(r))
            {
                if (picked) forgePicked.Remove(key); else forgePicked.Add(key);
                AudioManager.Play("inventory_move_item");
                if (!picked && forgeTutorial == 2) forgeTutorial = 3;
            }
        }

        private void DrawDismantleInfo(Rect info, Vector2 mouse)
        {
            ForgeSliced(info, "slot_off", new Color(1f, 1f, 1f, 0.8f));
            ForgeSliced(new Rect(info.x, info.y + 24f, 24f, 24f), "popup_deco", Color.black, true);
            ForgeSliced(new Rect(info.xMax - 24f, info.y + 24f, 24f, 24f), "popup_deco", Color.black);
            ForgeSliced(new Rect(info.x, info.yMax - 24f, 24f, 24f), "popup_deco", Color.black, true);
            ForgeSliced(new Rect(info.xMax - 24f, info.yMax - 24f, 24f, 24f), "popup_deco", Color.black);
            if (forgeOffers.Length == 0)
            {
                MenuUi.Text(info, "Select items to dismantle", 16f, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            var gives = new Rect(info.x + 32f, info.y + 18f, info.width - 64f, 30f);
            ForgeSliced(gives, "campaign_progress_back");
            float gw = gives.width / ForgeRules.Materials;
            for (int m = ForgeRules.Materials - 1, k = 0; m >= 0; m--, k++)
            {
                int add = forgeOffered.Where(f => f != null).Sum(f => f.Gives[m]);
                var cell = new Rect(gives.x + k * gw, gives.y, gw, gives.height);
                MenuUi.Text(new Rect(cell.x, cell.y, cell.width / 2f, cell.height), "+" + add, 18f, Color.white, TextAnchor.MiddleRight);
                ForgeImage(new Rect(cell.center.x + 11.24f - 12f, cell.center.y - 12f, 24f, 24f), MaterialSprites[m]);
            }
            var dismantle = ForgeRules.Dismantle(forgeOffered, forgeHave, forgeCaps, forgeFire, data.ForgeSettings.DismantleFirePercent);
            bool ok = dismantle.Ok;
            var proceed = new Rect(info.center.x - 87.5f, info.y + 60.4f, 175f, 29f);
            ForgeSliced(proceed, "button_red", ok ? Color.white : new Color(0.78f, 0.78f, 0.78f, 0.5f));
            if (ok && proceed.Contains(mouse)) ForgeSliced(proceed, "button_hover");
            float tw = MenuUi.TextWidth("Dismantle", 18f), tcx = proceed.center.x - 16f;
            MenuUi.Text(new Rect(tcx - tw / 2f, proceed.y - 2f, tw + 2f, proceed.height), "Dismantle", 18f, Color.white);
            ForgeImage(new Rect(tcx - tw / 2f - 10f - 7f, proceed.center.y - 1f - 7f, 14f, 14f), "symbols_0");
            string c = dismantle.Forgefire.ToString();
            float cw = MenuUi.TextWidth(c, 18f), ccx = proceed.xMax - 50f;
            MenuUi.Text(new Rect(ccx - cw / 2f, proceed.y - 2f, cw + 1f, proceed.height), c, 18f, Color.white);
            ForgeImage(new Rect(ccx + cw / 2f - 8f, proceed.center.y - 16f, 32f, 32f), "fireforge-points");
            if (ok && ForgeTakesInput && MenuUi.Clicked(proceed)) { AudioManager.Click(); AskForge(false); }
            if (forgeRecipe < 0 && forgeOffered.Any(f => f != null && f.Gives.Sum() == 0 && f.DismantleForgefire == 0))
                MenuUi.Text(new Rect(info.center.x - 267f, info.yMax + 2f, 534f, 20f), "Some selected items will be ignored", 16f, Color.white, TextAnchor.MiddleCenter);
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
