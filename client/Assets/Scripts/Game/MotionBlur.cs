using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class MotionBlur : MonoBehaviour
    {
        private const float NewFrame = 0.55f;
        private RenderTexture history;
        private Material mix;

        private void OnDisable()
        {
            if (history != null) { history.Release(); Destroy(history); history = null; }
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mix == null)
            {
                mix = new Material(Shader.Find("Sprites/Default"));
                mix.color = new Color(1f, 1f, 1f, NewFrame);
            }
            if (history == null || history.width != src.width || history.height != src.height)
            {
                if (history != null) { history.Release(); Destroy(history); }
                history = new RenderTexture(src.width, src.height, 0, src.format);
                Graphics.Blit(src, history);
            }
            Graphics.Blit(src, history, mix);
            Graphics.Blit(history, dst);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
