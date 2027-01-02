using System;
using System.Linq;
using System.Text.RegularExpressions;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.worlds;
using db;

namespace wServer.networking.handlers
{
    internal class HelloPacketHandler : PacketHandlerBase<HelloPacket>
    {

        public override PacketID ID
        {
            get { return PacketID.Hello; }
        }

        private static readonly log4net.ILog hlog = log4net.LogManager.GetLogger(typeof(HelloPacketHandler));

        private static string Who(Account acc) { return "acc " + acc.AccountId + " '" + acc.Name + "'"; }

        internal static string NeededClientVersion()
        {
            string configured = Program.Settings.GetValue<string>("minClientVersion", "").Trim();
            Version parsed;
            if (configured.Length > 0 && Version.TryParse(configured, out parsed)) return configured;
            string own = Program.ReleaseVersion();
            return Version.TryParse(own, out parsed) ? own : null;
        }

        private const int ContentFailure = 20;

        internal static bool RecentEnough(string have, string needed)
        {
            if (needed == null) return true;
            Version client;
            return !string.IsNullOrEmpty(have) && Version.TryParse(have, out client) && client >= Version.Parse(needed);
        }

        internal static string UpdateText(string needed, string have)
        {
            return "This server needs v" + (needed ?? Program.ReleaseVersion()) + ", you have " + (string.IsNullOrEmpty(have) ? "an older version" : "v" + have) +
                ". You need to use the launcher to update (exaltedsanctum.com).";
        }

        protected override void HandlePacket(Client client, HelloPacket packet)
        {
            if (client.Stage != ProtocalStage.Connected)
            {
                client.Disconnect("Hello sent twice");
                return;
            }
            string needed = NeededClientVersion();
            if (packet.BuildVersion != Client.Version || !RecentEnough(packet.ReleaseVersion, needed))
            {
                SendFailure(client, UpdateText(needed, packet.ReleaseVersion), 4);
                client.Disconnect("Hello rejected: client v" + (string.IsNullOrEmpty(packet.ReleaseVersion) ? "?" : packet.ReleaseVersion) + " protocol '" + packet.BuildVersion +
                    "', server wants v" + needed + " protocol '" + Client.Version + "'");
                return;
            }
            string content = client.Manager.GameData.Plugins.Client.Revision;
            if (content.Length > 0 && packet.ContentRevision != content)
            {
                SendFailure(client, "This server has new content. Close the game and start it again to get it.", ContentFailure);
                client.Disconnect("Hello rejected: content '" + (packet.ContentRevision.Length > 16 ? packet.ContentRevision.Substring(0, 16) : packet.ContentRevision) + "', server has '" + content.Substring(0, 16) + "'");
                return;
            }
            bool legacy = string.IsNullOrEmpty(packet.Secret) && Program.Settings.GetValue<bool>("allowLegacyWorldLogin", "false");
            client.LoginThen(db =>
            {
                string why = null;
                Account found = null;
                if (!string.IsNullOrEmpty(packet.Secret))
                    found = db.ConsumeWorldTicket(packet.Secret, packet.GUID, packet.BuildVersion, packet.GameId, out why);
                else if (legacy)
                {
                    found = db.Verify(packet.GUID, packet.Password);
                    if (found == null) why = "wrong name or password (legacy login)";
                }
                else
                    why = "no world ticket, and password login is off";
                return Tuple.Create(found, why);
            }, (ticket, error) =>
            {
                if (error != null)
                {
                    SendFailure(client, "The server is busy, please try again.");
                    client.Disconnect("Hello failed for world " + packet.GameId + ": the account could not be read (" + error.Message + ")");
                    return;
                }
                Verified(client, packet, ticket.Item1, ticket.Item2);
            });
        }

        private void Verified(Client client, HelloPacket packet, Account acc, string refused)
        {
            if (acc != null && (acc.isBanned || acc.isGuest)) { refused = Who(acc) + (acc.isBanned ? " is banned" : " is a guest"); acc = null; }
            if (acc == null)
            {
                SendFailure(client, "Invalid account.");
                client.Disconnect("Hello rejected for world " + packet.GameId + ": " + refused);
                return;
            }
            string draining = client.Manager.Drain.Refuses(acc.AccountId);
            int handoff = draining != null ? client.Manager.Drain.HandoffPort : 0;
            if (handoff > 0)
            {
                client.Redirect(WorldDrain.ToPartner(handoff), "Hello sent on: " + Who(acc) + " goes to the partner slot (port " + handoff + "), this one drains");
                return;
            }
            if (draining != null)
            {
                SendFailure(client, draining);
                client.Disconnect("Hello rejected: " + Who(acc) + ", the server is draining");
                return;
            }
            if (client.Manager.Clients.Count >= client.Manager.MaxClient && acc.Rank < 6 && !client.Manager.Clients.ContainsKey(acc.AccountId))
            {
                SendFailure(client, "Server Full!");
                client.Disconnect("Hello rejected: " + Who(acc) + ", server full (" + client.Manager.Clients.Count + " clients)");
                return;
            }
            if (acc.Rank < 6 && (acc.Name.Length > 10 || acc.Name.Length < 1 || acc.Name == null || acc.Name.Any(char.IsWhiteSpace) || !Regex.IsMatch(acc.Name, @"^[a-zA-Z]+$", RegexOptions.None, TimeSpan.FromSeconds(1))))
            {
                SendFailure(client, "Invalid account name.");
                client.Disconnect("Hello rejected: " + Who(acc) + ", name not allowed");
                return;
            }
            if (acc.Rank > 7)
            {
                SendFailure(client, "Invalid account.");
                client.Disconnect("Hello rejected: " + Who(acc) + ", rank " + acc.Rank + " above 7");
                return;
            }
            if (acc.isGuest)
            {
                SendFailure(client, "Guests have been disabled, Please register in order to play.", 7);
                client.Disconnect("Hello rejected: " + Who(acc) + " is a guest");
                return;
            }
            CheckInUse(client, packet, acc, 0);
        }

