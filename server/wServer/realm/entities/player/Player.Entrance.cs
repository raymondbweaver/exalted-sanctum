using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool entrancePlayed;

        private int EntranceToPlay
        {
            get
            {
                int type = Client?.Character?.Entrance ?? EntranceRules.Default;
                return type == EntranceRules.Default || Manager.GameData.Entrances.Get(type) == null ? EntranceRules.Default : type;
            }
        }

        private void ExportEntranceStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.EntranceArriving] = StatBox.Int(entrancePlayed ? EntranceRules.Default : EntranceToPlay);
        }

        public void Arrived()
        {
            if (entrancePlayed || Owner == null) return;
            entrancePlayed = true;
            int type = EntranceToPlay;
            if (type == EntranceRules.Default) return;
            UpdateCount++;
            Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType)EntranceRules.ShowEffect,
                TargetId = Id,
                PosA = new Position { X = X, Y = Y },
                Color = new ARGB((uint)type)
            }, null);
        }

        public void EntranceRequest(byte mode, int type)
        {
            int accId = AccountId;
            if (mode == EntranceRules.List)
            {
                DatabaseStep(db => db.ReadOwnedEntrances(accId), (owned, error) => EntranceAnswer(mode, error == null, type, "", owned));
                return;
            }
            if (!AtWardrobe) { EntranceAnswer(mode, false, type, "You can only change entrances at the Wardrobe.", null); return; }
            var def = Manager.GameData.Entrances.Get(type);
            if (mode == EntranceRules.Choose)
            {
                if (type != EntranceRules.Default && def == null) { EntranceAnswer(mode, false, type, "That is not an entrance.", null); return; }
                int charId = Client.Character.CharacterId;
                DatabaseStep(db =>
                {
                    var owned = db.ReadOwnedEntrances(accId);
                    if (type != EntranceRules.Default && !owned.Contains(type)) return null;
                    db.SetCharacterEntrance(accId, charId, type);
                    return owned;
                }, (owned, error) =>
                {
                    if (error != null) { EntranceAnswer(mode, false, type, "The entrance could not be saved.", null); return; }
                    if (owned == null) { EntranceAnswer(mode, false, type, "You do not own this entrance.", null); return; }
                    Client.Character.Entrance = type;
                    EntranceAnswer(mode, true, type, "", owned);
                });
                return;
            }
            if (mode != EntranceRules.Buy) return;
            if (def == null || !def.InWardrobe) { EntranceAnswer(mode, false, type, "That is not an entrance.", null); return; }
            Account acc = Client.Account;
            DatabaseStep(db =>
            {
                if (db.ReadOwnedEntrances(accId).Contains(type)) return -2;
                int left = db.TrySpend(acc, false, def.Price);
                if (left >= 0) db.AddOwnedEntrance(accId, type);
                return left;
            }, (left, error) =>
            {
                if (error != null) { EntranceAnswer(mode, false, type, "The purchase failed.", null); return; }
                if (left == -2) { EntranceAnswer(mode, false, type, "Entrance purchase failed. Player already owns entrance.", null); return; }
                if (left < 0) { EntranceAnswer(mode, false, type, "You do not have enough Gold.", null); return; }
                Credits = acc.Credits = left;
                UpdateCount++;
                DatabaseStep(db => db.ReadOwnedEntrances(accId), (owned, e2) => EntranceAnswer(mode, true, type, def.Name + " has been added to your Wardrobe!", owned));
            });
        }

        private void EntranceAnswer(byte mode, bool ok, int type, string text, HashSet<int> owned)
        {
            if (Owner == null) return;
            Client.SendPacket(new EntranceResultPacket
            {
                Mode = mode, Success = ok, Type = type, Message = text, Chosen = Client.Character.Entrance,
                Owned = owned == null ? null : owned.OrderBy(t => t).ToArray()
            });
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
