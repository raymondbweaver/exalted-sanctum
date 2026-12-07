using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ExaltedSanctum.UI
{
    public static class UiAtlas
    {
        private static Texture2D page;
        private static Dictionary<string, Sprite> sprites;
        private static Dictionary<string, string[]> rows;

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Load();
            Sprite s;
            if (sprites.TryGetValue(name, out s)) return s;
            string[] r;
            if (!rows.TryGetValue(name, out r)) return null;
            float F(int i) { return float.Parse(r[i], System.Globalization.CultureInfo.InvariantCulture); }
            s = Sprite.Create(page, new Rect(F(1), F(2), F(3), F(4)), new Vector2(F(9), F(10)), F(11), 0, SpriteMeshType.FullRect,
                new Vector4(F(5), F(6), F(7), F(8)));
            s.name = name;
            sprites[name] = s;
            return s;
        }

        public static bool Loaded { get { return page != null; } }

        private static void Load()
        {
            if (sprites != null) return;
            sprites = new Dictionary<string, Sprite>();
            rows = new Dictionary<string, string[]>();
            string folder = "Gui";
            try
            {
                page = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Exalt GUI Atlas" };
                page.LoadImage(ExaltedSanctum.Game.AssetFiles.ReadBytes(folder + "/ExaltGuiAtlas.png"), true);
                page.filterMode = FilterMode.Point;
                page.wrapMode = TextureWrapMode.Clamp;
                foreach (var line in ExaltedSanctum.Game.AssetFiles.ReadLines(folder + "/ExaltGuiAtlas.txt"))
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    var r = line.Split('\t');
                    if (r.Length >= 12) rows[r[0]] = r;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("Exalt GUI atlas not loaded: " + e.Message); page = null; }
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
