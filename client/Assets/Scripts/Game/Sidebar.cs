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

        internal static StatsType SlotStat(int index) { return index < 12 ? (StatsType)((int)StatsType.Inventory0 + index) : (StatsType)((int)StatsType.Backpack0 + index - 12); }
        private static int SlotItem(WorldObject o, int slot) { return Stat(o, SlotStat(slot)); }
        private static bool Empty(int item) { return item <= 0 || item == 0xffff; }
        internal static int BackpackSize(WorldObject me) { return Mathf.Clamp(Stat(me, StatsType.BackpackSlots), 0, PackMax); }

        private static bool IsBag(int slot) { return slot >= BagFirst && slot < PackFirst; }
        private WorldObject OwnerOf(int slot) { return IsBag(slot) || IsVault(slot) ? interactive : host.Me; }
        private static int IndexIn(int slot) { return IsBag(slot) ? slot - BagFirst : IsVault(slot) ? slot - VaultFirst : slot >= PackFirst ? slot - PackFirst + 12 : slot; }
        private static bool IsCarried(int slot) { return (slot >= 4 && slot < BagFirst) || (slot >= PackFirst && slot < VaultFirst); }
        private int ItemAt(int slot) { if (IsVault(slot)) return VaultItem(slot - VaultFirst); var o = OwnerOf(slot); return o == null ? 0 : SlotItem(o, IndexIn(slot)); }
        private ItemDataInfo DataAt(int slot) { if (IsVault(slot)) return VaultData(slot - VaultFirst); var o = OwnerOf(slot); int n = IndexIn(slot); return o == null || o.ItemData == null || n >= o.ItemData.Length ? null : o.ItemData[n]; }

        private int FreeCarriedSlot(WorldObject me)
        {
            for (int t = 4; t < BagFirst; t++) if (Empty(SlotItem(me, t))) return t;
            for (int k = 0; k < BackpackSize(me); k++) if (Empty(SlotItem(me, 12 + k))) return PackFirst + k;
            return -1;
        }

        private int SlotAt(Vector2 mouse)
        {
            for (int i = 0; i < slotRects.Length; i++) if (slotRects[i].Contains(mouse)) return i;
            return -1;
        }

        private ObjectSlot MakeSlot(int slot) { return new ObjectSlot { ObjectId = OwnerOf(slot).Id, SlotId = (byte)IndexIn(slot), ObjectType = (short)ItemAt(slot) }; }

        public void UseSlot(int slot, Vector2 at)
        {
            var me = host.Me;
            if (me == null || ItemAt(slot) <= 0 || ItemAt(slot) == 0xffff) return;
            if (AsksSkinRecycle(slot, at)) return;
            if (OpensInfoPopup(slot)) return;
            if (trading != null && slot >= 4) return;
            if (slot == 1 && dashItem == ItemAt(1) && Time.time < dashWindowEnd) { TryDash(at); return; }
            if (slot == 1)
            {
                if (Time.time < abilityUntil) { AudioManager.Play("error"); return; }
                if ((Stat(me, StatsType.Effects2) & CombatSystem.Fx2Silenced) != 0) { AudioManager.Play("error"); return; }
                ObjectInfo dash;
                if (((Stat(me, StatsType.Effects) & (1 << 13)) != 0 || (Stat(me, StatsType.Effects2) & CombatSystem.Fx2Petrified) != 0) &&
                    data.Objects.TryGetValue(ItemAt(slot), out dash) && dash.Activates.Any(a => a.Kind == "ChannelDash")) { AudioManager.Play("error"); return; }
                if ((Stat(me, StatsType.Effects) & CombatSystem.FxUnstable) != 0)
                {
                    float reach = Vector2.Distance(me.Position, at), turn = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    at = me.Position + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * reach;
                }
                ObjectInfo ab;
                if (data.Objects.TryGetValue(ItemAt(slot), out ab) && Stat(me, StatsType.MP) < AbilityCost(ab)) { AudioManager.Play("no_mana"); return; }
                if (data.Objects.TryGetValue(ItemAt(slot), out ab) && !CanTeleportTo(ab, ref at)) { AudioManager.Play("error"); return; }
                if (ab != null) at = CastAim(ab, at);
                if (data.Objects.TryGetValue(ItemAt(slot), out ab)) { abilityUntil = Time.time + Mathf.Max(0.3f, ab.Cooldown); abilityLength = Mathf.Max(0.3f, ab.Cooldown); }
            }
            if (slot != 1 && RefusesKey(ItemAt(slot))) return;
            if (slot != 1 && RefusesSickHeal(ItemAt(slot))) return;
            host.SendNow(new UseItemPacket { Time = host.NowMs, Slot = MakeSlot(slot), Position = new Position(at.x, at.y), UseType = slot == 1 ? UseItemPacket.UseStart : (byte)0 });
            chestUsedSlot = OwnerOf(slot) == host.Me ? IndexIn(slot) : -1; chestUsedType = ItemAt(slot);
            ObjectInfo used;
            if (slot == 1 && Combat != null && data.Objects.TryGetValue(ItemAt(slot), out used)) Combat.PredictAbility(ItemAt(slot), used, at);
            data.Objects.TryGetValue(ItemAt(slot), out used);
            if (slot == 1 && used != null && used.AbilityBlocks.Count == 0 && used.MpEndCost <= 0 && AbilityCost(used) > 0)
            {
                OwnMpFor(me);
                me.Stats[StatsType.MP] = ownMp.Spend(Stat(me, StatsType.MP), AbilityCost(used), Time.time);
            }
            if (slot == 1 || !StatsAllMaxed(me, used)) NoteUsed(used, slot, ItemAt(slot));
            NotePress(slot, used);
            if (slot == 1 && used != null && used.Dash != null) StartChannel(used);
        }

        private int dashItem = -1, dashCharges;
        private float channelEnd, dashWindowEnd, dashNext;
        private bool channelPending;
        private ActivateInfo dashChannel;

        private void StartChannel(ObjectInfo item)
        {
            dashChannel = item.Activates.Find(a => a.Kind == "ChannelDash");
            if (dashChannel == null) return;
            dashItem = item.Type;
            dashCharges = 0;
            channelPending = true;
            channelEnd = Time.time + dashChannel.Number("channelTime", 500f) / 1000f;
            dashWindowEnd = channelEnd + dashChannel.Number("duration");
            dashNext = channelEnd;
            var me = host.Me;
            if (me != null)
                world.Fx.ShowEffect(new ShowEffectPacket { EffectType = 37, TargetId = me.Id, Duration = channelEnd - Time.time, A = 0xFF, R = 0xFF, G = 0xFF, B = 0xFF }, me);
        }

        public bool ChannelConfirmed()
        {
            if (!channelPending || dashChannel == null) return false;
            channelPending = false;
            dashCharges = Mathf.Max(1, (int)dashChannel.Number("amount", 1f));
            return true;
        }

        private void TryDash(Vector2 aim)
        {
            ObjectInfo item;
            var me = host.Me;
            if (me == null) return;
            bool held = (Stat(me, StatsType.Effects) & ((1 << 20) | (1 << 21) | (1 << 13))) != 0 || (Stat(me, StatsType.Effects2) & CombatSystem.Fx2Petrified) != 0;
            if (dashCharges <= 0 || Time.time < channelEnd || Time.time < dashNext || host.Dashing || held
                || !data.Objects.TryGetValue(dashItem, out item) || item.Dash == null)
            {
                AudioManager.Play("error");
                return;
            }
            var dash = item.Dash;
            Vector2 from = host.MyPosition, to = DashEnd(from, aim, dash.Number("minDistance", 1f), dash.Number("maxDistance", 5f));
            if (Vector2.Distance(from, to) < dash.Number("minDistance", 1f)) { AudioManager.Play("error"); return; }
            dashCharges--;
            int rgb;
            string c = dash.Text("color", "0xffffff").Trim().ToLowerInvariant();
            if (!int.TryParse(c.StartsWith("0x") ? c.Substring(2) : c, System.Globalization.NumberStyles.HexNumber, null, out rgb)) rgb = 0xffffff;
            host.SendNow(new DashStartPacket { Time = host.NowMs, Start = new Position(from.x, from.y), End = new Position(to.x, to.y) });
            host.StartDash(to, dash.Number("speed", 3f) / 1000f, (int)(dash.Number("postCondDuration", 0.2f) * 1000f),
                new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f));
        }

        public void DashEnded()
        {
            ObjectInfo item;
            float cooldown = data.Objects.TryGetValue(dashItem, out item) && item.Dash != null ? item.Dash.Number("cooldown", 0.2f) : 0.2f;
            dashNext = Time.time + cooldown;
            abilityUntil = Mathf.Max(abilityUntil, Time.time + 0.1f);
        }

        private Vector2 DashEnd(Vector2 from, Vector2 aim, float min, float max)
        {
            Vector2 dir = aim - from;
            float dist = dir.magnitude;
            dir = dist > 0.0001f ? dir / dist : new Vector2(1f, 0f);
            float d = dist < min + 0.01f ? min + 0.01f : Mathf.Min(dist, max);
            Vector2 delta = Clear(from, dir * d);
            if (delta.magnitude < 0.1f)
            {
                var axis = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? new Vector2(Mathf.Sign(dir.x) * d, 0f) : new Vector2(0f, Mathf.Sign(dir.y) * d);
                delta = Clear(from, axis);
            }
            var end = from + delta;
            return world.MovePlayer(from, end);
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

        private void SwapSlots(WorldObject me, Vector2 myPos, int slotA, int slotB)
        {
            if ((IsVault(slotA) || IsVault(slotB)) && !VaultOpen) return;
            if (!SwapAllowed()) return;
            ForgetUse(slotA, slotB);
            var from = MakeSlot(slotA);
            var to = MakeSlot(slotB);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = from, To = to });
            int itemA = ItemAt(slotA), itemB = ItemAt(slotB);
            bool aTakes = SlotTakes(slotA, itemB, DataAt(slotB)), bTakes = SlotTakes(slotB, itemA, DataAt(slotA));
            SetSlotItem(slotA, aTakes ? itemB : -1); SetSlotItem(slotB, bTakes ? itemA : -1);
            SwapSlotData(slotA, slotB);
            AudioManager.Play("inventory_move_item");
        }

        public void ActivateBackpackSlot(int k, Vector2 myPos) { ActivateSlot(PackFirst + k, myPos); }

        public void ActivateTabSlot(int k, Vector2 myPos) { var me = host.Me; ActivateSlot(TabFirst(me != null && inventoryTab < TabCount(me) ? inventoryTab : 0) + k, myPos); }

        public void ActivateSlot(int slot, Vector2 myPos, bool shift = false)
        {
            var me = host.Me;
            if (me == null || trading != null) return;
            int itemType = ItemAt(slot);
            ObjectInfo item;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out item)) return;
            if (shift && IsBag(slot) && item.Consumable) { UseSlot(slot, myPos); return; }
            if (IsBag(slot) || IsVault(slot))
            {
                int quick = StackingQuickSlot(me, slot);
                if (quick >= 0) { FillQuickSlot(me, myPos, slot, quick); return; }
                int free = FreeCarriedSlot(me);
                if (free >= 0) { SwapSlots(me, myPos, slot, free); return; }
                if (IsBag(slot) && item.Consumable) { UseSlot(slot, myPos); return; }
                AudioManager.Play("error");
                return;
            }
            if (item.Consumable) { UseSlot(slot, myPos); return; }
            if (Unusable(itemType)) { AudioManager.Play("error"); return; }

            if (slot >= 4)
            {
                if (item.LevelReq > Stat(me, StatsType.Level) && item.SlotType > 0) { AudioManager.Play("error"); Hud.AddToast("Level " + item.LevelReq + " required", new Color32(0xE0, 0x30, 0x30, 255)); return; }
                for (int t = 0; t < 4 && me.Info != null && t < me.Info.SlotTypes.Length; t++)
                    if (item.SlotType > 0 && me.Info.SlotTypes[t] == item.SlotType) { SwapSlots(me, myPos, slot, t); return; }
                UseSlot(slot, myPos);
            }
            else
            {
                int free = FreeCarriedSlot(me);
                if (free >= 0) SwapSlots(me, myPos, slot, free);
            }
        }

        private bool SwitchToFromBackpack(WorldObject me, Vector2 myPos, int slot)
        {
            if (!Options.Bool("switchBackpack", false) || BackpackSize(me) == 0 || !IsCarried(slot)) return false;
            int to = -1;
            if (slot >= PackFirst) { for (int t = 4; t < BagFirst && to < 0; t++) if (Empty(SlotItem(me, t))) to = t; }
            else for (int k = 0; k < BackpackSize(me) && to < 0; k++) if (Empty(SlotItem(me, 12 + k))) to = PackFirst + k;
            if (to >= 0) SwapSlots(me, myPos, slot, to);
            else AudioManager.Play("error");
            return true;
        }

        private void HandleDrag(WorldObject me, Vector2 myPos, Event e, Vector2 mouse)
        {
            if (e.type == EventType.MouseUp && e.button == 0 && dragBag >= 0)
            {
                DropFromBag(me, mouse);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && QuickAt(mouse) >= 0)
            {
                int k = QuickAt(mouse);
                bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (QuickType(me, k) > 0 && me.QuickCounts[k] > 0)
                {
                    if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift) UseQuickSlot(k, myPos);
                    else { dragQuick = k; dragItem = QuickType(me, k); AudioManager.QuietClick = true; }
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && dragQuick >= 0)
            {
                int target = SlotAt(mouse), quick = QuickAt(mouse);
                if (quick >= 0)
                {
                    if (quick != dragQuick) MoveQuickStack(me, myPos, dragQuick, quick);
                }
                else if (target < 0 && mouse.x < 0 && !OverChestWindow(mouse))
                {
                    DropQuickSlot(me, dragQuick);
                }
                else if (IsCarried(target) || InventoryBox.Contains(mouse))
                {
                    int to = QuickDropSlot(me, target);
                    if (to >= 0) EmptyQuickSlot(me, myPos, dragQuick, to);
                    else AudioManager.Play("error");
                }
                else if (target >= 0) AudioManager.Play("error");
                dragQuick = -1;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && TabAt(me, mouse) >= 0)
            {
                inventoryTab = TabAt(me, mouse);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0)
            {
                int i = SlotAt(mouse);
                if (i >= 0 && ItemAt(i) > 0 && ItemAt(i) != 0xffff)
                {
                    bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    bool ctrl = e.control || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                    if (ctrl && OpenKeyRefine(i)) dragSlot = -1;
                    else if (ctrl && SwitchToFromBackpack(me, myPos, i)) dragSlot = -1;
                    else if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift) { if (!StorePotionOnClick(myPos, i)) ActivateSlot(i, myPos, shift); dragSlot = -1; }
                    else { dragSlot = i; dragItem = ItemAt(i); AudioManager.QuietClick = true; }
                    e.Use();
                }
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && dragSlot >= 0)
            {
                int target = SlotAt(mouse), quick = QuickAt(mouse);
                if (quick >= 0)
                {
                    if (dragSlot >= 4 && QuickFits(me, ItemAt(dragSlot), quick)) FillQuickSlot(me, myPos, dragSlot, quick);
                    else AudioManager.Play("error");
                }
                else if (target >= 0 && target != dragSlot && FitsSlot(me, ItemAt(dragSlot), target) && FitsSlot(me, ItemAt(target), dragSlot))
                {
                    SwapSlots(me, myPos, dragSlot, target);
                }
                else if (target < 0 && TabAt(me, mouse) >= 0)
                {
                    int to = FreeSlotIn(me, TabAt(me, mouse));
                    if (to >= 0 && to != dragSlot && FitsSlot(me, ItemAt(dragSlot), to)) SwapSlots(me, myPos, dragSlot, to);
                    else AudioManager.Play("error");
                }
                else if (target < 0 && DropOnPotionWindow(me, myPos, mouse, dragSlot))
                {
                }
                else if (target < 0 && DropOnVaultDrop(me, myPos, mouse, dragSlot))
                {
                }
                else if (target < 0 && DropOnForgeChest(me, myPos, mouse, dragSlot))
                {
                }
                else if (target < 0 && DropOnPetOverview(me, mouse, dragSlot))
                {
                }
                else if (target < 0 && VaultOpen && VaultWindow.Contains(mouse))
                {
                    int to = IsVault(dragSlot) ? -1 : FreeVaultSlot();
                    if (to >= 0) SwapSlots(me, myPos, dragSlot, to);
                    else if (!IsVault(dragSlot)) AudioManager.Play("error");
                }
                else if (target < 0 && mouse.x < 0 && !IsBag(dragSlot) && !IsVault(dragSlot))
                {
                    host.Send(new InvDropPacket { Slot = MakeSlot(dragSlot) });
                    ForgetUse(dragSlot, -1);
                    AudioManager.Play("inventory_move_item");
                    me.Stats[SlotStat(IndexIn(dragSlot))] = -1;
                }
                else if (target >= 0 && target != dragSlot) AudioManager.Play("error");
                dragSlot = -1;
                e.Use();
            }
            KeyboardMouseInput.Dragging = dragSlot >= 0 || dragQuick >= 0 || dragBag >= 0;
        }

        private bool FitsSlot(WorldObject me, int itemType, int slot)
        {
            if (itemType <= 0 || itemType == 0xffff) return true;
            if (slot >= 12) return true;
            int slotKind = me.Info != null && slot < me.Info.SlotTypes.Length ? me.Info.SlotTypes[slot] : 10;
            if (slotKind == 10) return true;
            ObjectInfo item;
            if (!data.Objects.TryGetValue(itemType, out item) || item.SlotType != slotKind) return false;
            if (slot < 4 && item.LevelReq > Stat(me, StatsType.Level)) { Hud.AddToast("Level " + item.LevelReq + " required", new Color32(0xE0, 0x30, 0x30, 255)); return false; }
            return true;
        }

        private float nextSwapTime;
        private bool SwapAllowed()
        {
            if (Time.time < nextSwapTime) return false;
            nextSwapTime = Time.time + 0.08f;
            return true;
        }

        private static readonly string[] StatNames = { "Att", "Def", "Spd", "Dex", "Vit", "Wis" };
        private static readonly StatsType[] StatTypes = { StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity, StatsType.Vitality, StatsType.Wisdom };
        private static readonly StatsType[] StatBonuses = { StatsType.AttackBonus, StatsType.DefenseBonus, StatsType.SpeedBonus, StatsType.DexterityBonus, StatsType.VitalityBonus, StatsType.WisdomBonus };
        private static readonly StatsType[] ExaltedStats = { StatsType.ExaltedAttack, StatsType.ExaltedDefense, StatsType.ExaltedSpeed, StatsType.ExaltedDexterity, StatsType.ExaltedVitality, StatsType.ExaltedWisdom };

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

        private static Texture2D starTexture;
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

        internal static Texture2D StarTexture()
        {
            if (starTexture != null) return starTexture;
            const int n = 32;
            starTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = (i % 2 == 0 ? 0.46f : 0.19f) * n;
                poly[i] = new Vector2(n / 2f + Mathf.Cos(a) * r, n / 2f + 1f + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                        if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                    starTexture.SetPixel(x, y, inside ? Color.white : new Color(1, 1, 1, 0));
                }
            starTexture.Apply();
            GuiAtlas.Allow(starTexture);
            return starTexture;
        }

        private void DrawPlayerTooltip(WorldObject o, Vector2 mouse, GUIStyle text)
        {
            string title = ShownTitleOf(data, o);
            string guild = o.Guild ?? "";
            const float w = 210f, head = 50f;
            bool more = MoreInfoHeld;
            float extra = more ? 121f + 38.11f + 38.11f - (4f + 38f) : 0f;
            float infoH = 6f + (guild.Length > 0 ? 20f + 4f : 0f) + 48f + 4f + 50f + 4f + 38f + extra, foot = 55f;
            float h = head + infoH + foot;
            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 8f;
            float x = Mathf.Max(minX, mouse.x - w - 8f), y = Mathf.Clamp(mouse.y - h, 8f, Height - h - 14f);
            HudArt.Sliced(new Rect(x - 6f, y + 6f, w + 15f, h + 7f), "tooltip_shadow");
            Fill(new Rect(x, y, w, head), new Color32(0x1F, 0x1F, 0x21, 255));
            Fill(new Rect(x + 8f, y + 5f, 40f, 40f), new Color32(0x2F, 0x2E, 0x31, 255));
            Portrait(new Rect(x + 4f, y + 1f, 48f, 48f), o);
            var drop = Stat(o, StatsType.BloodRitual) > 0 ? MenuUi.Tex("blood_drop") : null;
            if (drop != null) { var was = GUI.color; GUI.color = new Color32(0xFF, 0x86, 0x00, 255); GuiBatch.DrawTexture(new Rect(x + 36f, y + 33f, 12f, 12f), drop, ScaleMode.ScaleToFit); GUI.color = was; }
            string kind = (o.Info != null ? o.Info.ClassName : "") + " " + Stat(o, StatsType.Level);
            bool titled = title.Length > 0;
            HudArt.Text(new Rect(x + 58f, y + (titled ? 3f : 6f), 113f, 24f), o.Name, 22f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 14f);
            HudArt.Text(new Rect(x + 58f, y + (titled ? 20f : 28f), 113f, 16f), kind, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 12f);
            if (titled) HudArt.Text(new Rect(x + 57.7f, y + 42.2f - 9f, 140f, 18f), title, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 11f);
            int stars = Stat(o, StatsType.Stars);
            var old = GUI.color; GUI.color = StarColor(stars, data);
            HudArt.Draw(new Rect(x + w - 28f, y + 16f, 18f, 16f), "character_classRank_star");
            GUI.color = old;
            HudArt.Text(new Rect(x + w - 60.3f, y + 16f, 32f, 20f), UiNumbers.Of(stars), 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Shadows);

            float iy = y + head;
            Fill(new Rect(x, iy, w, infoH), new Color32(0x33, 0x33, 0x33, 255));
            iy += 6f;
            if (guild.Length > 0)
            {
                string icon = UiNumbers.Prefixed("icon_guild_", Stat(o, StatsType.GuildRank));
                if (HudArt.Texture(icon) == null) icon = null;
                if (icon != null) HudArt.Draw(new Rect(x + 12f, iy, 20f, 20f), icon);
                HudArt.Text(new Rect(x + 34f, iy - 2f, 150f, 20f), guild, 16f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
                iy += 24f;
            }
            int hp = Stat(o, StatsType.HP), maxHp = Mathf.Max(1, Stat(o, StatsType.MaximumHP));
            int mp = Stat(o, StatsType.MP), maxMp = Mathf.Max(1, Stat(o, StatsType.MaximumMP));
            Bar(new Rect(x + 10f, iy + 3f, 190f, 19f), hp / (float)maxHp, HpColour(hp / (float)maxHp), "HP", UiNumbers.Ratio(hp, maxHp), text, CharacterStatColors.For(o, StatsType.MaximumHP));
            Bar(new Rect(x + 10f, iy + 26f, 190f, 19f), mp / (float)maxMp, new Color32(0x69, 0x91, 0xF5, 255), "MP", UiNumbers.Ratio(mp, maxMp), text, CharacterStatColors.For(o, StatsType.MaximumMP));
            iy += 52f;
            var box = new Rect(x + 11f, iy, 188f, 50f);
            HudArt.Sliced(box, "gui_container_equipment");
            for (int i = 0; i < 4; i++)
            {
                var slot = new Rect(box.x + 1f + i * 46f, box.center.y - 22f, 44f, 44f);
                HudArt.Draw(slot, "gui_equipment");
                Icon(slot, Stat(o, (StatsType)((int)StatsType.Inventory0 + i)));
            }
            iy += 54f;
            if (more)
            {
                var block = new Color32(0x2D, 0x2D, 0x2D, 255);
                iy -= 4f;
                Fill(new Rect(x, iy, w, 121f), block);
                for (int i = 0; i < ExaltStats.Length; i++)
                    StatCell(new Rect(x + 12.5f + (i % 2) * 95f, iy + 8f + (i / 2) * 40f, 90f, 30f), ExaltStats[i], o);
                iy += 121f;
                int summon = Stat(o, StatsType.SummonPower);
                Fill(new Rect(x, iy, w, 38.11f), block);
                WideCell(new Rect(x + w / 2f - 91.98f, iy + (38.11f - 28.43f) / 2f, 183.96f, 28.43f), "SUMMON POWER", summon.ToString(), summon >= 9 ? CharacterStatColors.Gold : Color.white);
                iy += 38.11f;
                Fill(new Rect(x, iy, w, 38.11f), block);
                WideCell(new Rect(x + w / 2f - 91.98f, iy + (38.11f - 28.43f) / 2f, 183.96f, 28.43f), "POWER LEVEL", Stat(o, StatsType.PowerLevel).ToString(), Color.white);
            }
            else
            {
                HudArt.Text(new Rect(x, iy + 2f, w, 16f), "POWER LEVEL", 14f, new Color32(0x99, 0x99, 0x99, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(x, iy + 17f, w, 20f), Stat(o, StatsType.PowerLevel).ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            }

            var footer = new Rect(x, y + head + infoH, w, foot);
            Fill(footer, new Color32(0x1F, 0x1F, 0x21, 255));
            var greyIcon = new Color32(0x8D, 0x8D, 0x8D, 255);
            HudArt.Draw(new Rect(footer.x + 8f, footer.y + 5f, 20f, 20f), "icon_info", greyIcon);
            HudArt.Text(new Rect(footer.x + 33f, footer.y + 5f, 168f, 20f), "Hold " + MoreInfoKeyName + " to see more info", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 11f);
            var open = new Rect(footer.x, footer.y + 25f, w, 30f);
            float mw = 22f * 13f / 16f, tw = HudArt.Width("to open menu", 16f), fx = open.x + 8.5f;
            HudArt.Draw(new Rect(fx, open.center.y - 11f, mw, 22f), "mouse_input");
            HudArt.Text(new Rect(fx + mw + 4f, open.y, tw + 4f, open.height), "to open menu", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows);
        }

        private const KeyCode MoreInfoKey = KeyCode.LeftControl;
        private const string MoreInfoKeyName = "LeftControl";
        private bool MoreInfoHeld
        {
            get
            {
                return Input.GetKey(MoreInfoKey);
            }
        }
        public static float PixelWidth { get { return Width * Scale; } }

        private static readonly Color SlotColor = new Color32(0x30, 0x30, 0x30, 255), BoxColor = new Color32(0x1A, 0x1A, 0x1A, 255);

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

        public static readonly string[] ThemeNames = { "Normal", "Light", "Dark", "Dark Pink", "Darker Pink" };
        private static readonly string[] ThemeFiles = { null, "GUI.png", "GUI_Dark.png", "GUI_Dark_Pink.png", "GUI_Darker_Pink.png" };
        private static readonly Texture2D[] themeTextures = new Texture2D[ThemeFiles.Length];

        public static int PaintedFrame = -10;

        private static void DrawTheme()
        {
            var panel = new Rect(0, 0, Width, Height);
            Fill(panel, PanelColor);
            if (Event.current.type == EventType.Repaint) PaintedFrame = Time.frameCount;
            int i = Mathf.Clamp(Options.Int("guiTheme", 0), 0, ThemeFiles.Length - 1);
            if (i == 0) return;
            if (themeTextures[i] == null) themeTextures[i] = GameMenu.LoadGui(ThemeFiles[i]);
            if (themeTextures[i] != null) GuiBatch.DrawTexture(panel, themeTextures[i]);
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

        private void Icon(Rect r, int itemType, ItemDataInfo custom = null, int equipSlot = -1, bool? content = null, float labelFloor = 0f)
        {
            ObjectInfo info;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out info) || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            if (sp == null) return;
            sheets.Animate(sp);
            if (equipSlot >= 0 && equipShine[equipSlot] >= 0f) sp = sheets.Swept(sp, equipSlot, Time.time - equipShine[equipSlot]);
            float inset = content.HasValue ? r.width * 0.1f : 3f;
            var pic = new Rect(r.x + inset, r.y + inset, r.width - 2f * inset, r.height - 2f * inset);
            if (!StyledItemPicture(pic, info, sp)) { ItemOutline.Fit(pic, sp.texture); GuiBatch.DrawTexture(pic, sp.texture, ScaleMode.ScaleToFit); }
            if (info.MeterMax > 0 && r.width >= 30f)
            {
                float full = Mathf.Clamp01((custom != null ? custom.Meter : 0) / (float)info.MeterMax);
                var bar = new Rect(r.x + 4, r.yMax - 6, r.width - 8, 3);
                Fill(bar, new Color(0f, 0f, 0f, 0.7f));
                if (full > 0f) Fill(new Rect(bar.x, bar.y, bar.width * full, bar.height), info.MeterColor(full));
            }
            if (info.IsShiny && r.width >= 30f)
            {
                float b = Mathf.Round(r.width * ShinyBadgeSize);
                GuiBatch.DrawTexture(new Rect(r.x + Mathf.Round(r.width * ShinyBadgeInset), r.y + Mathf.Round(r.width * ShinyBadgeInset), b, b), sheets.ShinyBadge, ScaleMode.StretchToFill);
            }
            Color keyGrade;
            if (r.width >= 30f && KeyGradeColour(custom, out keyGrade)) KeyCorner(r, keyGrade);
            if (info.Quantity > 0 && r.width >= 30f)
            {
                float k = r.width / 48f;
                HudArt.Text(new Rect(r.x + 5f * k, r.y + 6f * k, 34f * k, 12f * k), UiNumbers.Of(info.Quantity), 16f * k, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            }
            int rarity = custom == null ? 0 : TipRarity(info, custom);
            bool tierShown = rarity == 0 && Options.Bool(OptionRows.TierLevelOption, true) && (r.width >= 30f || labelFloor > 0f) && !info.Consumable && info.SlotType > 0 && info.SlotType != 10;
            if (tierShown && content.HasValue && labelFloor > 20f * r.width / 48f)
            {
                float u = labelFloor / 12f;
                var label = new Rect(r.xMax - 0.19f * u - 48f * u, r.yMax - 4.75f * u - 9f * u, 48f * u, 18f * u);
                HudArt.Text(label, TierBadge(info), labelFloor, TierColor(info), TextAnchor.MiddleRight, HudArt.Look.Numbers);
            }
            else if (tierShown && content.HasValue)
            {
                float k = r.width / 48f;
                var label = content.Value ? new Rect(r.x + 8.4f * k, r.y + 32f * k, 34f * k, 12f * k) : new Rect(r.x + 9.16f * k, r.y + 34f * k, 33.68f * k, 12f * k);
                HudArt.Text(label, TierBadge(info), 20f * k, TierColor(info), TextAnchor.MiddleRight, HudArt.Look.Numbers);
            }
            else if (tierShown)
            {
                if (badgeStyle == null || badgeStyle.font != boldFont)
                    badgeStyle = new GUIStyle(GUI.skin.label) { font = boldFont, fontSize = 9, alignment = TextAnchor.LowerRight, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) };
                GameClient.OutlinedLabel(new Rect(r.x, r.y, r.width - 2, r.height - 1), TierBadge(info), badgeStyle, TierColor(info));
            }
            if (rarity > 0 && r.width >= 30f)
            {
                var box = content.HasValue ? r : new Rect(r.x - r.width * 2f / 44f, r.y - r.width * 2f / 44f, r.width * 48f / 44f, r.width * 48f / 44f);
                float k = box.width / 48f;
                AtlasSprite(new Rect(box.x + 29.25f * k, box.y + 29.27f * k, 13.68f * k, 13.73f * k), UiNumbers.Prefixed("RarityIcon_", rarity));
            }
        }
        private GUIStyle badgeStyle;

        private static void AtlasSprite(Rect r, string name)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture;
            var tr = sp.textureRect;
            GuiBatch.DrawTextureWithTexCoords(r, t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
        }

        private void Portrait(Rect r, WorldObject o)
        {
            var sp = o != null ? world.PictureOf(o) : null;
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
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
                || i.Class == "GuildRegister" || i.Class == "GuildBoard" || i.Class == "GuildChronicle" || i.Class == "NameChanger" || i.Class == "MarketplaceGround" || i.Class == "BloodRitualSwitcher"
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

        private static string CurrencyName(int c) { return c == 1 ? "Fame" : c == 2 ? "Guild Fame" : "Gold"; }

        private const int QuickSlotBase = 252;

        private static ObjectSlot QuickRef(WorldObject me, int k)
        {
            return new ObjectSlot { ObjectId = me.Id, SlotId = (byte)(QuickSlotBase + k), ObjectType = (short)QuickType(me, k) };
        }

        private bool QuickFits(WorldObject me, int itemType, int k)
        {
            ObjectInfo item;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out item) || !item.Consumable || item.QuickslotMax <= 0) return false;
            int held = QuickType(me, k);
            return held <= 0 || me.QuickCounts[k] <= 0 || held == itemType && me.QuickCounts[k] < item.QuickslotMax;
        }

        private int StackingQuickSlot(WorldObject me, int slot)
        {
            ObjectInfo item;
            int itemType = ItemAt(slot);
            if (!data.Objects.TryGetValue(itemType, out item) || !item.Consumable || item.QuickslotMax <= 0) return -1;
            var d = DataAt(slot);
            if (d != null && (d.Soulbound || d.MultiUse || d.Doses > 0)) return -1;
            for (int k = 0; k < QuickOpen(me); k++)
                if (QuickType(me, k) == itemType && me.QuickCounts[k] > 0 && me.QuickCounts[k] < item.QuickslotMax) return k;
            return -1;
        }

        public void UseQuickSlot(int k, Vector2 myPos)
        {
            var me = host.Me;
            ObjectInfo item;
            if (me == null || trading != null || k < 0 || k >= QuickOpen(me)) return;
            int type = QuickType(me, k);
            if (type <= 0 || me.QuickCounts[k] <= 0 || !data.Objects.TryGetValue(type, out item)) return;
            if (item.ForbidMaxHp && Stat(me, StatsType.HP) >= Stat(me, StatsType.MaximumHP)) return;
            if (item.ForbidMaxMp && Stat(me, StatsType.MP) >= Stat(me, StatsType.MaximumMP)) return;
            if (RefusesSickHeal(type)) return;
            host.Send(new UseItemPacket { Time = host.NowMs, Slot = QuickRef(me, k), Position = new Position(myPos.x, myPos.y) });
            if (StatsAllMaxed(me, item)) return;
            if (--me.QuickCounts[k] <= 0) { me.QuickCounts[k] = 0; me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = -1; }
            NoteUsed(item);
        }

        private void FillQuickSlot(WorldObject me, Vector2 myPos, int slot, int k)
        {
            if (!SwapAllowed()) return;
            int item = ItemAt(slot);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = MakeSlot(slot), To = QuickRef(me, k) });
            ForgetUse(slot, -1);
            SetSlotItem(slot, -1);
            if (QuickType(me, k) != item) me.QuickCounts[k] = 0;
            me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = item;
            me.QuickCounts[k]++;
            AudioManager.Play("inventory_move_item");
        }

        private bool OverChestWindow(Vector2 mouse)
        {
            return (VaultOpen || ForgeChestOpen) && VaultWindow.Contains(mouse) || PotionOpen && PotionWindow.Contains(mouse) ||
                   petOverview && PetOverviewRect.Contains(mouse) || VaultDropShown && VaultDropPanelRect.Contains(mouse);
        }

        private void MoveQuickStack(WorldObject me, Vector2 myPos, int a, int b)
        {
            if (!SwapAllowed() || trading != null) return;
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = QuickRef(me, a), To = QuickRef(me, b) });
            int typeA = QuickType(me, a), countA = me.QuickCounts[a], typeB = QuickType(me, b), countB = me.QuickCounts[b];
            me.Stats[(StatsType)((int)StatsType.QuickSlot0 + a)] = countB > 0 ? typeB : -1;
            me.QuickCounts[a] = countB > 0 ? countB : 0;
            me.Stats[(StatsType)((int)StatsType.QuickSlot0 + b)] = typeA;
            me.QuickCounts[b] = countA;
            AudioManager.Play("inventory_move_item");
        }

        private void DropQuickSlot(WorldObject me, int k)
        {
            if (trading != null) return;
            host.Send(new InvDropPacket { Slot = QuickRef(me, k) });
            if (--me.QuickCounts[k] <= 0) { me.QuickCounts[k] = 0; me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = -1; }
            AudioManager.Play("inventory_move_item");
        }

        private void EmptyQuickSlot(WorldObject me, Vector2 myPos, int k, int slot)
        {
            if (!SwapAllowed()) return;
            int item = QuickType(me, k);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = QuickRef(me, k), To = MakeSlot(slot) });
            me.Stats[SlotStat(IndexIn(slot))] = item;
            if (--me.QuickCounts[k] <= 0) { me.QuickCounts[k] = 0; me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = -1; }
            AudioManager.Play("inventory_move_item");
        }

        private int QuickDropSlot(WorldObject me, int target)
        {
            if (IsCarried(target) && Empty(ItemAt(target))) return target;
            return FreeCarriedSlot(me);
        }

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
            bool was = attrWindow || exaltWindow || petOverview; attrWindow = exaltWindow = petOverview = false; return was;
        }

        private void CloseWindowOnOutsideClick(Vector2 mouse, Event e)
        {
            bool open = attrWindow || exaltWindow || petOverview;
            KeyboardMouseInput.WindowOpen = open;
            if (!open || e.type != EventType.MouseDown || e.button != 0) return;
            if ((attrWindow || exaltWindow) && mouse.x < 0 && mouse.x > AttrWindow.x) return;
            if (petOverview && PetOverviewRect.Contains(mouse)) return;
            for (int i = 0; i < 3; i++) if (new Rect(NavX[i], NavY, 22f, 22f).Contains(mouse)) return;
            attrWindow = exaltWindow = petOverview = false;
        }

        public void ToggleAttributes() { attrWindow = !attrWindow; if (attrWindow) exaltWindow = petOverview = false; }

        private bool attrWindow;
        private int attrTab;
        public System.Func<int> CharacterId;
        public System.Func<List<int>> OwnedSkins;
        private CharStatsInfo attrStats;
        private float attrFetchedAt = -100f, attrScroll;
        private bool attrFetching;
        private static readonly Rect AttrBox = new Rect(-222f, 212f, 210f, 188f);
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

        private void DrawBox(Rect r)
        {
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.55f, 0.55f, 0.55f));
            Fill(r, new Color(0.13f, 0.13f, 0.13f, 0.97f));
        }

        public bool CanInteract { get { return interactive != null && interactive.Info != null; } }

        public void Interact()
        {
            var o = interactive;
            if (o == null || o.Info == null) return;
            if (o.Info.IsPortal || o.Info.Class == "GuildHallPortal")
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

        public bool AtMarketplace { get { return interactive != null && interactive.Info != null && interactive.Info.Class == "MarketplaceGround"; } }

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
                else HudArt.Text(button, o.Info.Locked ? "Locked" : "Full", 18f, Color.red, TextAnchor.MiddleCenter, HudArt.Look.Plain);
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

            if (VaultOpen) DrawVaultWindow(mouse, e, text);
            else { upgradeOpen = vaultSearching = false; vaultSearch = ""; for (int n = 0; n < VaultMax; n++) slotRects[VaultFirst + n] = new Rect(-1000, -1000, 0, 0); }
            if (PotionOpen) DrawPotionWindow(me, myPos, mouse, e, text);
            else potionUpgradeOpen = false;
            if (attrWindow && !VaultOpen) DrawAttrWindow(me, mouse, e, text);
            if (exaltWindow && !VaultOpen) DrawExaltWindow(me, mouse, e, text);
            if (petOverview && !VaultOpen) DrawPetOverview(me, mouse, e);
            if (marketOpen) DrawMarketWindow(me, mouse, e);
            HandleDrag(me, myPos, e, mouse);
            if (VaultOpen && VaultWindow.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            if (PotionOpen && PotionWindow.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            DrawGiftChest(me, myPos, mouse, e, text);
            DrawForgeChest(me, myPos, mouse, e, text);
            if ((attrWindow || exaltWindow) && mouse.x < 0 && mouse.x > AttrWindow.x) KeyboardMouseInput.Dragging = true;
            if (petOverview && PetOverviewRect.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            if (menuBox.Contains(mouse) || ModalOpen) KeyboardMouseInput.Dragging = true;
            CloseWindowOnOutsideClick(mouse, e);
            FrameLog.Site("sidebar:windows");

            if (dragSlot < 0 && dragQuick < 0)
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
                else if (hoverIcon == "combat") DrawCombatBox(me);
                else if (hoverIcon == "boost") DrawBoostBox(me, mouse);
                else if (PetPortraitHovered(mouse)) DrawPetHoverCard(interactive, mouse);
                else if (hovered != null && menuFor == null) DrawPlayerTooltip(hovered, mouse, text);
            }

            if (dragSlot >= 0 || dragQuick >= 0 || dragBag >= 0) Icon(new Rect(mouse.x - 24, mouse.y - 24, 48, 48), dragItem, dragSlot >= 0 ? DataAt(dragSlot) : null, -1, dragSlot >= 0 && dragSlot < 4);

            FrameLog.Site("sidebar:tooltips");
            DrawTutorialPrompts(me, myPos);
            if (ModalOpen) DrawModal(me, text, mouse, e);
            GUI.matrix = oldMatrix;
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
