using System;
using db;
using Char = db.Char;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class LoadPacketHandler : PacketHandlerBase<LoadPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Load; }
        }

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(LoadPacketHandler));

        internal static bool OutOfOrder(Client client, string what)
        {
            if (client.Stage == ProtocalStage.Handshaked && client.Character == null && !client.CharacterReserved && client.Player == null) return false;
            client.Disconnect(what + " out of order (stage " + client.Stage + (client.Character != null ? ", a character already loaded" : "") + ")");
            return true;
        }

        protected override void HandlePacket(Client client, LoadPacket packet)
        {
            if (OutOfOrder(client, "Load")) return;
            client.Entry.LoadReceived();
            var acc = client.Account;
            int charId = packet.CharacterId;
            var forge = client.Manager.GameData.ForgeSettings;
            client.LoginThen(db =>
            {
                if (!db.ReserveCharacter(acc, charId)) throw new AccountHeldException();
                if (!client.MarkCharacterReserved())
                {
                    db.UnlockAccount(acc);
                    return null;
                }
                db.CountLoginDay(acc.AccountId, LoginCalendarList.Today);
                if (db.ClaimHeldChest(acc.AccountId, charId))
                    log.InfoFormat("Character {0} of account {1} was saved with a held chest: it is in the Gift Chest", charId, acc.AccountId);
                var chr = db.LoadCharacter(acc, charId);
                if (chr != null) acc.CharacterSeason = chr.Season;
                var pre = chr != null && !chr.Dead && !acc.isBanned ? PlayerPreload.Read(db, acc, chr.ObjectType, forge, chr.CharacterId) : null;
                client.ReadSeasonVault(db);
                return Tuple.Create(chr, pre);
            }, (loaded, error) => Loaded(client, packet, loaded?.Item1, loaded?.Item2, error));
        }

        private void Loaded(Client client, LoadPacket packet, Char chr, PlayerPreload pre, Exception error)
        {
            client.Entry.Loaded();
            if (error != null)
            {
                SendFailure(client, error is AccountHeldException ? "Account in use." : "Failed to load character.");
                client.Disconnect("load failed: " + error.GetType().Name + ": " + error.Message);
                return;
            }
            client.Character = chr;
            if (client.Character != null)
            {
                if (client.Character.Dead || client.Account.isBanned)
                {
                    SendFailure(client, "Character is dead.");
                    client.Disconnect("load refused: " + (client.Character.Dead ? "character is dead" : "account banned"));
                }
                else if (!client.Manager.GameData.ObjectTypeToElement.ContainsKey((ushort)client.Character.ObjectType))
                {
                    SendFailure(client, "Failed to load character.");
                    client.Disconnect("load refused: class 0x" + client.Character.ObjectType.ToString("x4") + " is no class of the data; run tools/typeids/migrate-db.ps1");
                }
                else
                {
                    client.Preload = pre;
                    log.InfoFormat("Character loaded: {0} class {1} level {2}", client.Describe(), ClassName(client, client.Character.ObjectType), client.Character.Level);
                    client.EnterWorldThenReady(client.EntryWorld());
                }
            }
            else
            {
                SendFailure(client, "Failed to load character.");
                client.Disconnect("load refused: no character " + packet.CharacterId + " on this account");
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
