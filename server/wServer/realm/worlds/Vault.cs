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

        internal sealed class VaultRows
        {
            public StorageOwner Owner;
            public List<VaultChest> Chests;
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
            var rows = ReadRows(db, new StorageOwner(acc.AccountId, 0), Manager);
            rows.Chests = acc.Vault.Chests;
            try { rows.Levels = db.ReadExaltationLevels(acc.AccountId); }
            catch (Exception e) { log.WarnFormat("the Vault's statues: {0}", e.Message); }
            db.DeleteExpiredGifts(acc.AccountId);
            rows.Spoils = db.ReadGifts(rows.Owner, true);
            return rows;
        }

        internal static VaultRows ReadSeasonal(Database db, StorageOwner owner, RealmManager manager)
        {
            var rows = ReadRows(db, owner, manager);
            rows.Chests = db.ReadOrOpenVault(owner).Chests;
            rows.Spoils = new List<Database.Gift>();
            return rows;
        }

        private static VaultRows ReadRows(Database db, StorageOwner owner, RealmManager manager)
        {
            var rows = new VaultRows { Owner = owner };
            rows.Potions = db.ReadPotions(owner, out rows.PotionSize);
            rows.Gifts = db.ReadGifts(owner);
            db.ReadForgeChest(owner, manager.GameData.ForgeSettings.ChestSlots, out rows.ForgeTypes, out rows.ForgeDatas);
            return rows;
        }

        private void InitVault()
        {
            var rows = client.InstanceData as VaultRows ?? client.ReadNow(db => (VaultRows)ReadInstance(db, client));
            client.InstanceData = null;
            ShowStorage(rows);
            if (rows.Levels != null) GoldStatues(rows.Levels);
            AddEnchanter();
        }

        private StorageOwner owner;

        public override int EnterWorld(Entity entity)
        {
            var player = entity as Player;
            var rows = player?.Client.SeasonVault;
            if (rows != null)
            {
                player.Client.SeasonVault = null;
                foreach (var old in new Entity[] { storage, potions, gifts, forgeChest, spoils }) if (old != null) LeaveWorld(old);
                storage = null; potions = null; gifts = null; forgeChest = null; spoils = null;
                ShowStorage(rows);
            }
            return base.EnterWorld(entity);
        }

        private void ShowStorage(VaultRows rows)
        {
            owner = rows.Owner;
            for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                    if (Map[x, y].Region == TileRegion.Vault && storage == null)
                    {
                        storage = new VaultStorage(Manager, rows.Chests, SavedItem);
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
            spoils = new GiftStorage(Manager, rows.Spoils, SavedItem, GiftStorage.SpoilsType);
            spoils.Move(44.5f, 62.5f);
            EnterWorld(spoils);
        }

        private void AddEnchanter()
        {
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
            Item item = Manager.GameData.SavedItem(type);
            if (item != null || type == 0xffff) return item;
            log.WarnFormat("a vault chest of account {0} holds unknown item type 0x{1:x4}; the slot is emptied", account?.AccountId, type);
            return null;
        }

        public VaultStorage Storage { get { return storage; } }

        private const string ByItemOnly = "Can only be expanded by item";

        public void AddStorage(Player player)
        {
            string refusal = null;
            if (storage == null || player.Dist(storage) > VaultStorage.Range) refusal = "Stand at the Vault Chest to add storage.";
            else if (player.Seasonal) refusal = ByItemOnly;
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
                VaultChest chest;
                int left = db.BuyChest(acc, VaultStorage.Price, out chest);
                return Tuple.Create(left, chest);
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
            player.DatabaseStep(db => db.UpgradeForgeChest(owner, price, from, to), (left, error) =>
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
            else if (player.Seasonal) refusal = ByItemOnly;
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
            player.DatabaseStep(db => db.UpgradePotionRack(owner, price, from, to), (left, error) =>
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

        public bool ExpandPotionRack(int slots)
        {
            if (potions == null || potions.Inventory.Length + slots > Database.PotionSlots) return false;
            potions.Expand(slots);
            return true;
        }

        public bool HasPotionRack { get { return potions != null; } }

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

        private int potionsOwed = -1, forgeOwed = -1, storageOwed = -1;

        internal bool OweChangedRows(networking.Client c)
        {
            if (storage == null || c == null || account == null) return false;
            bool any = false;
            var owner = this.owner;
            if (potions != null && potions.UpdateCount != potionsOwed)
            {
                potionsOwed = potions.UpdateCount;
                var now = potions.Types();
                if (potions.TakeChanged(now)) { c.Owe("potions", db => db.SavePotions(owner, now)); any = true; }
            }
            if (forgeChest != null && forgeChest.UpdateCount != forgeOwed)
            {
                forgeOwed = forgeChest.UpdateCount;
                int[] types; ItemData[] datas;
                if (forgeChest.TakeChanged(out types, out datas)) { c.Owe("forgechest", db => db.SaveForgeChest(owner, types, datas)); any = true; }
            }
            if (storage.UpdateCount != storageOwed)
            {
                storageOwed = storage.UpdateCount;
                foreach (var chest in storage.TakeChanged())
                {
                    var row = new VaultChest { ChestId = chest.ChestId, _Items = chest._Items, _Datas = chest._Datas };
                    c.Owe("chest " + row.ChestId, db => db.SaveChest(owner.AccountId, row));
                    any = true;
                }
            }
            return any;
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
                if (OweChangedRows(plr.Client)) plr.Client.Save();
                if (potions != null && potions.UpdateCount != potionsSent)
                {
                    potionsSent = potions.UpdateCount;
                    plr.Client.SendPacket(potions.Content());
                }
                if (forgeChest != null && forgeChest.UpdateCount != forgeSent)
                {
                    forgeSent = forgeChest.UpdateCount;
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
                    plr.Client.SendPacket(storage.Content());
                }
            }
        }

        public void GiftArrived(Database.Gift gift)
        {
            gifts?.Arrive(gift, SavedItem(gift.Type));
        }

        public void SpoilsArrived(Database.Gift gift)
        {
            if (owner.Season == 0) spoils?.Arrive(gift, SavedItem(gift.Type));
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
