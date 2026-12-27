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
        public Dictionary<int, ObjectInfo> Objects { get; } = new Dictionary<int, ObjectInfo>();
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
            var files = AssetFiles.List("Data", ".xml", false);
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
            foreach (var g in doc.Descendants("Ground"))
            {
                int type;
                if (!TryHex((string)g.Attribute("type"), out type)) continue;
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
            foreach (var s in doc.Descendants("EquipmentSet"))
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
            foreach (var a in doc.Descendants("PetProjectile"))
            {
                int type;
                if (!TryHex((string)a.Attribute("type"), out type)) continue;
                var shot = new ObjectInfo { Type = type, Id = (string)a.Attribute("id") ?? "" };
                foreach (var pe in a.Elements("Projectile")) shot.Projectiles.Add(ReadProjectile(pe, 0));
                foreach (var p in shot.Projectiles) if (p.DrawSize == NoDrawSize) p.DrawSize = ShooterDrawSize(null);
                PetShots[type] = shot;
            }
            if (doc.Root != null && doc.Root.Name == "Wardrobe")
            foreach (var w in doc.Root.Elements())
            {
                string tag = w.Name.LocalName;
                if (tag == "WardrobeHiddenTitles") { WardrobeHiddenTitles = (int)ReadFloatAttr(w, "count", 0f); continue; }
                WardrobeTable.Add(tag, a => (string)w.Attribute(a));
                var list = tag == "WardrobeTitle" ? WardrobeTitles : tag == "WardrobeGravestone" ? WardrobeGravestones : null;
                if (list == null) continue;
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
            if (doc.Root != null && doc.Root.Name == "HelperDialogs")
            foreach (var h in doc.Root.Elements("HelperDialog"))
            {
                var id = (string)h.Attribute("id") ?? "";
                HelperDialogs[id] = h;
                ObjectInfo known;
                if (ObjectsById.TryGetValue(id, out known)) ApplyHelper(known, h);
            }
            foreach (var x in doc.Descendants("ItemExtra"))
            {
                int type;
                if (!TryHex((string)x.Attribute("type"), out type)) continue;
                var extra = new ItemExtraInfo
                {
                    CollectionIcon = (int)ReadFloatAttr(x, "collectionIcon", -1f),
                    FeedPower = (int)ReadFloatAttr(x, "feedPower", 0f)
                };
                foreach (var r in new[] { "Common", "Rare", "Legendary", "Mythical" })
                    if (x.Attribute("dismantle" + r) != null) { extra.DismantleRarity = r.ToLowerInvariant(); extra.Dismantle = (int)ReadFloatAttr(x, "dismantle" + r, 0f); }
                ItemExtras[type] = extra;
            }
            foreach (var o in doc.Descendants("Object"))
            {
                int type;
                if (!TryHex((string)o.Attribute("type"), out type)) continue;
                var cls = (string)o.Element("Class") ?? "";
                var info = new ObjectInfo
                {
                    Type = type,
                    Id = (string)o.Attribute("id") ?? "",
                    Class = cls,
                    Family = (string)o.Element("Family"),
                    Rarity = (string)o.Element("Rarity"),
                    DefaultSkin = (string)o.Element("DefaultSkin"),
                    Group = (string)o.Element("Group"),
                    PetObtain = o.Element("NoHatchOrFuse") != null ? 2 : o.Element("BasicPet") != null ? 0 : 1,
                    Texture = ReadTexture(o),
                    Scale = ReadFloat(o.Element("Size"), 100f) / 100f,
                    Static = o.Element("Static") != null,
                    BlocksMove = o.Element("OccupySquare") != null || o.Element("FullOccupy") != null,
                    FullOccupy = o.Element("FullOccupy") != null,
                    OccupySquare = o.Element("OccupySquare") != null,
                    EnemyOccupySquare = o.Element("EnemyOccupySquare") != null,
                    NoCover = o.Element("NoCover") != null,
                    BlockProjectiles = o.Element("BlockProjectiles") != null,
                    AlwaysPositiveHealth = o.Element("AlwaysPositiveHealth") != null,
                    IsEnemy = o.Element("Enemy") != null,
                    InRealm = o.Element("Terrain") != null,
                    Model = (string)o.Element("Model") ?? "",
                    Effect = ((string)o.Element("Effect") ?? "").Trim(),
                    EffectColor = o.Element("Effect") != null && o.Element("Effect").Attribute("color") != null
                        ? Convert.ToInt32((string)o.Element("Effect").Attribute("color"), 16) : -1,
                    EffectArgs = o.Element("Effect") != null ? ReadEffect(o.Element("Effect")) : null,
                    DrawOnGround = o.Element("DrawOnGround") != null,
                    DrawUnder = o.Element("DrawUnder") != null,
                    MinSize = ReadFloat(o.Element("MinSize"), 0f),
                    MaxSize = ReadFloat(o.Element("MaxSize"), 0f),
                    SizeStep = ReadFloat(o.Element("SizeStep"), 5f),
                    ShadowSize = ReadFloat(o.Element("ShadowSize"), 100f),
                    Z = ReadFloat(o.Element("Z"), 0f),
                    ShadowColor = o.Element("ShadowColor") != null ? Convert.ToInt32(((string)o.Element("ShadowColor")).Trim(), 16) : 0,
                    Defense = (int)ReadFloat(o.Element("Defense"), 0f),
                    SlotType = (int)ReadFloat(o.Element("SlotType"), -1f),
                    RateOfFire = ReadFloat(o.Element("RateOfFire"), 1f),
                    NumProjectiles = (int)ReadFloat(o.Element("NumProjectiles"), 1f),
                    ArcGapDegrees = ReadFloat(o.Element("ArcGap"), 11.25f),
                    AngleCorrection = ReadFloat(o.Element("AngleCorrection"), 0f),
                    Rotation = ReadFloat(o.Element("Rotation"), 0f)
                };
                foreach (var te in RandomTextures(o)) info.Textures.Add(te);
                if (o.Element("Top") != null)
                {
                    info.TopTextures.AddRange(RandomTextures(o.Element("Top")));
                    var one = ReadTexture(o.Element("Top"));
                    if (info.TopTextures.Count == 0 && one.IsValid) info.TopTextures.Add(one);
                }
                string[] shapeTags = { "DotTexture", "ShortLineTexture", "LTexture", "LineTexture", "TTexture", "CrossTexture" };
                for (int i = 0; i < shapeTags.Length; i++) if (o.Element(shapeTags[i]) != null) info.ShapeTops[i] = ReadRef(o.Element(shapeTags[i]));
                if (o.Element("Mask") != null) info.Mask = ReadRef(o.Element("Mask"));
                int wearer;
                if (TryHex((string)o.Element("PlayerClassType"), out wearer)) info.PlayerClass = wearer == 0xffff ? wearer : OurClass(wearer);
                info.SetSkin = ((string)o.Element("UnlockSpecial") ?? "").Trim() == "Set Skin";
                if (cls == "Skin")
                {
                    info.UnlockSpecial = ((string)o.Element("UnlockSpecial") ?? "").Trim();
                    int level;
                    if (o.Element("UnlockLevel") != null && o.Element("UnlockLevel").Attribute("level") == null && int.TryParse(o.Element("UnlockLevel").Value.Trim(), out level)) info.SkinUnlockLevel = level;
                    info.NoSkinSelect = o.Element("NoSkinSelect") != null;
                    if (!Objects.ContainsKey(type)) SkinOrder.Add(type);
                }
                foreach (var unlock in o.Elements("UnlockLevel"))
                    if (unlock.Attribute("level") != null) info.Unlocks.Add(new UnlockRule { ClassId = unlock.Value.Trim(), Level = (int)unlock.Attribute("level") });
                int dye;
                if (TryHex((string)o.Element("Tex1"), out dye)) { info.Tex1 = dye; info.HasTex1 = true; }
                if (TryHex((string)o.Element("Tex2"), out dye)) { info.Tex2 = dye; info.HasTex2 = true; }
                var moves = o.Element("AnimatedDye");
                if (moves != null)
                {
                    var m = new Dye.Motion { Type = (int?)moves.Attribute("type") ?? 0, Speed = (int?)moves.Attribute("speed") ?? 0, PivotX = (float?)moves.Attribute("pivotX") ?? 0f, PivotY = (float?)moves.Attribute("pivotY") ?? 0f };
                    if (info.HasTex1) DyeMotions[info.Tex1] = m;
                    if (info.HasTex2) DyeMotions[info.Tex2] = m;
                }
                info.Connects = o.Element("Connects") != null;
                info.Flying = o.Element("Flying") != null;
                if (o.Element("CustomHitbox") != null) info.HitboxScale = ReadFloatAttr(o.Element("CustomHitbox"), "scale", 1f);
                info.HealthBar = (int)ReadFloat(o.Element("HealthBar"), 0f);
                var boss = o.Element("HealthBarBoss");
                if (boss != null)
                {
                    info.BossRadius = (int)ReadFloatAttr(boss, "radius", 30f);
                    info.BossX = ReadFloatAttr(boss, "xOffset", 0f);
                    info.BossY = ReadFloatAttr(boss, "yOffset", 0f);
                }
                var moving = o.Element("WhileMoving");
                if (moving != null)
                {
                    info.HasWhileMoving = true;
                    info.MovingZ = ReadFloat(moving.Element("Z"), 0f);
                    info.MovingFlying = moving.Element("Flying") != null;
                }
                var ground = o.Element("DrawOnGround");
                if (ground != null) info.DrawOnGroundOrder = (int)ReadFloatAttr(ground, "order", 0f);
                info.RenderPriority = o.Element("RenderOrder") != null ? (int)ReadFloatAttr(o.Element("RenderOrder"), "priority", 0f) : 0;
                info.NoGlow = o.Element("NoGlow") != null;
                info.NoOutline = o.Element("NoOutline") != null;
                info.ShowName = o.Element("ShowName") != null;
                info.ProtectFromSink = o.Element("ProtectFromSink") != null;
                info.DontFaceAttacks = o.Element("DontFaceAttacks") != null;
                info.DontFaceMovement = o.Element("DontFaceMovement") != null;
                info.WallTextureRepeat = o.Element("NoWallTextureRepeat") == null;
                if (o.Element("BaseIndent") != null) info.BaseHalf = 0.5f - ReadFloat(o.Element("BaseIndent"), 0f);
                if (o.Element("TopIndent") != null) info.TopHalf = 0.5f - ReadFloat(o.Element("TopIndent"), 0f);
                info.WallTall = ReadFloat(o.Element("Height"), 1f);
                info.BloodProb = ReadFloat(o.Element("BloodProb"), 0f);
                int blood;
                if (TryHex((string)o.Element("BloodColor"), out blood)) info.BloodColor = Rgb(blood);
                info.NoMiniMap = o.Element("NoMiniMap") != null;
                info.BgObject = o.Element("BgObject") != null;
                info.Invincible = o.Element("Invincible") != null;
                info.StasisImmune = o.Element("StasisImmune") != null; info.StunImmune = o.Element("StunImmune") != null;
                info.DazedImmune = o.Element("DazedImmune") != null; info.ParalyzeImmune = o.Element("ParalyzeImmune") != null;
                info.SlowImmune = o.Element("SlowImmune") != null;
                info.FollowMouse = o.Element("FollowMouse") != null;
                var infoBox = o.Element("InteractInfo");
                if (infoBox != null)
                {
                    info.InfoDistance = ReadFloatAttr(infoBox, "distance", 1f);
                    info.InfoTitle = ((string)infoBox.Attribute("title") ?? "").Trim();
                    info.InfoText = ((string)infoBox.Attribute("text") ?? "").Trim();
                    info.InfoImage = ((string)infoBox.Attribute("image") ?? "").Trim();
                }
                var helper = o.Element("HelperDialog");
                if (helper != null) ApplyHelper(info, helper);
                var miniIcon = o.Element("MinimapIcon");
                if (miniIcon != null)
                {
                    info.MiniIcon = ((string)miniIcon.Attribute("piece") ?? "").Trim();
                    int iconColor;
                    if (TryColor((string)miniIcon.Attribute("color"), out iconColor)) { info.HasMiniIconColor = true; info.MiniIconColor = Rgb(iconColor); }
                }
                info.Encounter = o.Element("Encounter") != null;
                int mapColor;
                if (TryColor((string)o.Element("Color"), out mapColor)) { info.HasMapColor = true; info.MapColor = Rgb(mapColor); }
                int seq = 0;
                foreach (var pe in o.Elements("Projectile")) info.Projectiles.Add(ReadProjectile(pe, seq++));
                foreach (var p in info.Projectiles) if (p.DrawSize == NoDrawSize) p.DrawSize = ShooterDrawSize(o.Element("Size"));
                info.BurstCount = (int)ReadFloat(o.Element("BurstCount"), 0f);
                info.BurstDelay = ReadFloat(o.Element("BurstDelay"), 1f);
                info.BurstMinDelay = ReadFloat(o.Element("BurstMinDelay"), 0.6f);
                foreach (var se in o.Elements("Subattack"))
                {
                    var sub = new SubattackInfo
                    {
                        Index = (int)ReadFloatAttr(se, "index", 0f), ProjectileId = (int)ReadFloatAttr(se, "projectileId", 0f),
                        NumProjectiles = (int)ReadFloat(se.Element("NumProjectiles"), ReadFloat(o.Element("NumProjectiles"), 1f)),
                        RateOfFire = ReadFloat(se.Element("RateOfFire"), ReadFloat(o.Element("RateOfFire"), 1f)),
                        ArcGap = ReadFloat(se.Element("ArcGap"), -1f),
                        DefaultAngle = ReadFloat(se.Element("DefaultAngle") ?? se.Element("defaultAngle"), ReadFloat(o.Element("DefaultAngle"), 0f)),
                        BurstCount = (int)ReadFloat(se.Element("BurstCount"), info.BurstCount),
                        BurstDelay = ReadFloat(se.Element("BurstDelay"), info.BurstDelay),
                        BurstMinDelay = ReadFloat(se.Element("BurstMinDelay"), info.BurstMinDelay)
                    };
                    var incr = se.Element("DefaultAngleIncr");
                    if (incr != null)
                    {
                        sub.AngleIncr = ReadFloat(incr, 0f);
                        sub.AngleIncrMin = ReadFloatAttr(incr, "minAngle", 0f); sub.AngleIncrMax = ReadFloatAttr(incr, "maxAngle", 0f);
                    }
                    ReadOffset(se.Element("PosOffset") != null ? se : o, out sub.PosOffsetX, out sub.PosOffsetY);
                    foreach (var pe in se.Elements("ProjectilePattern"))
                    {
                        var pat = new SubattackInfo
                        {
                            ProjectileId = (int)ReadFloatAttr(pe, "projectileId", sub.ProjectileId),
                            NumProjectiles = (int)ReadFloat(pe.Element("NumProjectiles"), sub.NumProjectiles),
                            ArcGap = ReadFloat(pe.Element("ArcGap"), sub.ArcGap),
                            DefaultAngle = sub.DefaultAngle + ReadFloat(pe.Element("DefaultAngle") ?? pe.Element("defaultAngle"), 0f)
                        };
                        ReadOffset(pe, out pat.PosOffsetX, out pat.PosOffsetY);
                        pat.PosOffsetX += sub.PosOffsetX; pat.PosOffsetY += sub.PosOffsetY;
                        sub.Patterns.Add(pat);
                    }
                    info.Subattacks.Add(sub);
                    var kind = info.Projectiles.Find(p => p.BulletType == sub.ProjectileId) ?? (sub.ProjectileId < info.Projectiles.Count ? info.Projectiles[sub.ProjectileId] : null);
                    if (kind == null) continue;
                    kind.Shots = sub.NumProjectiles;
                    if (sub.ArcGap >= 0f) kind.ArcGapDegrees = sub.ArcGap;
                }
                var firstSub = info.Subattacks.Find(s => s.ProjectileId == 0) ?? (info.Subattacks.Count > 0 ? info.Subattacks[0] : null);
                if (firstSub != null)
                {
                    if (o.Element("RateOfFire") == null) info.RateOfFire = firstSub.RateOfFire;
                    if (o.Element("NumProjectiles") == null) info.NumProjectiles = firstSub.NumProjectiles;
                    if (o.Element("ArcGap") == null && firstSub.ArcGap >= 0f) info.ArcGapDegrees = firstSub.ArcGap;
                }
                var slotTypes = (string)o.Element("SlotTypes");
                if (!string.IsNullOrEmpty(slotTypes))
                {
                    var parts = slotTypes.Split(',');
                    info.SlotTypes = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++) { int st; TryHex(parts[i].Trim(), out st); info.SlotTypes[i] = st == 0 ? 10 : st; }
                }
                var equipment = (string)o.Element("Equipment");
                if (!string.IsNullOrEmpty(equipment))
                {
                    var parts = equipment.Split(',');
                    info.Equipment = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++) { int et; info.Equipment[i] = TryHex(parts[i].Trim(), out et) ? et : -1; }
                }
                if (o.Element("Player") != null)
                {
                    string[] statTags = { "MaxHitPoints", "MaxMagicPoints", "Attack", "Defense", "Speed", "Dexterity", "HpRegen", "MpRegen" };
                    info.StartStats = new int[statTags.Length]; info.MaxStats = new int[statTags.Length];
                    for (int i = 0; i < statTags.Length; i++)
                    {
                        var se = o.Element(statTags[i]);
                        if (se == null) continue;
                        info.StartStats[i] = (int)ReadFloat(se, 0f);
                        var ma = se.Attribute("max");
                        float mv; info.MaxStats[i] = ma != null && float.TryParse(ma.Value, out mv) ? (int)mv : 0;
                    }
                }
                info.HitSound = (string)o.Element("HitSound") ?? info.HitSound;
                info.DeathSound = (string)o.Element("DeathSound") ?? info.DeathSound;
                if (info.Class != "Character" && info.Class != "Player") info.HitSound = info.DeathSound = null;
                info.OldSound = (string)o.Element("OldSound");
                foreach (var se in o.Elements("Sound")) info.Sounds[(int)ReadFloatAttr(se, "id", 0f)] = se.Value.Trim();
                foreach (var alt in o.Elements("AltTexture"))
                {
                    int altId = (int)ReadFloatAttr(alt, "id", 0f);
                    var altPicture = ReadTexture(alt);
                    if (altPicture.IsValid)
                    {
                        if (info.AltTextures == null) info.AltTextures = new Dictionary<int, TextureRef>();
                        info.AltTextures[altId] = altPicture;
                    }
                    var ae = alt.Element("Effect");
                    if (ae == null) continue;
                    if (info.AltEffects == null) info.AltEffects = new Dictionary<int, EffectParams>();
                    var p = ReadEffect(ae);
                    p.Name = ae.Value.Trim();
                    p.Color = ae.Attribute("color") != null ? Convert.ToInt32((string)ae.Attribute("color"), 16) : -1;
                    info.AltEffects[altId] = p;
                }
                foreach (var style in o.Elements("Presentation").Elements("Style"))
                {
                    var sd = new StyleDef { Id = (string)style.Attribute("id") ?? "" };
                    foreach (var step in style.Elements("StyleStep"))
                        sd.Steps.Add(new StyleStep
                        {
                            Action = step.Value.Trim(),
                            AltTextureId = (int)ReadFloatAttr(step, "altTextureId", -1f),
                            AnimId = (string)step.Attribute("id"),
                            Plays = (int)ReadFloatAttr(step, "loop", 0f),
                            PeriodMs = (int)(ReadFloatAttr(step, "period", 0f) * 1000f),
                            TimeMs = (int)(ReadFloatAttr(step, "time", 0f) * 1000f),
                            Visible = (string)step.Attribute("visible") != "false"
                        });
                    if (info.Styles == null) info.Styles = new Dictionary<int, StyleDef>();
                    info.Styles[StyleHash(sd.Id)] = sd;
                }
                info.ArcaneStyle = (string)o.Element("SetArcaneStyle");
                foreach (var a in o.Elements("ArcaneStyle"))
                {
                    if (info.ArcaneStyleIds == null) info.ArcaneStyleIds = new Dictionary<string, string>();
                    info.ArcaneStyleIds[(string)a.Attribute("id") ?? ""] = a.Value.Trim();
                }
                info.Loot = o.Element("Loot") != null;
                info.NexusPortal = o.Element("NexusPortal") != null;
                info.DungeonPortal = o.Element("DungeonPortal") != null;
                info.TeleportingPortal = o.Element("TeleportingPortal") != null;
                info.Cooldown = ReadFloat(o.Element("Cooldown"), 0.5f);
                info.KeyDifficulty = ReadFloat(o.Element("DungeonDifficulty"), 0f);
                info.Consumable = o.Element("Consumable") != null;
                info.Potion = o.Element("Potion") != null;
                info.PetFood = o.Element("PetFood") != null;
                var quick = o.Element("QuickslotAllowed");
                info.QuickslotMax = quick == null ? 0 : (int)ReadFloatAttr(quick, "maxstack", 1f);
                info.ForbidMaxHp = o.Element("ForbidUseOnMaxHP") != null;
                info.ForbidMaxMp = o.Element("ForbidUseOnMaxMP") != null;
                info.Locked = o.Element("LockedPortal") != null;
                info.DisplayId = (string)o.Element("DisplayId") ?? "";
                info.Description = ((string)o.Element("Description") ?? "").Replace("\\n", "\n");
                info.DungeonName = (string)o.Element("DungeonName") ?? "";
                var common = o.Elements("CommonDungeon").ToArray();
                info.CommonDungeons = common.Select(c => ((string)c ?? "").Trim()).ToArray();
                info.CommonDungeonDiffs = common.Select(c => (string)c.Attribute("diff") ?? "").ToArray();
                info.Tier = o.Element("Tier") != null ? (int)ReadFloat(o.Element("Tier"), -1f) : -1;
                info.MpCost = (int)ReadFloat(o.Element("MpCost"), 0f);
                info.Quantity = (int)ReadFloat(o.Element("Quantity"), 0f);
                info.ItemTier = (int)ReadFloat(o.Element("ItemTier"), 0f);
                var blocks = o.Elements("Ability").ToArray();
                info.AbilityNames = blocks.Select(b => (string)b.Attribute("name") ?? "").ToArray();
                info.AbilitySwitchTimes = blocks.Select(b => ReadFloat(b.Element("SwitchTime"), 0f)).ToArray();
                foreach (var b in blocks)
                {
                    var blk = new AbilityBlockInfo { Name = (string)b.Attribute("name") ?? "", MpCost = (int)ReadFloat(b.Element("MpCost"), 0f), MpEndCost = (int)ReadFloat(b.Element("MpEndCost"), 0f),
                        AbilityTime = ReadFloat(b.Element("AbilityTime"), 0f), NoChange = b.Element("NoChange") != null, FullChange = b.Element("FullChange") != null };
                    foreach (var ae in b.Elements("Activate"))
                    {
                        var act = new ActivateInfo { Kind = ae.Value.Trim() };
                        foreach (var at in ae.Attributes()) act.Attributes[at.Name.LocalName] = at.Value;
                        blk.Activates.Add(act);
                    }
                    foreach (var tip in b.Elements("ExtraTooltipData").Elements("EffectInfo"))
                        blk.Tips.Add(new KeyValuePair<string, string>((string)tip.Attribute("name") ?? "", (string)tip.Attribute("description") ?? ""));
                    info.AbilityBlocks.Add(blk);
                }
                if (blocks.Length > 0 && o.Element("MpCost") == null)
                    info.MpCost = blocks.Min(b => (int)ReadFloat(b.Element("MpCost"), 0f));
                info.LevelReq = (int)ReadFloat(o.Element("LevelReq"), 0f);
                info.IsItem = o.Element("Item") != null;
                info.Usable = o.Element("Usable") != null;
                info.InvUse = o.Element("InvUse") != null;
                info.Soulbound = o.Element("Soulbound") != null;
                info.TakesNormal = o.Element("CanPutNormalObjects") != null;
                info.TakesSoulbound = o.Element("CanPutSoulboundObjects") != null;
                info.AdminOnly = o.Element("AdminOnly") != null;
                info.Resurrects = o.Element("Resurrects") != null;
                info.Doses = (int)ReadFloat(o.Element("Doses"), 0f);
                info.FameBonus = (int)ReadFloat(o.Element("FameBonus"), 0f);
                info.MpEndCost = (int)ReadFloat(o.Element("MpEndCost"), 0f);
                info.XpBoost = (int)ReadFloat(o.Element("XpBoost") ?? o.Element("XPBonus"), 0f);
                info.PowerLevel = ReadFloat(o.Element("PowerLevel"), 0f);
                var labels = (string)o.Element("Labels");
                if (!string.IsNullOrEmpty(labels)) info.Labels = labels.Split(',');
                info.InventoryAnimation = o.Element("InventoryAnimation") != null;
                info.SecretEmote = o.Element("SecretEmote") != null;
                var emoteAnim = o.Element("EmoteAnimation");
                if (emoteAnim != null)
                    foreach (var f in emoteAnim.Elements("Frame"))
                        if (f.Element("Texture") != null) info.EmoteFrames.Add(new KeyValuePair<float, TextureRef>(ReadFloatAttr(f, "time", 0.1f), ReadRef(f.Element("Texture"))));
                foreach (var te in o.Elements())
                {
                    string tag = te.Name.LocalName;
                    bool meterRuns = o.Element("Meter") != null && (tag == "OnPlayerKill" && te.Value.Trim() == "FillMeter" || tag == "OnMeterFull" && te.Value.Trim() == "SwapItem");
                    if (!tag.StartsWith("On") || !(tag.EndsWith("Activate") || tag == "OnPlayerKill" || tag == "OnMeterFull")) continue;
                    var proc = ProcInfo.Read(te);
                    info.Procs.Add(proc);
                    if (!proc.Runs && !meterRuns) info.InertEffects.Add(tag + " " + te.Value.Trim());
                }
                var meter = o.Element("Meter");
                if (meter != null)
                {
                    info.MeterMax = (int)ReadFloatAttr(meter, "maxValue", 0f);
                    info.MeterCharge = (string)meter.Attribute("chargeString") ?? "";
                    foreach (var bc in meter.Elements("BarColor"))
                    {
                        int rgb;
                        if (TryHex(bc.Value.Trim(), out rgb))
                            info.MeterColors.Add(new KeyValuePair<float, Color>(ReadFloatAttr(bc, "maxValue", 1f), new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f)));
                    }
                    var swap = o.Element("OnMeterFull");
                    if (swap != null && swap.Value.Trim() == "SwapItem") info.MeterFullItem = (string)swap.Attribute("newItem");
                }
                foreach (var ae in o.Elements("Activate"))
                {
                    var act = new ActivateInfo { Kind = ae.Value.Trim() };
                    foreach (var at in ae.Attributes()) act.Attributes[at.Name.LocalName] = at.Value;
                    info.Activates.Add(act);
                }
                var dashEl = o.Element("StartUse")?.Elements("Activate").FirstOrDefault(a => a.Value.Trim() == "Dash");
                if (dashEl != null)
                {
                    info.Dash = new ActivateInfo { Kind = "Dash" };
                    foreach (var at in dashEl.Attributes()) info.Dash.Attributes[at.Name.LocalName] = at.Value;
                }
                foreach (var tip in o.Elements("ExtraTooltipData").Elements("EffectInfo"))
                    info.ExtraTips.Add(new KeyValuePair<string, string>((string)tip.Attribute("name") ?? "", (string)tip.Attribute("description") ?? ""));
                foreach (var eq in o.Elements("ActivateOnEquip"))
                {
                    string kind = eq.Value.Trim();
                    int stat = StatId((string)eq.Attribute("stat")), relativeTo = StatId((string)eq.Attribute("statRelativeTo"));
                    if (kind == "IncrementStat" && stat >= 0 && eq.Attribute("amount") != null)
                        info.EquipBonuses.Add(new KeyValuePair<int, int>(stat, (int)ReadFloatAttr(eq, "amount", 0f)));
                    else if ((kind == "IncrementStatRelative" || kind == "BonusStatRelative") && stat >= 0 && relativeTo >= 0 && eq.Attribute("amount") != null)
                        info.RelativeBoosts.Add(new RelativeBoostInfo { Stat = stat, RelativeTo = relativeTo, Amount = ReadFloatAttr(eq, "amount", 0f), OfBonus = kind == "BonusStatRelative" });
                    else if (kind == "AbilityUseDiscount" && eq.Attribute("multiplier") != null)
                        info.AbilityDiscount *= ReadFloatAttr(eq, "multiplier", 1f);
                    else
                        info.EquipEffects.Add(kind);
                }
                foreach (var ae in o.Elements("Animation"))
                {
                    var ad = new AnimDef
                    {
                        Id = (string)ae.Attribute("id"),
                        Prob = ae.Attribute("prob") != null ? ReadFloatAttr(ae, "prob", 1f) : 1f,
                        PeriodMs = (int)(ReadFloatAttr(ae, "period", 0f) * 1000f),
                        JitterMs = (int)(ReadFloatAttr(ae, "periodJitter", 0f) * 1000f),
                        Sync = (string)ae.Attribute("sync") == "true"
                    };
                    foreach (var fe in ae.Elements("Frame"))
                    {
                        var fd = new AnimFrameDef { TimeMs = (int)(ReadFloatAttr(fe, "time", 0f) * 1000f) };
                        var random = fe.Element("RandomTexture");
                        foreach (var te in random != null ? random.Elements("Texture") : fe.Elements("Texture"))
                        {
                            int ti;
                            if (!TryHex((string)te.Element("Index"), out ti)) ti = 0;
                            fd.Textures.Add(new TextureRef { Sheet = (string)te.Element("File"), Index = ti });
                        }
                        if (random == null && fd.Textures.Count == 0)
                            foreach (var te in fe.Elements("AnimatedTexture"))
                            {
                                int ti;
                                if (!TryHex((string)te.Element("Index"), out ti)) ti = 0;
                                fd.Textures.Add(new TextureRef { Sheet = (string)te.Element("File"), Index = ti, Animated = true });
                            }
                        if (fd.Textures.Count > 0) ad.Frames.Add(fd);
                    }
                    if (ad.Frames.Count == 0) continue;
                    ad.Once = ad.Id == null && ad.PeriodMs == 0 && info.Texture.Sheet == "invisible"
                        && ad.Frames[ad.Frames.Count - 1].Textures.All(t => t.Sheet != "invisible");
                    if (ad.Id == null) info.Animations.Add(ad);
                    else
                    {
                        if (info.NamedAnimations == null) info.NamedAnimations = new Dictionary<string, AnimDef>();
                        info.NamedAnimations[ad.Id] = ad;
                    }
                }
                Objects[type] = info;
                if (!string.IsNullOrEmpty(info.Id)) ObjectsById[info.Id] = info;
                XElement card;
                if (HelperDialogs.TryGetValue(info.Id, out card)) ApplyHelper(info, card);
            }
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

        private static int OwnDrawSize(XElement size)
        {
            if (size == null || string.IsNullOrEmpty(size.Value.Trim())) return NoDrawSize;
            int s = (int)ReadFloat(size, 100f);
            return s > 0 ? s : 100;
        }

        private static int ShooterDrawSize(XElement size)
        {
            if (size == null || string.IsNullOrEmpty(size.Value.Trim())) return 100;
            return (int)ReadFloat(size, 100f);
        }

        private static ProjectileInfo ReadProjectile(XElement e, int sequence)
        {
            int bulletType;
            if (!TryHex((string)e.Attribute("id"), out bulletType)) bulletType = sequence;
            var p = new ProjectileInfo
            {
                BulletType = bulletType,
                ObjectId = (string)e.Element("ObjectId") ?? "",
                Speed = (int)ReadFloat(e.Element("Speed"), 100f),
                LifetimeMS = (int)ReadFloat(e.Element("LifetimeMS"), 1000f),
                SizePercent = ReadFloat(e.Element("Size"), 100f),
                DrawSize = OwnDrawSize(e.Element("Size")),
                Wavy = e.Element("Wavy") != null,
                Parametric = e.Element("Parametric") != null,
                Boomerang = e.Element("Boomerang") != null,
                MultiHit = e.Element("MultiHit") != null,
                ProtectFromSink = e.Element("ProtectFromSink") != null,
                ArmorPiercing = e.Element("ArmorPiercing") != null,
                PassesCover = e.Element("PassesCover") != null,
                Amplitude = ReadFloat(e.Element("Amplitude"), 0f),
                Frequency = ReadFloat(e.Element("Frequency"), 1f),
                Magnitude = ReadFloat(e.Element("Magnitude"), 3f),
                Shots = (int)ReadFloat(e.Element("Shots"), 1f),
                ArcGapDegrees = ReadFloat(e.Element("ArcGap"), 14f)
            };
            p.FaceDir = e.Element("FaceDir") != null;
            p.Acceleration = ReadFloat(e.Element("Acceleration"), 0f);
            p.AccelerationDelay = ReadFloat(e.Element("AccelerationDelay"), 0f);
            p.SpeedClamp = ReadFloat(e.Element("SpeedClamp"), 0f);
            p.CollisionMult = ReadFloat(e.Element("CollisionMult"), 1f);
            p.CurrentHealthDamage = ReadFloat(e.Element("CurrentHealthDamage"), 0f);
            p.MaxHealthDamage = ReadFloat(e.Element("MaxHealthDamage"), 0f);
            var mult = e.Element("DamageMultiplier");
            if (mult != null)
            {
                p.VulnerableMult = ReadFloatAttr(mult, "mult", 1f);
                p.VulnerableSeconds = ReadFloatAttr(mult, "duration", 0f);
            }
            if (e.Element("LeechLife") != null) p.LeechLife = ReadFloatAttr(e.Element("LeechLife"), "perc", 0f);
            p.LaserDistance = ReadFloat(e.Element("Laser"), 0f);
            int glow;
            var glowText = (string)e.Element("GlowColor");
            if (glowText != null && int.TryParse(glowText.Trim().Replace("0x", "").Replace("0X", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out glow))
                p.GlowColor = glow;
            p.Path =ExaltedSanctum.Protocol.ProjectilePath.Read(name => (string)e.Element(name));
            var trail = e.Element("ParticleTrail");
            if (trail != null)
            {
                p.Trail = true;
                int rgb;
                var attr = (string)trail.Attribute("color");
                if ((TryHex(trail.Value, out rgb) || (attr != null && int.TryParse(attr.Trim().Replace("0x", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))) && rgb != 0)
                    p.TrailColor = Rgb(rgb);
                p.TrailLifetimeMS = (int)ReadFloatAttr(trail, "lifetimeMS", 600f);
                p.TrailIntensity = ReadFloatAttr(trail, "intensity", -1f);
            }
            foreach (var c in e.Elements("ConditionEffect")) p.Effects.Add(new KeyValuePair<string, float>(c.Value.Trim(), ReadFloatAttr(c, "duration", 0f)));
            if (e.Element("Damage") != null) p.MinDamage = p.MaxDamage = (int)ReadFloat(e.Element("Damage"), 0f);
            else { p.MinDamage = (int)ReadFloat(e.Element("MinDamage"), 0f); p.MaxDamage = (int)ReadFloat(e.Element("MaxDamage"), 0f); }
            return p;
        }

        private static TextureRef ReadRef(XElement e)
        {
            int index;
            if (!TryHex((string)e.Element("Index"), out index)) index = 0;
            return new TextureRef { Sheet = (string)e.Element("File"), Index = index };
        }

        private static IEnumerable<TextureRef> RandomTextures(XElement e)
        {
            var list = e.Element("RandomTexture");
            if (list == null) yield break;
            foreach (var t in list.Elements())
            {
                if (t.Name.LocalName != "Texture" && t.Name.LocalName != "AnimatedTexture") continue;
                var r = ReadRef(t);
                r.Animated = t.Name.LocalName == "AnimatedTexture";
                yield return r;
            }
        }

        private static TextureRef ReadTexture(XElement e)
        {
            var random = e.Element("RandomTexture");
            var tex = e.Element("Texture") ?? e.Element("AnimatedTexture") ?? (random != null ? random.Element("Texture") ?? random.Element("AnimatedTexture") : null);
            if (tex == null) return new TextureRef();
            int index;
            if (!TryHex((string)tex.Element("Index"), out index)) index = 0;
            return new TextureRef { Sheet = (string)tex.Element("File"), Index = index, Animated = tex.Name.LocalName == "AnimatedTexture" };
        }

        public static int StyleHash(string id)
        {
            uint h = 2166136261;
            foreach (var b in System.Text.Encoding.UTF8.GetBytes(id ?? ""))
            {
                h ^= b;
                h *= 16777619;
            }
            return (int)h;
        }

        private static void ReadOffset(XElement e, out float x, out float y)
        {
            x = y = 0f;
            var offset = ((string)e.Element("PosOffset") ?? "").Split(',');
            if (offset.Length > 0) float.TryParse(offset[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x);
            if (offset.Length > 1) float.TryParse(offset[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y);
        }

        private static void ApplyHelper(ObjectInfo info, XElement helper)
        {
            info.HelperTitle = ((string)helper.Attribute("title") ?? "").Trim();
            info.HelperText = ((string)helper ?? "").Trim();
            info.HelperRadius = ReadFloatAttr(helper, "radius", 0f);
        }

        private static float ReadFloatAttr(XElement e, string name, float fallback)
        {
            float v;
            return e.Attribute(name) != null && float.TryParse((string)e.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static EffectParams ReadEffect(XElement e)
        {
            var d = new EffectParams();
            return new EffectParams
            {
                Particle = (string)e.Attribute("particle") ?? "", Cooldown = ReadFloatAttr(e, "cooldown", 0f),
                Rate = ReadFloatAttr(e, "rate", d.Rate), Life = ReadFloatAttr(e, "life", d.Life), LifeVariance = ReadFloatAttr(e, "lifeVariance", 0f),
                Speed = ReadFloatAttr(e, "speed", 0f), SpeedVariance = ReadFloatAttr(e, "speedVariance", d.SpeedVariance),
                Rise = ReadFloatAttr(e, "rise", d.Rise), RiseVariance = ReadFloatAttr(e, "riseVariance", 0f), RiseAcc = ReadFloatAttr(e, "riseAcc", 0f),
                Size = ReadFloatAttr(e, "size", d.Size), Growth = ReadFloatAttr(e, "growth", 0f),
                RangeX = ReadFloatAttr(e, "rangeX", 0f), RangeY = ReadFloatAttr(e, "rangeY", 0f), RangeZ = ReadFloatAttr(e, "rangeZ", 0f),
                ZOffset = ReadFloatAttr(e, "zOffset", 0f), FadeIn = ReadFloatAttr(e, "fadeIn", -1f), FadeOut = ReadFloatAttr(e, "fadeOut", -1f),
                Attached = (string)e.Attribute("attached") == "true",
                BitmapFile = (string)e.Attribute("bitmapFile") ?? "", BitmapIndex = (int)ReadFloatAttr(e, "bitmapIndex", 0f),
                HasRate = e.Attribute("rate") != null,
                MinRadius = ReadFloatAttr(e, "minRadius", 0f), MaxRadius = ReadFloatAttr(e, "maxRadius", d.MaxRadius), Amount = ReadFloatAttr(e, "amount", d.Amount),
                Color2 = e.Attribute("color2") != null ? Convert.ToInt32((string)e.Attribute("color2"), 16) : -1,
            };
        }

        private static float ReadFloat(XElement e, float fallback)
        {
            float v;
            return e != null && float.TryParse(e.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private List<ObjectInfo> playable;

        private static readonly string[] ClassOrder =
        {
            "Wizard", "Priest", "Archer", "Rogue", "Warrior", "Knight", "Necromancer", "Assassin", "Huntress",
            "Paladin", "Ninja", "Mystic", "Sorcerer", "Trickster", "Samurai", "Bard", "Summoner", "Kensei", "Druid"
        };

        public List<ObjectInfo> PlayableClasses()
        {
            if (playable != null) return playable;
            playable = new List<ObjectInfo>();
            foreach (var info in Objects.Values) if (info.IsPlayer && info.Texture.IsValid) playable.Add(info);
            Func<ObjectInfo, int> place = c => { int at = Array.IndexOf(ClassOrder, c.Id); return at >= 0 ? at : ClassOrder.Length; };
            playable.Sort((p, q) => place(p) != place(q) ? place(p).CompareTo(place(q)) : p.Type.CompareTo(q.Type));
            return playable;
        }

        private List<ObjectInfo> createOrder;

        private static readonly string[] CreateClassOrder =
        {
            "Rogue", "Archer", "Wizard", "Priest", "Warrior", "Knight", "Paladin", "Assassin", "Necromancer", "Huntress",
            "Mystic", "Trickster", "Sorcerer", "Ninja", "Samurai", "Bard", "Summoner", "Kensei", "Druid"
        };

        public List<ObjectInfo> CreateClasses()
        {
            if (createOrder != null) return createOrder;
            createOrder = new List<ObjectInfo>(PlayableClasses());
            Func<ObjectInfo, int> place = c => { int at = Array.IndexOf(CreateClassOrder, c.Id); return at >= 0 ? at : CreateClassOrder.Length; };
            createOrder.Sort((p, q) => place(p) != place(q) ? place(p).CompareTo(place(q)) : p.Type.CompareTo(q.Type));
            return createOrder;
        }

        private static Color32 Rgb(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

        public static bool TryColor(string s, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            else if (s.StartsWith("#")) s = s.Substring(1);
            return int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        private static readonly HashSet<int> exaltClasses = new HashSet<int>
        {
            0x300, 0x307, 0x30e, 0x310, 0x31d, 0x31e, 0x31f, 0x320, 0x321, 0x322, 0x323, 0x324, 0x325, 0x326,
            0x311, 0x31c, 0x331, 0x332, 0x333,
        };

        public static int OurClass(int exalt)
        {
            return exaltClasses.Contains(exalt) ? exalt : -1;
        }

        public static bool TryHex(string s, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
