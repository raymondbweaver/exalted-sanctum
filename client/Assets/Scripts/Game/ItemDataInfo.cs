using UnityEngine;

namespace ExaltedSanctum.Game
{
    [System.Serializable]
    public sealed class ItemDataInfo
    {
        public string Name = "";
        public string Description = "";
        public bool ExtraStat;
        public bool Soulbound;
        public bool MultiUse;
        public string TextureFile = "";
        public uint TextureIndex;
        public int Doses;
        public int Meter;
        public int Rarity;
        public int[] Enchantments;
        public int FameBonus;
        public int MinDamage;
        public int MaxDamage;
        public double Range;
        public uint ParticleTrail = 0xFFFFFF;
        public int MPCost;
        public string DungeonMods;

        public static ItemDataInfo Parse(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length <= 2) return null;
            try { return JsonUtility.FromJson<ItemDataInfo>(json); }
            catch { return null; }
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
