using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public static class EnchantWeapons
    {
        private static readonly Dictionary<string, ObjectInfo> made = new Dictionary<string, ObjectInfo>();

        internal static void DropPlugins() { made.Clear(); }

        public static ObjectInfo For(GameData data, ObjectInfo weapon, ItemDataInfo d, out string key)
        {
            key = "";
            if (weapon == null || d == null || d.Enchantments == null || d.Rarity <= 0) return weapon;
            var mods = EnchantWeapon.Mods(data.Enchant, d.Rarity, d.Enchantments);
            if (!EnchantWeapon.Changes(mods)) return weapon;
            key = EnchantWeapon.Key(mods);
            ObjectInfo w;
            string cacheKey = weapon.Type + "#" + key;
            if (!made.TryGetValue(cacheKey, out w)) made[cacheKey] = w = Build(data, weapon, mods);
            return w;
        }

        private static ObjectInfo Build(GameData data, ObjectInfo weapon, List<WeaponMod> mods)
        {
            Func<string, ObjectInfo> byId = id => { ObjectInfo o; return data.ObjectsById.TryGetValue(id, out o) ? o : null; };
            var w = weapon.CopyShots();
            var offsets = EnchantWeapon.Offsets(weapon.Projectiles.Select(p => p.BulletType), mods,
                id => byId(id) == null ? null : byId(id).Projectiles.Select(p => p.BulletType));
            if (w.Subattacks.Count == 0 && mods.Any(m => m.Kind == "Set" || m.Kind == "Add"))
                w.Subattacks.Add(new SubattackInfo { Index = 0, ProjectileId = 0, NumProjectiles = Math.Max(1, weapon.NumProjectiles), RateOfFire = weapon.RateOfFire,
                    BurstCount = weapon.BurstCount, BurstDelay = weapon.BurstDelay, BurstMinDelay = weapon.BurstMinDelay });
            foreach (var m in mods)
            {
                if (m.Kind == "Size" || m.Kind == "Life")
                {
                    foreach (var p in w.Projectiles.Where(p => m.Index < 0 || p.BulletType == m.Index))
                    {
                        if (m.Kind == "Size") { p.DrawSize = (int)Math.Round(p.DrawSize * m.Mult); p.SizePercent = (float)Math.Round(p.SizePercent * m.Mult); }
                        else p.LifetimeMS = (int)Math.Round(p.LifetimeMS * m.Mult);
                    }
                    continue;
                }
                var c = byId(m.Object);
                int offset = offsets.Where(o => o.Key == m.Object).Select(o => o.Value).DefaultIfEmpty(-1).First();
                var src = c == null ? null : c.Subattacks.FirstOrDefault(s => s.Index == m.From) ?? c.Subattacks.ElementAtOrDefault(m.From);
                if (src == null || offset < 0) continue;
                var sub = src.Copy();
                sub.Index = m.Index;
                sub.ProjectileId += offset;
                foreach (var pat in sub.Patterns) pat.ProjectileId += offset;
                int at = m.Kind == "Set" ? w.Subattacks.FindIndex(s => s.Index == m.Index) : -1;
                if (at >= 0) w.Subattacks[at] = sub; else w.Subattacks.Add(sub);
                foreach (var p in c.Projectiles)
                {
                    int id = offset + p.BulletType;
                    if (w.Projectiles.Any(q => q.BulletType == id)) continue;
                    var copy = p.Copy();
                    copy.BulletType = id;
                    w.Projectiles.Add(copy);
                }
            }
            return w;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