        private const int ReleaseWaitMs = 100, ReleaseWaitTries = 30;

        private void CheckInUse(Client client, HelloPacket packet, Account acc, int tries)
        {
            client.LoginThen(db =>
            {
                int? timeout = null;
                int? held = db.CheckAccountInUse(acc, ref timeout) ? timeout ?? -1 : (int?)null;
                var fresh = held == null ? db.GetAccount(acc.AccountId) : null;
                if (fresh != null && fresh.StoredSeason == 0) SeasonEnd.NothingLeft(acc.AccountId);
                if (fresh != null && fresh.StoredSeason != 0 && (client.SeasonEnded = SeasonEnd.Settle(db, client.Manager, fresh)) != null) fresh = db.GetAccount(acc.AccountId);
                return Tuple.Create(held, fresh);
            }, (read, error) =>
            {
                if (error != null)
                {
                    SendFailure(client, "The server is busy, please try again.");
                    client.Disconnect("Hello failed: " + Who(acc) + ", the account lock could not be read (" + error.Message + ")");
                    return;
                }
                int? inUse = read.Item1;
                if (inUse != null && tries < ReleaseWaitTries && (tries == 0 || Client.ReleasePending(acc.AccountId)))
                {
                    client.LoginAgainAfter(ReleaseWaitMs, () => CheckInUse(client, packet, acc, tries + 1));
                    return;
                }
                if (inUse != null)
                {
                    int? timeout = inUse < 0 ? null : inUse;
                    if (timeout == null)
                    {
                        SendFailure(client, "Account in use.");
                    }
                    else
                    {
                        SendFailure(client, "Account in use. (" + timeout + " seconds until timeout.)");
                    }
                    client.Disconnect("Hello rejected: " + Who(acc) + " in use or locked (timeout " + (timeout?.ToString() ?? "none") + ")");
                    return;
                }
                NotInUse(client, packet, read.Item2 ?? acc);
            });
        }

        private void NotInUse(Client client, HelloPacket packet, Account acc)
        {
            if (packet.Copyright != Client.Copyright || packet._5c2_ != Client._5c2_)
            {
                SendFailure(client, "Invalid Game Client.");
                client.Disconnect("Hello rejected: " + Who(acc) + ", wrong client strings");
                return;
            }
            client.Account = acc;
            if (!client.Manager.TryConnect(client))
            {
                Client old;
                client.Manager.Clients.TryGetValue(acc.AccountId, out old);
                client.Account = null;
                SendFailure(client, "Failed to Connect.");
                client.Disconnect("Hello rejected: " + Who(acc) + " already online here" + (old == null ? "" : " as conn " + old.ConnId));
            }
            else
            {
                World world = client.Manager.GetWorld(packet.GameId);
                if (world == null)
                {
                    SendFailure(client, "Invalid world.");
                    client.Disconnect("Hello rejected: no world " + packet.GameId);
                    return;
                }

                if (world is GameWorld && ((GameWorld)world).Closed)
                    world = GameWorld.Live(world, client.Manager);

                if (wServer.realm.commands.BazaarKick.Refusal(world, acc.AccountId) != null)
                    world = client.Manager.GetWorld(World.NEXUS_ID);

                string entry = EntryRefusal(client.Manager, world, acc);
                if (entry != null)
                {
                    hlog.WarnFormat("Hello: {0} may not enter {1}({2}): {3}; sent to the Nexus", Who(acc), world.Name, world.Id, entry);
                    world = client.Manager.GetWorld(World.NEXUS_ID);
                }

                if (Tutorial.Holds(acc, world))
                {
                    hlog.InfoFormat("Hello: {0} has not finished the Tutorial (stage {1}), the Tutorial instead of {2}", Who(acc), acc.TutorialStage, world.Name);
                    world = client.Manager.GetWorld(World.TUT_ID);
                }

                if (world is Test)
                {
                    if (client.Account.Rank != 7)
                    {
                        SendFailure(client, "Account is not a Mapper!");
                        client.Disconnect("Hello rejected: test world needs rank 7, account has " + client.Account.Rank);
                        return;
                    }
                    if (world.Id == World.TEST_ID)
                    {
                        string error;
                        byte[] wmap = MapStore.Prepare(client.Manager, packet.MapInfo, out error);
                        world = wmap == null ? null : MapStore.OpenTestWorld(client.Manager, wmap);
                        if (world == null)
                        {
                            SendFailure(client, error ?? "The map could not be opened.");
                            client.Disconnect("Hello rejected: test map could not be opened");
                            return;
                        }
                    }
                }
                else if (world.IsLimbo)
                {
                    var limbo = world;
                    client.LoginThen(db => limbo.ReadInstance(db, client), (rows, error) =>
                    {
                        if (error != null)
                        {
                            SendFailure(client, "The server is busy, please try again.");
                            client.Disconnect("Hello failed: " + Who(acc) + ", " + limbo.Name + " could not be read (" + error.Message + ")");
                            return;
                        }
                        client.InstanceData = rows;
                        Enter(client, packet, acc, limbo.GetInstance(client));
                    });
                    return;
                }
                Enter(client, packet, acc, world);
            }
        }

