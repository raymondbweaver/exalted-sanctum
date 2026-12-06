using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class DrunkBlur : MonoBehaviour
    {
        public static bool Active;

        private void OnEnable() { Active = true; }
        private void OnDisable() { Active = false; }

        private static void Sway(out Vector2 scale, out Vector2 offset)
        {
            float t = Time.time;
            float zoom = 0.93f + 0.025f * Mathf.Sin(t * 1.1f);
            scale = new Vector2(zoom, zoom);
            offset = new Vector2((1f - zoom) / 2f + Mathf.Sin(t * 1.7f) * 0.025f + Mathf.Sin(t * 0.6f) * 0.015f,
                                 (1f - zoom) / 2f + Mathf.Cos(t * 1.3f) * 0.025f + Mathf.Cos(t * 0.8f) * 0.015f);
        }

        public static Vector3 Project(Camera cam, Vector3 world)
        {
            var sp = cam.WorldToScreenPoint(world);
            if (!Active) return sp;
            Vector2 scale, offset;
            Sway(out scale, out offset);
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            sp.x = ((sp.x / w - offset.x) / scale.x) * w;
            sp.y = ((sp.y / h - offset.y) / scale.y) * h;
            return sp;
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            int w = Mathf.Max(2, src.width / 4), h = Mathf.Max(2, src.height / 4);
            var tiny = RenderTexture.GetTemporary(w, h, 0, src.format);
            tiny.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, tiny);
            var half = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, src.format);
            half.filterMode = FilterMode.Bilinear;
            half.wrapMode = TextureWrapMode.Mirror;
            Graphics.Blit(tiny, half);

            Vector2 scale, offset;
            Sway(out scale, out offset);
            Graphics.Blit(half, dst, scale, offset);

            RenderTexture.ReleaseTemporary(half);
            RenderTexture.ReleaseTemporary(tiny);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
