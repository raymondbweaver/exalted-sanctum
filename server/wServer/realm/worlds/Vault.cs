using System;
using System.Collections.Generic;
using System.Linq;
using db;
using log4net;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.networking.svrPackets;

namespace wServer.realm.worlds
{
    public partial class Vault : World
    {
        public override bool IsPrivate { get { return true; } }
        private static readonly ILog log = LogManager.GetLogger(typeof(Vault));
        private readonly Client client;
        private readonly Account account;

        private VaultStorage storage;
        private PotionStorage potions;
        private GiftStorage gifts;
        private GiftStorage spoils;
        private int potionsSent = -1;
        private int giftsSent = -1;
        private int spoilsSent = -1;
        private bool spoilsWarned;
        private DateTime nextExpiry = DateTime.MinValue;
        private ForgeStorage forgeChest;
        public ForgeStorage ForgeChest { get { return forgeChest; } }
        private int forgeSent = -1;
        private bool potionBuying, forgeBuying;
        private int sentCount = -1;

        public const string VAULTMAP = "wServer.realm.worlds.vault.jm";

        public Vault(bool isLimbo, Client client = null)
        {
            Id = VAULT_ID;
            Name = "Vault";
            Background = 2;
            Difficulty = 0;
            IsLimbo = isLimbo;
            SetMusic("Vault");
            SetRemovalMS(60 * 1000);
            SightRadius = ExtendedSightRadius;

            this.client = client;
            account = client?.Account;
        }

        protected override void Init()
        {
            if (!IsLimbo)
            {
                LoadMap(VAULTMAP, MapType.Json);
                VaultFloor.Redraw(this, wServer.logic.Behavior.Random);
                InitVault();
            }
        }

        private sealed class VaultRows
        {
            public ushort[] Potions;
            public int PotionSize;
            public List<Database.Gift> Gifts, Spoils;
            public int[] ForgeTypes;
            public ItemData[] ForgeDatas;
            public IDictionary<int, int[]> Levels;
        }

        public override object ReadInstance(Database db, Client client)
        {
            var acc = client.Account;
            var rows = new VaultRows();
            rows.Potions = db.ReadPotions(acc, out rows.PotionSize);
            rows.Gifts = db.ReadGifts(acc.AccountId);
            db.ReadForgeChest(acc.AccountId, Manager.GameData.ForgeSettings.ChestSlots, out rows.ForgeTypes, out rows.ForgeDatas);
            try { rows.Levels = db.ReadExaltationLevels(acc.AccountId); }
            catch (Exception e) { log.WarnFormat("the Vault's statues: {0}", e.Message); }
            db.DeleteExpiredGifts(acc.AccountId);
            rows.Spoils = db.ReadGifts(acc.AccountId, true);
            return rows;
        }

        private void InitVault()
        {
            var rows = client.InstanceData as VaultRows ?? client.ReadNow(db => (VaultRows)ReadInstance(db, client));
            client.InstanceData = null;
            for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                    if (Map[x, y].Region == TileRegion.Vault && storage == null)
                    {
                        storage = new VaultStorage(Manager, client.Account.Vault.Chests, SavedItem);
                        storage.Move(x + 0.5f, y + 0.5f);
                        EnterWorld(storage);
                    }
                    else if (Map[x, y].Region == TileRegion.Potion_Chest && potions == null)
                    {
                        potions = new PotionStorage(Manager, rows.Potions, rows.PotionSize, SavedItem);
                        potions.Move(x + 0.5f, y + 0.5f);
                        EnterWorld(potions);
                    }
                    else if (Map[x, y].Region == TileRegion.Gifting_Chest && gifts == null)
                    {
                        gifts = new GiftStorage(Manager, rows.Gifts, SavedItem);
                        gifts.Move(x + 0.5f, y + 0.5f);
                        EnterWorld(gifts);
                    }
                    else if (Map[x, y].Region == TileRegion.Forge_Chest && forgeChest == null)
                    {
                        forgeChest = new ForgeStorage(Manager, rows.ForgeTypes, rows.ForgeDatas, SavedItem);
                        forgeChest.Move(x + 0.5f, y + 0.5f);
                        EnterWorld(forgeChest);
                    }
            if (storage == null)
                log.Error("the Vault map has no Vault region: no Vault Chest");
            if (rows.Levels != null) GoldStatues(rows.Levels);
            spoils = new GiftStorage(Manager, rows.Spoils, SavedItem, GiftStorage.SpoilsType);
            spoils.Move(44.5f, 62.5f);
            EnterWorld(spoils);
            ushort enchanter;
            if (Manager.GameData.IdToObjectType.TryGetValue(Player.EnchanterObject, out enchanter))
            {
                var npc = new StaticObject(Manager, enchanter, null, true, false, false);
                npc.Move(49.5f, 53.5f);
                EnterWorld(npc);
            }
            foreach (var id in new[] { "New Enchanter Ritual Circle", "New Enchanter Enchanting Sword" })
            {
                ushort type;
                if (!Manager.GameData.IdToObjectType.TryGetValue(id, out type)) continue;
                var o = new StaticObject(Manager, type, null, true, false, false);
                o.Move(50.5f, 53.5f);
                EnterWorld(o);
            }
        }

