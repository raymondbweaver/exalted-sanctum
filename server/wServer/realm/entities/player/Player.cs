using System;
using db;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using log4net;
using ExaltedSanctum.Protocol;
using wServer.logic;
using wServer.networking;
using wServer.networking.svrPackets;
using Char = db.Char;

namespace wServer.realm.entities
{
    internal interface IPlayer
    {
        void Damage(int dmg, Entity chr, bool noDef, bool toSelf = false, float pvpReduction = 0.20f);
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
        private bool resurrecting;
        public StatsManager statsMgr;
        private SentTiles tiles;
        public bool usingShuriken = false;
        public int cheatCount = 0;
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
            Inventory = new Inventory(this, SavedInventory(client, slots), SavedData(client, slots));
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

        private static Item SavedItem(Client client, ushort type)
        {
            Item item;
            if (type == 0xffff) return null;
            if (client.Manager.GameData.Items.TryGetValue(type, out item)) return item;
            log.WarnFormat("{0} holds unknown item type 0x{1:x4}; the slot is emptied (see server/setup/tools/remap-item-types.ps1)", client.Describe(), type);
            return null;
        }

        public bool PvP { get; set; }
        public int Team { get; set; }
        public bool CanNexus { get; set; }
        public int Floors { get; set; }
        public Party Party { get; set; }

        public string Effect { get; set; }

        public FameCounter FameCounter
        {
            get { return fames; }
        }

        public int[] SlotTypes { get; private set; }
        public Inventory Inventory { get; private set; }

        public void Damage(int dmg, Entity chr, bool noDef, bool toSelf = false, float pvpReduction = 0.20f)
        {
            Damage(dmg, chr, noDef, toSelf, pvpReduction, null);
        }

        public void Damage(int dmg, Entity chr, bool noDef, ProjectileDesc shot)
        {
            Damage(dmg, chr, noDef, false, 0.20f, shot);
        }

        private void Damage(int dmg, Entity chr, bool noDef, bool toSelf, float pvpReduction, ProjectileDesc shot)
        {
            if (Paused || HasConditionEffect(ConditionEffects.Stasis) || HasConditionEffect(ConditionEffects.Invincible)) return;
            if (exitAccepted) return;
            if (chr != this && DashUnhittable) return;

            float taken = statsMgr.GetPlayerDamage(dmg, noDef);
            dmg = taken > 0 ? Math.Max(1, (int)taken) : 0;
            float curShare = (shot != null ? shot.CurrentHealthDamage : 0f) + DungeonCurrentHealthShare(chr), maxShare = shot != null ? shot.MaxHealthDamage : 0f;
            if (dmg > 0 && (curShare > 0 || maxShare > 0))
                dmg += (int)((ShotRoll.Taken(dmg, HP, Stats[0] + Boost[0], curShare, maxShare, 1f) - dmg) * DamageTakenMult);
            if (chr is Player && dmg > 0)
                dmg = Math.Max(1, (int)(dmg * pvpReduction));
            if (!HasConditionEffect(ConditionEffects.Invulnerable))
            {
                HP -= dmg;
                EnterCombat(dmg);
                LeachedBy(chr as Enemy, dmg);
            }
            UpdateCount++;
            Owner.BroadcastPacket(new DamagePacket
            {
                TargetId = Id,
                Effects = 0,
                Damage = (ushort)dmg,
                Killed = HP <= 0,
                ArmorPierce = StatsManager.Pierces(this, noDef),
                BulletId = 0,
                ObjectId = chr != null ? chr.Id : -1
            }, null);
            SaveToCharacter();
            if (HP > 0 && dmg > 0)
                RunHitProcs(dmg, chr);

            string killerName = chr is Player
                ? chr.Name
                : chr != null ? (chr.ObjectDesc.DisplayId ?? chr.ObjectDesc.ObjectId) : "Unknown";

            if (HP <= 0) Death(killerName);
        }

