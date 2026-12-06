using System;
using System.Collections.Generic;
using System.IO;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class ArcaneStyleLook
    {
        internal static readonly int ScrollTexId = Shader.PropertyToID("_ScrollTex"), ScrollSpeedId = Shader.PropertyToID("_ScrollTexSpeed"),
            ScrollIntensityId = Shader.PropertyToID("_ScrollTexIntensity"), FlipbookTexId = Shader.PropertyToID("_FlipbookTex"),
            FlipbookTintId = Shader.PropertyToID("_FlipbookTexTint"), FlipbookRowId = Shader.PropertyToID("_FlipbookTexInvRowSize"),
            FlipbookFramerateId = Shader.PropertyToID("_FlipbookFramerate"), FlipbookScaleId = Shader.PropertyToID("_FlipbookTexInvScale"),
            FlipbookOffsetId = Shader.PropertyToID("_FlipbookOffset"), StyleRectId = Shader.PropertyToID("_StyleRect"),
            StyleShapeId = Shader.PropertyToID("_StyleShape");

        private static readonly Dictionary<string, Texture2D> sheets = new Dictionary<string, Texture2D>();

        internal static Texture2D Sheet(string name)
        {
            Texture2D t;
            if (sheets.TryGetValue(name ?? "", out t)) return t;
            t = null;
            var path = "ArcaneStyles/" + (name ?? "") + ".png";
            if (AssetFiles.Exists(path))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(AssetFiles.ReadBytes(path));
                t.filterMode = FilterMode.Point;
                t.wrapMode = TextureWrapMode.Repeat;
                t.name = "arcane " + name;
            }
            else Debug.LogWarning("Arcane Style sheet missing: " + path);
            sheets[name ?? ""] = t;
            return t;
        }

        internal static void Set(MaterialPropertyBlock b, ArcaneStyles.Style s)
        {
            Set(s, b.SetTexture, b.SetVector, b.SetFloat);
        }

        internal static void Set(Material m, ArcaneStyles.Style s)
        {
            Set(s, m.SetTexture, m.SetVector, m.SetFloat);
        }

        private static void Set(ArcaneStyles.Style s, Action<int, Texture> tex, Action<int, Vector4> vec, Action<int, float> num)
        {
            bool scroll = s != null && s.Sheet != "" && s.Scroller && s.Drawable;
            bool flip = s != null && s.Sheet != "" && !s.Scroller && s.Drawable;
            Texture2D sheet = scroll || flip ? Sheet(s.Sheet) : null;
            tex(ScrollTexId, scroll && sheet != null ? sheet : Texture2D.blackTexture);
            vec(ScrollSpeedId, scroll ? new Vector4(s.ScrollSpeedX, s.ScrollSpeedY, 0f, 0f) : Vector4.zero);
            num(ScrollIntensityId, scroll && sheet != null ? s.ScrollIntensity : 0f);
            tex(FlipbookTexId, flip && sheet != null ? sheet : Texture2D.blackTexture);
            vec(FlipbookTintId, flip && sheet != null ? new Vector4(s.FlipTint[0], s.FlipTint[1], s.FlipTint[2], s.FlipTint[3]) : Vector4.zero);
            num(FlipbookRowId, flip ? 1f / s.Frames : 0.25f);
            num(FlipbookFramerateId, flip ? s.Framerate : 6f);
            num(FlipbookScaleId, flip ? 1f / s.FlipScale : 1f);
            vec(FlipbookOffsetId, flip ? new Vector4(s.OffsetX, s.OffsetY, 0f, 0f) : Vector4.zero);
        }

        internal const int Border = 2;

        internal static readonly int SpriteRectId = Shader.PropertyToID("_SpriteRect");

        internal static void Rect(Action<int, Vector4> vec, Texture t, Rect texels, int texelScale)
        {
            if (t == null || texels.width <= 0f || texels.height <= 0f) return;
            int scale = Mathf.Max(1, texelScale);
            float b = Border * scale;
            var r = new Rect(texels.x - b, texels.y - b, texels.width + 2f * b, texels.height + 2f * b);
            vec(SpriteRectId, new Vector4(texels.x / t.width, texels.y / t.height, texels.width / t.width, texels.height / t.height));
            vec(StyleRectId, new Vector4(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
            vec(StyleShapeId, new Vector4(r.width / r.height, r.height / scale, 0f, 0f));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
