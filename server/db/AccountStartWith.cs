using System.Linq;

namespace db
{
    public static class AccountStartWith
    {
        public static string Apply(XmlData data, ushort classType, string equipment, string[] slots)
        {
            if (slots == null || slots.All(s => s == null)) return equipment;
            var cls = data.ObjectTypeToElement[classType];
            var slotTypes = cls.Element("SlotTypes") == null ? null : Utils.FromCommaSepString32(cls.Element("SlotTypes").Value);
            var items = Utils.FromCommaSepString16(equipment);
            for (int i = 0; i < slots.Length && i < items.Length; i++)
            {
                if (slots[i] == null) continue;
                ushort type;
                if (Resolve(data, slots[i], slotTypes == null || i >= slotTypes.Length ? -1 : slotTypes[i], out type)) items[i] = type;
            }
            return Utils.GetCommaSepString(items);
        }

        public static bool Resolve(XmlData data, string value, int slotType, out ushort type)
        {
            int tier;
            if (value.Length > 1 && value[0] == 'T' && int.TryParse(value.Substring(1), out tier))
            {
                var hit = data.Items.Values.Where(it => it.SlotType == slotType && it.Tier == tier && !it.Soulbound)
                    .OrderBy(it => it.ObjectType).FirstOrDefault();
                type = hit == null ? (ushort)0 : hit.ObjectType;
                return hit != null && slotType > 0;
            }
            return data.IdToObjectType.TryGetValue(value, out type);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
