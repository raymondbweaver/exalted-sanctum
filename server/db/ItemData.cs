using System.Xml;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace db
{
    public class ItemData
    {
        private static JsonSerializerSettings jSettings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
        public string Name = "";
        public string Description = "";
        public bool ExtraStat = false; 
        public bool Soulbound = false;
        public bool MultiUse = false;

        public string TextureFile = "";
        public uint TextureIndex = 0;

        public int Doses = 0;
        public int Meter = 0;

        public int Rarity = 0;
        public int[] Enchantments = null;

        public string DungeonMods = null;

        #region Stats

        #endregion

        #region Weapons
        public int FameBonus = 0;
        public int MinDamage = 0;
        public int MaxDamage = 0;
        public double Range = 0;
        public uint ParticleTrail = 0xFFFFFF;
        #endregion

        #region Abilities
        public int MPCost = 0;
        #endregion

        public string GetJson()
        {
            return JsonConvert.SerializeObject(this, jSettings);
        }

        public ItemData Snapshot()
        {
            var c = (ItemData)MemberwiseClone();
            if (Enchantments != null) c.Enchantments = (int[])Enchantments.Clone();
            return c;
        }

        public bool SameAs(ItemData o)
        {
            if (o == null || Name != o.Name || Description != o.Description || ExtraStat != o.ExtraStat || Soulbound != o.Soulbound ||
                MultiUse != o.MultiUse || TextureFile != o.TextureFile || TextureIndex != o.TextureIndex || Doses != o.Doses ||
                Meter != o.Meter || Rarity != o.Rarity || DungeonMods != o.DungeonMods || FameBonus != o.FameBonus || MinDamage != o.MinDamage || MaxDamage != o.MaxDamage ||
                Range.CompareTo(o.Range) != 0 || ParticleTrail != o.ParticleTrail || MPCost != o.MPCost)
                return false;
            if (Enchantments == o.Enchantments) return true;
            if (Enchantments == null || o.Enchantments == null || Enchantments.Length != o.Enchantments.Length) return false;
            for (int i = 0; i < Enchantments.Length; i++) if (Enchantments[i] != o.Enchantments[i]) return false;
            return true;
        }

        public sealed class JsonCache
        {
            private ItemData snap;
            private string json;

            private static readonly bool complete = typeof(ItemData).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Length == 18;

            public string Get(ItemData data)
            {
                if (data == null) { snap = null; json = null; return "{}"; }
                if (!complete) return data.GetJson();
                if (json != null && data.SameAs(snap)) return json;
                json = data.GetJson();
                snap = data.Snapshot();
                return json;
            }
        }

        public static ItemData CreateData(string js)
        {
            return JsonConvert.DeserializeObject<ItemData>(js, jSettings);
        }
    }

    public class ItemDataList
    {
        public ItemData[] datas;

        public static string GetJson(ItemData[] datas)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings();
            settings.DefaultValueHandling = DefaultValueHandling.Ignore;
            return JsonConvert.SerializeObject(new ItemDataList
            {
                datas = datas
            }, settings);
        }

        public static ItemData[] CreateData(string js)
        {
            return JsonConvert.DeserializeObject<ItemDataList>(js).datas;
        }
    }

    public class JsonItem
    {
        public ushort item;
        public ItemData data;

        public JsonItem(Item item, ItemData data)
        {
            this.item = item.ObjectType;
            this.data = data;
        }

        public string GetJson()
        {
            JsonSerializerSettings settings = new JsonSerializerSettings();
            settings.DefaultValueHandling = DefaultValueHandling.Ignore;
            return JsonConvert.SerializeObject(this, settings);
        }
    }

    public class JsonItemList
    {
        public JsonItem[] items;

        public static string GetJson(JsonItem[] items)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings();
            settings.DefaultValueHandling = DefaultValueHandling.Ignore;
            return JsonConvert.SerializeObject(new JsonItemList
            {
                items = items
            }, settings);
        }

        public static string GetJson(Item[] items, ItemData[] datas)
        {
            var jsItems = new JsonItem[items.Length];
            for (int i = 0; i < items.Length; i++)
                if (items[i] != null)
                    jsItems[i] = new JsonItem(items[i], datas[i]);
                else
                    jsItems[i] = null;
            return GetJson(jsItems);
        }

        public static JsonItem[] CreateJsonItems(string js)
        {
            return JsonConvert.DeserializeObject<JsonItemList>(js).items;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
