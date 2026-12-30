using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        private const int AtlasSize = 1024;
        private Material defaultShotMaterial;
        private static readonly bool ShotPagesOff = false;
        private sealed class PageCopy { public Texture2D TriedOn; public Sprite Sprite; }
        private readonly Dictionary<Sprite, PageCopy> pageShots = new Dictionary<Sprite, PageCopy>();

        private void ShowArt(Bullet b)
        {
            var sp = b.Art;
            Sprite drawn = null;
            Material m = defaultShotMaterial;
            if (OldFight) drawn = sp;
            else
            {
                if (!ShotPagesOff) { drawn = PageShot(sp); if (drawn != null) m = WorldView.ShotMaterial; }
                if (drawn == null) drawn = AtlasSprite(sp) ?? sp;
            }
            b.Renderer.sprite = drawn;
            if (m != null && b.Renderer.sharedMaterial != m) b.Renderer.sharedMaterial = m;
        }

        private Sprite PageShot(Sprite sp)
        {
            if (sp == null) return null;
            var page = PictureAtlas.ShotPage;
            if (page == null) return null;
            PageCopy c;
            if (!pageShots.TryGetValue(sp, out c)) { c = new PageCopy(); pageShots[sp] = c; }
            if (c.TriedOn == page) return c.Sprite;
            c.TriedOn = page;
            var fresh = PictureAtlas.Shot(sp);
            if (fresh != null) c.Sprite = fresh;
            return c.Sprite;
        }

        private readonly Dictionary<Sprite, Sprite> atlasSprites = new Dictionary<Sprite, Sprite>();
        private readonly List<Texture2D> atlasPages = new List<Texture2D>();
        private int atlasX, atlasY, atlasRow;

        private Sprite AtlasSprite(Sprite sp)
        {
            if (sp == null) return null;
            Sprite copy;
            if (atlasSprites.TryGetValue(sp, out copy)) return copy;
            copy = null;
            var tex = sp.texture;
            var r = sp.textureRect;
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height), sx = Mathf.RoundToInt(r.x), sy = Mathf.RoundToInt(r.y);
            if (tex != null && w > 0 && h > 0 && w + 2 <= AtlasSize && h + 2 <= AtlasSize && tex.format == TextureFormat.RGBA32 && tex.mipmapCount == 1
                && sp.packed == false && r.width.CompareTo(w) == 0 && r.height.CompareTo(h) == 0 && sp.rect == r
                && SystemInfo.copyTextureSupport != UnityEngine.Rendering.CopyTextureSupport.None
                && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                if (atlasPages.Count == 0) NewPage();
                if (atlasX + w + 2 > AtlasSize) { atlasX = 0; atlasY += atlasRow; atlasRow = 0; }
                if (atlasY + h + 2 > AtlasSize) NewPage();
                var page = atlasPages[atlasPages.Count - 1];
                int dx = atlasX + 1, dy = atlasY + 1;
                Graphics.CopyTexture(tex, 0, 0, sx, sy, w, h, page, 0, 0, dx, dy);
                Graphics.CopyTexture(tex, 0, 0, sx, sy, 1, h, page, 0, 0, dx - 1, dy);
                Graphics.CopyTexture(tex, 0, 0, sx + w - 1, sy, 1, h, page, 0, 0, dx + w, dy);
                Graphics.CopyTexture(tex, 0, 0, sx, sy, w, 1, page, 0, 0, dx, dy - 1);
                Graphics.CopyTexture(tex, 0, 0, sx, sy + h - 1, w, 1, page, 0, 0, dx, dy + h);
                Graphics.CopyTexture(tex, 0, 0, sx, sy, 1, 1, page, 0, 0, dx - 1, dy - 1);
                Graphics.CopyTexture(tex, 0, 0, sx + w - 1, sy, 1, 1, page, 0, 0, dx + w, dy - 1);
                Graphics.CopyTexture(tex, 0, 0, sx, sy + h - 1, 1, 1, page, 0, 0, dx - 1, dy + h);
                Graphics.CopyTexture(tex, 0, 0, sx + w - 1, sy + h - 1, 1, 1, page, 0, 0, dx + w, dy + h);
                atlasX += w + 2; atlasRow = Mathf.Max(atlasRow, h + 2);
                copy = Sprite.Create(page, new Rect(dx, dy, w, h), new Vector2(sp.pivot.x / w, sp.pivot.y / h), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            atlasSprites[sp] = copy;
            return copy;
        }

        private void NewPage()
        {
            var page = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "shot atlas" };
            page.Apply(false, true);
            atlasPages.Add(page);
            atlasX = atlasY = atlasRow = 0;
        }

        internal static readonly Color HpBarBack = new Color(0.2196f, 0.0627f, 0.0588f), HpBarFill = new Color32(0x20, 0xFE, 0x06, 255),
            HpBarHalf = new Color32(0xFF, 0x80, 0x10, 255), HpBarLow = new Color32(0xDE, 0x38, 0x3D, 255);
        internal static readonly Color BreathBarBack = new Color(0.1294f, 0.1569f, 0.3843f), BreathBarFill = new Color(0.149f, 0.7922f, 1f);
        internal static readonly Color FrostBarFill = Color.white;
        internal static readonly Color HpBarCombat = new Color(0.996f, 0.827f, 0.188f);
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
