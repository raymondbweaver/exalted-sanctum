using System;
using db;
using System.Collections.Generic;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public void CalculateBoost()
        {
            if (Boost == null)
                Boost = new int[12];
            else
                for (int i = 0; i < Boost.Length; i++) Boost[i] = 0;
            for (int i = 0; i < 4; i++)
            {
                if (Inventory[i] == null) continue;
                foreach (var b in Inventory[i].StatsBoost) AddBoost(b.Key, b.Value);
            }
            AddSetBoosts();
            AddEnchantmentBoosts();
            AddRelativeBoosts();
            AddTimedBoosts();
            AddExaltationBoosts();
            AddDungeonModBoosts();
            AddRitualBoost();
            if (Stats != null)
            {
                HP = Math.Min(HP, Stats[0] + Boost[0]);
                MP = Math.Min(MP, Stats[1] + Boost[1]);
            }
        }

        private void AddBoost(int stat, int amount)
        {
            int idx = BoostIndex(stat);
            if (idx >= 0) Boost[idx] += amount;
        }

        private void AddSetBoosts()
        {
            var sets = Manager.GameData.SetsOfPiece;
            Dictionary<EquipmentSetDesc, int> worn = null;
            for (int i = 0; i < 4; i++)
            {
                List<EquipmentSetDesc> of;
                if (Inventory[i] == null || !sets.TryGetValue(Inventory[i].ObjectType, out of)) continue;
                foreach (var set in of)
                {
                    if (set.Pieces[Inventory[i].ObjectType] != i) continue;
                    if (worn == null) worn = new Dictionary<EquipmentSetDesc, int>();
                    int n;
                    worn.TryGetValue(set, out n);
                    worn[set] = n + 1;
                }
            }
            SetSkinDesc look = null;
            if (worn != null)
            {
                var items = new HashSet<ushort>();
                for (int i = 0; i < 4; i++)
                    if (Inventory[i] != null) items.Add(Inventory[i].ObjectType);
                foreach (var w in worn)
                {
                    for (int t = 0; t < w.Key.TiersFor(w.Value); t++)
                        foreach (var b in w.Key.Tiers[t]) AddBoost(b.Key, b.Value);
                    if (look == null) look = w.Key.SkinFor(w.Value, items);
                }
            }
            ApplySetLook(look);
        }

        private SetSkinDesc setLook;
        private int sizeBeforeSet = -1;

        private void ApplySetLook(SetSkinDesc look)
        {
            if (look == setLook) return;
            if (look != null && !Manager.GameData.Skins.ContainsKey((ushort)look.Skin))
            {
                Missing("ChangeSkin skin", "0x" + look.Skin.ToString("x4"));
                look = null;
                if (setLook == null) return;
            }
            if (setLook == null) sizeBeforeSet = Size;
            setLook = look;
            Size = look != null ? look.Size : sizeBeforeSet;
            UpdateCount++;
        }

        private int SetProjectile
        {
            get
            {
                ushort type;
                if (setLook == null || setLook.BulletType == null) return -1;
                return Manager.GameData.IdToObjectType.TryGetValue(setLook.BulletType, out type) ? type : -1;
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