        private void LeachedBy(Enemy enemy, int dmg)
        {
            if (enemy == null || dmg <= 0 || enemy.ObjectDesc == null || !enemy.ObjectDesc.LeachHealth || enemy.Owner == null || enemy.HP <= 0) return;
            int hp = Math.Min(enemy.MaxHP, enemy.HP + dmg);
            if (hp == enemy.HP) return;
            enemy.HP = hp;
            enemy.UpdateCount++;
            enemy.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = enemy.Id, Color = new ARGB(0xffffffff) }, null);
        }

        internal void Leech(int amount)
        {
            amount = DungeonHeal(amount);
            int newHp = Math.Min(Stats[0] + Boost[0], HP + amount);
            if (amount <= 0 || newHp <= HP || HP <= 0 || Owner == null || !CanBeHealed) return;
            Owner.BroadcastPacket(new NotificationPacket { Color = new ARGB(0xff00ff00), ObjectId = Id, Text = "+ " + (newHp - HP) }, null);
            Healed(newHp - HP);
            HP = newHp;
            UpdateCount++;
        }

        private void EnterCombat(int dmg)
        {
            if (dmg < CombatTrigger()) return;
            ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.InCombat, DurationMS = InCombatMS() });
        }

        public int CombatTrigger()
        {
            int def = statsMgr.GetStats(3);
            float t = Math.Min(def, 15)
                + 0.75f * Math.Max(0, Math.Min(def, 35) - 15)
                + 0.5f * Math.Max(0, Math.Min(def, 65) - 35)
                + 0.25f * Math.Max(0, Math.Min(def, 125) - 65);
            return Math.Max(1, (int)t);
        }

        public int InCombatMS()
        {
            return Math.Max(1000, 7000 - 40 * statsMgr.GetStats(5)) - ExaltationInCombatMs;
        }

        private readonly db.ItemData.JsonCache[] invJson = NewJsonCaches(12);
        internal static db.ItemData.JsonCache[] NewJsonCaches(int n)
        {
            var c = new db.ItemData.JsonCache[n];
            for (int i = 0; i < n; i++) c[i] = new db.ItemData.JsonCache();
            return c;
        }

        private string accountKey;

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            base.ExportStats(stats);
            if (Paused) stats[StatsType.Effects] = StatBox.Int((int) stats[StatsType.Effects] | (int) ConditionEffects.Stasis);
            stats[StatsType.AccountId] = StatBox.Int(AccountId);
            stats[StatsType.SinkOffset] = StatBox.Int(SinkLevel);
            var realm = Owner as worlds.GameWorld;
            if (realm != null && realm.OpenedAt > 0) stats[StatsType.RealmOpenedAt] = StatBox.Int(realm.OpenedAt);

            stats[StatsType.Experience] = StatBox.Int(Experience - GetLevelExp(Level));
            stats[StatsType.ExperienceGoal] = StatBox.Int(ExperienceGoal);
            stats[StatsType.Level] = StatBox.Int(Level);

            stats[StatsType.CurrentFame] = StatBox.Int(CurrentFame);
            stats[StatsType.Fame] = StatBox.Int(Fame);
            stats[StatsType.FameGoal] = StatBox.Int(FameGoal);
            stats[StatsType.Stars] = StatBox.Int(Stars);
            ExportDiscoverable(stats);

            var guild = Guild.Of(accountKey ?? (accountKey = AccountId.ToString()));
            stats[StatsType.Guild] = guild.Name;
            stats[StatsType.GuildRank] = StatBox.Int(guild.Rank);

            stats[StatsType.Credits] = StatBox.Int(Credits);
            stats[StatsType.Keys] = StatBox.Int(Keys);
            stats[StatsType.NameChosen] = StatBox.Int(NameChosen ? 1 : 0);
            stats[StatsType.BloodRitual] = StatBox.Int(BloodRitualLevel);
            stats[StatsType.AccountLevel] = StatBox.Int(AccountLevel);
            stats[StatsType.AccountXp] = StatBox.Int((int)Math.Min(AccountXp, int.MaxValue));
            ExportExaltationStats(stats);
            ExportTitleStats(stats);
            stats[StatsType.Texture1] = StatBox.Int(Texture1);
            stats[StatsType.Texture2] = StatBox.Int(Texture2);
            stats[StatsType.ArcaneStyle] = StatBox.Int(ArcaneStyle);
            ExportEntranceStats(stats);
            stats[StatsType.WorldPlayers] = StatBox.Int(Owner?.PlayerCount ?? 0);
            stats[StatsType.Skin] = StatBox.Int(ShownSkin);

            stats[StatsType.Glowing] = StatBox.Int(Glowing);
            stats[StatsType.SetProjectile] = StatBox.Int(SetProjectile);
            stats[StatsType.BaseSkin] = StatBox.Int(Skin);
            stats[StatsType.HP] = StatBox.Int(HP);
            stats[StatsType.MP] = StatBox.Int(MP);

            for (int i = 0; i < 12; i++)
                stats[(StatsType)((int)StatsType.InvData0 + i)] = invJson[i].Get(Inventory.Data[i]);

            stats[StatsType.Inventory0] = StatBox.Int((Inventory[0] != null ? Inventory[0].ObjectType : -1));
            stats[StatsType.Inventory1] = StatBox.Int((Inventory[1] != null ? Inventory[1].ObjectType : -1));
            stats[StatsType.Inventory2] = StatBox.Int((Inventory[2] != null ? Inventory[2].ObjectType : -1));
            stats[StatsType.Inventory3] = StatBox.Int((Inventory[3] != null ? Inventory[3].ObjectType : -1));
            stats[StatsType.Inventory4] = StatBox.Int((Inventory[4] != null ? Inventory[4].ObjectType : -1));
            stats[StatsType.Inventory5] = StatBox.Int((Inventory[5] != null ? Inventory[5].ObjectType : -1));
            stats[StatsType.Inventory6] = StatBox.Int((Inventory[6] != null ? Inventory[6].ObjectType : -1));
            stats[StatsType.Inventory7] = StatBox.Int((Inventory[7] != null ? Inventory[7].ObjectType : -1));
            stats[StatsType.Inventory8] = StatBox.Int((Inventory[8] != null ? Inventory[8].ObjectType : -1));
            stats[StatsType.Inventory9] = StatBox.Int((Inventory[9] != null ? Inventory[9].ObjectType : -1));
            stats[StatsType.Inventory10] = StatBox.Int((Inventory[10] != null ? Inventory[10].ObjectType : -1));
            stats[StatsType.Inventory11] = StatBox.Int((Inventory[11] != null ? Inventory[11].ObjectType : -1));

            if (Boost == null) CalculateBoost();

            stats[StatsType.MaximumHP] = StatBox.Int(Stats[0] + Boost[0]);
            stats[StatsType.MaximumMP] = StatBox.Int(Stats[1] + Boost[1]);
            stats[StatsType.Attack] = StatBox.Int(Stats[2] + Boost[2]);
            stats[StatsType.Defense] = StatBox.Int(Stats[3] + Boost[3]);
            stats[StatsType.Speed] = StatBox.Int(Stats[4] + Boost[4]);
            stats[StatsType.Vitality] = StatBox.Int(Stats[5] + Boost[5]);
            stats[StatsType.Wisdom] = StatBox.Int(Stats[6] + Boost[6]);
            stats[StatsType.Dexterity] = StatBox.Int(Stats[7] + Boost[7]);

            if (Owner is worlds.IUnderwater)
                stats[StatsType.OxygenBar] = StatBox.Int(OxygenBar);
            if (Owner is worlds.IceCitadel)
                stats[StatsType.Blizzard] = StatBox.Int(Blizzard);

            stats[StatsType.HPBoost] = StatBox.Int(Boost[0]);
            stats[StatsType.MPBoost] = StatBox.Int(Boost[1]);
            stats[StatsType.AttackBonus] = StatBox.Int(Boost[2]);
            stats[StatsType.DefenseBonus] = StatBox.Int(Boost[3]);
            stats[StatsType.SpeedBonus] = StatBox.Int(Boost[4]);
            stats[StatsType.VitalityBonus] = StatBox.Int(Boost[5]);
            stats[StatsType.WisdomBonus] = StatBox.Int(Boost[6]);
            stats[StatsType.DexterityBonus] = StatBox.Int(Boost[7]);

            stats[StatsType.XpBoost] = XpBoost;
            stats[StatsType.PowerLevel] = StatBox.Int(PowerLevel);
            stats[StatsType.SummonPower] = StatBox.Int((int)Math.Round(SummonPower));
            stats[StatsType.ProjectileSpeedMult] = StatBox.Int((int)System.Math.Round(ShotSpeedMult * 1000));
            stats[StatsType.ProjectileLifeMult] = StatBox.Int((int)System.Math.Round(ShotLifeMult * 1000));

            stats[StatsType.LootDropTimer] = StatBox.Int(LootDropTimer);
            stats[StatsType.LootTierTimer] = StatBox.Int(LootTierTimer);
            stats[StatsType.Party] = StatBox.Int(Party != null ? Party.ID : -1);
            stats[StatsType.PartyLeader] = StatBox.Int(Party != null ? (Party.Leader == this ? 1 : 0) : 0);
        }

        public void SaveToCharacter()
        {
            Char chr = client.Character;
            chr.Exp = Experience;
            chr.Level = Level;
            chr.Tex1 = Texture1;
            chr.Tex2 = Texture2;
            chr.ArcaneStyle = ArcaneStyle;
            chr.Effect = Effect;
            chr.Skin = Skin;
            chr.PermaSkin = PermaSkin ? 1 : 0;
            chr.CurrentFame = Fame;
            chr.HitPoints = HP;
            chr.MagicPoints = MP;
            chr.Equipment = Inventory.Select(_ => _ == null ? (ushort)0xffff : _.ObjectType).ToArray();
            chr.EquipData = Inventory.Data;
            chr.MaxHitPoints = Stats[0];
            chr.MaxMagicPoints = Stats[1];
            chr.Attack = Stats[2];
            chr.Defense = Stats[3];
            chr.Speed = Stats[4];
            chr.HpRegen = Stats[5];
            chr.MpRegen = Stats[6];
            chr.Dexterity = Stats[7];
            chr.XpBoost = XpBoost;
            chr.LootDropTimer = LootDropTimer;
            chr.LootTierTimer = LootTierTimer;
            chr.QuickSlots = QuickSlotsText();
            chr.BackpackSlots = BackpackSlots;
            chr.BloodRitual = BloodRitualLevel;
            SaveHeldChest(chr);
        }

        public void CalculateBoost()
        {
            if (Boost == null)
                Boost = new int[12];
            else
                for (int i = 0; i < Boost.Length; i++) Boost[i] = 0;
            for (int i = 0; i < 4; i++)
            {
                if (Inventory[i] == null) continue;
                foreach (var b in Inventory[i].StatsBoost) AddBoost(b.Key, b.Value);
            }
            AddSetBoosts();
            AddEnchantmentBoosts();
            AddRelativeBoosts();
            AddTimedBoosts();
            AddExaltationBoosts();
            AddDungeonModBoosts();
            AddRitualBoost();
            if (Stats != null)
            {
                HP = Math.Min(HP, Stats[0] + Boost[0]);
                MP = Math.Min(MP, Stats[1] + Boost[1]);
            }
        }

        private void AddBoost(int stat, int amount)
        {
            switch ((StatsType)stat)
            {
                case StatsType.MaximumHP: Boost[0] += amount; break;
                case StatsType.MaximumMP: Boost[1] += amount; break;
                case StatsType.Attack: Boost[2] += amount; break;
                case StatsType.Defense: Boost[3] += amount; break;
                case StatsType.Speed: Boost[4] += amount; break;
                case StatsType.Vitality: Boost[5] += amount; break;
                case StatsType.Wisdom: Boost[6] += amount; break;
                case StatsType.Dexterity: Boost[7] += amount; break;
            }
        }

        private void AddSetBoosts()
        {
            var sets = Manager.GameData.SetsOfPiece;
            Dictionary<EquipmentSetDesc, int> worn = null;
            for (int i = 0; i < 4; i++)
            {
                List<EquipmentSetDesc> of;
                if (Inventory[i] == null || !sets.TryGetValue(Inventory[i].ObjectType, out of)) continue;
                foreach (var set in of)
                {
                    if (set.Pieces[Inventory[i].ObjectType] != i) continue;
                    if (worn == null) worn = new Dictionary<EquipmentSetDesc, int>();
                    int n;
                    worn.TryGetValue(set, out n);
                    worn[set] = n + 1;
                }
            }
            SetSkinDesc look = null;
            if (worn != null)
            {
                var items = new HashSet<ushort>();
                for (int i = 0; i < 4; i++)
                    if (Inventory[i] != null) items.Add(Inventory[i].ObjectType);
                foreach (var w in worn)
                {
                    for (int t = 0; t < w.Key.TiersFor(w.Value); t++)
                        foreach (var b in w.Key.Tiers[t]) AddBoost(b.Key, b.Value);
                    if (look == null) look = w.Key.SkinFor(w.Value, items);
                }
            }
            ApplySetLook(look);
        }

        private SetSkinDesc setLook;
        private int sizeBeforeSet = -1;

        private void ApplySetLook(SetSkinDesc look)
        {
            if (look == setLook) return;
            if (look != null && !Manager.GameData.Skins.ContainsKey((ushort)look.Skin))
            {
                Missing("ChangeSkin skin", "0x" + look.Skin.ToString("x4"));
                look = null;
                if (setLook == null) return;
            }
            if (setLook == null) sizeBeforeSet = Size;
            setLook = look;
            Size = look != null ? look.Size : sizeBeforeSet;
            UpdateCount++;
        }

        private int SetProjectile
        {
            get
            {
                ushort type;
                if (setLook == null || setLook.BulletType == null) return -1;
                return Manager.GameData.IdToObjectType.TryGetValue(setLook.BulletType, out type) ? type : -1;
            }
        }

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

            CanNexus = Owner.AllowNexus;
            UpdateCount++;
            if (Party != null) Party.BroadcastInfo();
        }

        private int accountHeartbeat, lockRenew;
        private volatile bool accountLockLost;
        public override void Tick(RealmTime time)
        {
            if (client.Stage == ProtocalStage.Disconnected)
            {
                RemoveActivePet();
                Owner.LeaveWorld(this);

                if (!client.IsReconnecting && !client.AccountUnlockQueued)
                {
                    var unlockAcc = Client.Account;
                    client.QueueDatabaseOperation(db => db.UnlockAccount(unlockAcc));
                }
                return;
            }

            if (accountLockLost)
            {
                accountLockLost = false;
                Client.Disconnect("account lock is held by another server");
                return;
            }
            if (++lockRenew >= Manager.Logic.TicksFor(30000))
            {
                lockRenew = 0;
                var lockAcc = Client.Account;
                Client.QueueDatabaseOperation(db => { if (!db.RenewAccountLock(lockAcc)) accountLockLost = true; });
            }
            if (++accountHeartbeat >= Manager.Logic.TicksFor(60000))
            {
                accountHeartbeat = 0;
                var accountId = Client.Account.AccountId;
                var charId = Client.Character.CharacterId;
                var location = Owner.Name;
                Client.QueueDatabaseOperation(db => db.UpdateLastSeen(accountId, charId, location));
            }
            if (!KeepAlive(time)) return;
            AbilityTick(time);
            MissedHitTick();
            AoeTick();
            LootBoostTick();

            if (cheatCount > 10)
            {
                var x = Name;
                Client.Player.SendError("Error Code 2044! Please contact a staff member!");
                Client.Save();
                Client.Player.Owner.Timers.Add(new WorldTimer(1500, (world, RealmTime) =>
                {
                    Client.Disconnect("cheat count " + cheatCount + " (error 2044)");
                }));
                foreach(Player y in client.Player.Owner.Players.Values)
                {
                    if (y != null && y.Owner != null && y.Client.Account.Rank > 5)
                        y.SendInfo(x + " is using Cheat Engine!");
                }
                return;
            }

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

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            return false;
        }

        public void Hit(Projectile proj)
        {
            if (exitAccepted) return;
            int dmg = (int)statsMgr.GetPlayerDamage(proj.Damage, proj.Descriptor.ArmorPiercing);
            if (!HasConditionEffect(ConditionEffects.Invulnerable))
                HP -= dmg;
            ApplyConditionEffect(proj.Descriptor.Effects);
            UpdateCount++;
            Owner.BroadcastPacket(new DamagePacket
            {
                TargetId = Id,
                Effects = HasConditionEffect(ConditionEffects.Invincible) ? 0 : proj.ConditionEffects,
                Damage = (ushort)dmg,
                Killed = HP <= 0,
                ArmorPierce = StatsManager.Pierces(this, proj.Descriptor.ArmorPiercing),
                BulletId = proj.ProjectileId,
                ObjectId = proj.ProjectileOwner.Self.Id
            }, this);

            string killerName = proj.ProjectileOwner is Player
                ? proj.ProjectileOwner.Self.Name
                : (proj.ProjectileOwner.Self.ObjectDesc.DisplayId ?? proj.ProjectileOwner.Self.ObjectDesc.ObjectId);

            if (HP <= 0)
                Death(killerName);

            if (HP <= 0 && !isDead)
                Death(killerName);
        }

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

        public List<string> GetMaxed()
        {
            List<string> maxed = new List<string>();
            foreach (XElement i in Manager.GameData.ObjectTypeToElement[ObjectType].Elements("LevelIncrease"))
            {
                int limit =
                    int.Parse(Manager.GameData.ObjectTypeToElement[ObjectType].Element(i.Value).Attribute("max").Value);
                int idx = StatsManager.StatsNameToIndex(i.Value);
                if (Stats[idx] >= limit)
                    maxed.Add(i.Value);
            }
            return maxed;
        }

        public int PowerLevel
        {
            get
            {
                double items = 0;
                for (int i = 0; i < 4; i++)
                    if (Inventory[i] != null)
                        items += EnchantRules.PowerLevel(Enchanting, Inventory[i].PowerLevel, Inventory.Data[i] == null || Inventory.Data[i].Enchantments == null
                            ? null : Inventory.Data[i].Enchantments.Take(Math.Min(EnchantRules.MaxSlots, Inventory.Data[i].Rarity)));
                double stats = Stats[2] + Stats[3] + Stats[4] + Stats[5] + Stats[6] + Stats[7] + (Stats[0] + Stats[1]) / 5.0;
                return (int) (items + Math.Round(stats * 0.16));
            }
        }

        public void SaveToAcc()
        {
            var acc = Client.Account;
            acc.Credits = Credits;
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
            if (rn.Split(' ')[0].StartsWith("[") || Name.Split(' ').Length == 1)
                if (Name.ToLower().StartsWith(rn)) return true;
                else return false;
            if (Name.Split(' ')[1].ToLower().StartsWith(rn)) return true;
            return false;
        }

        public string GetNameColor()
        {
            if (client.Account.Rank >= 6 && client.Account.Rank < 7)
                return "0xE678CC";
            if (client.Account.Rank == 7)
                return "0x00796B";
            else
                return "0xFF0000";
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
                SaveToCharacter();
                var acc = client.Account;
                var dead = client.Character.Snapshot();
                var gameData = client.Manager.GameData;
                var who = client;
                Client.QueueDatabaseWrite(db => db.Death(gameData, acc, dead, killer), error =>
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
                    Killer = killer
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
