using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private static void StyleRect(MaterialPropertyBlock block, WorldObject o)
        {
            var sp = o.Renderer.sprite;
            if (sp == null || o.Shown == null) return;
            int scale = TexelScale(o.Shown), p = Pad * scale;
            var r = sp.textureRect;
            var body = StyleBody(o.Shown);
            ArcaneStyleLook.Rect(block.SetVector, sp.texture, new Rect(r.x + p + body.x, r.y + p, body.width, o.Shown.rect.height), scale);
        }

        private static int ObjectArcaneStyle(WorldObject o)
        {
            string name = o.StyleArcane ?? (o.Info != null ? o.Info.ArcaneStyle : null);
            if (string.IsNullOrEmpty(name) || Current == null) return 0;
            var s = Current.data.ArcaneStyles.Named(name);
            return s != null && s.Drawable ? s.Id : 0;
        }

        internal static Rect StyleBody(Sprite shown)
        {
            float w = shown.rect.width;
            return CharAnim.WideFrames.Contains(shown) ? new Rect(w / 3f, 0f, w / 3f, shown.rect.height) : new Rect(0f, 0f, w, shown.rect.height);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
