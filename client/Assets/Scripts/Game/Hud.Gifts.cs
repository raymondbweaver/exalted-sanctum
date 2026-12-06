using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public static readonly Rect GiftButton = new Rect(238f, 4f, 40f, 40f);
        private const float ShineSeconds = 2.5f;
        public const string GiftTitle = "Gift Chest", GiftText = "New Gift in Vault";

        private void DrawGiftIcon(Rect r)
        {
            float t = (Time.time % ShineSeconds) / ShineSeconds;
            GUI.BeginGroup(r);
            HudArt.Draw(new Rect(-240f + t * (240f + r.width), (r.height - 44f) / 2f, 240f, 44f), "claim_gradient", new Color(1f, 1f, 1f, 0.75f));
            GUI.EndGroup();
            ObjectInfo chest;
            var sp = data.ObjectsById.TryGetValue("Gift Chest", out chest) ? sheets.Picture(chest) : null;
            if (sp != null) GuiBatch.DrawTexture(new Rect(r.center.x - 16f, r.center.y - 16f, 32f, 32f), sp.texture, ScaleMode.ScaleToFit);
        }

        public static Rect InfoTip(Vector2 at, string title, string text, float maxWidth = 0f)
        {
            var size = InfoTipSize(title, text, maxWidth);
            float w = size.x;
            var head = new Rect(at.x, at.y, w, 40f);
            var body = new Rect(at.x, head.yMax, w, size.y - head.height);
            var all = new Rect(at.x, at.y, w, head.height + body.height);
            HudArt.Sliced(new Rect(all.x - 5f, all.y - 5f, all.width + 13f, all.height + 16f), "tooltip_shadow");
            GuiBatch.DrawTexture(head, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color32(0x22, 0x22, 0x24, 255), 0f, 0f);
            HudArt.Text(new Rect(head.x + 16f, head.y + 10f, w - 32f, 22f), title, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            if (text != null)
            {
                GuiBatch.DrawTexture(body, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color32(0x2D, 0x2D, 0x2D, 255), 0f, 0f);
                bool wrap = body.height > 36f;
                HudArt.Text(new Rect(body.x + 16f, body.y + 8f, w - 32f, wrap ? body.height - 16f : 20f), text, 16f, new Color32(0x6C, 0x6C, 0x6C, 255),
                    wrap ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, wrap);
            }
            HudArt.Sliced(new Rect(all.x - 2f, all.y - 5f, all.width + 6f, all.height + 10f), "tooltip_combat");
            return all;
        }

        public static Vector2 InfoTipSize(string title, string text, float maxWidth = 0f)
        {
            float w = Mathf.Max(HudArt.Width(title, 18f), text != null ? HudArt.Width(text, 16f) : 0f) + 32f;
            if (text == null) return new Vector2(w, 40f);
            if (maxWidth <= 0f || w <= maxWidth) return new Vector2(w, 40f + 36f);
            w = maxWidth;
            return new Vector2(w, 40f + Mathf.Max(20f, HudArt.Height(text, 16f, w - 32f)) + 16f);
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
