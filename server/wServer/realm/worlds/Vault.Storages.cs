using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;
using wServer.networking.svrPackets;

namespace wServer.realm.worlds
{
    public partial class Vault
    {
        public class PotionStorage : Container
        {
            public static readonly ushort[] Normal = { 0xa1f, 0xa20, 0xa21, 0xa4c, 0xa34, 0xa35, 0xae9, 0xaea };
            public static readonly ushort[] Greater = { 0x2368, 0x2369, 0x236a, 0x236d, 0x236b, 0x236c, 0x236e, 0x236f };

            private string saved;
            private readonly XmlData data;

            public PotionStorage(RealmManager manager, ushort[] types, int size, Func<ushort, Item> item)
                : base(manager, 0x0743, null, false, true)
            {
                data = manager.GameData;
                var kept = new Item[types.Length];
                int last = -1;
                for (int i = 0; i < types.Length; i++)
                {
                    Item it = item(types[i]);
                    kept[i] = it != null && Accepts(it) ? it : null;
                    if (kept[i] != null) last = i;
                }
                int slots = size > 0 ? size : data.PotionRackSizes[0];
                if (last >= slots) slots = data.PotionRackSizeFor(last);
                Resize(Math.Min(Database.PotionSlots, slots));
                for (int i = 0; i < kept.Length && i < Inventory.Length; i++) Inventory[i] = kept[i];
                saved = slots == size ? Utils.GetCommaSepString(Types()) : null;
            }

            public int NextSize { get { return data.NextPotionRackSize(Inventory.Length); } }

            public bool Full { get { return NextSize < 0; } }

            public void Grow()
            {
                if (Full) return;
                Resize(NextSize);
                UpdateCount++;
            }

            public void Expand(int slots)
            {
                Resize(Inventory.Length + slots);
                UpdateCount++;
            }

            protected override bool SlotsAsStats { get { return false; } }

            public override bool Accepts(Item item)
            {
                return Array.IndexOf(Normal, item.ObjectType) >= 0 || Array.IndexOf(Greater, item.ObjectType) >= 0;
            }

            public ushort[] Types()
            {
                return Enumerable.Range(0, Inventory.Length).Select(i => Inventory[i] == null ? (ushort)0xffff : Inventory[i].ObjectType).ToArray();
            }

            public bool TakeChanged(ushort[] types)
            {
                string now = Utils.GetCommaSepString(types);
                if (now == saved) return false;
                saved = now;
                return true;
            }

            public PotionContentPacket Content()
            {
                return new PotionContentPacket
                {
                    ObjectId = Id,
                    Items = Enumerable.Range(0, Inventory.Length).Select(i => Inventory[i] == null ? -1 : (int)Inventory[i].ObjectType).ToArray(),
                    NextMax = NextSize,
                    UpgradeCost = Full ? -1 : data.PotionRackUpgradeCost
                };
            }
        }

        public class ForgeStorage : Container
        {
            public const string Label = "FORGESTORE";

            private string saved;

            private readonly ExaltedSanctum.Protocol.ForgeSettings settings;

            public ForgeStorage(RealmManager manager, int[] types, ItemData[] datas, Func<ushort, Item> item)
                : base(manager, 0x046f, null, false, true)
            {
                settings = manager.GameData.ForgeSettings;
                Resize(types.Length);
                for (int i = 0; i < types.Length; i++)
                {
                    Item it = types[i] < 0 ? null : item((ushort)types[i]);
                    Inventory[i] = it != null && Accepts(it) ? it : null;
                    Inventory.Data[i] = Inventory[i] == null ? null : datas[i];
                }
                saved = Saved();
            }

            protected override bool SlotsAsStats { get { return false; } }

            public override bool Accepts(Item item) { return item.Labels.Any(l => l.Trim() == Label); }

            public override string Refusal { get { return "You cannot store item of that type here."; } }

            private int[] Types() { return Enumerable.Range(0, Inventory.Length).Select(i => Inventory[i] == null ? -1 : (int)Inventory[i].ObjectType).ToArray(); }

            private ItemData[] Datas() { return Enumerable.Range(0, Inventory.Length).Select(i => Inventory.Data[i]).ToArray(); }

            private string Saved() { return string.Join(",", Types()) + "|" + ItemDataList.GetJson(Datas()); }

            public bool TakeChanged(out int[] types, out ItemData[] datas)
            {
                types = Types();
                datas = Datas();
                string now = Saved();
                if (now == saved) return false;
                saved = now;
                return true;
            }

            public bool Full { get { return Inventory.Length >= settings.ChestSlotsMax; } }

            public int NextSize { get { return Math.Min(settings.ChestSlotsMax, Inventory.Length + settings.ChestUpgradeSlots); } }

            public void Grow()
            {
                Resize(NextSize);
                UpdateCount++;
            }

            public ForgeChestContentPacket Content()
            {
                return new ForgeChestContentPacket
                {
                    ObjectId = Id,
                    Items = Types(),
                    Datas = Enumerable.Range(0, Inventory.Length).Select(i => Inventory.Data[i] == null ? "{}" : Inventory.Data[i].GetJson()).ToArray(),
                    UpgradeCost = Full ? -1 : settings.ChestUpgradeCost
                };
            }
        }

        public class GiftStorage : Container
        {
            public const string NoStoring = "You cannot store any items here, only get items out from the Gift Chest.";
            public const ushort GiftType = 0x0744, SpoilsType = 0x2944;
            public const string CleanupNotice = "Your Seasonal Spoils will be emptied soon. Please transfer out any items you wish to keep after the end of the season.";

