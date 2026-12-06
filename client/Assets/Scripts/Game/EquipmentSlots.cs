using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class EquipmentSlots
    {
        private static readonly string[] Names = { "item", "Sword", "Dagger", "Bow", "Tome", "Shield", "Leather Armor", "Armor", "Wand", "Ring", "item", "Spell", "Holy Seal", "Cloak", "Robe", "Quiver", "Helm", "Staff", "Poison", "Skull", "Trap", "Orb", "Prism", "Scepter", "Katana", "Shuriken", "Scythe", "Heart", "Bone", "Flame" };
        private static readonly int[] Indices = { -1, 48, 96, 80, 80, 112, 0, 32, 64, 44, -1, 64, 160, 32, 16, 48, 96, 112, 128, 0, 16, 144, 176, 192, 512, 547, 208, 224, 208, 34 };
        private static readonly Dictionary<int, Texture2D> Masks = new Dictionary<int, Texture2D>();
        public static int Kind(ObjectInfo character, int slot) { return character != null && slot >= 0 && slot < 4 && slot < character.SlotTypes.Length ? character.SlotTypes[slot] : 10; }
        public static string EmptyLabel(int kind) { return "Empty " + (kind > 0 && kind < Names.Length ? Names[kind] : "Item") + " Slot"; }
        public static void DrawEmpty(Rect rect, int kind, SheetLibrary sheets)
        {
            if (kind <= 0 || kind >= Indices.Length || Indices[kind] < 0) return;
            Texture2D mask;
            if (!Masks.TryGetValue(kind, out mask))
            {
                string sheet = kind == 29 ? "customitems" : kind == 9 ? "lofiObj" : kind == 24 || kind == 25 ? "lofiObj3" : kind == 1 || kind == 2 || kind == 3 || kind == 6 || kind == 7 || kind == 8 || kind == 14 || kind == 17 || kind == 26 || kind == 27 ? "lofiObj5" : "lofiObj6";
                var sprite = sheets.Get(sheet, Indices[kind]); if (sprite == null) return;
                var source = sprite.texture; var pixels = source.GetPixels();
                int left = source.width, right = -1, bottom = source.height, top = -1;
                for (int y = 0; y < source.height; y++) for (int x = 0; x < source.width; x++)
                    if (pixels[y * source.width + x].a > 0.05f) { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
                if (right < left) return;
                int width = right - left + 1, height = top - bottom + 1;
                var centered = new Color[width * height];
                for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
                    centered[y * width + x] = new Color(0.22f, 0.22f, 0.22f, pixels[(y + bottom) * source.width + x + left].a);
                mask = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                mask.SetPixels(centered); mask.Apply(); Masks[kind] = mask;
            }
            GuiBatch.DrawTexture(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8), mask, ScaleMode.ScaleToFit);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
