using System;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool resurrecting;

        private bool CheckResurrection()
        {
            for (int i = 0; i < 4; i++)
            {
                Item item = Inventory[i];
                if (item == null || !item.Resurrects) continue;

                HP = Stats[0] + Stats[0];
                MP = Stats[1] + Stats[1];
                Inventory[i] = null;
                Inventory.Data[i] = null;
                foreach (Player player in Owner.Players.Values)
                    player.SendInfo(string.Format("{0}'s {1} breaks and he disappears", Name, item.ObjectId));

                client.Reconnect(new ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = World.NEXUS_ID,
                    Name = "Nexus",
                    Key = Empty<byte>.Array,
                });
                newbieTime += 1000;

                resurrecting = true;
                return true;
            }
            return false;
        }

        private int GenerateGravestone()
        {
            int tier = WardrobeTabRules.Tier(Level, GetMaxed().Count);
            int objType = Manager.GameData.Wardrobe.GraveObject(graveChoice, tier, gravesOwned);
            if (objType == 0 || !Manager.GameData.ObjectDescs.ContainsKey((ushort)objType)) objType = 0x0723 + Math.Min(tier, 8);
            int? time = WardrobeTabRules.LifetimeMs(tier);
            var obj = new StaticObject(Manager, (ushort)objType, time, true, time != null, false);
            obj.Move(X, Y);
            obj.Name = Name;
            Owner.EnterWorld(obj);
            return objType;
        }

        public bool CompareName(string name)
        {
            string rn = name.ToLower();
            if (rn.Split(' ')[0].StartsWith('[') || Name.Split(' ').Length == 1)
                if (Name.ToLower().StartsWith(rn)) return true;
                else return false;
            if (Name.Split(' ')[1].ToLower().StartsWith(rn)) return true;
            return false;
        }

        public void Death(string killer)
        {
            if (client.Stage == ProtocalStage.Disconnected || resurrecting || isDead)
                return;
            if (exitAccepted) return;

            isDead = true;

            switch (Owner.Name)
            {
                case "Editor":
                    Owner.BroadcastPacket(new TextPacket
                    {
                        BubbleTime = 0,
                        Stars = -1,
                        Name = "",
                        Text = Name + " was eliminated by " + killer
                    }, null);
                    HP = Stats[0] + Stats[0];
                    MP = Stats[1] + Stats[1];
                    client.Reconnect(new ReconnectPacket
                    {
                        Host = "",
                        Port = Program.Port,
                        GameId = World.NEXUS_ID,
                        Name = "Nexus",
                        Key = Empty<byte>.Array,
                    });
                    return;
                case "Nexus":
                    HP = Stats[0] + Stats[0];
                    MP = Stats[1] + Stats[1];
                    client.Disconnect("died in the Nexus, killed by " + killer);
                    return;
            }
            if (CheckResurrection())
                return;

            RemoveActivePet();

            if (client.Character.Dead)
            {
                client.Disconnect("died, but the character was already dead");
                return;
            }

            int grave = GenerateGravestone();
            if (killer != "" && killer != "Unknown" && killer != "???")
            {
                Owner.BroadcastPacket(new TypedNotificationPacket
                {
                    Type = NoticeType.PlayerDeath,
                    Text = Name,
                    Extra = killer,
                    A = Level,
                    B = grave
                }, null);
            }
            try
            {
                log.InfoFormat("Character died: {0} level {1} fame {2}, killed by {3}", client.Describe(), Level, Fame, killer);
                client.Character.Dead = true;
                heldChest = null;
                long alxpBefore = AccountXpBefore();
                var buried = EarnDeathAccountXp();
                SaveToCharacter();
                var acc = client.Account;
                var dead = client.Character.Snapshot();
                var gameData = client.Manager.GameData;
                var who = client;
                Client.QueueDatabaseWrite(db => { who.WriteTrades(db); db.Death(gameData, acc, dead, killer); buried(); }, error =>
                {
                    if (error != null)
                        log.ErrorFormat("Death write failed for {0}, killed by {1}: {2}; {3} ({4}: {5})", who.Describe(), killer.Length > 40 ? killer.Substring(0, 40) + "..." : killer,
                            "no grave and no fame", error is UncertainWriteException ? "it may or may not have been written (the COMMIT failed)" : "nothing was written, the character stays alive at its last save",
                            error.GetType().Name, error.Message);
                });
                var death = new DeathPacket
                {
                    AccountId = AccountId,
                    CharId = dead.CharacterId,
                    Killer = killer,
                    AlxpBefore = alxpBefore,
                    AlxpAfter = AccountXp
                };
                Client.QueueAfterDatabaseWork(() =>
                {
                    client.SendPacket(death);
                    System.Threading.Tasks.Task.Delay(1000).ContinueWith(_ => client.Disconnect("died, killed by " + killer));
                });
                Owner.LeaveWorld(this);
            }
            catch (Exception e)
            {
                log.Error("Death failed for " + client.Describe() + ", killed by " + killer, e);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
