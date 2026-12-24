using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace db
{
[Serializable, XmlRoot("Fame"), XmlType(TypeName = "Fame")]
public class FameStats
{
    [XmlElement("Char")]
    public Char __Char { get; set; }

    public int Shots { get; set; }
    public int ShotsThatDamage { get; set; }
    public int SpecialAbilityUses { get; set; }
    public int TilesUncovered { get; set; }
    public int Teleports { get; set; }
    public int PotionsDrunk { get; set; }
    public int MonsterKills { get; set; }
    public int MonsterAssists { get; set; }
    public int GodKills { get; set; }
    public int GodAssists { get; set; }
    public int CubeKills { get; set; }
    public int OryxKills { get; set; }
    public int QuestsCompleted { get; set; }
    public int PirateCavesCompleted { get; set; }
    public int UndeadLairsCompleted { get; set; }
    public int AbyssOfDemonsCompleted { get; set; }
    public int SnakePitsCompleted { get; set; }
    public int SpiderDensCompleted { get; set; }
    public int SpriteWorldsCompleted { get; set; }
    public int LevelUpAssists { get; set; }
    public int MinutesActive { get; set; }
    public int TombsCompleted { get; set; }
    public int TrenchesCompleted { get; set; }
    public int JunglesCompleted { get; set; }
    public int ManorsCompleted { get; set; }
    public int BeatBestLevel { get; set; }
    public int KingOfRealm { get; set; }
    [XmlIgnore] public int RealmBestFame { get; set; }
    [XmlIgnore] public Dictionary<int, int> Counters { get; } = new Dictionary<int, int>();
    const byte TextId = (byte)'X';

    public int Get(int index)
    {
        if (index == 77) return LevelUpAssists;
        if (index >= 0 && index < 25 && index != 19) return (int)Named[index].GetValue(this, null);
        int v;
        return Counters.TryGetValue(index, out v) ? v : 0;
    }

    public void Add(int index, int amount = 1)
    {
        if (index == 77) LevelUpAssists += amount;
        else if (index >= 0 && index < 25 && index != 19) Named[index].SetValue(this, Get(index) + amount, null);
        else Counters[index] = Get(index) + amount;
    }

    static readonly System.Reflection.PropertyInfo[] Named = Array.ConvertAll(new[]
    {
        "Shots", "ShotsThatDamage", "SpecialAbilityUses", "TilesUncovered", "Teleports", "PotionsDrunk", "MonsterKills", "MonsterAssists",
        "GodKills", "GodAssists", "CubeKills", "OryxKills", "QuestsCompleted", "PirateCavesCompleted", "UndeadLairsCompleted",
        "AbyssOfDemonsCompleted", "SnakePitsCompleted", "SpiderDensCompleted", "SpriteWorldsCompleted", "LevelUpAssists", "MinutesActive",
        "TombsCompleted", "TrenchesCompleted", "JunglesCompleted", "ManorsCompleted"
    }, n => typeof(FameStats).GetProperty(n));

    const double LegacyBuilderPct = 5, KingOfRealmPct = 10, TravelingLightPct = 5;

    public static bool TravelingLight(XmlData data, Char chr)
    {
        System.Xml.Linq.XElement el;
        if (!data.ObjectTypeToElement.TryGetValue((ushort)chr.ObjectType, out el) || el.Element("SlotTypes") == null) return false;
        int[] slots = Utils.FromCommaSepString32(el.Element("SlotTypes").Value);
        ushort[] eq = chr.Equipment;
        for (int i = 4; i < eq.Length; i++)
        {
            Item item;
            if (eq[i] == 0xffff || !data.Items.TryGetValue(eq[i], out item)) continue;
            if (item.SlotType <= 0 || item.SlotType == 10) continue;
            if (Array.IndexOf(slots, item.SlotType, 0, Math.Min(4, slots.Length)) < 0) return false;
        }
        return true;
    }

    public string ToText()
    {
        return Convert.ToBase64String(Zlib.Compress(Write())).Replace('+', '-').Replace('/', '_');
    }

    public void ReadText(string text)
    {
        Read(Zlib.Decompress(Convert.FromBase64String(text.Replace('-', '+').Replace('_', '/'))));
    }

    public void Read(byte[] bytes)
    {
        var stream = new MemoryStream(bytes);
        var reader = new NReader(stream);
        byte id;
        while (stream.Position < stream.Length)
        {
            id = reader.ReadByte();
            switch (id)
            {
                case 0:
                    Shots = reader.ReadInt32();
                    break;
                case 1:
                    ShotsThatDamage = reader.ReadInt32();
                    break;
                case 2:
                    SpecialAbilityUses = reader.ReadInt32();
                    break;
                case 3:
                    TilesUncovered = reader.ReadInt32();
                    break;
                case 4:
                    Teleports = reader.ReadInt32();
                    break;
                case 5:
                    PotionsDrunk = reader.ReadInt32();
                    break;
                case 6:
                    MonsterKills = reader.ReadInt32();
                    break;
                case 7:
                    MonsterAssists = reader.ReadInt32();
                    break;
                case 8:
                    GodKills = reader.ReadInt32();
                    break;
                case 9:
                    GodAssists = reader.ReadInt32();
                    break;
                case 10:
                    CubeKills = reader.ReadInt32();
                    break;
                case 11:
                    OryxKills = reader.ReadInt32();
                    break;
                case 12:
                    QuestsCompleted = reader.ReadInt32();
                    break;
                case 13:
                    PirateCavesCompleted = reader.ReadInt32();
                    break;
                case 14:
                    UndeadLairsCompleted = reader.ReadInt32();
                    break;
                case 15:
                    AbyssOfDemonsCompleted = reader.ReadInt32();
                    break;
                case 16:
                    SnakePitsCompleted = reader.ReadInt32();
                    break;
                case 17:
                    SpiderDensCompleted = reader.ReadInt32();
                    break;
                case 18:
                    SpriteWorldsCompleted = reader.ReadInt32();
                    break;
                case 19:
                    LevelUpAssists = reader.ReadInt32();
                    break;
                case 20:
                    MinutesActive = reader.ReadInt32();
                    break;
                case 21:
                    TombsCompleted = reader.ReadInt32();
                    break;
                case 22:
                    TrenchesCompleted = reader.ReadInt32();
                    break;
                case 23:
                    JunglesCompleted = reader.ReadInt32();
                    break;
                case 24:
                    ManorsCompleted = reader.ReadInt32();
                    break;
                case 25:
                    BeatBestLevel = reader.ReadInt32();
                    break;
                case 26:
                    KingOfRealm = reader.ReadInt32();
                    break;
                case TextId:
                    var text = new System.Text.StringBuilder();
                    for (byte b; stream.Position < stream.Length && (b = reader.ReadByte()) != (byte)';';) text.Append((char)b);
                    var parts = text.ToString().Split(':');
                    int index, value;
                    if (parts.Length == 2 && int.TryParse(parts[0], out index) && int.TryParse(parts[1], out value)) Counters[index] = value;
                    break;
                default:
                    reader.ReadInt32();
                    break;
            }
        }
    }

    public byte[] Write()
    {
        var dat = new[]
        {
            new Tuple<byte, int>(0, Shots),
            new Tuple<byte, int>(1, ShotsThatDamage),
            new Tuple<byte, int>(2, SpecialAbilityUses),
            new Tuple<byte, int>(3, TilesUncovered),
            new Tuple<byte, int>(4, Teleports),
            new Tuple<byte, int>(5, PotionsDrunk),
            new Tuple<byte, int>(6, MonsterKills),
            new Tuple<byte, int>(7, MonsterAssists),
            new Tuple<byte, int>(8, GodKills),
            new Tuple<byte, int>(9, GodAssists),
            new Tuple<byte, int>(10, CubeKills),
            new Tuple<byte, int>(11, OryxKills),
            new Tuple<byte, int>(12, QuestsCompleted),
            new Tuple<byte, int>(13, PirateCavesCompleted),
            new Tuple<byte, int>(14, UndeadLairsCompleted),
            new Tuple<byte, int>(15, AbyssOfDemonsCompleted),
            new Tuple<byte, int>(16, SnakePitsCompleted),
            new Tuple<byte, int>(17, SpiderDensCompleted),
            new Tuple<byte, int>(18, SpriteWorldsCompleted),
            new Tuple<byte, int>(19, LevelUpAssists),
            new Tuple<byte, int>(20, MinutesActive),
            new Tuple<byte, int>(21, TombsCompleted),
            new Tuple<byte, int>(22, TrenchesCompleted),
            new Tuple<byte, int>(23, JunglesCompleted),
            new Tuple<byte, int>(24, ManorsCompleted),
            new Tuple<byte, int>(25, BeatBestLevel),
            new Tuple<byte, int>(26, KingOfRealm)
        };

        var ret = new MemoryStream();
        using (var wtr = new NWriter(ret))
        {
            foreach (var i in dat)
            {
                wtr.Write(i.Item1);
                wtr.Write(i.Item2);
            }
            foreach (var c in Counters)
            {
                if (c.Value <= 0) continue;
                wtr.Write(TextId);
                foreach (char ch in c.Key + ":" + c.Value + ";") wtr.Write((byte)ch);
            }
        }
        return ret.ToArray();
    }

    public class Earned
    {
        public string Name, Description, Group = "", Category = "";
        public int Fame;
    }

    static readonly Dictionary<string, string> MaxedElement = new Dictionary<string, string>
    {
        { "health", "MaxHitPoints" }, { "magic", "MaxMagicPoints" }, { "attack", "Attack" }, { "defense", "Defense" },
        { "speed", "Speed" }, { "dexterity", "Dexterity" }, { "vitality", "HpRegen" }, { "wisdom", "MpRegen" }
    };

    static int BaseStat(Char chr, string stat)
    {
        switch (stat)
        {
            case "health": return chr.MaxHitPoints;
            case "magic": return chr.MaxMagicPoints;
            case "attack": return chr.Attack;
            case "defense": return chr.Defense;
            case "speed": return chr.Speed;
            case "dexterity": return chr.Dexterity;
            case "vitality": return chr.HpRegen;
            case "wisdom": return chr.MpRegen;
        }
        return 0;
    }

    static bool Maxed(XmlData data, Char chr, string stat)
    {
        System.Xml.Linq.XElement el;
        string name;
        if (!MaxedElement.TryGetValue(stat, out name) || !data.ObjectTypeToElement.TryGetValue((ushort)chr.ObjectType, out el)) return false;
        var max = el.Element(name) == null ? null : el.Element(name).Attribute("max");
        return max != null && BaseStat(chr, stat) >= Utils.FromString(max.Value);
    }

    static int Pct(int baseFame, double pct) { return (int)Math.Floor(baseFame * pct / 100); }

    public List<Earned> Bonuses(XmlData data, Char chr, int baseFame)
    {
        var list = new List<Earned>();
        foreach (var b in data.FameBonuses)
        {
            if (b.FirstCharacter && chr.CharacterId >= 2) continue;
            if (b.MaxedStat != null && !Maxed(data, chr, b.MaxedStat)) continue;
            int times = b.Repeat > 0 ? b.Repeat : 1;
            for (int i = 0; i < b.Stats.Length; i++)
                times = Math.Min(times, b.Stats[i] < 0 ? 0 : Get(b.Stats[i]) / b.Thresholds[i]);
            if (times <= 0) continue;
            list.Add(new Earned { Name = b.Name.Replace("{0}", times.ToString()), Description = b.Description, Group = b.Group, Category = b.Category, Fame = b.Absolute * times + Pct(baseFame, b.Relative) });
        }
        int itemPct = 0;
        for (int i = 0; i < 4 && i < chr.Equipment.Length; i++)
        {
            Item item;
            if (chr.Equipment[i] != 0xffff && data.Items.TryGetValue(chr.Equipment[i], out item) && item.FameBonus > 0) itemPct += item.FameBonus;
        }
        if (itemPct > 0) list.Add(new Earned { Name = "Well Equipped", Description = "Combined Fame Bonus of all worn equipment.", Fame = Pct(baseFame, itemPct) });
        if (BeatBestLevel > 0) list.Add(new Earned { Name = "Legacy Builder", Description = "Beat previous best level for this class.", Fame = Pct(baseFame, LegacyBuilderPct) });
        if (TravelingLight(data, chr)) list.Add(new Earned { Name = "Traveling Light", Description = "Not carrying equipment you couldn't use.", Fame = Pct(baseFame, TravelingLightPct) });
        if (KingOfRealm > 0) list.Add(new Earned { Name = "King of the Realm", Description = "Best fame yet achieved in Realm.", Fame = Pct(baseFame, KingOfRealmPct) });
        return list;
    }

    public class Progress
    {
        public string Name, Description, Group, Category;
        public int Fame, Value, Needed;
        public bool Earned;
    }

    public List<Progress> AllBonuses(XmlData data, Char chr, int baseFame)
    {
        var list = new List<Progress>();
        foreach (var b in data.FameBonuses)
        {
            int times = b.Repeat > 0 ? b.Repeat : 1, value = 0, needed = 1;
            if (b.FirstCharacter) { value = chr.CharacterId < 2 ? 1 : 0; if (value == 0) times = 0; }
            if (b.MaxedStat != null) { value = Maxed(data, chr, b.MaxedStat) ? 1 : 0; if (value == 0) times = 0; }
            for (int i = 0; i < b.Stats.Length; i++)
                times = Math.Min(times, b.Stats[i] < 0 ? 0 : Get(b.Stats[i]) / b.Thresholds[i]);
            if (b.Stats.Length > 0)
            {
                value = b.Stats[0] < 0 ? 0 : Get(b.Stats[0]);
                needed = b.Thresholds[0] * (b.Repeat > 0 && times > 0 && times < b.Repeat ? times + 1 : 1);
            }
            list.Add(new Progress
            {
                Name = b.Name.Replace("{0}", Math.Max(1, times).ToString()), Description = b.Description, Group = b.Group, Category = b.Category,
                Earned = times > 0, Fame = times > 0 ? b.Absolute * times + Pct(baseFame, b.Relative) : 0, Value = value, Needed = needed
            });
        }
        return list;
    }

    public int CalculateTotal(XmlData data, Char chr, int baseFame)
    {
        KingOfRealm = 0;
        int total = baseFame;
        foreach (var b in Bonuses(data, chr, baseFame)) total += b.Fame;
        KingOfRealm = total > RealmBestFame ? 1 : 0;
        return KingOfRealm > 0 ? total + Pct(baseFame, KingOfRealmPct) : total;
    }

    public static string EncodeBonuses(List<Earned> list)
    {
        var root = new System.Xml.Linq.XElement("Bonuses");
        foreach (var b in list)
            root.Add(new System.Xml.Linq.XElement("Bonus", new System.Xml.Linq.XAttribute("id", b.Name), new System.Xml.Linq.XAttribute("desc", b.Description), b.Fame));
        return root.ToString(System.Xml.Linq.SaveOptions.DisableFormatting);
    }

    public static List<Earned> DecodeBonuses(string saved)
    {
        if (string.IsNullOrEmpty(saved)) return null;
        try
        {
            var list = new List<Earned>();
            foreach (var e in System.Xml.Linq.XElement.Parse(saved).Elements("Bonus"))
                list.Add(new Earned { Name = (string)e.Attribute("id") ?? "", Description = (string)e.Attribute("desc") ?? "", Fame = int.Parse(e.Value) });
            return list;
        }
        catch (Exception) { return null; }
    }

    private void SerializeBonus(XmlDocument doc, List<Earned> bonuses)
    {
        foreach (var b in bonuses)
        {
            XmlElement x = doc.CreateElement("Bonus");
            x.SetAttribute("id", b.Name);
            x.SetAttribute("desc", b.Description);
            x.InnerText = b.Fame.ToString();
            doc.DocumentElement.AppendChild(x);
        }
    }

    public string Serialize(XmlData dat, Account acc, Char chr, int time, string killer, int? creditedTotal = null, List<Earned> savedBonuses = null)
    {
        __Char = chr;
        var xmlDoc = new XmlDocument();
        {
            var serializer = new XmlSerializer(GetType());
            using (XmlWriter wtr = xmlDoc.CreateNavigator().AppendChild())
                serializer.Serialize(wtr, this);
            xmlDoc.DocumentElement.Attributes.RemoveAll();
        }
        XmlElement ac = xmlDoc.CreateElement("Account");
        XmlElement name = xmlDoc.CreateElement("Name");
        name.InnerText = acc.Name;
        ac.AppendChild(name);

        xmlDoc.SelectSingleNode("/Fame/Char").AppendChild(ac);

        SerializeBonus(xmlDoc, savedBonuses ?? Bonuses(dat, chr, chr.CurrentFame));

        XmlElement basFame = xmlDoc.CreateElement("BaseFame");
        basFame.InnerText = chr.CurrentFame.ToString();
        xmlDoc.DocumentElement.AppendChild(basFame);
        XmlElement totalFame = xmlDoc.CreateElement("TotalFame");
        totalFame.InnerText = (creditedTotal ?? CalculateTotal(dat, chr, chr.CurrentFame)).ToString();
        xmlDoc.DocumentElement.AppendChild(totalFame);
        XmlElement deathTime = xmlDoc.CreateElement("CreatedOn");
        deathTime.InnerText = time.ToString();
        xmlDoc.DocumentElement.AppendChild(deathTime);
        XmlElement killed = xmlDoc.CreateElement("KilledBy");
        killed.InnerText = killer;
        xmlDoc.DocumentElement.AppendChild(killed);

        var result = new StringWriter();
        xmlDoc.Save(result);
        return result.ToString();
    }
}
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
