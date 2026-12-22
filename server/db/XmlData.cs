using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.XPath;
using log4net;

namespace db
{
public class XmlData : IDisposable
{
    private static readonly ILog log = LogManager.GetLogger(typeof (XmlData));
    private readonly XElement addition;

    private readonly AutoAssign assign;

    private readonly Dictionary<string, ushort> id2type_obj;

    private readonly Dictionary<string, ushort> id2type_tile;

    private readonly Dictionary<ushort, Item> items;
    private readonly Dictionary<ushort, ObjectDesc> objDescs;
    private readonly Dictionary<ushort, PortalDesc> portals;
    private readonly Dictionary<ushort, SkinDesc> skins;
    private readonly Dictionary<ushort, TileDesc> tiles;
    private readonly XmlStore type2elem_obj = new XmlStore();
    private readonly XmlStore type2elem_tile = new XmlStore();
    private readonly Dictionary<ushort, string> type2class_obj = new Dictionary<ushort, string>();
    private readonly Dictionary<ushort, string> type2id_obj;
    private readonly Dictionary<ushort, string> type2id_tile;
    private readonly Dictionary<ushort, Item> skin2item;
    public IDictionary<ushort, int> ItemPrices;
    public IDictionary<int, string> ItemShops;
    public IDictionary<ushort, int> KeyPrices;
    public List<ushort> Keys;
    private string[] addXml;

    private Dictionary<ushort, int> itemPrices;
    private Dictionary<int, string> itemShops;
    private Dictionary<ushort, int> keyPrices;
    private int prevUpdateCount = -1;
    private int updateCount;

    public XmlData(string path = "data")
    {
        ObjectTypeToElement = type2elem_obj;
        ObjectTypeToClass = new ReadOnlyDictionary<ushort, string>(type2class_obj);

        ObjectTypeToId = new ReadOnlyDictionary<ushort, string>(
            type2id_obj = new Dictionary<ushort, string>());
        IdToObjectType = new ReadOnlyDictionary<string, ushort>(
            id2type_obj = new Dictionary<string, ushort>(StringComparer.InvariantCultureIgnoreCase));

        TileTypeToElement = type2elem_tile;

        TileTypeToId = new ReadOnlyDictionary<ushort, string>(
            type2id_tile = new Dictionary<ushort, string>());
        IdToTileType = new ReadOnlyDictionary<string, ushort>(
            id2type_tile = new Dictionary<string, ushort>(StringComparer.InvariantCultureIgnoreCase));

        SkinToItem = new ReadOnlyDictionary<ushort, Item>(
            skin2item = new Dictionary<ushort, Item>());

        Tiles = new ReadOnlyDictionary<ushort, TileDesc>(
            tiles = new Dictionary<ushort, TileDesc>());
        Items = new ReadOnlyDictionary<ushort, Item>(
            items = new Dictionary<ushort, Item>());
        ObjectDescs = new ReadOnlyDictionary<ushort, ObjectDesc>(
            objDescs = new Dictionary<ushort, ObjectDesc>());
        Portals = new ReadOnlyDictionary<ushort, PortalDesc>(
            portals = new Dictionary<ushort, PortalDesc>());
        Skins = new ReadOnlyDictionary<ushort, SkinDesc>(
            skins = new Dictionary<ushort, SkinDesc>());

        ItemPrices = new ReadOnlyDictionary<ushort, int>(
            itemPrices = new Dictionary<ushort, int>());
        KeyPrices = new ReadOnlyDictionary<ushort, int>(
            keyPrices = new Dictionary<ushort, int>());
        ItemShops = new ReadOnlyDictionary<int, string>(
            itemShops = new Dictionary<int, string>());

        Keys = new List<ushort>();

        addition = new XElement("ExtData");

        assign = new AutoAssign(this);

        string basePath = Path.Combine(AssemblyDirectory, path);
        log.InfoFormat("Loading game data from '{0}'...", basePath);
        string[] xmls = Directory.EnumerateFiles(basePath, "*.xml", SearchOption.AllDirectories).ToArray();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var parsed = new XElement[xmls.Length];
        System.Threading.Tasks.Parallel.For(0, xmls.Length, i =>
        {
            using (Stream stream = File.OpenRead(xmls[i]))
                parsed[i] = XElement.Load(stream);
        });
        long parseMs = watch.ElapsedMilliseconds;
        for (int i = 0; i < xmls.Length; i++)
        {
            log.InfoFormat("Loading '{0}'({1}/{2})...", xmls[i], i + 1, xmls.Length);
            ProcessXml(parsed[i]);
            parsed[i] = null;
        }
        log.InfoFormat("{0} data files parsed in {1} ms, applied in {2} ms", xmls.Length, parseMs, watch.ElapsedMilliseconds - parseMs);
        DailyQuests = DailyQuestList.Parse(dailyQuestsXml, IdToObjectType);
        LoginCalendar = LoginCalendarList.Parse(loginCalendarXml, IdToObjectType);
        AccountLevels = AccountLevelList.Parse(accountLevelsXml, IdToObjectType);
        ApplyEnemyExp();
        ApplyEnemyRealmScore();
        ApplyEnemyShotStart();
        ApplySpecialSpawns();
        dailyQuestsXml = loginCalendarXml = accountLevelsXml = null;
        enemyExpXml.Clear(); enemyRealmScoreXml.Clear(); enemyShotStartXml.Clear();
        LoadShop();
        log.Info("Finish loading game data.");
        log.InfoFormat("{0} Items", items.Count);
        int inert = items.Values.Count(i => i.InertEffects.Length > 0);
        if (inert > 0)
            log.InfoFormat("{0} items carry Exalt effects the server does not run yet (OnPlayer*Activate and the like)", inert);
        log.InfoFormat("{0} Tiles", tiles.Count);
        log.InfoFormat("{0} Objects", objDescs.Count);
        log.InfoFormat("{0} Additions", addition.Elements().Count());
    }

