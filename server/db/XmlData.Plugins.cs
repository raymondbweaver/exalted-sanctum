using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace db
{
    public partial class XmlData
    {
        public PluginSet Plugins { get; private set; }

        private readonly ConcurrentDictionary<int, Item> sealedItems = new ConcurrentDictionary<int, Item>();

        private void AddPlugins(PluginSet plugins)
        {
            Plugins = plugins;
            var bound = plugins.Bind(this);
            foreach (var root in bound.Roots)
            {
                AddObjects(root);
                AddGrounds(root);
            }
            if (bound.Loot.Count > 0)
            {
                if (QuestChests == null) QuestChests = new XElement("QuestChests");
                QuestChests.Add(bound.Loot);
            }
            foreach (var forge in bound.Recipes) AddForge(forge);
            int kept = 0;
            foreach (var row in bound.Ledger.Where(r => r.Item && !items.ContainsKey((ushort)r.Type)))
            {
                AddSealed(row.Type, row.Name, row.DisplayName, row.SlotType, row.QuickStack);
                kept++;
            }
            if (bound.LedgerLost)
                for (int type = PluginIds.FirstObject; type <= PluginIds.LastObject; type++) { AddSealed(type, null, null, 10, LostStack); kept++; }
            if (kept > 0) log.InfoFormat("{0} items of plugins that are not loaded are sealed", kept);
            plugins.Client.Finish();
        }

        private const int LostStack = 99;

        private void AddSealed(int type, string id, string displayName, int slotType, int quickStack)
        {
            var elem = SealedElement(type, id, displayName, slotType, quickStack);
            items[(ushort)type] = new Item((ushort)type, elem);
            type2id_obj[(ushort)type] = (string)elem.Attribute("id");
            type2class_obj[(ushort)type] = "Equipment";
            type2elem_obj.Set((ushort)type, elem);
        }

        private static XElement SealedElement(int type, string id, string displayName, int slotType, int quickStack)
        {
            string hex = "0x" + type.ToString("x4");
            var e = new XElement("Object", new XAttribute("type", hex), new XAttribute("id", id ?? "sealed:" + hex),
                new XElement("Class", "Equipment"), new XElement("Item"), new XElement("Sealed"), new XElement("Soulbound"),
                new XElement("SlotType", slotType), new XElement("DisplayId", string.IsNullOrEmpty(displayName) ? "Sealed item" : displayName),
                new XElement("Description", "Sealed: its content is not on this server at the moment"));
            if (quickStack > 0) e.Add(new XElement("QuickslotAllowed", new XAttribute("maxstack", quickStack)));
            return e;
        }

        public Item SavedItem(int type)
        {
            Item item;
            if (type < 0 || type >= 0xffff) return null;
            if (items.TryGetValue((ushort)type, out item)) return item;
            return PluginIds.IsObject(type) ? sealedItems.GetOrAdd(type, t => new Item((ushort)t, SealedElement(t, null, null, 10, LostStack))) : null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