            private readonly List<int> ids = new List<int>();
            private readonly List<DateTime?> expiries = new List<DateTime?>();

            public GiftStorage(RealmManager manager, List<Database.Gift> rows, Func<ushort, Item> item, ushort type = GiftType)
                : base(manager, type, null, false, true)
            {
                Resize(0);
                foreach (var row in rows)
                    Arrive(row, item(row.Type));
            }

            public bool Spoils { get { return ObjectType == SpoilsType; } }

            public bool Expires { get { return expiries.Any(e => e != null); } }

            protected override bool SlotsAsStats { get { return false; } }

            public override bool Accepts(Item item) { return false; }

            public int GiftId(int slot) { return ids[slot]; }

            public int SlotOf(int id) { return ids.IndexOf(id); }

            public void Arrive(Database.Gift row, Item item)
            {
                if (item == null) return;
                int n = ids.Count;
                Resize(n + 1);
                ids.Add(row.Id);
                expiries.Add(row.SecondsLeft < 0 ? (DateTime?)null : DateTime.UtcNow.AddSeconds(row.SecondsLeft));
                Inventory[n] = item;
                ItemData data = null;
                try { if (row.Data != "{}") data = ItemData.CreateData(row.Data); }
                catch (Exception) { log.WarnFormat("gift {0} has unreadable item data; it is given without", row.Id); }
                Inventory.Data[n] = data;
                UpdateCount++;
            }

            public void Remove(int slot)
            {
                var items = Enumerable.Range(0, Inventory.Length).Where(i => i != slot).Select(i => Inventory[i]).ToArray();
                var datas = Enumerable.Range(0, Inventory.Length).Where(i => i != slot).Select(i => Inventory.Data[i]).ToArray();
                ids.RemoveAt(slot);
                expiries.RemoveAt(slot);
                Resize(items.Length);
                for (int i = 0; i < items.Length; i++)
                {
                    Inventory[i] = items[i];
                    Inventory.Data[i] = datas[i];
                }
                UpdateCount++;
            }

            public int Expire(DateTime now)
            {
                int gone = 0;
                for (int i = expiries.Count - 1; i >= 0; i--)
                    if (expiries[i] != null && expiries[i] <= now) { Remove(i); gone++; }
                return gone;
            }

            public GiftContentPacket Content()
            {
                var now = DateTime.UtcNow;
                return new GiftContentPacket
                {
                    ObjectId = Id,
                    Items = Enumerable.Range(0, Inventory.Length).Select(i => (int)Inventory[i].ObjectType).ToArray(),
                    Datas = Enumerable.Range(0, Inventory.Length).Select(i => Inventory.Data[i] == null ? "{}" : Inventory.Data[i].GetJson()).ToArray(),
                    SecondsLeft = expiries.Select(e => e == null ? -1 : Math.Max(0, (int)Math.Ceiling((e.Value - now).TotalSeconds))).ToArray()
                };
            }
        }

        public class VaultStorage : Container
        {
            public const int Price = 500;
            public const int MaxChests = 31;
            public const float Range = 1f;

            public List<VaultChest> Chests { get; }
            private readonly string[] saved;

            public VaultStorage(RealmManager manager, List<VaultChest> chests, Func<ushort, Item> item)
                : base(manager, 0x0504, null, false, true)
            {
                Chests = chests.Take(MaxChests).ToList();
                saved = new string[MaxChests];
                Resize(Chests.Count * 8);
                for (int c = 0; c < Chests.Count; c++)
                {
                    ushort[] types = Chests[c].Items;
                    ItemData[] datas = Chests[c].Datas;
                    for (int j = 0; j < 8; j++)
                    {
                        Inventory[c * 8 + j] = j < types.Length ? item(types[j]) : null;
                        Inventory.Data[c * 8 + j] = datas != null && j < datas.Length ? datas[j] : null;
                    }
                    saved[c] = Chests[c]._Items + "|" + Chests[c]._Datas;
                }
            }

            protected override bool SlotsAsStats { get { return false; } }

            public void Add(VaultChest chest)
            {
                Chests.Add(chest);
                saved[Chests.Count - 1] = chest._Items + "|" + chest._Datas;
                Resize(Chests.Count * 8);
                UpdateCount++;
            }

            public IEnumerable<VaultChest> TakeChanged()
            {
                var changed = new List<VaultChest>();
                for (int c = 0; c < Chests.Count; c++)
                {
                    var chest = Chests[c];
                    chest._Items = Utils.GetCommaSepString(Enumerable.Range(c * 8, 8)
                        .Select(i => Inventory[i] == null ? (ushort)0xffff : Inventory[i].ObjectType).ToArray());
                    chest._Datas = ItemDataList.GetJson(Enumerable.Range(c * 8, 8).Select(i => Inventory.Data[i]).ToArray());
                    string now = chest._Items + "|" + chest._Datas;
                    if (now == saved[c]) continue;
                    saved[c] = now;
                    changed.Add(chest);
                }
                return changed;
            }

            public VaultContentPacket Content()
            {
                return new VaultContentPacket
                {
                    ObjectId = Id,
                    Items = Enumerable.Range(0, Inventory.Length).Select(i => Inventory[i] == null ? -1 : (int)Inventory[i].ObjectType).ToArray(),
                    Datas = Enumerable.Range(0, Inventory.Length).Select(i => Inventory.Data[i] == null ? "{}" : Inventory.Data[i].GetJson()).ToArray(),
                    UpgradeCost = Chests.Count >= MaxChests ? -1 : Price,
                    UpgradeCurrency = (int)CurrencyType.Gold
                };
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