        internal static string EntryRefusal(RealmManager manager, World world, Account acc)
        {
            if (acc.Rank >= 7 || world is Test) return null;
            if (world is PetYard && acc.AccountLevel < ExaltedSanctum.Protocol.AccountLevels.PetYard)
                return "the Pet Yard needs account level " + ExaltedSanctum.Protocol.AccountLevels.PetYard;
            if (world.IsLimbo || world.Id == World.NEXUS_ID || world is Nexus || world is GameWorld || world is Market) return null;
            int sentTo;
            if (manager.Destinations.TryGetValue(acc.AccountId, out sentTo) && sentTo == world.Id) return null;
            return "no Reconnect named it";
        }

        private void Enter(Client client, HelloPacket packet, Account acc, World world)
        {
            if (world.Quarantined)
            {
                hlog.InfoFormat("Hello: {0} was quarantined, {1} goes to the Nexus", world.Name, Who(acc));
                world = client.Manager.GetWorld(World.NEXUS_ID);
            }
            else if (world is GameWorld && ((GameWorld)world).Full)
            {
                hlog.InfoFormat("Hello: {0} is full ({1} players), {2} goes to the Nexus", world.Name, world.Players.Count, Who(acc));
                world = client.Manager.GetWorld(World.NEXUS_ID);
            }
            uint seed = (uint)((long)Environment.TickCount64 * packet.GUID.GetHashCode()) % uint.MaxValue;
            client.Random = new wRandom(seed);
            client.ShotSeed = seed; client.ShotsReceived = 0;
            client.targetInstance = world;
            if (world.Manager == null)
            {
                hlog.InfoFormat("Hello: {0} was removed, {1} goes to the Nexus", world.Name, Who(acc));
                client.targetInstance = world = client.Manager.GetWorld(World.NEXUS_ID);
            }
            if (Tutorial.Holds(acc, world))
                client.targetInstance = world = client.Manager.AddWorld(new Tutorial(false));
            client.targetWorld = world.Id;
            hlog.InfoFormat("Hello accepted: {0} rank {1} -> {2}({3})", client.Describe(), acc.Rank, world.Name, world.Id);
            int wait = 0;
            long handoffAt;
            if (client.Manager.TransferTimes.TryRemove(acc.AccountId, out handoffAt))
                wait = Program.Settings.GetValue<int>("transitionDelayMs", "800") - (int)Math.Min(int.MaxValue, Environment.TickCount64 - handoffAt);

            Action sendMapInfo = () =>
            {
            client.MapInfoMs = LogicTicker.ServerMs;
            client.SendPacket(new MapInfoPacket
            {
                Width = world.Map.Width,
                Height = world.Map.Height,
                Name = world.Name,
                ConMessage = world.ConMessage,
                Seed = seed,
                Background = world.Background,
                Difficulty = WorldLimits.DifficultyThousandths(world),
                AllowTeleport = world.AllowTeleport,
                ShowDisplays = world.ShowDisplays,
                Weatherx = world.Weather,
                Music = world.GetMusic(client.Random),
                ClientXML = client.Manager.GameData.AdditionXml,
                ExtraXML = world.ExtraXML,
                MaxPlayers = WorldLimits.MaxPlayers(world),
                KeyStars = wServer.realm.KeyStars.Configured,
                DungeonMods = world.Modifiers.Text,
                Winter = wServer.realm.Season.WinterActive
            });
            client.AdvanceStage(ProtocalStage.Handshaked);
            client.Entry.MapInfoSent();
            };

            if (wait > 0)
                System.Threading.Tasks.Task.Delay(wait).ContinueWith(_ =>
                {
                    try { sendMapInfo(); }
                    catch (Exception ex) { hlog.Error("Delayed MapInfo failed for " + client.Describe(), ex); }
                });
            else
                sendMapInfo();
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