    private void LoadShop()
    {
        foreach (var p in SkinPrices.All.OrderBy(p => p.Key))
        {
            SkinDesc desc;
            if (!Skins.TryGetValue((ushort)p.Key, out desc) || desc.SetSkin) continue;
            int price = ExaltedSanctum.Protocol.SkinRules.PriceOf(p.Value, desc.UnlockSpecial, desc.NoSkinSelect);
            if (ExaltedSanctum.Protocol.SkinRules.ForSale(price)) Shop.AddSkin(p.Key, desc.ObjectId, price);
        }
        foreach (var o in Shop.Offers)
            foreach (var name in o.Items.Concat(o.Rewards.SelectMany(r => r.Items)).Select(i => i.Name))
                if (!IdToObjectType.ContainsKey(name)) Shop.Problems.Add("offer " + o.Id + " names " + name + ", which is not an object");
        foreach (var p in Shop.Problems) log.WarnFormat("shop.xml: {0}", p);
        log.InfoFormat("{0} Shop offers", Shop.Offers.Count);
    }

    private static string AssemblyDirectory
    {
        get
        {
            string codeBase = Assembly.GetExecutingAssembly().CodeBase;
            var uri = new UriBuilder(codeBase);
            string path = Uri.UnescapeDataString(uri.Path);
            return Path.GetDirectoryName(path);
        }
    }

    public IDictionary<ushort, XElement> ObjectTypeToElement { get; private set; }

    public IDictionary<ushort, string> ObjectTypeToId { get; private set; }
    public IDictionary<string, ushort> IdToObjectType { get; private set; }

    public IDictionary<ushort, string> ObjectTypeToClass { get; private set; }

    public IEnumerable<KeyValuePair<ushort, XElement>> ObjectsOfClass(string cls)
    {
        foreach (var kv in type2class_obj)
            if (kv.Value == cls) yield return new KeyValuePair<ushort, XElement>(kv.Key, type2elem_obj[kv.Key]);
    }

    public IDictionary<ushort, XElement> TileTypeToElement { get; private set; }

    public IDictionary<ushort, string> TileTypeToId { get; private set; }
    public IDictionary<string, ushort> IdToTileType { get; private set; }

    public IDictionary<ushort, Item> SkinToItem { get; private set; }

    public IDictionary<ushort, TileDesc> Tiles { get; private set; }
    public IDictionary<ushort, Item> Items { get; private set; }
    public IDictionary<ushort, ObjectDesc> ObjectDescs { get; private set; }
    public IDictionary<ushort, PortalDesc> Portals { get; private set; }
    public IDictionary<ushort, SkinDesc> Skins { get; private set; }

    public List<PlayerStatDesc> PlayerStats { get; } = new List<PlayerStatDesc>();
    public Dictionary<string, int[]> KillStats { get; } = new Dictionary<string, int[]>(StringComparer.InvariantCultureIgnoreCase);
    public HashSet<string> DungeonBosses { get; } = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);
    public List<FameBonusDesc> FameBonuses { get; } = new List<FameBonusDesc>();

