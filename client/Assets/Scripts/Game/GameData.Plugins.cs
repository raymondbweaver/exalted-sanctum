using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class ObjectTable : Dictionary<int, ObjectInfo>
    {
        private readonly Dictionary<int, ObjectInfo> sealedItems = new Dictionary<int, ObjectInfo>();

        public ObjectTable() { }
        public ObjectTable(int size) : base(size) { }

        public new bool TryGetValue(int type, out ObjectInfo info)
        {
            if (base.TryGetValue(type, out info)) return true;
            if (type < ContentCatalog.FirstObject || type > ContentCatalog.LastObject) return false;
            lock (sealedItems)
                if (!sealedItems.TryGetValue(type, out info)) sealedItems[type] = info = GameData.SealedItem(type);
            return true;
        }
    }

    public sealed partial class GameData
    {
        internal static ObjectInfo SealedItem(int type)
        {
            var data = new GameData();
            data.AddObject(new XElement("Object", new XAttribute("type", "0x" + type.ToString("x4")), new XAttribute("id", "Sealed Item"),
                new XElement("Class", "Equipment"), new XElement("Item"), new XElement("Soulbound"), new XElement("SlotType", 10),
                new XElement("Texture", new XElement("File", "lofiObj"), new XElement("Index", "0x79")),
                new XElement("Description", "This item belongs to content that is not installed on this server. It is kept safe, and works again when the content is back.")));
            return data.Objects[type];
        }

        private void AddPluginDocument(byte[] bytes)
        {
            XDocument doc;
            using (var reader = XmlReader.Create(new MemoryStream(bytes), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                doc = XDocument.Load(reader);
            foreach (var e in doc.Root.Elements())
            {
                bool ground = e.Name == "Ground";
                string id = (string)e.Attribute("id") ?? "";
                int type;
                if (e.Name == "Recipe")
                {
                    var recipe = ForgeRecipe.Parse(n => (string)e.Attribute(n));
                    if (recipe.Type >= ContentCatalog.FirstObject && recipe.Type <= ContentCatalog.LastObject && !Forge.ContainsKey(recipe.Type)) Forge[recipe.Type] = recipe;
                    else Debug.LogWarning("[content] the recipe of \"" + id + "\" of a plugin is not used");
                    continue;
                }
                bool sound = (ground || e.Name == "Object") && TryHex((string)e.Attribute("type"), out type) && id.IndexOf(':') > 0 && (ground
                    ? type >= ContentCatalog.FirstGround && type <= ContentCatalog.LastGround && !Grounds.ContainsKey(type)
                    : type >= ContentCatalog.FirstObject && type <= ContentCatalog.LastObject && !Objects.ContainsKey(type) && !ObjectsById.ContainsKey(id));
                if (!sound) { Debug.LogWarning("[content] \"" + id + "\" of a plugin is not used"); continue; }
                if (ground) AddGround(e); else AddObject(e);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
