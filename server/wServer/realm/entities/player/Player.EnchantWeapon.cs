using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private sealed class EnchantedWeapon
        {
            public Item Item;
            public List<KeyValuePair<ushort, int>> Containers = new List<KeyValuePair<ushort, int>>();
        }

        private static readonly ConcurrentDictionary<string, EnchantedWeapon> enchantedWeapons = new ConcurrentDictionary<string, EnchantedWeapon>();

        private Item askedWeapon;
        private int[] askedCodes;
        private int askedRarity;
        private EnchantedWeapon askedAnswer;

        private EnchantedWeapon EnchantedOf(Item weapon)
        {
            var data = Inventory.Data[0];
            if (weapon == null || data == null || data.Enchantments == null || data.Rarity <= 0) return null;
            if (askedWeapon == weapon && askedCodes == data.Enchantments && askedRarity == data.Rarity) return askedAnswer;
            var answer = MakeEnchanted(weapon, data);
            askedWeapon = weapon; askedCodes = data.Enchantments; askedRarity = data.Rarity; askedAnswer = answer;
            return answer;
        }

        private EnchantedWeapon MakeEnchanted(Item weapon, db.ItemData data)
        {
            var mods = EnchantWeapon.Mods(Enchanting, data.Rarity, data.Enchantments);
            if (!EnchantWeapon.Changes(mods)) return null;
            var gd = Manager.GameData;
            return enchantedWeapons.GetOrAdd(weapon.ObjectType + "#" + EnchantWeapon.Key(mods), _ =>
            {
                System.Func<string, XElement> byId = id =>
                {
                    ushort t;
                    XElement e;
                    return gd.IdToObjectType.TryGetValue(id, out t) && gd.ObjectTypeToElement.TryGetValue(t, out e) ? e : null;
                };
                XElement baseElem;
                gd.ObjectTypeToElement.TryGetValue(weapon.ObjectType, out baseElem);
                var built = EnchantWeapon.Build(baseElem, mods, byId);
                var made = new EnchantedWeapon { Item = built == null ? weapon : new Item(weapon.ObjectType, built) };
                var offsets = EnchantWeapon.Offsets(weapon.Projectiles.Select(p => p.BulletType), mods,
                    id => byId(id) == null ? null : byId(id).Elements("Projectile").Select(p => p.Attribute("id") != null ? EnchantRules.Int(p.Attribute("id").Value, 0) : 0));
                foreach (var o in offsets)
                {
                    ushort t;
                    if (gd.IdToObjectType.TryGetValue(o.Key, out t)) made.Containers.Add(new KeyValuePair<ushort, int>(t, o.Value));
                }
                made.Containers = made.Containers.OrderByDescending(c => c.Value).ToList();
                return made;
            });
        }

        internal Item ShotWeapon(Item weapon)
        {
            var e = EnchantedOf(weapon);
            return e == null ? weapon : e.Item;
        }

        internal void AllyShotOf(Item weapon, byte kind, out ushort container, out byte allyKind)
        {
            container = weapon.ObjectType;
            allyKind = kind;
            var e = EnchantedOf(weapon);
            if (e == null) return;
            foreach (var c in e.Containers)
                if (kind >= c.Value) { container = c.Key; allyKind = (byte)(kind - c.Value); return; }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