        public void GoldStatues(IDictionary<int, int[]> levels)
        {
            var data = Manager.GameData;
            foreach (var o in StaticObjects.Values)
            {
                string id = o.ObjectDesc != null ? o.ObjectDesc.ObjectId : "";
                if (!id.StartsWith("destnex ") || !id.EndsWith(" Grave")) continue;
                ushort cls;
                int[] l;
                bool gold = data.IdToObjectType.TryGetValue(id.Substring(8, id.Length - 14), out cls) && levels.TryGetValue(cls, out l)
                            && l.All(v => v >= data.Exaltations.MaxLevel);
                if (o.AltTextureIndex != (gold ? 1 : 0)) { o.AltTextureIndex = gold ? 1 : 0; o.UpdateCount++; }
            }
        }

        private Item SavedItem(ushort type)
        {
            Item item;
            if (type == 0xffff) return null;
            if (Manager.GameData.Items.TryGetValue(type, out item)) return item;
            log.WarnFormat("a vault chest of account {0} holds unknown item type 0x{1:x4}; the slot is emptied", account?.AccountId, type);
            return null;
        }

        public VaultStorage Storage { get { return storage; } }

        public void AddStorage(Player player)
        {
            string refusal = null;
            if (storage == null || player.Dist(storage) > VaultStorage.Range) refusal = "Stand at the Vault Chest to add storage.";
            else if (storage.Chests.Count >= VaultStorage.MaxChests) refusal = "Your Vault is as big as it gets.";
            else if (!player.NameChosen) refusal = "Not enough Gold";
            if (refusal != null)
            {
                player.Client.SendPacket(new BuyResultPacket { Result = refusal == "Not enough Gold" ? 3 : 1, Message = refusal });
                return;
            }
            Account acc = player.Client.Account;
            player.DatabaseStep(db =>
            {
                int left = db.TrySpend(acc, false, VaultStorage.Price);
                return left < 0 ? Tuple.Create(left, (VaultChest)null) : Tuple.Create(left, db.CreateChest(acc));
            }, (bought, error) =>
            {
                if (error != null || bought.Item1 < 0)
                {
                    player.Client.SendPacket(new BuyResultPacket { Result = error != null ? 1 : 3, Message = error != null ? "The Vault is busy, try again." : "Not enough Gold" });
                    return;
                }
                player.Credits = acc.Credits = bought.Item1;
                player.UpdateCount++;
                storage.Add(bought.Item2);
                player.Client.SendPacket(new BuyResultPacket { Result = 0, Message = "New vault chest unlocked successfully!" });
            });
        }

        public void AddForgeStorage(Player player)
        {
            string refusal = null;
            if (forgeChest == null || player.Dist(forgeChest) > VaultStorage.Range) refusal = "Stand at the Forge Chest to add storage.";
            else if (forgeChest.Full) refusal = "Your Materials Storage is as big as it gets.";
            else if (forgeBuying) refusal = "The Vault is busy, try again.";
            else if (!player.NameChosen) refusal = "Not enough Gold";
            if (refusal != null)
            {
                player.Client.SendPacket(new BuyResultPacket { Result = refusal == "Not enough Gold" ? 3 : 1, Message = refusal });
                return;
            }
            Account acc = player.Client.Account;
            int price = Manager.GameData.ForgeSettings.ChestUpgradeCost;
            int from = forgeChest.Inventory.Length, to = forgeChest.NextSize;
            forgeBuying = true;
            player.DatabaseStep(db => db.UpgradeForgeChest(acc.AccountId, price, from, to), (left, error) =>
            {
                forgeBuying = false;
                if (error != null || left < 0)
                {
                    player.Client.SendPacket(new BuyResultPacket { Result = left == -1 && error == null ? 3 : 1, Message = left == -1 && error == null ? "Not enough Gold" : "The Vault is busy, try again." });
                    return;
                }
                player.Credits = acc.Credits = left;
                player.UpdateCount++;
                if (forgeChest.Inventory.Length == from) forgeChest.Grow();
                player.Client.SendPacket(new BuyResultPacket { Result = 0, Message = "New material chest unlocked successfully!" });
            });
        }

