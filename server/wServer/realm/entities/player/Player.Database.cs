using System;
using System.Collections.Generic;
using db;
using Char = db.Char;
using ExaltedSanctum.Protocol;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private int databaseSteps;
        private Queue<Action> afterDatabase;
        private List<Action> whenSettled;
        private int giftsOwed;

        internal bool AwaitingDatabase { get { return databaseSteps > 0; } }

        internal void WhenSettled(Action action)
        {
            if (whenSettled == null) whenSettled = new List<Action>();
            whenSettled.Add(action);
        }

        internal void DatabaseStep<T>(Func<Database, T> work, Action<T, Exception> apply)
        {
            databaseSteps++;
            client.DatabaseThen(work, (result, error) =>
            {
                try { apply(result, error); }
                catch (Exception e) { log.Error("Database step of " + client.Describe() + " failed on the logic thread", e); }
                finally
                {
                    databaseSteps--;
                    RunAfterDatabase();
                }
            });
        }

        internal void WhenIdle(Action request)
        {
            if (databaseSteps == 0 && (afterDatabase == null || afterDatabase.Count == 0)) { request(); return; }
            if (afterDatabase == null) afterDatabase = new Queue<Action>();
            if (afterDatabase.Count >= networking.TransportLimits.AfterDatabase)
            {
                if (afterDatabase.Count == networking.TransportLimits.AfterDatabase)
                {
                    log.WarnFormat("{0} has {1} requests waiting for the database (afterDatabase): disconnecting", client.Describe(), afterDatabase.Count);
                    networking.TransportLimits.Floods++;
                    afterDatabase.Enqueue(null);
                    client.Disconnect("requests waiting for the database over " + networking.TransportLimits.AfterDatabase);
                }
                return;
            }
            afterDatabase.Enqueue(request);
        }

        private void RunAfterDatabase()
        {
            while (databaseSteps == 0 && afterDatabase != null && afterDatabase.Count > 0)
            {
                var next = afterDatabase.Dequeue();
                if (next == null) continue;
                try { next(); }
                catch (Exception e) { log.Error("Request of " + client.Describe() + " that waited for the database failed", e); }
            }
            while (databaseSteps == 0 && whenSettled != null && whenSettled.Count > 0)
            {
                var next = whenSettled[0];
                whenSettled.RemoveAt(0);
                try { next(); }
                catch (Exception e) { log.Error("Ending the session of " + client.Describe() + " failed", e); }
            }
        }

        internal Char SavedNow()
        {
            SaveToCharacter();
            return client.Character.Snapshot();
        }

        internal void GiveOrGift(Item item, ItemData data, int slot = -1, int heldChestOf = 0)
        {
            if (Owner != null && slot >= 0 && slot < Inventory.Length && Inventory[slot] == null && this.AuditItem(item, slot))
            {
                Inventory[slot] = item;
                Inventory.Data[slot] = data;
                UpdateCount++;
                return;
            }
            if (Owner != null)
                for (int i = 4; i < Inventory.Length; i++)
                    if (Inventory[i] == null && this.AuditItem(item, i))
                    {
                        Inventory[i] = item;
                        Inventory.Data[i] = data;
                        UpdateCount++;
                        return;
                    }
            var storage = Storage;
            string json = data == null ? null : data.GetJson();
            log.WarnFormat("{0}: no room for {1}, sent to the Gift Chest", client.Describe(), item.ObjectId);
            if (heldChestOf > 0)
                client.QueueDatabaseOperation(db => db.GiftHeldChest(storage, heldChestOf, item.ObjectType, json));
            else if (client.SavesClosed)
                client.QueueDatabaseOperation(db => db.AddGift(storage, item.ObjectType, json));
            else
                client.SaveWith("gift " + ++giftsOwed, db => db.AddGift(storage, item.ObjectType, json));
        }
    }

    internal sealed class PlayerPreload
    {
        public List<int> Locked, Ignored;
        public ExaltationProgress Exaltations;
        public Dictionary<int, int[]> ClassExaltations;
        public HashSet<int> OwnedPetSkins;
        public HashSet<int> OwnedEmotes;
        public string EmotePresets;
        public string Accelerators;
        public int Gifts = -1;
        public ForgeState Forge;
        public string ForgeError;
        public Database.WardrobeTabsRow WardrobeTabs;
        public Dictionary<int, long> AccountCounters;
        public DustState Dust;
        public string DustError;

        public static PlayerPreload Read(Database db, Account acc, int classType, ForgeSettings forge, int charId = 0)
        {
            var p = new PlayerPreload();
            int accId = acc.AccountId;
            var storage = acc.Storage;
            p.Locked = acc.Locked;
            p.Ignored = acc.Ignored;
            var row = db.ReadAccountPreload(accId);
            try
            {
                p.Exaltations = db.ReadExaltations(accId, classType);
                p.ClassExaltations = db.ReadExaltationLevels(accId);
                p.OwnedPetSkins = row != null ? row.PetSkins : db.ReadOwnedPetSkins(accId);
            }
            catch (Exception) { p.Exaltations = null; }
            try { p.Gifts = db.CountGifts(storage); } catch { }
            try
            {
                p.OwnedEmotes = row != null ? row.Emotes : db.ReadOwnedEmotes(accId);
                p.EmotePresets = row != null ? row.EmotePresets : db.ReadEmotePresets(accId);
            }
            catch { }
            try { p.Accelerators = row != null ? row.Accelerators : db.ReadAccelerators(accId); } catch { }
            try { p.Forge = db.ReadForge(storage, forge); } catch (Exception e) { p.ForgeError = e.GetType().Name + ": " + e.Message; }
            try { p.WardrobeTabs = row != null ? row.WardrobeTabs : db.ReadWardrobeTabs(accId); } catch { }
            try { p.Dust = db.ReadDust(storage); } catch (Exception e) { p.DustError = e.GetType().Name + ": " + e.Message; }
            try { p.AccountCounters = db.ReadAccountCounters(accId, charId); } catch { }
            return p;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
