using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public struct TextureRef
    {
        public string Sheet;
        public int Index;
        public bool Animated;
        public bool IsValid { get { return !string.IsNullOrEmpty(Sheet); } }
    }

    public sealed class ProjectileInfo
    {
        public ProjectileInfo Copy() { var c = (ProjectileInfo)MemberwiseClone(); c.Path = null; return c; }
        public int BulletType;
        public string ObjectId = "";
        public float Speed;
        public int MinDamage, MaxDamage, LifetimeMS;
        public float SizePercent = 100f;
        public int DrawSize = 100;
        public bool Wavy, Parametric, Boomerang, MultiHit, ArmorPiercing, PassesCover, ProtectFromSink;
        public HashSet<string> SeenOver;
        public string Cover = "normal";
        public HashSet<string> CoverOnly;
        public bool OverVoid;
        public float Amplitude, Frequency = 1f, Magnitude = 3f;
        public List<KeyValuePair<string, float>> Effects = new List<KeyValuePair<string, float>>();
        public int Shots = 1;
        public float ArcGapDegrees = 14f;
        public bool FaceDir;
        public bool Trail;
        public Color32 TrailColor = new Color32(0xFF, 0x00, 0xFF, 255);
        public int TrailLifetimeMS = 600;
        public float Acceleration, AccelerationDelay, SpeedClamp;
        public float CollisionMult = 1f;
        public float CurrentHealthDamage, MaxHealthDamage;
        public float VulnerableMult = 1f;
        public float VulnerableSeconds;
        public float LeechLife;
        public float LaserDistance;
        public int GlowColor = 0xccff66;
        public ExaltedSanctum.Protocol.ProjectilePath Path;

        public ExaltedSanctum.Protocol.ProjectilePath Flight
        {
            get
            {
                if (Path == null)
                {
                    Path = new ExaltedSanctum.Protocol.ProjectilePath
                    {
                        Speed = Speed, LifetimeMS = LifetimeMS, Amplitude = Amplitude, Frequency = Frequency, Magnitude = Magnitude,
                        Wavy = Wavy, Parametric = Parametric, Boomerang = Boomerang,
                        Acceleration = Acceleration, AccelerationDelay = AccelerationDelay, SpeedClamp = SpeedClamp
                    };
                    Path.Prepare();
                }
                return Path;
            }
        }
        public float TrailIntensity = -1f;
    }

    public sealed class AnimFrameDef
    {
        public int TimeMs;
        public List<TextureRef> Textures = new List<TextureRef>();
    }

    public sealed class AnimDef
    {
        public string Id;
        public float Prob = 1f;
        public int PeriodMs, JitterMs;
        public bool Sync;
        public bool Once;
        public List<AnimFrameDef> Frames = new List<AnimFrameDef>();
    }

    public sealed class StyleStep
    {
        public string Action = "";
        public int AltTextureId = -1;
        public string AnimId;
        public int Plays;
        public int PeriodMs;
        public int TimeMs;
        public bool Visible = true;
    }

    public sealed class StyleDef
    {
        public string Id = "";
        public List<StyleStep> Steps = new List<StyleStep>();
    }

    public class AbilityBlockInfo
    {
        public string Name = "";
        public int MpCost, MpEndCost;
        public float AbilityTime;
        public bool NoChange, FullChange;
        public List<ActivateInfo> Activates = new List<ActivateInfo>();
        public List<KeyValuePair<string, string>> Tips = new List<KeyValuePair<string, string>>();
    }

    public class ActivateInfo
    {
        public string Kind = "";
        public Dictionary<string, string> Attributes = new Dictionary<string, string>();
        public string Text(string name, string fallback = "") { string v; return Attributes.TryGetValue(name, out v) ? v : fallback; }
        public float Number(string name, float fallback = 0f)
        {
            float v;
            return float.TryParse(Text(name), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }

    public sealed class UnlockRule { public string ClassId; public int Level; }

    public sealed class ProcInfo : ActivateInfo
    {
        public string Family = "";
        public bool Runs;
        public float Proc { get { return Number("proc", 1f); } }
        public float Cooldown { get { return Number("cooldown", 0f); } }
        public string[] BlastConditions
        {
            get { return Text(Attributes.ContainsKey("condEffect") ? "condEffect" : "effect").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(c => c.Trim()).ToArray(); }
        }

        public static ProcInfo Read(XElement e)
        {
            var p = new ProcInfo { Family = e.Name.LocalName, Kind = e.Value.Trim() };
            foreach (var at in e.Attributes()) p.Attributes[at.Name.LocalName] = at.Value;
            var owner = e.Ancestors("Object").FirstOrDefault();
            p.Runs = ExaltedSanctum.Protocol.ProcRule.Runs(p.Family, p.Kind, a => { string v; return p.Attributes.TryGetValue(a, out v) ? v : null; },
                owner != null && owner.Element("Projectile") != null);
            return p;
        }
    }

    public sealed class RelativeBoostInfo
    {
        public int Stat, RelativeTo;
        public float Amount;
        public bool OfBonus;
    }

    public sealed class SubattackInfo
    {
        public SubattackInfo Copy() { var c = (SubattackInfo)MemberwiseClone(); c.Patterns = Patterns.Select(p => p.Copy()).ToList(); return c; }
        public int Index, ProjectileId;
        public int NumProjectiles = 1, BurstCount;
        public float RateOfFire = 1f, ArcGap = -1f, DefaultAngle, PosOffsetX, PosOffsetY, BurstDelay, BurstMinDelay;
        public float AngleIncr, AngleIncrMin, AngleIncrMax;
        public List<SubattackInfo> Patterns = new List<SubattackInfo>();

        public float BurstPause(float dex) { return BurstDelay + (BurstMinDelay - BurstDelay) * Mathf.Clamp01(dex / 75f); }
    }

    public sealed class EffectParams
    {
        public string Name = "";
        public int Color = -1;
        public string Particle = "";
        public float Cooldown;
        public float Rate = 5f, Life = 1f, LifeVariance, Speed, SpeedVariance = 0.5f, Rise = 3f, RiseVariance, RiseAcc;
        public float Size = 3f, Growth;
        public float RangeX, RangeY, RangeZ, ZOffset, FadeIn = -1f, FadeOut = -1f;
        public bool Attached;
        public string BitmapFile = "";
        public int BitmapIndex;
        public bool HasRate;
        public float MinRadius, MaxRadius = 1f, Amount = 1f;
        public int Color2 = -1;
    }

    public sealed class WardrobeEntry
    {
        public int Type, Tier;
        public string Name = "", Kind = "", Theme = "", Text = "";
        public string Amount = "";
        public bool Secret;
        public TextureRef Picture;
    }

    public sealed class ObjectInfo
    {
        public ObjectInfo CopyShots()
        {
            var c = (ObjectInfo)MemberwiseClone();
            c.Projectiles = Projectiles.Select(p => p.Copy()).ToList();
            c.Subattacks = Subattacks.Select(s => s.Copy()).ToList();
            return c;
        }
        public List<AnimDef> Animations = new List<AnimDef>();
        public int Type;
        public string Id = "", Class = "";
        public TextureRef Texture;
        public List<TextureRef> Textures = new List<TextureRef>();
        public List<TextureRef> TopTextures = new List<TextureRef>();
        public TextureRef[] ShapeTops = new TextureRef[6];
        public TextureRef Mask;
        public bool HasTex1, HasTex2;
        public int PlayerClass = -1;
        public bool SetSkin;
        public string UnlockSpecial = "";
        public int SkinUnlockLevel = -1;
        public bool NoSkinSelect;
        public string Family;
        public string Rarity;
        public string DefaultSkin;
        public string Group;
        public int PetObtain;
        public string ClassName { get { return (Id ?? "").TrimStart('_'); } }
        public List<UnlockRule> Unlocks = new List<UnlockRule>();
        public int Tex1, Tex2;
        public bool Connects;
        public bool Flying, ProtectFromSink;
        public bool DontFaceAttacks, DontFaceMovement;
        public bool WallTextureRepeat = true;
        public float BaseHalf = 0.5f, TopHalf = 0.25f, WallTall = 1f;
        public bool IsWall { get { return Class == "Wall" || Class == "DoubleWall"; } }
        public bool IsConnectedShape { get { return Class == "ConnectedWall" || Class == "CaveWall"; } }
        public float Scale = 1f;
        public bool Static, BlocksMove;
        public bool NoCover, BlockProjectiles;
        public bool AlwaysPositiveHealth;
        public bool OccupySquare, EnemyOccupySquare;
        public int ShotStopMask { get { return ExaltedSanctum.Protocol.ShotCover.StopMask(OccupySquare, EnemyOccupySquare, NoCover, BlockProjectiles, Static, IsEnemy); } }
        public bool FullOccupy;
        public bool NoMiniMap;
        public bool Encounter;
        public bool BgObject;
        public bool Invincible;
        public bool StasisImmune, StunImmune, DazedImmune, ParalyzeImmune, SlowImmune;
        public bool Immune { get { return Invincible && Array.IndexOf(Labels, "ENEMY") >= 0; } }
        public float InfoDistance;
        public string InfoTitle = "", InfoText = "", InfoImage = "";
        public string HelperTitle = "", HelperText = "";
        public float HelperRadius;
        public bool FollowMouse;
        public string MiniIcon = "";
        public bool HasMiniIconColor, HasMapColor;
        public Color32 MiniIconColor, MapColor;
        public TextureRef TextureFor(int objectId) { return Textures.Count > 1 ? Textures[(objectId & int.MaxValue) % Textures.Count] : Texture; }
        public TextureRef TopFor(int objectId) { return TopTextures.Count > 0 ? TopTextures[(objectId & int.MaxValue) % TopTextures.Count] : TextureFor(objectId); }
        public bool IsPortal { get { return Class == "Portal"; } }
        public bool IsPlayer { get { return Class == "Player"; } }
        public bool IsEnemy;
        internal sbyte InteractiveKnown;
        public bool InRealm;
        public float MinSize, MaxSize, SizeStep = 5f;
        public float ShadowSize = 100f;
        public float Z;
        public int ShadowColor;
        public float HitboxScale = 1f;
        public int HealthBar;
        public int BossRadius = 30;
        public float BossX, BossY;
        public bool HasWhileMoving, MovingFlying;
        public float MovingZ;
        public bool ShowName;
        public bool Locked;
        public bool Consumable;
        public bool Potion;
        public bool PetFood;
        public int QuickslotMax;
        public bool ForbidMaxHp, ForbidMaxMp;
        public int[] Equipment = new int[0];
        public int[] SlotTypes = new int[0];
        public int[] StartStats, MaxStats;
        public string DisplayId = "", Description = "";
        public string DungeonName = "";
        public string[] CommonDungeons = new string[0];
        public string[] CommonDungeonDiffs = new string[0];
        public int Tier = -1, MpCost;
        public int Quantity;
        public int ItemTier;
        public int LevelReq;
        public float Cooldown = 0.5f;
        public float KeyDifficulty;
        public List<KeyValuePair<int, int>> EquipBonuses = new List<KeyValuePair<int, int>>();
        public bool IsItem, Usable, InvUse, Soulbound, AdminOnly, Resurrects;
        public bool TakesNormal, TakesSoulbound;
        public int Doses, FameBonus, MpEndCost, XpBoost;
        public string[] AbilityNames = new string[0];
        public float[] AbilitySwitchTimes = new float[0];
        public List<AbilityBlockInfo> AbilityBlocks = new List<AbilityBlockInfo>();
        public float PowerLevel;
        public string[] Labels = new string[0];
        public bool IsST { get { return Array.IndexOf(Labels, "ST") >= 0; } }
        public bool InventoryAnimation;
        public bool SecretEmote;
        public List<KeyValuePair<float, TextureRef>> EmoteFrames = new List<KeyValuePair<float, TextureRef>>();
        public bool IsShiny { get { return InventoryAnimation || Array.IndexOf(Labels, "SHINY") >= 0; } }
        public List<SubattackInfo> Subattacks = new List<SubattackInfo>();
        public List<RelativeBoostInfo> RelativeBoosts = new List<RelativeBoostInfo>();
        public float AbilityDiscount = 1f;
        public int MeterMax;
        public string MeterCharge = "", MeterFullItem;
        public List<KeyValuePair<float, Color>> MeterColors = new List<KeyValuePair<float, Color>>();
        public Color MeterColor(float full) { foreach (var c in MeterColors) if (full <= c.Key) return c.Value; return MeterColors.Count > 0 ? MeterColors[MeterColors.Count - 1].Value : Color.green; }
        public List<string> EquipEffects = new List<string>();
        public List<string> InertEffects = new List<string>();
        public List<ProcInfo> Procs = new List<ProcInfo>();
        public List<ActivateInfo> Activates = new List<ActivateInfo>();
        public ActivateInfo Dash;
        public List<KeyValuePair<string, string>> ExtraTips = new List<KeyValuePair<string, string>>();
        public bool DrawOnGround, DrawUnder;
        public int DrawOnGroundOrder;
        public int RenderPriority;
        public bool NoGlow, NoOutline;
        public string Effect = "";
        public int EffectColor = -1;
        public EffectParams EffectArgs;
        public Dictionary<int, EffectParams> AltEffects;
        public Dictionary<int, TextureRef> AltTextures;
        public Dictionary<string, AnimDef> NamedAnimations;
        public Dictionary<int, StyleDef> Styles;
        public string ArcaneStyle;
        public Dictionary<string, string> ArcaneStyleIds;
        public string Model = "";
        public int Defense;
        public float BloodProb;
        public Color32 BloodColor = new Color32(0xFF, 0x00, 0x00, 255);
        public List<ProjectileInfo> Projectiles = new List<ProjectileInfo>();
        public int SlotType = -1;
        public float RateOfFire = 1f, ArcGapDegrees = 11.25f;
        public int NumProjectiles = 1;
        public int BurstCount;
        public float BurstDelay = 1f, BurstMinDelay = 0.6f;
        public float AngleCorrection, Rotation;
        public string HitSound = "monster/default_hit", DeathSound = "monster/default_death", OldSound;
        public Dictionary<int, string> Sounds = new Dictionary<int, string>();
        public bool Loot;
        public bool NexusPortal;
        public bool DungeonPortal;
        public bool TeleportingPortal;
        public string UseSound { get { string s; return Sounds.TryGetValue(0, out s) && !string.IsNullOrEmpty(s) ? s : !string.IsNullOrEmpty(OldSound) ? OldSound : null; } }
        public string ShotSound { get { return !string.IsNullOrEmpty(OldSound) ? OldSound : UseSound; } }
    }

    public sealed class GroundInfo
    {
        public int Type;
        public string Id = "";
        public TextureRef Texture;
        public List<TextureRef> Textures = new List<TextureRef>();
        public bool NoWalk;
        public bool HasMapColor;
        public Color32 MapColor;
        public float Speed = 1f;
        public TextureRef Edge, Corner, InnerCorner;
        public TextureRef Top;
        public List<TextureRef> TopTextures = new List<TextureRef>();
        public int CompositePriority;
        public int BlendPriority = -1;
        public bool NoBlend;
        public bool RandomOffset;
        public int AnimateKind;
        public float AnimateDx, AnimateDy;
        public bool SameTypeEdge;
        public bool Push;
        public bool Sink;
        public float Slip;
        public bool Sinking;
        public bool Alpha;
        public int MinDamage, MaxDamage;
    }

    public sealed class EquipmentSetInfo
    {
        public string Name;
        public HashSet<int> Pieces { get; } = new HashSet<int>();
        public readonly List<KeyValuePair<int, int>>[] Tiers = { new List<KeyValuePair<int, int>>(), new List<KeyValuePair<int, int>>(), new List<KeyValuePair<int, int>>() };
    }

    public sealed class ItemExtraInfo
    {
        public int CollectionIcon = -1, FeedPower, Dismantle;
        public string DismantleRarity;
    }

    public sealed partial class GameData
    {
        public int KeyStars = ExaltedSanctum.Protocol.StarRule.FromData;
        public ObjectTable Objects { get; } = new ObjectTable();
        public Dictionary<string, ObjectInfo> ObjectsById { get; } = new Dictionary<string, ObjectInfo>();
        public Dictionary<int, GroundInfo> Grounds { get; } = new Dictionary<int, GroundInfo>();
        public Dictionary<int, EquipmentSetInfo> SetOfItem { get; } = new Dictionary<int, EquipmentSetInfo>();
        public Dictionary<int, int> SetSkinColors { get; } = new Dictionary<int, int>();
        public ExaltedSanctum.Protocol.ExaltationTable Exaltations = new ExaltedSanctum.Protocol.ExaltationTable();
        public Dictionary<int, ItemExtraInfo> ItemExtras { get; } = new Dictionary<int, ItemExtraInfo>();
        public Dictionary<string, XElement> HelperDialogs { get; } = new Dictionary<string, XElement>();
        public Dictionary<int, ExaltedSanctum.Protocol.ForgeRecipe> Forge { get; } = new Dictionary<int, ExaltedSanctum.Protocol.ForgeRecipe>();
        public ExaltedSanctum.Protocol.ForgeSettings ForgeSettings = new ExaltedSanctum.Protocol.ForgeSettings();
        public readonly ExaltedSanctum.Protocol.EnchantTable Enchant = new ExaltedSanctum.Protocol.EnchantTable();
        public Dictionary<int, ObjectInfo> PetShots { get; } = new Dictionary<int, ObjectInfo>();
        public Dictionary<int, string> PetAbilities { get; } = new Dictionary<int, string>();
        public List<int> SkinOrder { get; } = new List<int>();
        public List<WardrobeEntry> WardrobeTitles { get; } = new List<WardrobeEntry>();
        public List<WardrobeEntry> WardrobeGravestones { get; } = new List<WardrobeEntry>();
        public readonly ExaltedSanctum.Protocol.EntranceTable Entrances = new ExaltedSanctum.Protocol.EntranceTable();
        public Dictionary<int, Dye.Motion> DyeMotions { get; } = new Dictionary<int, Dye.Motion>();
        public readonly ExaltedSanctum.Protocol.SkinPriceTable SkinPrices = new ExaltedSanctum.Protocol.SkinPriceTable();
        public readonly ExaltedSanctum.Protocol.EmotePriceTable EmotePrices = new ExaltedSanctum.Protocol.EmotePriceTable();
        public readonly ExaltedSanctum.Protocol.ShopCatalogue Shop = new ExaltedSanctum.Protocol.ShopCatalogue();
        public readonly ExaltedSanctum.Protocol.ArcaneStyles ArcaneStyles = new ExaltedSanctum.Protocol.ArcaneStyles();
        public int WardrobeHiddenTitles;
        public readonly ExaltedSanctum.Protocol.WardrobeTabTable WardrobeTable = new ExaltedSanctum.Protocol.WardrobeTabTable();

        public static GameData LoadFromStreamingAssets() { return FromFiles(ReadDataFiles()); }

        public sealed class DataFiles
        {
            public string[] Names;
            public byte[][] Bytes;
            public Exception[] Errors;
            public double ReadMs;
            public string Stamp, CachePath;
            public int Skipped;
            public bool ByBuild;
            public bool Unread;
        }

        public static DataFiles ReadDataFiles(bool lazy = false)
        {
            double t = LoadTimes.Now;
            var files = PluginAssets.AndDefinitions(AssetFiles.List("Data", ".xml", false));
            var d = new DataFiles { Names = files, Bytes = new byte[files.Length][], Errors = new Exception[files.Length] };
#if EXALTEDSANCTUM_DEPLOY
            d.ByBuild = true;
            d.Unread = lazy;
#endif
            if (!d.Unread) ReadBytes(d);
            d.ReadMs = LoadTimes.Now - t;
            string module = "";
            try { module = typeof(GameData).Module.ModuleVersionId.ToString("N"); } catch (Exception) { }
            d.Stamp = Application.version + "|" + Application.buildGUID + "|" + module;
            if (PluginAssets.Revision.Length > 0) d.Stamp += "|" + PluginAssets.Revision;
            d.CachePath = DataCache.PathFor(Application.persistentDataPath, Application.dataPath);
            return d;
        }

        public static void ReadBytes(DataFiles d)
        {
            double t = LoadTimes.Now;
            for (int i = 0; i < d.Names.Length; i++)
                try { d.Bytes[i] = AssetFiles.ReadBytes(d.Names[i]); }
                catch (Exception ex) { d.Errors[i] = ex; }
            d.Unread = false;
            d.ReadMs += LoadTimes.Now - t;
        }

        public static string LastSource = "";

        public static GameData Load(DataFiles d)
        {
            if (d.CachePath == null) { LastSource = "xml (no cache)"; if (d.Unread) return null; return FromFiles(d); }
            double t = LoadTimes.Now;
            string key = d.ByBuild ? DataCache.KeyOfBuild(d.Names, d.Stamp) : DataCache.KeyOf(d.Names, d.Bytes, d.Stamp), why;
            double hash = LoadTimes.Now - t;
            t = LoadTimes.Now;
            var cached = DataCache.TryRead(d.CachePath, key, out why);
            if (cached != null)
            {
                LastSource = "cache";
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "[load] data: from the cache, read {0:0} ms, hash {1:0} ms, cache {2:0} ms; {3} objects, {4} grounds",
                    d.ReadMs, hash, LoadTimes.Now - t, cached.Objects.Count, cached.Grounds.Count));
                Dye.Use(cached.DyeMotions);
                return cached;
            }
            Debug.Log("[load] data cache not used: " + why);
            LastSource = "xml (" + why + ")";
            if (d.Unread) return null;
            var data = FromFiles(d);
            if (d.Skipped > 0) { Debug.Log("[load] data cache not written: " + d.Skipped + " files skipped"); return data; }
            t = LoadTimes.Now;
            if (DataCache.Write(data, d.CachePath, key, out why))
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "[load] data cache written in {0:0} ms ({1:0.0} MB)", LoadTimes.Now - t, new FileInfo(d.CachePath).Length / 1048576.0));
            else Debug.LogWarning("[load] data cache not written: " + why);
            return data;
        }

        public static GameData FromFiles(DataFiles d)
        {
            var data = new GameData();
            double parse = 0, apply = 0, t;
            int files = 0;
            d.Skipped = 0;
            for (int i = 0; i < d.Names.Length; i++)
            {
                try
                {
                    if (d.Errors[i] != null) throw d.Errors[i];
                    if (PluginAssets.Owns(d.Names[i])) { data.AddPluginDocument(d.Bytes[i]); files++; continue; }
                    t = LoadTimes.Now; var doc = XDocument.Parse(AssetFiles.Text(d.Bytes[i])); parse += LoadTimes.Now - t;
                    t = LoadTimes.Now; data.AddDocument(doc); apply += LoadTimes.Now - t;
                    files++;
                }
                catch (Exception ex) { d.Skipped++; Debug.LogWarning("Skipped " + Path.GetFileName(d.Names[i]) + ": " + ex.Message); }
            }
            t = LoadTimes.Now;
            data.AddShopSkins();
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[load] data: {0} files, read {1:0} ms, parse {2:0} ms, apply {3:0} ms, shop {4:0} ms; {5} objects, {6} grounds",
                files, d.ReadMs, parse, apply, LoadTimes.Now - t, data.Objects.Count, data.Grounds.Count));
            data.Compact();
            Dye.Use(data.DyeMotions);
            return data;
        }

        private void AddShopSkins()
        {
            foreach (var p in SkinPrices.All.OrderBy(p => p.Key))
            {
                ObjectInfo s;
                if (!Objects.TryGetValue(p.Key, out s) || s.Class != "Skin" || s.SetSkin) continue;
                int price = ExaltedSanctum.Protocol.SkinRules.PriceOf(p.Value, s.UnlockSpecial, s.NoSkinSelect);
                if (ExaltedSanctum.Protocol.SkinRules.ForSale(price)) Shop.AddSkin(p.Key, s.DisplayId != "" ? s.DisplayId : s.Id, price);
            }
        }

        public void AddXml(string xml) { AddDocument(XDocument.Parse(xml)); }

        private void AddDocument(XDocument doc)
        {
            ArcaneStyles.Add(doc.Root);
            AddWinterLooks(doc.Root);
            foreach (var g in doc.Descendants("Ground")) AddGround(g);
            foreach (var s in doc.Descendants("EquipmentSet")) AddEquipmentSet(s);
            if (doc.Root != null && doc.Root.Name == "Exaltations") Exaltations = ExaltedSanctum.Protocol.ExaltationTable.Parse(doc.Root);
            Enchant.Add(doc.Root);
            Entrances.Add(doc.Root);
            SkinPrices.Add(doc.Root);
            EmotePrices.Add(doc.Root);
            Shop.Add(doc.Root);
            foreach (var f in doc.Descendants("ForgeSettings")) { var fe = f; ForgeSettings = ExaltedSanctum.Protocol.ForgeSettings.Parse(n => (string)fe.Attribute(n)); }
            foreach (var f in doc.Descendants("Recipe"))
            {
                var fe = f;
                var recipe = ExaltedSanctum.Protocol.ForgeRecipe.Parse(n => (string)fe.Attribute(n));
                if (recipe.Type >= 0) Forge[recipe.Type] = recipe;
            }
            foreach (var a in doc.Descendants("PetAbility"))
            {
                int type;
                if (TryHex((string)a.Attribute("type"), out type)) PetAbilities[type] = (string)a.Attribute("id") ?? "";
            }
            foreach (var a in doc.Descendants("PetProjectile")) AddPetShots(a);
            if (doc.Root != null && doc.Root.Name == "Wardrobe")
            foreach (var w in doc.Root.Elements()) AddWardrobe(w);
            if (doc.Root != null && doc.Root.Name == "HelperDialogs")
            foreach (var h in doc.Root.Elements("HelperDialog"))
            {
                var id = (string)h.Attribute("id") ?? "";
                HelperDialogs[id] = h;
                ObjectInfo known;
                if (ObjectsById.TryGetValue(id, out known)) ApplyHelper(known, h);
            }
            foreach (var x in doc.Descendants("ItemExtra")) AddItemExtra(x);
            foreach (var o in doc.Descendants("Object")) AddObject(o);
        }

        private void AddItemExtra(XElement x)
        {
            int type;
            if (!TryHex((string)x.Attribute("type"), out type)) return;
            var extra = new ItemExtraInfo
            {
                CollectionIcon = (int)ReadFloatAttr(x, "collectionIcon", -1f),
                FeedPower = (int)ReadFloatAttr(x, "feedPower", 0f)
            };
            foreach (var r in new[] { "Common", "Rare", "Legendary", "Mythical" })
                if (x.Attribute("dismantle" + r) != null) { extra.DismantleRarity = r.ToLowerInvariant(); extra.Dismantle = (int)ReadFloatAttr(x, "dismantle" + r, 0f); }
            ItemExtras[type] = extra;
        }

        private void AddWardrobe(XElement w)
        {
            string tag = w.Name.LocalName;
            if (tag == "WardrobeHiddenTitles") { WardrobeHiddenTitles = (int)ReadFloatAttr(w, "count", 0f); return; }
            WardrobeTable.Add(tag, a => (string)w.Attribute(a));
            var list = tag == "WardrobeTitle" ? WardrobeTitles : tag == "WardrobeGravestone" ? WardrobeGravestones : null;
            if (list == null) return;
            int wt;
            TryHex((string)w.Attribute("type"), out wt);
            var entry = new WardrobeEntry { Type = wt, Name = (string)w.Attribute("name") ?? "", Kind = (string)w.Attribute("kind") ?? "",
                Theme = (string)w.Attribute("theme") ?? "", Tier = (int)ReadFloatAttr(w, "tier", 0f),
                Text = (string)w.Attribute("unlock") ?? (string)w.Attribute("description") ?? "", Amount = (string)w.Attribute("amount") ?? "",
                Secret = (string)w.Attribute("secret") == "1" };
            int index;
            if (w.Attribute("file") != null && TryHex((string)w.Attribute("index"), out index))
                entry.Picture = new TextureRef { Sheet = (string)w.Attribute("file"), Index = index };
            list.Add(entry);
        }

        private void AddPetShots(XElement a)
        {
            int type;
            if (!TryHex((string)a.Attribute("type"), out type)) return;
            var shot = new ObjectInfo { Type = type, Id = (string)a.Attribute("id") ?? "" };
            foreach (var pe in a.Elements("Projectile")) shot.Projectiles.Add(ReadProjectile(pe, 0));
            foreach (var p in shot.Projectiles) if (p.DrawSize == NoDrawSize) p.DrawSize = ShooterDrawSize(null);
            PetShots[type] = shot;
        }

        private void AddEquipmentSet(XElement s)
        {
            var set = new EquipmentSetInfo { Name = (string)s.Attribute("id") ?? "" };
            string[] tierTags = { "ActivateOnEquip2", "ActivateOnEquip3", "ActivateOnEquipAll" };
            for (int t = 0; t < 3; t++)
                foreach (var eq in s.Elements(tierTags[t]))
                {
                    int stat = StatId((string)eq.Attribute("stat"));
                    if (eq.Value.Trim() == "IncrementStat" && stat >= 0) set.Tiers[t].Add(new KeyValuePair<int, int>(stat, (int)ReadFloatAttr(eq, "amount", 0f)));
                }
            foreach (var eq in s.Elements().Where(e => (e.Name.LocalName == "ActivateOnEquipAll" || e.Name.LocalName == "ActivateOnEquipCustom") && e.Value.Trim() == "ChangeSkin"))
            {
                int skinType, color;
                if (!TryHex((string)eq.Attribute("skinType"), out skinType)) continue;
                SetSkinColors[skinType] = TryHex((string)eq.Attribute("color"), out color) && color != 0 ? color : 0x00ff00;
            }
            foreach (var p in s.Elements("Setpiece"))
            {
                int piece;
                if (TryHex((string)p.Attribute("itemtype"), out piece)) { set.Pieces.Add(piece); SetOfItem[piece] = set; }
            }
        }

        private void AddGround(XElement g)
        {
            int type;
            if (!TryHex((string)g.Attribute("type"), out type)) return;
            Grounds[type] = new GroundInfo
            {
                Type = type,
                Id = (string)g.Attribute("id") ?? "",
                Texture = ReadTexture(g),
                NoWalk = g.Element("NoWalk") != null,
                Edge = g.Element("Edge") != null ? ReadTexture(g.Element("Edge")) : new TextureRef(),
                Corner = g.Element("Corner") != null ? ReadTexture(g.Element("Corner")) : new TextureRef(),
                InnerCorner = g.Element("InnerCorner") != null ? ReadTexture(g.Element("InnerCorner")) : new TextureRef(),
                SameTypeEdge = g.Element("SameTypeEdgeMode") != null,
                BlendPriority = (int)ReadFloat(g.Element("BlendPriority"), -1f),
                NoBlend = g.Element("NoBlend") != null,
                RandomOffset = g.Element("RandomOffset") != null,
                CompositePriority = (int)ReadFloat(g.Element("CompositePriority"), 0f),
                AnimateKind = g.Element("Animate") == null ? 0 : ((string)g.Element("Animate")).Trim() == "Wave" ? 1 : ((string)g.Element("Animate")).Trim() == "Flow" ? 2 : 0,
                AnimateDx = ReadFloatAttr(g.Element("Animate") ?? g, "dx", 0f),
                AnimateDy = ReadFloatAttr(g.Element("Animate") ?? g, "dy", 0f),
                Speed = ReadFloat(g.Element("Speed"), 1f),
                Push = g.Element("Push") != null,
                Sink = g.Element("Sink") != null,
                Sinking = g.Element("Sinking") != null,
                Slip = Mathf.Clamp(ReadFloat(g.Element("Slip"), 0f), 0f, ExaltedSanctum.Protocol.GroundSlip.MaxMs),
                Alpha = g.Element("Alpha") != null,
                MinDamage = (int)ReadFloat(g.Element("MinDamage"), 0f),
                MaxDamage = (int)ReadFloat(g.Element("MaxDamage"), 0f)
            };
            Grounds[type].Textures.AddRange(RandomTextures(g));
            if (g.Element("Top") != null)
            {
                Grounds[type].Top = ReadTexture(g.Element("Top"));
                Grounds[type].TopTextures.AddRange(RandomTextures(g.Element("Top")));
            }
            int groundColor;
            if (TryColor((string)g.Element("Color"), out groundColor)) { Grounds[type].HasMapColor = true; Grounds[type].MapColor = Rgb(groundColor); }
        }

        public static bool OwnsSkin(ExaltedSanctum.Protocol.AccountInfo account, ObjectInfo skin)
        {
            return skin != null && (ExaltedSanctum.Protocol.SkinRules.Free(skin.Type, skin.SkinUnlockLevel) || (account != null && account.OwnedSkins.Contains(skin.Type)));
        }

        public List<ObjectInfo> SkinsOf(int classType)
        {
            var list = new List<ObjectInfo>();
            foreach (int t in SkinOrder)
            {
                ObjectInfo s;
                if (Objects.TryGetValue(t, out s) && s.Class == "Skin" && s.PlayerClass == classType && !s.SetSkin) list.Add(s);
            }
            return list;
        }

        public static int StatId(string stat)
        {
            switch ((stat ?? "").Trim().ToUpperInvariant())
            {
                case "MAXHP": return 0; case "MAXMP": return 3; case "ATT": return 20; case "DEF": return 21; case "SPD": return 22;
                case "VIT": return 26; case "WIS": return 27; case "DEX": return 28;
            }
            int id;
            return int.TryParse(stat, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) ? id : -1;
        }

        internal const int NoDrawSize = int.MinValue;
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
