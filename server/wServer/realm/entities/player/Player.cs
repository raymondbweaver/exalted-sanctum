using System;
using db;
using System.Collections.Generic;
using System.Linq;
using log4net;
using wServer.logic;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    internal interface IPlayer
    {
        void Damage(int dmg, Entity chr, bool noDef);
        bool IsVisibleToEnemy();
    }

    public partial class Player : Character, IContainer, IPlayer
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(Player));

        private readonly Client client;
        private FameCounter fames;
        private float hpRegenCounter;
        public bool isNotVisible = false;
        private float mpRegenCounter;
        public StatsManager statsMgr;
        private SentTiles tiles;
        public bool usingShuriken = false;
        internal int UnknownHits;
        public const int TransferDelayMS = 0;

        public void CancelTransfer()
        {
            connecting_Paused = 0;
            RefuseExit();
        }
        public int connecting_Paused = 0;

        public Player(Client client)
            : base(client.Manager, (ushort)client.Character.ObjectType, client.Random)
        {
            this.client = client;
            statsMgr = new StatsManager(this, client.Random.CurrentSeed);
            Name = client.Account.Name;
            AccountId = client.Account.AccountId;
            AccountLevel = client.Account.AccountLevel;
            LoadAccountXp(client.Account.AccountXp);
            TutorialStage = client.Account.TutorialStage;

            Name = client.Account.Name;
            Level = client.Character.Level;
            Experience = client.Character.Exp;
            ExperienceGoal = GetExpGoal(client.Character.Level);
            Stars = GetStars();
            Texture1 = client.Character.Tex1;
            Texture2 = client.Character.Tex2;
            Effect = client.Character.Effect;
            Skin = client.Character.Skin;
            PermaSkin = client.Character.PermaSkin != 0;
            XpBoost = client.Character.XpBoost;
            LootDropTimer = client.Character.LootDropTimer;
            LootTierTimer = client.Character.LootTierTimer;
            Credits = client.Account.Credits;
            Keys = client.Account.Keys;
            NameChosen = client.Account.NameChosen;
            CurrentFame = client.Account.Stats.Fame;
            Fame = client.Character.CurrentFame;
            ClassStats state = client.Account.Stats.ClassStates.SingleOrDefault(_ => _.ObjectType == ObjectType);
            FameGoal = GetFameGoal(state != null ? state.BestFame : 0);

            Glowing = -1;
            switch (client.Account.Rank)
            {
                case 6: Glowing = 0xFFFFFF; break;
                case 7: Glowing = 0xFF0080; break;
            }
            Guild = GuildManager.Add(this, client.Account.Guild);
            HP = client.Character.HitPoints;
            MP = client.Character.MagicPoints;
            BloodRitualLevel = ExaltedSanctum.Protocol.BloodRitual.Valid(client.Character.BloodRitual) ? client.Character.BloodRitual : 0;
            var style = Manager.GameData.ArcaneStyles.Find(client.Character.ArcaneStyle);
            ArcaneStyle = style != null && style.Drawable ? style.Id : 0;
            ConditionEffects = 0;
            OxygenBar = 100;

            Party = Party.GetParty(this);
            if (Party != null)
                if (Party.Leader.AccountId == AccountId)
                    Party.Leader = this;
                else
                    Party.Members.Add(this);

            if (HP <= 0)
                HP = client.Character.MaxHitPoints;

            var pre = client.Preload ?? client.ReadNow(db => PlayerPreload.Read(db, client.Account, ObjectType, Manager.GameData.ForgeSettings, client.Character.CharacterId));
            client.Preload = null;
            Locked = pre.Locked ?? client.Account.Locked ?? new List<int>();
            Ignored = pre.Ignored ?? client.Account.Ignored ?? new List<int>();
            LoadForge(pre);

            int slots = BaseSlots + SavedBackpackSlots(client);
            Inventory = new Inventory(SavedInventory(client, slots), SavedData(client, slots));
            for (int i = 0; i < Inventory.Length; i++) if (Inventory[i] == null) Inventory.Data[i] = null;
            Inventory.InventoryChanged += (sender, e) => CalculateBoost();
            LoadQuickSlots(client.Character.QuickSlots);
            SlotTypes =
                Utils.FromCommaSepString32(
                    Manager.GameData.ObjectTypeToElement[ObjectType].Element("SlotTypes").Value);
            Stats = new[]
            {
                client.Character.MaxHitPoints,
                client.Character.MaxMagicPoints,
                client.Character.Attack,
                client.Character.Defense,
                client.Character.Speed,
                client.Character.HpRegen,
                client.Character.MpRegen,
                client.Character.Dexterity            };
            LoadExaltations(pre);
            LoadGiftCount(pre);
            LoadWardrobeTabs(pre);
            LoadOwnedEmotes(pre);
            LoadAccelerators(pre);
            LoadDust(pre);
            LoadTitleStats(pre);
            if (SlotTypes.Length < slots)
                SlotTypes = SlotTypes.Concat(new int[slots - SlotTypes.Length]).ToArray();

            for (int i = 0; i < SlotTypes.Length; i++)
                if (SlotTypes[i] == 0) SlotTypes[i] = 10;

        }

        public Client Client
        {
            get { return client; }
        }

        public int AccountId { get; private set; }

        public int Experience { get; set; }
        public int ExperienceGoal { get; set; }
        public int Level { get; set; }

        public List<int> Locked { get; set; }
        public List<int> Ignored { get; set; }

        public int CurrentFame { get; set; }
        public int Fame { get; set; }
        public int FameGoal { get; set; }
        public int Stars { get; set; }

        public GuildManager Guild { get; set; }

        public bool Invited { get; set; }

        public int Credits { get; set; }
        public int Keys { get; set; }
        public bool NameChosen { get; set; }
        public int OxygenBar { get; set; }
        public int Texture1 { get; set; }
        public int Texture2 { get; set; }
        public int ArcaneStyle { get; set; }
        public int Skin { get; set; }
        public bool PermaSkin { get; set; }

        public int Glowing { get; set; }
        public int MP { get; set; }

        public int[] Stats { get; private set; }
        public int[] Boost { get; private set; }

        public int? XpBoost { get; set; }

        public Party Party { get; set; }

        public string Effect { get; set; }

        public FameCounter FameCounter
        {
            get { return fames; }
        }

        public int[] SlotTypes { get; private set; }
        public Inventory Inventory { get; private set; }

        public override void Init(World owner)
        {
            Owner = owner;
            Move(0.5f, 0.5f);
            SetNewbiePeriod();

            base.Init(owner);
            TakeDungeonModStats();
            int grace = EntryGraceMs(owner);
            if (grace > 0) ArrivalGrace(grace);
            tiles = new SentTiles(owner.Map.Width, owner.Map.Height);
            fames = new FameCounter(this);
            SpawnActivePet();
            LoadBeacons();

            var initAcc = Client.Account;
            var initCharId = Client.Character.CharacterId;
            var initWorldName = owner.Name;
            Client.QueueDatabaseOperation(db =>
            {
                db.UpdateLastSeen(initAcc.AccountId, initCharId, initWorldName);
                if (!db.LockAccount(initAcc)) accountLockLost = true;
            });

            SendAccountList(Locked, Client.LOCKED_LIST_ID);
            SendAccountList(Ignored, Client.IGNORED_LIST_ID);
            SendOwnedEmotes();
            SendAccelerators();
            TellSeasonEnded();

            UpdateCount++;
            if (Party != null) Party.BroadcastInfo();
        }

        private int accountHeartbeat, lockRenew;
        private const int LockRenewMs = 30000;
        private volatile bool accountLockLost;
        public override void Tick(RealmTime time)
        {
            if (client.Stage == ProtocalStage.Disconnected)
            {
                if (!client.SessionEnded) return;
                RemoveActivePet();
                Owner.LeaveWorld(this);
                return;
            }

            if (accountLockLost)
            {
                accountLockLost = false;
                Client.LockLost = true;
                Client.Disconnect("account lock is held by another server");
                return;
            }
            TickBattlePass(time);
            TickMissions();
            if (!Client.SavesClosed && ++lockRenew >= Manager.Logic.TicksFor(LockRenewMs))
            {
                lockRenew = 0;
                RenewLock();
            }
            if (!Client.SavesClosed && ++accountHeartbeat >= Manager.Logic.TicksFor(60000))
            {
                accountHeartbeat = 0;
                SaveLastSeen();
            }
            if (!KeepAlive()) return;
            AbilityTick(time);
            MissedHitTick();
            AoeTick();
            LootBoostTick();

            if (Boost == null) CalculateBoost();
            ExpireTimedBoosts();

            TradeTick(time);
            HandleRegen(time);
            HandleQuest(time);
            HandleGround(time);
            if (Owner == null || isDead) return;
            HandleEffects(time);
            TickWorldPlayers();
            fames.Tick(time);
            TitleStatsTick(time);

            ShurikenTick(time);

            ConditionEndProcs(time);
            DashTick(time);

            tickSendDue = true;

            if (HP <= -1)
            {
                log.WarnFormat("Death with no killer: {0} HP {1} of {2}+{3}, effects {4}, in {5}", Name, HP, Stats[0], Boost[0], ConditionEffects, Owner != null ? Owner.Name : "?");
                Death("Unknown");
                return;
            }

            base.Tick(time);
        }

        private void RenewLock()
        {
            var lockAcc = Client.Account;
            Client.QueueDatabaseOperation(db => { if (!db.RenewAccountLock(lockAcc)) accountLockLost = true; });
        }

        private void SaveLastSeen()
        {
            var accountId = Client.Account.AccountId;
            var charId = Client.Character.CharacterId;
            var location = Owner.Name;
            Client.QueueDatabaseOperation(db => db.UpdateLastSeen(accountId, charId, location));
        }

        private bool tickSendDue;

        internal void SendTickEnd()
        {
            if (!tickSendDue) return;
            tickSendDue = false;
            Flush();
            try
            {
                SendUpdate(true);
            }
            catch
            {
            }
        }

        private void HandleRegen(RealmTime time)
        {
            if (HP == Stats[0] + Boost[0] || !CanHpRegen())
                hpRegenCounter = 0;
            else
            {
                hpRegenCounter += statsMgr.GetHPRegen() * DungeonRegen(true) * time.thisTickTimes / 1000f;
                var regen = (int)hpRegenCounter;
                if (regen > 0)
                {
                    HP = Math.Min(Stats[0] + Boost[0], HP + regen);
                    hpRegenCounter -= regen;
                    UpdateCount++;
                }
            }

            bool AboveMax = Stats[2] > client.Player.ObjectDesc.MaxAttack || Stats[0] > client.Player.ObjectDesc.MaxHitPoints || Stats[1] > client.Player.ObjectDesc.MaxMagicPoints || Stats[3] > client.Player.ObjectDesc.MaxDefense || Stats[4] > client.Player.ObjectDesc.MaxSpeed || Stats[5] > client.Player.ObjectDesc.MaxHpRegen || Stats[6] > client.Player.ObjectDesc.MaxMpRegen || Stats[7] > client.Player.ObjectDesc.MaxDexterity;

            if (AboveMax && client.Account.Rank < 6)
                client.Disconnect("stats above the class maximum");

            if (MP == Stats[1] + Boost[1] || !CanMpRegen())
                mpRegenCounter = 0;
            else
            {
                mpRegenCounter += statsMgr.GetMPRegen() * DungeonRegen(false) * time.thisTickTimes / 1000f;
                var regen = (int)mpRegenCounter;
                if (regen > 0)
                {
                    MP = Math.Min(Stats[1] + Boost[1], MP + regen);
                    mpRegenCounter -= regen;
                    UpdateCount++;
                }
            }
        }

        public void Teleport(RealmTime time, int objId)
        {
            Entity target = Owner.GetEntity(objId);
            var beacon = target as TeleportBeacon;
            if (target == null || !(target is Player || beacon != null)) return;
            if (beacon != null && BeaconTeleportRefused(beacon)) return;
            var other = target as Player;
            if (other != null && !Owner.AllowTeleport) { SendError("You are not allowed to teleport in this area!"); return; }
            if (other != null && (other.isNotVisible || other == this)) return;
            if (other != null && other.HasConditionEffect(ConditionEffects.Invisible)) { SendError("Can not teleport to " + other.Name + " while they are invisible"); return; }
            string closed = Owner.ArrivalRefusal(this, target.X, target.Y);
            if (closed != null) { SendError(closed); return; }
            if (!TPCooledDown())
            {
                SendNotice(NoticeType.TeleportationError, "You need to wait at least " + (int)System.Math.Ceiling(TPCooldownLeft / 1000.0) + " seconds between teleports");
                return;
            }
            SetTPDisabledPeriod();
            ServerTeleport(target.X, target.Y);
            fames.Teleport();
            ArrivalGrace(Owner is worlds.GameWorld ? 3000 : 2000);
            if (!isNotVisible)
                Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Teleport,
                    TargetId = Id,
                    PosA = new Position
                    {
                        X = X,
                        Y = Y
                    },
                    Color = new ARGB(0xFFFFFFFF)
                }, null);
            if (ActivePet != null)
            {
                ActivePet.Move(X, Y);
                ActivePet.UpdateCount++;
                Owner.BroadcastPacket(new GotoPacket
                {
                    ObjectId = ActivePet.Id,
                    Position = new Position
                    {
                        X = ActivePet.X,
                        Y = ActivePet.Y
                    }
                }, null);
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
