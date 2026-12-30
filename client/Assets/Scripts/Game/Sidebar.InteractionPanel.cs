using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float PanelTop = 5f, PanelTitleH = 35.48f, PanelBottom = 10f, PanelButtonH = 32f;

        private static int interactKeyFrame = -10;
        private static bool panelKeyArmed;
        private void ArmPanelKey()
        {
            panelKeyArmed = Time.frameCount - interactKeyFrame <= 1 && !PanelKeyCovered;
            if (!panelKeyArmed) interactKeyFrame = -10;
        }

        private bool PanelKeyCovered
        {
            get
            {
                return FullScreenOpen || CentredPopupOpen || ModalOpen || VaultOpen || GiftOpen || ForgeChestOpen || PotionOpen || MarketOpen || PartyFinderOpen
                    || attrWindow || exaltWindow || petOverview || upgradeOpen || forgeUpgradeOpen || potionUpgradeOpen || trading != null;
            }
        }

        private static bool TakePanelKey()
        {
            if (!panelKeyArmed) return false;
            panelKeyArmed = false;
            interactKeyFrame = -10;
            return true;
        }

        private int InteractionPanel(string title, string info, Color infoColor, Vector2 mouse, Event e, params string[] buttons)
        {
            return InteractionPanel(title, info, infoColor, mouse, e, buttons, null);
        }

        private int InteractionPanel(string title, string info, Color infoColor, Vector2 mouse, Event e, string[] buttons, bool[] closed)
        {
            const float infoW = 184f;
            float infoSize = 20f, infoH = 0f;
            if (!string.IsNullOrEmpty(info))
            {
                float room = 100f - PanelTop - PanelTitleH - PanelBottom - (buttons.Length > 0 ? PanelButtonH : 0f);
                while ((infoH = HudArt.Height(info, infoSize, infoW)) > Mathf.Max(room, 24f) + 24f && infoSize > 12f) infoSize -= 1f;
            }
            float height = Mathf.Max(100f, PanelTop + PanelTitleH + infoH + (buttons.Length > 0 ? PanelButtonH : 0f) + PanelBottom);
            float top = Height - height;
            panelTop = top;
            HudArt.Text(new Rect(4f, top + PanelTop, Width - 8f, PanelTitleH), title, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            if (infoH > 0f)
                HudArt.Text(new Rect((Width - infoW) / 2f, top + PanelTop + PanelTitleH, infoW, infoH), info, infoSize, infoColor, TextAnchor.UpperCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            int clicked = -1;
            if (buttons.Length == 0) return clicked;
            float w = (168f - 8f * (buttons.Length - 1)) / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
            {
                var r = new Rect(16f + i * (w + 8f), Height - PanelBottom - PanelButtonH, w, PanelButtonH);
                if (closed != null && closed[i])
                {
                    DeathUi.Sliced(r, "button_secondary", new Color(0.45f, 0.45f, 0.45f, 1f));
                    ButtonLabel(r, buttons[i], new Color(0.6f, 0.6f, 0.6f), SnugLabel);
                    if (e.type == EventType.MouseDown && r.Contains(mouse)) e.Use();
                }
                else if (InteractionButton(r, buttons[i], mouse, e, closed == null ? 0f : SnugLabel)) clicked = i;
            }
            return clicked;
        }

        private static void PlainLabel(Rect r, string s, GUIStyle st, Color c)
        {
            HudArt.Text(r, s, st.fontSize > 0 ? st.fontSize : 14f, c, st.alignment, HudArt.Look.Plain, 0f, st.fontStyle, st.wordWrap);
        }

        private bool InteractionButton(Rect r, string label, Vector2 mouse, Event e, float spare = 0f)
        {
            bool over = r.Contains(mouse);
            DeathUi.Sliced(r, over ? "button_hover" : "button_secondary", Color.white);
            ButtonLabel(r, label, over ? new Color(0.12f, 0.12f, 0.12f) : Color.white, spare);
            if (TakePanelKey() || (e.type == EventType.MouseDown && e.button == 0 && over)) { if (e.type == EventType.MouseDown) e.Use(); AudioManager.Click(); return true; }
            return false;
        }

        private const float SnugLabel = 8f;

        private static void ButtonLabel(Rect r, string label, Color c, float spare)
        {
            float size = 18f;
            bool wrap = HudArt.Width(label, size) > r.width - 6f && label.IndexOf(' ') > 0;
            if (wrap) while (size > 12f && HudArt.Height(label, size, r.width - 6f) > r.height - spare) size -= 1f;
            HudArt.Text(new Rect(r.x + 3f, r.y, r.width - 6f, r.height - 2f), label, size, c, TextAnchor.MiddleCenter, HudArt.Look.Plain, wrap ? 0f : 12f, FontStyle.Normal, wrap);
        }

        public string AreaName = "";
        public bool AllowTeleport;
        public System.Action<string> PrefillChat;
        private WorldObject menuFor;
        private Vector2 menuAt;

        private const float InteractDistance = 1f;

        private static bool IsInteractive(ObjectInfo i)
        {
            if (i == null) return false;
            if (i.InteractiveKnown == 0) i.InteractiveKnown = (sbyte)(InteractiveKind(i) ? 1 : -1);
            return i.InteractiveKnown > 0;
        }

        private static bool InteractiveKind(ObjectInfo i)
        {
            return (i.Class == "Portal" || i.Class == "GuildHallPortal" || i.Class == "Container" || i.Class == "Merchant" || i.Class == "GuildMerchant" || i.Class == "VaultContainer" || i.Class == "PremiumVaultContainer" || i.Class == "VaultGiftContainer" || i.Class == "TemporaryGiftContainer" || i.Class == "VaultForgeContainer"
                || i.Class == "GuildRegister" || i.Class == "GuildBoard" || i.Class == "GuildChronicle" || i.Class == "NameChanger" || i.Class == "MarketplaceGround" || i.Class == "BloodRitualSwitcher" || i.Class == "SeasonalitySwitcher"
                || i.Class == "InteractiveInfoObject" || i.Id == ForgeObject || i.Id == EnchanterObject || i.Class == "Pet" || i.Class == "YardUpgrader" || i.Class == "ReskinVendor" || i.Class == "PetUpgrader" || i.Class == "QuestRewards" || i.Class == "DailyLoginRewards" || i.Class == "InformationBoard" || i.Class == "MysteryBoxGround");
        }

        private WorldObject FindInteractive(WorldObject me, Vector2 myPos)
        {
            WorldObject best = null; float bestD = float.MaxValue;
            foreach (var o in world.Objects)
            {
                if (o == me || !IsInteractive(o.Info)) continue;
                if (IsPet(o) && AreaName != "Pet Yard") continue;
                var d = Vector2.Distance(o.Position, myPos);
                if (IsPet(o) && Stat(o, StatsType.PetOwner) == me.Id) d += 0.15f;
                if (d < InteractReach(o.Info) && d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        public bool CanInteract { get { return interactive != null && interactive.Info != null; } }

        public void Interact()
        {
            var o = interactive;
            if (o == null || o.Info == null) return;
            if (HasDevicePanel(o)) interactKeyFrame = Time.frameCount;
            else if (o.Info.IsPortal || o.Info.Class == "GuildHallPortal")
            {
                if (!PortalUsable(o) || (o.Info.Class == "GuildHallPortal" && string.IsNullOrEmpty(host.Me.Guild))) return;
                host.Send(new UsePortalPacket { ObjectId = o.Id });
            }
            else if (o.Info.Class == "Merchant" || o.Info.Class == "GuildMerchant") { if (MeetsRank(o)) host.Send(new BuyPacket { ObjectId = o.Id }); }
            else if (o.Info.Class == "MarketplaceGround") OpenMarket();
            else if (o.Info.Class == "InformationBoard" && OpenNews != null) OpenNews();
            else if (o.Info.Class == "MysteryBoxGround") OpenShop("Deals");
            else if (o.Info.Class == "InteractiveInfoObject") OpenInfoObjectPopup(o);
            else interactKeyFrame = Time.frameCount;
        }

        private bool MeetsRank(WorldObject o) { return IsStaff || Stat(host.Me, StatsType.Stars) >= Stat(o, StatsType.SellableRankRequirement); }

        public static string RealmPortalTime(WorldObject o)
        {
            int opened;
            if (o.Info == null || !o.Info.NexusPortal || !o.Stats.TryGetValue(StatsType.PortalOpenedAt, out opened) || opened <= 0) return null;
            var open = System.TimeSpan.FromSeconds(System.Math.Max(0L, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - opened));
            return open.Hours.ToString("00") + ":" + open.Minutes.ToString("00");
        }

        private static bool PortalUsable(WorldObject o)
        {
            int usable;
            return !o.Info.Locked && (!o.Stats.TryGetValue(StatsType.PortalUsable, out usable) || usable != 0);
        }

        private bool Button(Rect r, string label, GUIStyle text, Vector2 mouse, Event e, bool white = false)
        {
            bool over = r.Contains(mouse);
            if (white)
            {
                DeathUi.Sliced(r, over ? "button_hover" : "button_secondary", Color.white);
                HudArt.Text(new Rect(r.x, r.y, r.width, r.height - 2f), label, 18f, over ? new Color(0.12f, 0.12f, 0.12f) : Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                if (e.type == EventType.MouseDown && e.button == 0 && over) { e.Use(); AudioManager.Click(); return true; }
                return false;
            }
            Fill(r, over ? new Color(0.55f, 0.55f, 0.55f) : new Color(0.42f, 0.42f, 0.42f));
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), over ? new Color(0.3f, 0.3f, 0.3f) : new Color(0.2f, 0.2f, 0.2f));
            PlainLabel(r, label, new GUIStyle(text) { fontSize = 16, alignment = TextAnchor.MiddleCenter }, Color.white);
            if (e.type == EventType.MouseDown && e.button == 0 && over) { e.Use(); AudioManager.Click(); return true; }
            return false;
        }

        private void DrawInteractivePanel(WorldObject me, Vector2 myPos, float y, GUIStyle text, Vector2 mouse, Event e)
        {
            var o = interactive;
            if (DrawDevicePanel(o, mouse, e)) return;
            var centered = new GUIStyle(text) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            if (o.Info.IsPortal || o.Info.Class == "GuildHallPortal")
            {
                string name = !string.IsNullOrEmpty(o.Name) ? o.Name : !string.IsNullOrEmpty(o.Info.DisplayId) ? o.Info.DisplayId : o.Info.Id;
                if (o.Info.Locked && name.StartsWith("Locked ")) name = name.Substring(7);
                DrawPortalName(o, string.IsNullOrEmpty(name) ? "Portal" : name, mouse);
                var button = new Rect(16, Height - 21f - 32f, 168, 32);
                string realmTime = RealmPortalTime(o);
                if (realmTime != null)
                    HudArt.Text(new Rect(50, Height - 7.5f - 8f, 100, 16), realmTime, 14f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleCenter, HudArt.Look.Numbers);
                if (o.Info.Class == "GuildHallPortal" && string.IsNullOrEmpty(me.Guild)) HudArt.Text(button, "Not In Guild", 18f, Color.red, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                else if (o.Info.Type == PetYardPortalType && AccountLevelOf(me) < AccountLevels.PetYard)
                    HudArt.Text(new Rect(8, Height - 21f - 32f, 184, 32), AccountLevels.PetYardLocked, 14f, Color.red, TextAnchor.MiddleCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
                else if (PortalUsable(o)) { if (Button(button, "Enter", text, mouse, e, true)) Interact(); }
                else HudArt.Text(button, o.Info.Locked ? "Locked" : o.Info.TeleportingPortal && PluginAssets.IsObject(o.Info.Type) ? "Closed" : "Full", 18f, Color.red, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                DrawPendingPortalTip();
            }
            else if (o.Info.Class == "Container")
            {
                for (int i = 0; i < 8; i++)
                {
                    var slot = new Rect(8 + (i % 4) * 47, y + 4 + (i / 4) * 49, 42, 42);
                    slotRects[12 + i] = slot;
                    DrawSlot(slot);
                    int item = SlotItem(o, i);
                    if (Unusable(item)) Fill(new Rect(slot.x + 1, slot.y + 1, slot.width - 2, slot.height - 2), UnusableTint);
                    if (item > 0 && item != 0xffff && 12 + i != dragSlot) DrawSlotItem(slot, item, o.ItemData != null ? o.ItemData[i] : null, -1, false);
                }
            }
            else if (o.Info.Class == "VaultContainer") DrawVaultPanel(y, text, mouse, e);
            else if (o.Info.Class == "PremiumVaultContainer") DrawPotionPanel(y, mouse, e);
            else if (IsGiftChest(o.Info)) DrawGiftPanel(y);
            else if (o.Info.Class == "VaultForgeContainer") DrawForgeChestPanel(y, mouse, e);
            else if (o.Info.Class == "GuildRegister") DrawGuildRegister(me, y, centered, text, mouse, e);
            else if (o.Info.Class == "GuildBoard") DrawGuildWindowPanel(me, y, centered, text, mouse, e, "Guild Board", OpenGuildWindow);
            else if (o.Info.Class == "GuildChronicle") DrawGuildWindowPanel(me, y, centered, text, mouse, e, "Guild Chronicle", OpenGuildWindow);
            else if (o.Info.Class == "NameChanger") DrawNameChanger(me, y, centered, text, mouse, e);
            else if (o.Info.Class == "BloodRitualSwitcher") DrawRitualPanel(me, y, centered, text, mouse, e);
            else if (o.Info.Class == "SeasonalitySwitcher") DrawSwitcherPanel(me, y, mouse, e);
            else if (o.Info.Class == "InteractiveInfoObject") DrawInfoObjectPanel(y, text);
            else if (o.Info.Id == ForgeObject) DrawForgePanel(y, centered, text, mouse, e);
            else if (o.Info.Id == EnchanterObject) DrawEnchanterPanel(y, centered, text, mouse, e);
            else if (o.Info.Class == "Pet") DrawPetPanel(me, o, y, centered, text, mouse, e);
            else if (o.Info.Class == "YardUpgrader") DrawCaretakerPanel(me, o, y, centered, text, mouse, e);
            else if (o.Info.Class == "ReskinVendor") DrawReskinPanel(me, y, mouse, e);
            else if (IsYardConsole(o)) DrawYardConsolePanel(me, y, centered, text, mouse, e);
            else if (IsTinkerer(o)) DrawTinkererPanel(y, centered, text, mouse, e);
            else if (IsLoginSeer(o)) DrawLoginSeerPanel(y, centered, text, mouse, e);
            else if (o.Info.Class == "InformationBoard" || o.Info.Class == "MysteryBoxGround") DrawInfoBoardPanel(o, mouse, e);
            else if (o.Info.Class == "MarketplaceGround")
            {
                HudArt.Text(new Rect(6, y + 2, 188, 26), "Marketplace", 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(6, y + 28, 188, 20), "Trade items with other players.", 16f, MenuUi.Grey, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
                if (Button(new Rect(16, y + 52, 168, 32), "Open", text, mouse, e, true)) OpenMarket();
            }
            else if (o.Info.Class == "Merchant" || o.Info.Class == "GuildMerchant")
            {
                int type = Stat(o, StatsType.MerchantMerchandiseType), price = Stat(o, StatsType.SellablePrice), currency = Stat(o, StatsType.SellablePriceCurrency);
                ObjectInfo item;
                data.Objects.TryGetValue(type, out item);
                string name = o.SellsNothing ? "" : item == null ? "Item" : (!string.IsNullOrEmpty(item.DisplayId) ? item.DisplayId : item.Id);
                var picture = new Rect(6, y + 6, 36, 36);
                Fill(picture, SlotColor);
                Icon(picture, type);
                if (picture.Contains(mouse) && !o.SellsNothing) hoverItem = type;
                HudArt.Text(new Rect(48, y + 4, 146, 40), name, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
                int stars = Stat(o, StatsType.SellableRankRequirement);
                if (!MeetsRank(o)) HudArt.Text(new Rect(8, y + 52, 184, 32), "Rank Required: " + stars, 18f, Color.red, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                else if (Button(new Rect(16, y + 52, 168, 32), o.SellsNothing ? "Buy for 0" : "Buy for " + price + " " + CurrencyName(currency), text, mouse, e, true)) Interact();
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
