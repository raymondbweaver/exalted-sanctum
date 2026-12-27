using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler : PacketHandlerBase<UsePortalPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.UsePortal; }
        }

        protected override void HandlePacket(Client client, UsePortalPacket packet)
        {
            if (client.Player == null || client.Player.Owner == null || client.Player.connecting_Paused == 1) return;
            if (HasTeleporters(client.Player.Owner))
            {
                client.Manager.Logic.AddPromptAction(t =>
                {
                    var player = client.Player;
                    if (player == null || player.Owner == null || player.connecting_Paused == 1) return;
                    if (!TeleportInWorld(player, packet)) Use(client, packet);
                });
                return;
            }
            Use(client, packet);
        }

        private void Use(Client client, UsePortalPacket packet)
        {
            client.Player.connecting_Paused = 1;
            if (ExitAcceptable(client.Player, packet)) client.Player.AcceptExit();
            client.Manager.Logic.AddPromptAction(t => { if (client.Player != null && client.Player.Owner != null) Handle(client.Player, packet); });
        }

        private void Handle(Player player, UsePortalPacket packet)
        {
            Entity entity = player.Owner.GetEntity(packet.ObjectId);
            if (entity == null) { player.CancelTransfer(); return; }
            if (!InReach(player, entity, "UsePortal")) { player.CancelTransfer(); return; }

            var eport = entity as Portal;
            if (eport == null || !eport.Usable) { player.CancelTransfer(); return; }
            if (eport.Closed)
            {
                if (eport.Owner != null) eport.Owner.LeaveWorld(eport);
                player.CancelTransfer();
                return;
            }

            Portal portal = null;
            World world = null;
            if (entity is Portal)
            {
                portal = entity as Portal;
                world = portal.WorldInstance;
            }
            if (world == null)
            {
                if (portal != null)
                {
                    bool setInstance = true;
                    switch (entity.ObjectType)
                    {
                        case 0x0703:
                        case 0x070d:
                        case 0x0d40:
                        case 0x0704:
                        case 0x070e:
                        case 0x5145:
                            world = ExitOf(player.Owner, player.Manager);
                            setInstance = false;
                            break;
                        case 0x0712:
                            world = player.Manager.GetWorld(World.VAULT_ID);
                            break;
                        case 0x071c:
                            world = player.Manager.Monitor.GetRandomRealm();
                            break;
                        case 0x071d:
                            world = player.Manager.GetWorld(World.NEXUS_ID);
                            break;
                        case 0x0753:
                            if (player.AccountLevel < ExaltedSanctum.Protocol.AccountLevels.PetYard)
                            {
                                player.SendError(ExaltedSanctum.Protocol.AccountLevels.PetYardLocked);
                                player.CancelTransfer();
                                return;
                            }
                            world = player.Manager.GetWorld(World.PET_YARD_ID);
                            setInstance = false;
                            break;
                        case 0x1756:
                            world = player.Manager.GetWorld(World.DAILY_QUEST_ID);
                            break;
                        case 0x0750:
                            world = player.Manager.GetWorld(World.MARKET_ID);
                            break;
                        case 0x027b:
                        case 0x071e:
                            world = new Kitchen();
                            break;
                        case 0x0720:
                            world = player.Manager.GetWorld(World.VAULT_ID);
                            break;
                        case 0x0242:
                            world = new WineCellar(player.Owner is OryxChamber ? ((OryxChamber)player.Owner).Infested : OryxCastle.InfestedOn);
                            break;
                        case 0x075d:
                            world = new DeadwaterDocks();
                            break;
                        case 0xb013:
                            world = new TheVoid();
                            if (portal.Owner is LostHalls) world.EnteredWith.Add("Vial of Pure Darkness");
                            break;
                        case 0x184b:
                        case 0x184a:
                            world = new OryxSanctuary();
                            break;
                        case 0x0d89:
                            world = new OryxCastle(OryxCastle.InfestedOn);
                            break;
                        case 0x0d7b:
                            world = new OryxChamber(player.Owner is OryxCastle ? ((OryxCastle)player.Owner).Infested : OryxCastle.InfestedOn);
                            break;
                        case 0x071b:
                            world = new Abyss(); 
                            break;
                        case 0x0718:
                            world = new SnakePit();
                            break;
                        case 0x0719:
                            world = new SpiderDen();
                            break;
                        case 0x5f34:
                            world = new ForestMaze();
                            break;
                        case 0x075c:
                            world = new WoodlandLabyrinth();
                            break;
                        case 0x0798:
                            world = new ParasiteChambers();
                            break;
                        case 0x070c:
                            world = new SpriteWorld();
                            break;
                        case 0x0734:
                            world = new TombAncients();
                            break;
                        case 0xab56:
                            world = new CursedLibrary();
                            break;
                        case 0x0890:
                            world = new MadLab();
                            break;
                        case 0x3962:
                            world = new HeroicUndeadLair();
                            break;
                        case 0x071a:
                            world = new UndeadLair();
                            break;
                        case 0x0733:
                            world = new ForbiddenJungle();
                            break;
                        case 0xbd02:
                            world = new OceanTrench();
                            break;
                        case 0x0739:
                            world = new Manor();
                            break;
                        case 0xb024:
                            world = new LostHalls();
                            break;
                        case 0xb062:
                            world = player.Manager.GetWorld(World.NEXUS_ID);
                            setInstance = false;
                            break;
                        case 0xb063:
                        case 0x4c03:
                            world = new CultistHideout();
                            break;
                        case 0x0741:
                            world = new DavyJonesLocker();
                            break;
                        case 0x25b9:
                            world = new AncientRuins();
                            break;
                        case 0x023e:
                            world = new ToxicSewers();
                            break;
                        case 0x074a:
                            world = new Candyland();
                            break;
                        case 0x011d:
                            world = new Hive();
                            break;
                        case 0x4b66:
                            world = new ThirdDimension();
                            break;
                        case 0x10a3:
                            world = new TheNest();
                            break;
                        case 0x09fa:
                            world = new CnidarianReef();
                            break;
                        case 0x072e:
                            world = new CrawlingDepths();
                            break;
                        case 0xb26f:
                            world = new FungalCavern();
                            break;
                        case 0x6392:
                            world = new SulfurousWetlands();
                            break;
                        case 0x273a:
                        case 0x65ee:
                            world = new CrystalCavern();
                            break;
                        case 0x5c8b:
                            world = new SpectralPenitentiary();
                            break;
                        case 0x3a0d:
                            world = new InfernalAbyss();
                            break;
                        case 0x087c:
                            world = new MagicWoods();
                            break;
                        case 0x2353:
                            world = new PuppetTheatre();
                            break;
                        case 0x7466:
                            world = new PuppetEncore();
                            break;
                        case 0x369f:
                            world = new SecludedThicket();
                            break;
                        case 0x4fdf:
                            world = new MoonlightVillage();
                            break;
                        case 0xc268:
                        case 0xcad2:
                            world = new HiddenInterregnum();
                            break;
                        case 0xabd2:
                            world = new TheMachine();
                            break;
                        case 0x4550:
                            world = new TheTavern();
                            break;
                        case 0xc500:
                            world = new InnerWorkings();
                            break;
                        case 0xc119:
                            world = new KogboldSteamworks();
                            break;
                        case 0x7096:
                            world = new AdvancedKogboldSteamworks();
                            break;
                        case 0xb217:
                            world = new LairOfDraconis();
                            break;
                        case 0x0730:
                            world = new LegacyOceanTrench();
                            break;
                        case 0x2001:
                            world = new CourtOfOryx();
                            break;
                        case 0x2291:
                            world = new BelladonnaGarden();
                            break;
                        case 0x9cfd:
                            world = new IceCitadel();
                            break;
                        case 0x7fb8:
                            world = new IceTomb();
                            break;
                        case 0x3cce:
                            world = new SantaWorkshop();
                            break;
                        case 0x3d72:
                            world = new HighTechTerror();
                            break;
                        case 0x074b:
                            world = new HauntedCemetery();
                            break;
                        case 0x0717:
                            world = new PirateCave();
                            break;
                        case 0x0742:
                            world = new Beachzone();
                            break;
                        case 0x246c:
                            world = new LegacyHeroicAbyss();
                            break;
                        case 0x246b:
                            world = new LegacyHeroicUndeadLair();
                            break;
                        case 0x5e2e:
                            world = new CaveTreasures();
                            break;
                        case 0x6d99:
                            world = new Shaitan();
                            break;
                        case 0xfe25:
                        case 0x727e:
                            world = new Shatters();
                            break;
                        case 0xf5a1:
                            world = new LegacyShatters();
                            break;
                        case 0x072f:
                            setInstance = false;
                            if (player.Guild == null || player.Guild.IsDefault)
                                player.SendError("You must be in a guild to enter the Guild Hall.");
                            else if ((world = player.Guild.OpenHall) == null)
                            {
                                var guild = player.Guild;
                                string name = guild.Name;
                                player.DatabaseStep(db => db.GetGuildLevel(db.GetGuildId(name)), (level, error) =>
                                {
                                    if (player.Owner == null) return;
                                    if (error != null) player.SendError("The Guild Hall could not be opened, try again.");
                                    Go(player, error == null ? guild.MakeHall(level) : null);
                                });
                                return;
                            }
                            break;
                        default:
                            string folderRefusal;
                            if (FolderWorlds.WorldFor(player.Manager, portal, out world, out folderRefusal))
                            {
                                if (folderRefusal != null) player.SendError(folderRefusal);
                                break;
                            }
                            string rumbleRefusal;
                            if (OryxmaniaRumble.WorldFor(entity, out world, out rumbleRefusal))
                            {
                                if (rumbleRefusal != null) player.SendError(rumbleRefusal);
                                break;
                            }
                            string dungeon = portal != null && portal.Descriptor != null ? portal.Descriptor.DungeonName : null;
                            player.SendError(dungeon != null ? NotInGame(dungeon) : "Portal not added yet, please be patient!");
                            break;
                    }
                    if (setInstance)
                    {
                        if (world != null && world.Manager == null)
                        {
                            world.TakeOpenersModifiers(player);
                            if (world.Modifiers.Text.Length == 0 && world.TakesModifiers) world.Modifiers = portal.Modifiers;
                        }
                        portal.WorldInstance = world;
                        RememberSource(world, portal.Owner);
                        wServer.realm.commands.BazaarKick.Made(portal, world);
                    }
                }
                else
                {
                    switch (entity.ObjectType)
                    {
                        default:
                            player.SendError("Semi-Portal Not Implemented!");
                            break;
                    }
                }
            }

            if (world != null && entity.ObjectType == 0x027b && player.Owner is Tutorial) player.ReachTutorialStage(Player.StageTutorial);

            if (world != null && (world.Building || world.Manager == null)) { GoWhenBuilt(player, world); return; }
            Go(player, world);
        }

        private static void Go(Player player, World world)
        {
            if (world == null) { player.CancelTransfer(); return; }
            var realm = world as GameWorld;
            if (realm != null && realm.Full && player.Owner != realm)
            {
                player.SendError(RealmManager.RealmFull);
                player.CancelTransfer();
                return;
            }

            var folder = world as FolderDungeon;
            if (folder != null && folder.PlayerCount >= folder.Capacity && player.Owner != folder)
            {
                player.SendError(folder.Name + " is full.");
                player.CancelTransfer();
                return;
            }

            if (folder == null && player.Owner != world && WorldLimits.DungeonFull(world))
            {
                player.SendError(world.Name + " is full.");
                player.CancelTransfer();
                return;
            }

            string kicked = wServer.realm.commands.BazaarKick.Refusal(world, player);
            if (kicked != null)
            {
                player.SendError(kicked);
                player.CancelTransfer();
                return;
            }

            player.Client.Reconnect(new ReconnectPacket
            {
                Host = "",
                Port = Program.Port,
                GameId = world.Id,
                Name = world.Name,
                Key = Empty<byte>.Array,
            });
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