    public List<EquipmentSetDesc> EquipmentSets { get; } = new List<EquipmentSetDesc>();
    public Dictionary<ushort, List<EquipmentSetDesc>> SetsOfPiece { get; } = new Dictionary<ushort, List<EquipmentSetDesc>>();

    public ExaltedSanctum.Protocol.ExaltationTable Exaltations = new ExaltedSanctum.Protocol.ExaltationTable();
    public readonly ExaltedSanctum.Protocol.ArcaneStyles ArcaneStyles = new ExaltedSanctum.Protocol.ArcaneStyles();

    public int DungeonStat(string dungeon)
    {
        foreach (var s in PlayerStats)
            if (s.DungeonId.Length > 0 && string.Equals(s.DungeonId, dungeon, StringComparison.InvariantCultureIgnoreCase)) return s.Index;
        return -1;
    }

    private void AddPlayerStats(XElement root)
    {
        if (root.Name != "PlayerStats") return;
        var byId = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        foreach (var e in root.Elements("PlayerStat"))
        {
            var s = new PlayerStatDesc
            {
                Index = (int)e.Attribute("index"), Id = (string)e.Attribute("id"), DisplayName = (string)e.Attribute("displayName") ?? "",
                OnDeath = (string)e.Attribute("displayOnDeath") == "true", DungeonId = (string)e.Attribute("dungeonId") ?? "",
                Portal = (string)e.Attribute("portal") ?? "", PortalName = (string)e.Attribute("portalName") ?? ""
            };
            PlayerStats.Add(s);
            byId[s.Id] = s.Index;
        }
        foreach (var e in root.Elements("Enemy"))
        {
            var id = (string)e.Attribute("id");
            int index;
            KillStats[id] = ((string)e.Attribute("killStats") ?? "").Split(',').Where(k => byId.TryGetValue(k, out index)).Select(k => byId[k]).ToArray();
            if ((string)e.Attribute("dungeonBoss") == "true") DungeonBosses.Add(id);
        }
        foreach (var e in root.Elements("FameBonus"))
        {
            var b = new FameBonusDesc
            {
                Id = (string)e.Attribute("id"), Name = (string)e.Attribute("name") ?? "", Description = (string)e.Attribute("desc") ?? "",
                Group = (string)e.Attribute("group") ?? "", Category = (string)e.Attribute("category") ?? "",
                Absolute = (int?)e.Attribute("absolute") ?? 0, Repeat = (int?)e.Attribute("repeat") ?? 0,
                Relative = double.Parse((string)e.Attribute("relative") ?? "0", System.Globalization.CultureInfo.InvariantCulture)
            };
            var stats = new List<int>(); var thresholds = new List<int>();
            foreach (var c in ((string)e.Attribute("conditions") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int at = c.IndexOf(">="), index;
                if (c == "FirstCharacter") b.FirstCharacter = true;
                else if (c.StartsWith("max:")) b.MaxedStat = c.Substring(4);
                else if (at > 0)
                {
                    stats.Add(byId.TryGetValue(c.Substring(0, at), out index) ? index : -1);
                    thresholds.Add(int.Parse(c.Substring(at + 2)));
                }
            }
            b.Stats = stats.ToArray(); b.Thresholds = thresholds.ToArray();
            FameBonuses.Add(b);
        }
    }

    public string[] AdditionXml
    {
        get
        {
            UpdateXml();
            return addXml;
        }
    }

    public void Dispose()
    {
        assign.Dispose();
    }

    public void AddObjects(XElement root)
    {
        foreach (XElement elem in root.Descendants("Object"))
        {
            if (elem.Element("Class") == null) continue;
            string cls = elem.Element("Class").Value;
            string id = elem.Attribute("id").Value;

            ushort type;
            XAttribute typeAttr = elem.Attribute("type");
            if (typeAttr == null)
                type = assign.Assign(id, elem);
            else
                type = (ushort) Utils.FromString(typeAttr.Value);

            if (type2id_obj.ContainsKey(type))
                log.WarnFormat("'{0}' and '{1}' has the same ID of 0x{2:x4}!", id, type2id_obj[type], type);
            if (id2type_obj.ContainsKey(id))
                log.WarnFormat("0x{0:x4} and 0x{1:x4} has the same name of {2}!", type, id2type_obj[id], id);

            type2id_obj[type] = id;
            id2type_obj[id] = type;
            type2class_obj[type] = string.Intern(cls);

            switch (cls)
            {
                case "Dye":
                case "Equipment":
                case "Entrance":
                case "Emote":
                    items[type] = new Item(type, elem);
                    if (elem.Element("Shop") != null)
                    {
                        XElement shop = elem.Element("Shop");
                        ItemShops[type] = shop.Element("Name").Value;
                        ItemPrices[type] = Utils.FromString(shop.Element("Price").Value);
                    }
                    foreach(var eff in items[type].ActivateEffects)
                        if (eff.Effect == ActivateEffects.UnlockSkin)
                            skin2item[(ushort)eff.SkinType] = items[type];
                    break;
                case "Skin":
                    skins[type] = new SkinDesc(type, elem);
                    break;
                case "Portal":
                case "GuildHallPortal":
                    try
                    {
                        portals[type] = new PortalDesc(type, elem);
                    }
                    catch
                    {
                        Console.WriteLine("Error for portal: " + type + " id: " + id);
                    }
                    break;
                default:
                    objDescs[type] = new ObjectDesc(type, elem);
                    break;
            }

            XAttribute extAttr = elem.Attribute("ext");
            bool ext;
            if (extAttr != null && bool.TryParse(extAttr.Value, out ext) && ext)
            {
                if (elem.Attribute("type") == null)
                    elem.Add(new XAttribute("type", type));
                addition.Add(elem);
                updateCount++;
            }
            type2elem_obj.Set(type, elem);
        }
    }

    public void AddGrounds(XElement root)
    {
        foreach (XElement elem in root.Descendants("Ground"))
        {
            string id = elem.Attribute("id").Value;

            ushort type;
            XAttribute typeAttr = elem.Attribute("type");
            type = (ushort) Utils.FromString(typeAttr.Value);

            if (type2id_tile.ContainsKey(type))
                log.WarnFormat("'{0}' and '{1}' has the same ID of 0x{2:x4}!", id, type2id_tile[type], type);
            if (id2type_tile.ContainsKey(id))
                log.WarnFormat("0x{0:x4} and 0x{1:x4} has the same name of {2}!", type, id2type_tile[id], id);

            type2id_tile[type] = id;
            id2type_tile[id] = type;

            tiles[type] = new TileDesc(type, elem);
            type2elem_tile.Set(type, elem);

            XAttribute extAttr = elem.Attribute("ext");
            bool ext;
            if (extAttr != null && bool.TryParse(extAttr.Value, out ext) && ext)
            {
                addition.Add(elem);
                updateCount++;
            }
        }
    }

    private void ProcessXml(XElement root)
    {
        AddObjects(root);
        AddGrounds(root);
        AddPlayerStats(root);
        AddEquipmentSets(root);
        AddAppSettings(root);
        if (root.Name == "Exaltations") Exaltations = ExaltedSanctum.Protocol.ExaltationTable.Parse(root);
        AddForge(root);
        AddPotionRack(root);
        AddPetAbilities(root);
        AddPetEggDrops(root);
        AddBossMarks(root);
        AddDungeonModifiers(root);
        ModRolls.Add(root);
        ModEffects.Add(root);
        Enchant.Add(root);
        Entrances.Add(root);
        SkinPrices.Add(root);
        EmotePrices.Add(root);
        Shop.Add(root);
        if (root.Name == "DailyQuests") dailyQuestsXml = root;
        if (root.Name == "Wardrobe")
            foreach (var e in root.Elements()) Wardrobe.Add(e.Name.LocalName, a => (string)e.Attribute(a));
        ArcaneStyles.Add(root);
        if (root.Name == "QuestChests") QuestChests = root;
        if (root.Name == "ChestContents") ChestContents = root;
        if (root.Name == "LoginCalendar") loginCalendarXml = root;
        if (root.Name == "AccountLevels") accountLevelsXml = root;
        if (root.Name == "Missions") Missions = ExaltedSanctum.Protocol.MissionTable.Parse(root);
        if (root.Name == "EnemyExp") enemyExpXml.Add(root);
        if (root.Name == "EnemyRealmScore") enemyRealmScoreXml.Add(root);
        if (root.Name == "EnemyShotStart") enemyShotStartXml.Add(root);
        if (root.Name == "SpecialSpawns") specialSpawnsXml.Add(root);
    }

    private readonly List<XElement> specialSpawnsXml = new List<XElement>();

    private void ApplySpecialSpawns()
    {
        int set = 0;
        foreach (var root in specialSpawnsXml)
            foreach (var e in root.Elements("Enemy"))
            {
                ushort type;
                ObjectDesc desc;
                if (!IdToObjectType.TryGetValue((string)e.Attribute("id"), out type) || !objDescs.TryGetValue(type, out desc)) continue;
                foreach (var s in e.Elements("SpecialSpawn"))
                {
                    string cat = (string)s.Attribute("category"), id = s.Value.Trim();
                    if (string.IsNullOrEmpty(cat) || id.Length == 0 || desc.SpecialSpawns.ContainsKey(cat)) continue;
                    desc.SpecialSpawns[cat] = id;
                    set++;
                }
            }
        specialSpawnsXml.Clear();
        if (set > 0) log.InfoFormat("{0} SpecialSpawn tags added to enemies (exalt_special_spawns.xml)", set);
    }

    private readonly List<XElement> enemyShotStartXml = new List<XElement>();

    private void ApplyEnemyShotStart()
    {
        int set = 0, volleys = 0;
        foreach (var root in enemyShotStartXml)
            foreach (var e in root.Elements("Enemy"))
            {
                ObjectDesc desc;
                if (!objDescs.TryGetValue((ushort)Utils.FromString((string)e.Attribute("type")), out desc) || desc.Projectiles == null)
                {
                    log.WarnFormat("exalt_shot_start.xml: no enemy '{0}'", (string)e.Attribute("id"));
                    continue;
                }
                foreach (var id in ((string)e.Attribute("afterMove") ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var p = desc.ProjectileById(int.Parse(id));
                    if (p == null) log.WarnFormat("exalt_shot_start.xml: {0} has no projectile {1}", desc.ObjectId, id);
                    else { p.AfterMove = true; set++; }
                }
                foreach (var v in ((string)e.Attribute("volleys") ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = v.Split(':', 'x', '=');
                    var p = parts.Length == 4 ? desc.ProjectileById(int.Parse(parts[0])) : null;
                    if (p == null) { log.WarnFormat("exalt_shot_start_volleys.xml: {0} has no volley {1}", desc.ObjectId, v); continue; }
                    p.SetVolleyAfterMove(int.Parse(parts[1]), double.Parse(parts[2], CultureInfo.InvariantCulture), parts[3] == "after");
                    volleys++;
                }
            }
        if (volleys > 0) log.InfoFormat("{0} volley shapes keep their own side of the move (exalt_shot_start_volleys.xml)", volleys);
        if (set > 0) log.InfoFormat("{0} projectiles start after their enemy's move (exalt_shot_start.xml)", set);
    }

    private readonly List<XElement> enemyExpXml = new List<XElement>();

    private void ApplyEnemyExp()
    {
        int set = 0;
        foreach (var root in enemyExpXml)
            foreach (var e in root.Elements("Enemy"))
            {
                ushort type;
                ObjectDesc desc;
                if (!id2type_obj.TryGetValue((string)e.Attribute("id"), out type) || !objDescs.TryGetValue(type, out desc))
                {
                    log.WarnFormat("exalt_enemy_exp.xml: no enemy '{0}'", (string)e.Attribute("id"));
                    continue;
                }
                if (desc.Exp != null) continue;
                desc.Exp = float.Parse((string)e.Attribute("exp"), System.Globalization.CultureInfo.InvariantCulture);
                set++;
            }
        if (set > 0) log.InfoFormat("{0} enemies take Exalt's Exp from exalt_enemy_exp.xml", set);
    }

    private readonly List<XElement> enemyRealmScoreXml = new List<XElement>();

    private void ApplyEnemyRealmScore()
    {
        int set = 0;
        foreach (var root in enemyRealmScoreXml)
            foreach (var e in root.Elements("Enemy"))
            {
                ushort type;
                ObjectDesc desc;
                if (!id2type_obj.TryGetValue((string)e.Attribute("id"), out type) || !objDescs.TryGetValue(type, out desc))
                {
                    log.WarnFormat("exalt_enemy_realmscore.xml: no enemy '{0}'", (string)e.Attribute("id"));
                    continue;
                }
                if (desc.RealmScore != null) continue;
                desc.SetRealmScore(int.Parse((string)e.Attribute("score")), (string)e.Attribute("biome"));
                set++;
            }
        if (set > 0) log.InfoFormat("{0} enemies take Exalt's RealmScore from exalt_enemy_realmscore.xml", set);
    }

    public readonly ExaltedSanctum.Protocol.WardrobeTabTable Wardrobe = new ExaltedSanctum.Protocol.WardrobeTabTable();

    public readonly ExaltedSanctum.Protocol.EnchantTable Enchant = new ExaltedSanctum.Protocol.EnchantTable();
    public readonly ExaltedSanctum.Protocol.EntranceTable Entrances = new ExaltedSanctum.Protocol.EntranceTable();
    public readonly ExaltedSanctum.Protocol.SkinPriceTable SkinPrices = new ExaltedSanctum.Protocol.SkinPriceTable();
    public readonly ExaltedSanctum.Protocol.EmotePriceTable EmotePrices = new ExaltedSanctum.Protocol.EmotePriceTable();
    public readonly ExaltedSanctum.Protocol.ShopCatalogue Shop = new ExaltedSanctum.Protocol.ShopCatalogue();
    public System.Text.RegularExpressions.Regex FilterList { get; private set; }
    private void AddAppSettings(XElement root)
    {
        if (root.Name != "AppSettings") return;
        var list = root.Element("FilterList");
        if (list == null) return;
        var words = list.Value.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim()).Where(w => w.Length > 0).Select(System.Text.RegularExpressions.Regex.Escape).ToArray();
        if (words.Length > 0) FilterList = new System.Text.RegularExpressions.Regex(string.Join("|", words));
    }

    public Dictionary<ushort, ExaltedSanctum.Protocol.ForgeRecipe> Forge { get; } = new Dictionary<ushort, ExaltedSanctum.Protocol.ForgeRecipe>();
    public ExaltedSanctum.Protocol.ForgeSettings ForgeSettings = new ExaltedSanctum.Protocol.ForgeSettings();

    private void AddForge(XElement root)
    {
        if (root.Name != "Forge") return;
        var s = root.Element("ForgeSettings");
        if (s != null) ForgeSettings = ExaltedSanctum.Protocol.ForgeSettings.Parse(a => (string)s.Attribute(a));
        foreach (var e in root.Elements("Recipe"))
        {
            var r = ExaltedSanctum.Protocol.ForgeRecipe.Parse(a => (string)e.Attribute(a));
            if (r.Type >= 0 && r.Type <= ushort.MaxValue) Forge[(ushort)r.Type] = r;
        }
    }

    public int[] PotionRackSizes = { 16, 64, 128, 192, 256 };
    public int PotionRackUpgradeCost = 500;

    private void AddPotionRack(XElement root)
    {
        if (root.Name != "PotionRack") return;
        var s = root.Element("PotionRackSettings");
        if (s == null) return;
        var sizes = ((string)s.Attribute("sizes") ?? "").Split(',').Select(v => { int n; return int.TryParse(v.Trim(), out n) ? n : 0; }).Where(n => n > 0).ToArray();
        if (sizes.Length > 0 && sizes.Last() <= 256 && sizes.Zip(sizes.Skip(1), (x, y) => y > x).All(b => b)) PotionRackSizes = sizes;
        int cost;
        if (int.TryParse((string)s.Attribute("upgradeCost"), out cost) && cost >= 0) PotionRackUpgradeCost = cost;
    }

    public int NextPotionRackSize(int size)
    {
        foreach (int n in PotionRackSizes) if (n > size) return n;
        return -1;
    }

    public int PotionRackSizeFor(int slot)
    {
        foreach (int n in PotionRackSizes) if (n > slot) return n;
        return PotionRackSizes.Last();
    }

    public Dictionary<string, ushort> PetAbilities { get; } = new Dictionary<string, ushort>(StringComparer.InvariantCultureIgnoreCase);

    public Dictionary<string, XElement> PetBehaviors { get; } = new Dictionary<string, XElement>(StringComparer.InvariantCultureIgnoreCase);
    public Dictionary<string, XElement> PetProjectiles { get; } = new Dictionary<string, XElement>(StringComparer.InvariantCultureIgnoreCase);
    public List<XElement> PetWikiRows { get; } = new List<XElement>();
    public Dictionary<ushort, int> FeedPower { get; } = new Dictionary<ushort, int>();

    private void AddPetAbilities(XElement root)
    {
        foreach (var e in root.Elements("PetAbility"))
            PetAbilities[(string)e.Attribute("id")] = (ushort)Utils.FromString((string)e.Attribute("type"));
        foreach (var e in root.Elements("PetBehavior"))
            PetBehaviors[(string)e.Attribute("id")] = new XElement(e);
        foreach (var e in root.Elements("PetProjectile"))
            PetProjectiles[(string)e.Attribute("id")] = new XElement(e);
        PetWikiRows.AddRange(root.Elements("PetWikiRow").Select(e => new XElement(e)));
        if (root.Name != "ItemExtras") return;
        foreach (var e in root.Elements("ItemExtra"))
        {
            int power;
            if (e.Attribute("feedPower") != null && int.TryParse((string)e.Attribute("feedPower"), out power))
                FeedPower[(ushort)Utils.FromString((string)e.Attribute("type"))] = power;
        }
    }

    public DailyQuestList DailyQuests { get; private set; }
    private XElement dailyQuestsXml;
    public XElement QuestChests { get; private set; }
    public XElement ChestContents { get; private set; }
    public LoginCalendarList LoginCalendar { get; private set; }
    private XElement loginCalendarXml;
    public AccountLevelList AccountLevels { get; private set; }
    public ExaltedSanctum.Protocol.MissionTable Missions { get; private set; } = new ExaltedSanctum.Protocol.MissionTable();
    private XElement accountLevelsXml;

    public Dictionary<string, List<KeyValuePair<string, double>>> PetEggDrops { get; } =
        new Dictionary<string, List<KeyValuePair<string, double>>>(StringComparer.InvariantCultureIgnoreCase);
    public double PetEggThreshold = 0.01;

    private void AddPetEggDrops(XElement root)
    {
        if (root.Name != "PetEggDrops") return;
        var chances = new Dictionary<string, double>(StringComparer.InvariantCultureIgnoreCase);
        foreach (var r in root.Elements("Rarity"))
            chances[(string)r.Attribute("name")] = double.Parse((string)r.Attribute("chance"), System.Globalization.CultureInfo.InvariantCulture);
        var t = root.Element("Threshold");
        if (t != null) PetEggThreshold = double.Parse((string)t.Attribute("value"), System.Globalization.CultureInfo.InvariantCulture);
        foreach (var e in root.Elements("Enemy"))
        {
            double chance;
            PetEggDrops[(string)e.Attribute("id")] = ((string)e.Attribute("rarities") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(r => r.Trim()).Where(r => chances.TryGetValue(r, out chance)).Select(r => new KeyValuePair<string, double>(r, chances[r])).ToList();
        }
    }

    public Dictionary<string, string> BossMarks { get; } = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
    public double BossMarkThreshold = 0.01;

    private void AddBossMarks(XElement root)
    {
        if (root.Name != "BossMarks") return;
        var t = root.Element("Threshold");
        if (t != null) BossMarkThreshold = double.Parse((string)t.Attribute("value"), System.Globalization.CultureInfo.InvariantCulture);
        foreach (var e in root.Elements("Boss"))
            BossMarks[(string)e.Attribute("id")] = (string)e.Attribute("mark");
    }

    public Dictionary<string, DungeonModifierDef> DungeonModifiers { get; } = new Dictionary<string, DungeonModifierDef>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ModifierBosses { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ModifierMinions { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public readonly db.DungeonModRolls ModRolls = new db.DungeonModRolls();
    public readonly db.DungeonModEffects ModEffects = new db.DungeonModEffects();

    private void AddDungeonModifiers(XElement root)
    {
        if (root.Name == "DungeonModifiers")
            foreach (var e in root.Elements("Modifier"))
            {
                var m = new DungeonModifierDef(e);
                DungeonModifiers[m.Name] = m;
            }
        if (root.Name != "ModifierTargets") return;
        foreach (var e in root.Elements("Boss")) ModifierBosses.Add((string)e.Attribute("id"));
        foreach (var e in root.Elements("Minion")) ModifierMinions.Add((string)e.Attribute("id"));
    }

    private void AddEquipmentSets(XElement root)
    {
        if (root.Name != "EquipmentSets") return;
        foreach (var e in root.Elements("EquipmentSet"))
        {
            var set = new EquipmentSetDesc(e);
            EquipmentSets.Add(set);
            foreach (var piece in set.Pieces.Keys)
            {
                List<EquipmentSetDesc> sets;
                if (!SetsOfPiece.TryGetValue(piece, out sets)) SetsOfPiece[piece] = sets = new List<EquipmentSetDesc>();
                sets.Add(set);
            }
        }
    }

    private void UpdateXml()
    {
        if (prevUpdateCount != updateCount)
        {
            addXml = new[] {addition.ToString()};
            prevUpdateCount = updateCount;
        }
    }

    private class AutoAssign : SimpleSettings
    {
        private XmlData dat;
        private ushort nextFullId;
        private ushort nextSignedId;

        internal AutoAssign(XmlData dat)
            : base("autoId")
        {
            this.dat = dat;
            nextSignedId = GetValue<ushort>("nextSigned", "24576");
            nextFullId = GetValue<ushort>("nextFull", "32768");
        }

        public ushort Assign(string id, XElement elem)
        {
            var type = GetValue<ushort>(id, "0");
            if (type == 0)
            {
                XElement cls = elem.Element("Class");
                bool isFull = cls.Value == "Dye" ||
                              cls.Value == "Skin" ||
                              (cls.Value == "Equipment" && !elem.Elements("Projectile").Any());
                if (isFull)
                {
                    type = nextFullId++;
                    SetValue("nextFull", nextFullId.ToString());
                }
                else
                {
                    type = nextSignedId++;
                    SetValue("nextSigned", nextSignedId.ToString());
                }
                SetValue(id, type.ToString());
                log.InfoFormat("Auto assigned '{0}' to 0x{1:x4}", id, type);
            }
            return type;
        }
    }
}

public class EquipmentSetDesc
{
    public readonly string Id;
    public Dictionary<ushort, int> Pieces { get; } = new Dictionary<ushort, int>();
    public readonly List<KeyValuePair<int, int>>[] Tiers = { new List<KeyValuePair<int, int>>(), new List<KeyValuePair<int, int>>(), new List<KeyValuePair<int, int>>() };
    public List<SetSkinDesc> Skins { get; } = new List<SetSkinDesc>();

    public EquipmentSetDesc(XElement e)
    {
        Id = (string)e.Attribute("id") ?? "";
        foreach (var p in e.Elements("Setpiece"))
            Pieces[(ushort)Utils.FromString((string)p.Attribute("itemtype"))] = (int)p.Attribute("slot");
        string[] tags = { "ActivateOnEquip2", "ActivateOnEquip3", "ActivateOnEquipAll" };
        for (int t = 0; t < 3; t++)
            foreach (var a in e.Elements(tags[t]))
            {
                if (t == 2 && a.Value.Trim() == "ChangeSkin") Skins.Add(new SetSkinDesc(a));
                int stat = StatNames.Id((string)a.Attribute("stat"));
                if (a.Value.Trim() == "IncrementStat" && stat >= 0 && a.Attribute("amount") != null)
                    Tiers[t].Add(new KeyValuePair<int, int>(stat, (int)float.Parse(a.Attribute("amount").Value, System.Globalization.CultureInfo.InvariantCulture)));
            }
        foreach (var a in e.Elements("ActivateOnEquipCustom"))
            if (a.Value.Trim() == "ChangeSkin") Skins.Add(new SetSkinDesc(a));
    }

    public SetSkinDesc SkinFor(int worn, ICollection<ushort> items)
    {
        SetSkinDesc full = null;
        foreach (var s in Skins)
        {
            if (s.RequiredItems == null) { if (worn >= 4 && full == null) full = s; }
            else if (Array.TrueForAll(s.RequiredItems, items.Contains)) return s;
        }
        return full;
    }

    public int TiersFor(int worn)
    {
        return Math.Max(0, Math.Min(3, worn - 1));
    }
}

public class SetSkinDesc
{
    public readonly int Skin, Size, Color = -1;
    public readonly string BulletType;
    public ushort[] RequiredItems { get; }

    public SetSkinDesc(XElement a)
    {
        Skin = Utils.FromString((string)a.Attribute("skinType"));
        Size = a.Attribute("size") != null ? (int)a.Attribute("size") : 100;
        if (a.Attribute("color") != null)
            Color = int.Parse(((string)a.Attribute("color")).ToLowerInvariant().Replace("0x", ""), System.Globalization.NumberStyles.HexNumber);
        BulletType = (string)a.Attribute("bulletType");
        if (a.Name.LocalName == "ActivateOnEquipCustom" && a.Attribute("requiredItems") != null)
            RequiredItems = Array.ConvertAll(((string)a.Attribute("requiredItems")).Split(','), x => (ushort)Utils.FromString(x.Trim().ToLowerInvariant()));
    }
}

public class PlayerStatDesc
{
    public int Index;
    public string Id, DisplayName, DungeonId;
    public string Portal = "", PortalName = "";
    public bool OnDeath;
}

public class FameBonusDesc
{
    public string Id, Name, Description, MaxedStat, Group, Category;
    public int Absolute, Repeat;
    public double Relative;
    public bool FirstCharacter;
    public int[] Stats, Thresholds;
}
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