        public void AddPotionStorage(Player player)
        {
            string refusal = null;
            if (potions == null || player.Dist(potions) > VaultStorage.Range) refusal = "Stand at the Potion Rack to add storage.";
            else if (potions.Full) refusal = "Your Potion Rack is as big as it gets.";
            else if (potionBuying) refusal = "The Vault is busy, try again.";
            else if (!player.NameChosen) refusal = "Not enough Gold";
            if (refusal != null)
            {
                player.Client.SendPacket(new BuyResultPacket { Result = refusal == "Not enough Gold" ? 3 : 1, Message = refusal });
                return;
            }
            Account acc = player.Client.Account;
            int price = Manager.GameData.PotionRackUpgradeCost;
            int from = potions.Inventory.Length, to = potions.NextSize;
            potionBuying = true;
            player.DatabaseStep(db => db.UpgradePotionRack(acc, price, from, to), (left, error) =>
            {
                potionBuying = false;
                if (error != null || left < 0)
                {
                    player.Client.SendPacket(new BuyResultPacket { Result = left == -1 && error == null ? 3 : 1, Message = left == -1 && error == null ? "Not enough Gold" : "The Vault is busy, try again." });
                    return;
                }
                player.Credits = acc.Credits = left;
                player.UpdateCount++;
                if (potions.Inventory.Length == from) potions.Grow();
                player.Client.SendPacket(new BuyResultPacket { Result = 0, Message = "" });
            });
        }

        public bool UnlockForgeChest()
        {
            if (forgeChest == null || forgeChest.Full) return false;
            forgeChest.Grow();
            return true;
        }

        public bool HasForgeChest { get { return forgeChest != null; } }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Vault(false, client));
        }

        internal void SaveChangedRows(networking.Client c)
        {
            if (storage == null || c == null || account == null) return;
            if (potions != null) { var now = potions.Types(); if (potions.TakeChanged(now)) c.QueueDatabaseOperation(db => db.SavePotions(account, now)); }
            int[] types; ItemData[] datas;
            if (forgeChest != null && forgeChest.TakeChanged(out types, out datas)) c.QueueDatabaseOperation(db => db.SaveForgeChest(account.AccountId, types, datas));
            foreach (var chest in storage.TakeChanged())
            {
                var row = new VaultChest { ChestId = chest.ChestId, _Items = chest._Items, _Datas = chest._Datas };
                c.QueueDatabaseOperation(db => db.SaveChest(account, row));
            }
        }

        public override void LeaveWorld(Entity entity)
        {
            var plr = entity as Player;
            if (plr != null && plr.Client != null && plr.AccountId == account?.AccountId) SaveChangedRows(plr.Client);
            base.LeaveWorld(entity);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            TickTalk(time);
            if (storage == null) return;

            int count = 0;
            foreach (var plr in Players.Values)
            {
                if (++count > 1)
                {
                    plr.Client.Disconnect("same account twice in one vault");
                    continue;
                }
                bool chestSaved = false;
                if (potions != null && potions.UpdateCount != potionsSent)
                {
                    potionsSent = potions.UpdateCount;
                    var now = potions.Types();
                    if (potions.TakeChanged(now)) { plr.Client.QueueDatabaseOperation(db => db.SavePotions(account, now)); chestSaved = true; }
                    plr.Client.SendPacket(potions.Content());
                }
                if (forgeChest != null && forgeChest.UpdateCount != forgeSent)
                {
                    forgeSent = forgeChest.UpdateCount;
                    int[] types; ItemData[] datas;
                    if (forgeChest.TakeChanged(out types, out datas))
                    {
                        plr.Client.QueueDatabaseOperation(db => db.SaveForgeChest(account.AccountId, types, datas));
                        chestSaved = true;
                    }
                    plr.Client.SendPacket(forgeChest.Content());
                }
                if (gifts != null && gifts.UpdateCount != giftsSent)
                {
                    giftsSent = gifts.UpdateCount;
                    plr.Client.SendPacket(gifts.Content());
                }
                if (spoils != null) TickSpoils(plr);
                if (storage.UpdateCount != sentCount)
                {
                    sentCount = storage.UpdateCount;
                    foreach (var chest in storage.TakeChanged())
                    {
                        var row = new VaultChest { ChestId = chest.ChestId, _Items = chest._Items, _Datas = chest._Datas };
                        plr.Client.QueueDatabaseOperation(db => db.SaveChest(account, row));
                        chestSaved = true;
                    }
                    plr.Client.SendPacket(storage.Content());
                }
                if (chestSaved) plr.Client.Save();
            }
        }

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

        public void GiftArrived(Database.Gift gift)
        {
            gifts?.Arrive(gift, SavedItem(gift.Type));
        }

        public void SpoilsArrived(Database.Gift gift)
        {
            spoils?.Arrive(gift, SavedItem(gift.Type));
        }

        private void TickSpoils(Player plr)
        {
            var now = DateTime.UtcNow;
            if (now >= nextExpiry)
            {
                nextExpiry = now.AddSeconds(1);
                if (spoils.Expire(now) > 0)
                {
                    int accId = account.AccountId;
                    plr.Client.QueueDatabaseOperation(db => db.DeleteExpiredGifts(accId));
                }
            }
            if (spoils.UpdateCount != spoilsSent)
            {
                spoilsSent = spoils.UpdateCount;
                plr.Client.SendPacket(spoils.Content());
            }
            if (!spoilsWarned && spoils.Expires)
            {
                spoilsWarned = true;
                plr.SendInfo(GiftStorage.CleanupNotice);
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
// Last modified by raymond at 2:02 AM EST December 21st, 2026
