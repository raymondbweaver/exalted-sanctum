using System;
using System.Collections.Generic;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameData
    {
        private static class Empty<T>
        {
            public static readonly List<T> List = new List<T>();
        }
        private static class EmptyArray<T>
        {
            public static readonly T[] Array = new T[0];
        }
        private static class EmptyMap<K, V>
        {
            public static readonly Dictionary<K, V> Map = new Dictionary<K, V>();
        }
        private static readonly TextureRef[] NoShapeTops = new TextureRef[6];

        private static List<T> Lean<T>(List<T> l)
        {
            if (l == null) return null;
            if (l.Count == 0) return Empty<T>.List;
            if (l.Capacity > l.Count) l.TrimExcess();
            return l;
        }

        private static T[] Lean<T>(T[] a) { return a != null && a.Length == 0 ? EmptyArray<T>.Array : a; }

        private static Dictionary<K, V> Lean<K, V>(Dictionary<K, V> d) { return d != null && d.Count == 0 ? EmptyMap<K, V>.Map : d; }

        public void Compact()
        {
            foreach (var o in Objects.Values)
            {
                o.Animations = Lean(o.Animations); o.Textures = Lean(o.Textures); o.TopTextures = Lean(o.TopTextures); o.Unlocks = Lean(o.Unlocks);
                o.EquipBonuses = Lean(o.EquipBonuses); o.AbilityBlocks = Lean(o.AbilityBlocks); o.EmoteFrames = Lean(o.EmoteFrames);
                o.Subattacks = Lean(o.Subattacks); o.RelativeBoosts = Lean(o.RelativeBoosts); o.MeterColors = Lean(o.MeterColors);
                o.EquipEffects = Lean(o.EquipEffects); o.InertEffects = Lean(o.InertEffects); o.Procs = Lean(o.Procs); o.Activates = Lean(o.Activates);
                o.ExtraTips = Lean(o.ExtraTips); o.Projectiles = Lean(o.Projectiles);
                o.Equipment = Lean(o.Equipment); o.SlotTypes = Lean(o.SlotTypes); o.CommonDungeons = Lean(o.CommonDungeons);
                o.CommonDungeonDiffs = Lean(o.CommonDungeonDiffs); o.AbilityNames = Lean(o.AbilityNames); o.AbilitySwitchTimes = Lean(o.AbilitySwitchTimes);
                o.Labels = Lean(o.Labels);
                o.Sounds = Lean(o.Sounds);
                if (o.ShapeTops != null && Array.TrueForAll(o.ShapeTops, t => !t.IsValid)) o.ShapeTops = NoShapeTops;
            }
            foreach (var g in Grounds.Values) { g.Textures = Lean(g.Textures); g.TopTextures = Lean(g.TopTextures); }
        }

    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
