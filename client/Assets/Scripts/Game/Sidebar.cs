using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const float Width = 200f, Height = 600f;
        private readonly SheetLibrary sheets;
        private readonly GameData data;
        private readonly WorldView world;
        private readonly Minimap minimap;
        private Font boldFont;
        private GUIStyle panelText;

        private readonly ICombatHost host;
        private const int BagFirst = 12, PackFirst = 20, PackMax = 16;
        private readonly Rect[] slotRects = new Rect[VaultFirst + VaultMax];
        private int dragSlot = -1, dragItem;
        private int dragQuick = -1;
        public System.Action OpenMenu;
        public CombatSystem Combat;
        private float abilityUntil, abilityLength = 0.5f;
        private WorldObject interactive;
        private int hoverItem = -1;

        public Sidebar(SheetLibrary sheets, GameData data, WorldView world, Minimap minimap, ICombatHost host)
        {
            this.sheets = sheets; this.data = data; this.world = world; this.minimap = minimap; this.host = host;
            minimap.TeleportTo = o => host.Send(new TeleportPacket { ObjectId = o.Id });
            minimap.DrawPortrait = Portrait;
            minimap.OpenPlayerMenu = OpenPlayerMenu;
        }

        private Vector2 Clear(Vector2 from, Vector2 delta)
        {
            float len = delta.magnitude;
            if (len < 0.0001f) return Vector2.zero;
            var dir = delta / len;
            for (float t = 0.5f; t < len + 0.5f; t += 0.5f)
            {
                var p = from + dir * Mathf.Min(t, len);
                if (!world.IsWalkable(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)))
                    return dir * Mathf.Max(0f, t - 0.75f);
            }
            return delta;
        }

        private readonly OwnMp ownMp = new OwnMp();
        private WorldObject ownMpOf;

        private void OwnMpFor(WorldObject me)
        {
            if (ownMpOf == me) return;
            ownMp.Reset(); ownMpOf = me;
        }

        public void OnMyStats(WorldObject me, ObjectStats s)
        {
            if (s.Stats == null) return;
            foreach (var v in s.Stats)
            {
                if (v.IsText || v.Type != StatsType.MP) continue;
                OwnMpFor(me);
                me.Stats[StatsType.MP] = ownMp.OnServer(v.Int, Time.time);
                return;
            }
        }

        public void UpdateOwnMp()
        {
            var me = host.Me;
            if (me == null || ownMpOf != me) return;
            int mp = ownMp.Expire(Time.time);
            if (mp >= 0) me.Stats[StatsType.MP] = mp;
        }

        private void NoteUsed(ObjectInfo used, int slot = -1, int type = 0)
        {
            if (used != null && slot == 1 && !string.IsNullOrEmpty(used.UseSound)) AudioManager.Play(used.UseSound);
            else if (used != null && slot != 1) AudioManager.Play("use_potion");
            if (used != null && used.Consumable)
            {
                if (slot >= 0) AwaitUse(slot, type, used);
                else ShowConsumed(used);
            }
        }

        private const float MaxAimRange = 12.499f;
        private static readonly HashSet<string> CastRangeKinds = new HashSet<string>
        {
            "DamageNova", "BulletNova", "BulletCreate", "PoisonGrenade", "VampireBlast", "Trap", "StasisBlast", "EffectBlast",
            "ObjectToss", "Lightning", "RaiseDead"
        };

        private Vector2 CastAim(ObjectInfo ability, Vector2 at)
        {
            return ability.Activates.Exists(a => CastRangeKinds.Contains(a.Kind)) ? PullBack(host.MyPosition, at, MaxAimRange) : at;
        }

        private static Vector2 PullBack(Vector2 from, Vector2 at, float range)
        {
            var d = at - from;
            return d.sqrMagnitude <= range * range ? at : from + d.normalized * range;
        }

        private bool CanTeleportTo(ObjectInfo ability, ref Vector2 at)
        {
            var tp = ability.Activates.Find(a => a.Kind == "Teleport");
            if (tp == null) return true;
            if (Input.mousePosition.x >= UnityEngine.Screen.width - Sidebar.PixelWidth) return false;
            float range = tp.Number("maxDistance");
            if (range <= 0) range = float.MaxValue;
            var me = host.MyPosition;
            for (int k = 0; k <= 3; k++)
            {
                var spot = PullBack(me, at, range - k);
                if (world.IsWalkable(spot.x, spot.y)) { at = spot; return true; }
            }
            return false;
        }

        public static float Scale { get { return UnityEngine.Screen.height / Height; } }

        public static bool Inert;

        public static Vector2 LocalMouse
        {
            get
            {
                if (Inert) return new Vector2(-10000f, -10000f);
                float s = Scale;
                return new Vector2((Input.mousePosition.x - (UnityEngine.Screen.width - Width * s)) / s, (UnityEngine.Screen.height - Input.mousePosition.y) / s);
            }
        }

        private static readonly Color[] StarTiers =
        {
            new Color32(138, 152, 222, 255), new Color32(49, 77, 219, 255), new Color32(193, 39, 45, 255),
            new Color32(247, 147, 30, 255), new Color32(255, 255, 0, 255), Color.white
        };

        private static GameData classesOf;
        private static int classCount;
        internal static Color StarColor(int stars, GameData data)
        {
            if (!ReferenceEquals(data, classesOf)) { classesOf = data; classCount = data.PlayableClasses().Count; }
            return StarColor(stars, classCount);
        }
        internal static Color StarColor(int stars, int classes) { return StarTiers[StarRank.Tier(stars, classes)]; }
        public static float PixelWidth { get { return Width * Scale; } }

        private static readonly Color SlotColor = new Color32(0x30, 0x30, 0x30, 255);

        private readonly Dictionary<int, string> usableClassCache = new Dictionary<int, string>();

        private string UsableClasses(int slotType)
        {
            string s;
            if (usableClassCache.TryGetValue(slotType, out s)) return s;
            var names = new List<string>();
            foreach (var o in data.Objects.Values)
            {
                if (!o.IsPlayer || o.Type < 0x300 || o.Type >= 0x400 || o.SlotTypes.Length < 4) continue;
                for (int i = 0; i < 4; i++) if (o.SlotTypes[i] == slotType) { names.Add(o.Id); break; }
            }
            names.Sort();
            s = string.Join(", ", names.ToArray());
            usableClassCache[slotType] = s;
            return s;
        }

        private static readonly Color UnusableTint = new Color(0.75f, 0.1f, 0.1f, 0.45f);

        private bool Unusable(int itemType)
        {
            ObjectInfo info;
            var me = host.Me;
            if (itemType <= 0 || itemType == 0xffff || me == null || me.Info == null || me.Info.SlotTypes.Length < 4) return false;
            if (!data.Objects.TryGetValue(itemType, out info) || info.Consumable || info.SlotType <= 0 || info.SlotType == 10) return false;
            for (int s = 0; s < 4; s++) if (me.Info.SlotTypes[s] == info.SlotType) return false;
            return true;
        }

        private static void DrawSlot(Rect r) { HudArt.Draw(r, "gui_inventory"); }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c; GuiBatch.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static int Stat(WorldObject o, StatsType t)
        {
            int v;
            return o.Stats.TryGetValue(t, out v) ? v : 0;
        }

        private static string BarText(int value, int max, int bonus)
        {
            if (Options.Bool("barPercent", false)) return Mathf.RoundToInt(100f * value / max) + "% (" + value + ")";
            return value + "/" + max + (bonus != 0 ? " (" + (bonus > 0 ? "+" : "") + bonus + ")" : "");
        }

        public static int PaintedFrame = -10;

        private static void DrawTheme()
        {
            Fill(new Rect(0, 0, Width, Height), PanelColor);
            var decor = new Color(1f, 1f, 1f, 0.5f);
            ExaltImage(new Rect(19f - 16f, Height - 20f - 16f, 32f, 32f), "gui_deco", decor, false);
            ExaltImage(new Rect(Width - 19f - 16f, Height - 20f - 16f, 32f, 32f), "gui_deco", decor, true);
            if (Event.current.type == EventType.Repaint) PaintedFrame = Time.frameCount;
        }

        public float AbilitySwitchTime()
        {
            ObjectInfo ab;
            if (!data.Objects.TryGetValue(ItemAt(1), out ab) || ab.AbilitySwitchTimes.Length < 2) return -1f;
            return ab.AbilitySwitchTimes.Max();
        }

        private int AbilityCost(ObjectInfo ability)
        {
            float cost = ability.MpCost;
            for (int i = 0; i < 4; i++)
            {
                ObjectInfo worn;
                if (data.Objects.TryGetValue(ItemAt(i), out worn)) cost *= worn.AbilityDiscount;
            }
            return Mathf.FloorToInt(cost + 1e-3f);
        }

        internal const float ShinyBadgeSize = 6.7f / 48f, ShinyBadgeInset = 6.2f / 48f;

        private readonly float[] equipShine = { -1f, -1f, -1f, -1f };
        private readonly int[] equipShown = { -1, -1, -1, -1 };

        private void NoteEquipped(int slot, int item)
        {
            if (item == equipShown[slot]) return;
            ObjectInfo info;
            if (equipShown[slot] >= 0 && item > 0 && item != 0xffff && data.Objects.TryGetValue(item, out info) && info.IsShiny) equipShine[slot] = Time.time;
            equipShown[slot] = item;
        }

        private static string CurrencyName(int c) { return c == 1 ? "Fame" : c == 2 ? "Guild Fame" : "Gold"; }

        public bool CloseWindows()
        {
            if (trading != null) { CancelTrade(); return true; }
            if (CloseMarketStep()) return true;
            if (vaultSearching) { vaultSearching = false; vaultSearch = ""; return true; }
            if (upgradeOpen) { upgradeOpen = false; return true; }
            if (forgeUpgradeOpen) { forgeUpgradeOpen = false; return true; }
            if (potionUpgradeOpen) { potionUpgradeOpen = false; return true; }
            if (recycleSlot >= 0) { recycleSlot = -1; return true; }
            if (refineSlot >= 0) { CloseKeyRefine(); return true; }
            if (ritualOpen) { ritualOpen = false; return true; }
            if (forgeOpen) { forgeOpen = false; return true; }
            if (enchantOpen) { enchantOpen = false; return true; }
            if (membersOpen) { membersOpen = boardEditing = false; return true; }
            bool was = attrWindow || exaltWindow || petOverview || missionsWindow; attrWindow = exaltWindow = petOverview = missionsWindow = false; return was;
        }

        private void CloseWindowOnOutsideClick(Vector2 mouse, Event e)
        {
            bool open = attrWindow || exaltWindow || petOverview || missionsWindow;
            KeyboardMouseInput.WindowOpen = open;
            if (!open || e.type != EventType.MouseDown || e.button != 0) return;
            if ((attrWindow || exaltWindow) && mouse.x < 0 && mouse.x > AttrWindow.x) return;
            if (petOverview && PetOverviewRect.Contains(mouse)) return;
            if (missionsWindow && MissionsWindow.Contains(mouse)) return;
            for (int i = 0; i < 4; i++) if (new Rect(NavX[i], NavY, 22f, 22f).Contains(mouse)) return;
            attrWindow = exaltWindow = petOverview = missionsWindow = false;
        }

        public void ToggleAttributes() { attrWindow = !attrWindow; if (attrWindow) exaltWindow = petOverview = false; }

        private bool attrWindow;
        private int attrTab;
        public System.Func<int> CharacterId;
        public System.Func<List<int>> OwnedSkins;
        private CharStatsInfo attrStats;
        private float attrFetchedAt = -100f, attrScroll;
        private bool attrFetching;
        private static readonly Rect AttrBox = new Rect(-222f, 212f, 210f, 180f);
        private static readonly Rect AttrWindow = new Rect(-244f, 2f, 240f, 596f);

        private void DrawTip(string label, Vector2 mouse, GUIStyle text)
        {
            var style = new GUIStyle(text) { fontSize = 11, alignment = TextAnchor.MiddleLeft };
            float w = TmpGui.CalcSize(style, label).x + 16f, h = 22f;
            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 2f;
            var box = new Rect(Mathf.Max(minX, mouse.x - w - 8f), Mathf.Clamp(mouse.y - 8f, 2f, Height - h - 2f), w, h);
            Fill(new Rect(box.x - 1, box.y - 1, box.width + 2, box.height + 2), new Color(0.55f, 0.55f, 0.55f));
            Fill(box, new Color(0.1f, 0.1f, 0.1f, 0.97f));
            PlainLabel(new Rect(box.x + 8, box.y, box.width - 8, box.height), label, style, Color.white);
        }

        public void Draw(WorldObject me, Vector2 myPos)
        {
            if (me == null) return;
            if (!Inert && PopupOverMouse()) { DrawUnderPopup(me, myPos); return; }
            DrawPanel(me, myPos);
        }

        private void DrawPanel(WorldObject me, Vector2 myPos)
        {
            PartyTick();
            if (boldFont == null) boldFont = UiText.GetFont(UiText.ChronoFont);
            var oldMatrix = GUI.matrix;
            float s = Scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(UnityEngine.Screen.width - Width * s, 0f, 0f), Quaternion.identity, new Vector3(s, s, 1f));

            if (panelText == null || panelText.font != boldFont)
                panelText = new GUIStyle(GUI.skin.label) { font = boldFont, fontSize = 12, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), alignment = TextAnchor.MiddleLeft };
            var text = panelText;
            var input = Event.current;
            if (ModalOpen && (input.isMouse || input.isKey)) { DrawModal(me, text, LocalMouse, input); GUI.matrix = oldMatrix; return; }

            DrawTheme();
            FrameLog.Site("sidebar:theme");

            minimap.WheelBlocked = MinimapWheelTaken;
            minimap.Draw(me, myPos, new Rect(0, 0, Width, Width));
            FrameLog.Site("sidebar:minimap");

            if (trading != null)
            {
                for (int i = 0; i < slotRects.Length; i++) slotRects[i] = new Rect(-1000, -1000, 0, 0);
                dragSlot = dragQuick = dragBag = -1; KeyboardMouseInput.Dragging = false;
                DrawTrade(text, LocalMouse, input);
                if (ModalOpen) DrawModal(me, text, LocalMouse, input);
                GUI.matrix = oldMatrix;
                return;
            }

            var mouse = LocalMouse;
            var e = Event.current;
            string hoverIcon = DrawNavigation(me, mouse, e);
            FrameLog.Site("sidebar:navigation");
            DrawBars(me, text);
            FrameLog.Site("sidebar:bars");
            DrawEquipment(me, text);
            FrameLog.Site("sidebar:equipment");
            DrawInventory(me, mouse);
            FrameLog.Site("sidebar:inventory");
            DrawQuickSlots(me, mouse);
            FrameLog.Site("sidebar:quickslots");
            float y = ListY;
            for (int i = BagFirst; i < PackFirst; i++) slotRects[i] = new Rect(-1000, -1000, 0, 0);
            interactive = FindInteractive(me, myPos);
            FrameLog.Site("sidebar:findinteractive");
            TrackInfoObjectPopup();
            WorldObject hovered = null;
            hoverItem = -1;
            if (DrawInvite(y, text, mouse, e)) { }
            else if (interactive != null && VaultDropShown) DrawVaultDrop();
            else if (interactive != null)
            {
                ArmPanelKey();
                DrawInteractivePanel(me, myPos, y, text, mouse, e);
                panelKeyArmed = false;
            }
            else hovered = DrawPlayerList(me, y, text, mouse, e);
            FrameLog.Site("sidebar:list");
            minimap.AllowTeleport = AllowTeleport;
            minimap.DrawHoverList(text, e);
            FrameLog.Site("sidebar:hoverlist");
            DrawPartyFinder(me, text, mouse, e);
            DrawSocialPanel(me, text, mouse, e);
            DrawPlayerMenu(text, mouse, e);
            FrameLog.Site("sidebar:menus");

            DrawWindows(me, myPos, text, mouse, e);
            FrameLog.Site("sidebar:windows");

            if (dragSlot < 0 && dragQuick < 0) DrawHoverTip(me, text, mouse, hoverIcon, hovered);

            if (dragSlot >= 0 || dragQuick >= 0 || dragBag >= 0) Icon(new Rect(mouse.x - 24, mouse.y - 24, 48, 48), dragItem, dragSlot >= 0 ? DataAt(dragSlot) : null, -1, dragSlot >= 0 && dragSlot < 4);

            FrameLog.Site("sidebar:tooltips");
            DrawTutorialPrompts(me, myPos);
            if (ModalOpen) DrawModal(me, text, mouse, e);
            GUI.matrix = oldMatrix;
        }

        private void DrawHoverTip(WorldObject me, GUIStyle text, Vector2 mouse, string hoverIcon, WorldObject hovered)
        {
            int over = SlotAt(mouse);
            bool emptyOver = over >= 0 && (ItemAt(over) <= 0 || ItemAt(over) == 0xffff);
            if (over >= 0 && !emptyOver) { tipInBag = IsBag(over); DrawItemTooltip(ItemAt(over), DataAt(over), mouse, text, over < 4); tipInBag = false; }
            else if (quickHover >= 0) DrawItemTooltip(QuickType(me, quickHover), null, mouse, text);
            else if (hoverItem > 0) DrawItemTooltip(hoverItem, null, mouse, text);
            else if (emptyOver && IsVault(over)) DrawVaultTip("Empty item Slot", mouse);
            else if (emptyOver && !IsBag(over)) DrawTip(EquipmentSlots.EmptyLabel(EquipmentSlots.Kind(me.Info, over < BagFirst ? over : 4)), mouse, text);
            else if (tabHover >= 0) DrawTip(TabNames[tabHover], mouse, text);
            else if (hoverIcon == "stats" && !attrWindow) DrawAttributesBox(me, text);
            else if (hoverIcon == "exaltation" && !exaltWindow) DrawExaltBox(me);
            else if (hoverIcon == "pet" && !petOverview) DrawPetBox(me, text);
            else if (hoverIcon == "missions" && !missionsWindow) DrawMissionsBox();
            else if (hoverIcon == "combat") DrawCombatBox(me);
            else if (hoverIcon == "boost") DrawBoostBox(me, mouse);
            else if (PetPortraitHovered(mouse)) DrawPetHoverCard(interactive, mouse);
            else if (hovered != null && menuFor == null) DrawPlayerTooltip(hovered, mouse, text);
        }

        private void DrawWindows(WorldObject me, Vector2 myPos, GUIStyle text, Vector2 mouse, Event e)
        {
            if (VaultOpen) DrawVaultWindow(mouse, e, text);
            else { upgradeOpen = vaultSearching = false; vaultSearch = ""; for (int n = 0; n < VaultMax; n++) slotRects[VaultFirst + n] = new Rect(-1000, -1000, 0, 0); }
            if (PotionOpen) DrawPotionWindow(me, myPos, mouse, e, text);
            else potionUpgradeOpen = false;
            if (attrWindow && !VaultOpen) DrawAttrWindow(me, mouse, e, text);
            if (exaltWindow && !VaultOpen) DrawExaltWindow(me, mouse, e, text);
            if (petOverview && !VaultOpen) DrawPetOverview(me, mouse, e);
            if (marketOpen) DrawMarketWindow(me, mouse, e);
            DrawMissionsWindow(mouse, e);
            HandleDrag(me, myPos, e, mouse);
            if (VaultOpen && VaultWindow.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            if (PotionOpen && PotionWindow.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            DrawGiftChest(me, myPos, mouse, e, text);
            DrawForgeChest(me, myPos, mouse, e, text);
            if ((attrWindow || exaltWindow) && mouse.x < 0 && mouse.x > AttrWindow.x) KeyboardMouseInput.Dragging = true;
            if (petOverview && PetOverviewRect.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            if (menuBox.Contains(mouse) || ModalOpen) KeyboardMouseInput.Dragging = true;
            CloseWindowOnOutsideClick(mouse, e);
        }
    }

    internal sealed class OwnMp
    {
        private readonly List<KeyValuePair<float, int>> spent = new List<KeyValuePair<float, int>>();
        private int server = -1;
        internal const float Wait = 1f;

        private int Pending { get { int n = 0; foreach (var s in spent) n += s.Value; return n; } }

        public int Spend(int shown, int cost, float now)
        {
            if (server < 0 || spent.Count == 0) server = shown;
            spent.Add(new KeyValuePair<float, int>(now, cost));
            return Mathf.Max(0, server - Pending);
        }

        public int OnServer(int mp, float now)
        {
            if (server >= 0)
                for (int fall = server - mp; fall > 0 && spent.Count > 0; ) { fall -= spent[0].Value; spent.RemoveAt(0); }
            server = mp;
            DropOld(now);
            return Mathf.Max(0, mp - Pending);
        }

        public int Expire(float now)
        {
            if (server < 0 || DropOld(now) == 0) return -1;
            return Mathf.Max(0, server - Pending);
        }

        private int DropOld(float now)
        {
            int kept = 0;
            for (int i = 0; i < spent.Count; i++) if (now - spent[i].Key < Wait) spent[kept++] = spent[i];
            int dropped = spent.Count - kept;
            if (dropped > 0) spent.RemoveRange(kept, dropped);
            return dropped;
        }

        public void Reset() { spent.Clear(); server = -1; }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
