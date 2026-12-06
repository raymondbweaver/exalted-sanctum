using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class EntranceViewfinder : MonoBehaviour
    {
        public const float TilesHigh = 7.63f;

        private static EntranceViewfinder instance;
        private Camera cam;
        private RenderTexture rt;
        private WorldObject me;
        private int width, height, askedFrame = -10;
        private float tilesWide;

        public static Texture Show(WorldObject who, int w, int h, float tilesWide)
        {
            if (who == null || who.Go == null || w < 4 || h < 4 || WorldCamera() == null) return null;
            if (instance == null)
            {
                var go = new GameObject("entrance viewfinder");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<EntranceViewfinder>();
                instance.cam = go.AddComponent<Camera>();
                instance.cam.enabled = false;
            }
            var v = instance;
            v.me = who; v.width = w; v.height = h; v.tilesWide = tilesWide; v.askedFrame = Time.frameCount;
            return v.rt != null && v.rt.IsCreated() && v.rt.width == w && v.rt.height == h ? v.rt : null;
        }

        private void LateUpdate()
        {
            if (Time.frameCount - askedFrame > 2 || me == null || me.Go == null)
            {
                if (rt != null && Time.frameCount - askedFrame > 120) { rt.Release(); Destroy(rt); rt = null; }
                return;
            }
            var main = WorldCamera();
            if (main == null) return;
            if (rt == null || rt.width != width || rt.height != height)
            {
                if (rt != null) { rt.Release(); Destroy(rt); }
                rt = new RenderTexture(width, height, 24) { filterMode = FilterMode.Point, name = "entrance viewfinder" };
            }
            cam.clearFlags = main.clearFlags;
            cam.backgroundColor = main.backgroundColor;
            cam.cullingMask = main.cullingMask;
            WorldView.AimSmall(cam, WorldView.ToWorld(me.Position), tilesWide, TilesHigh);
            cam.targetTexture = rt;
            bool body = me.Renderer != null && me.Renderer.enabled, shadow = me.Shadow != null && me.Shadow.enabled, glow = me.Glow != null && me.Glow.enabled;
            if (body) me.Renderer.enabled = false;
            if (shadow) me.Shadow.enabled = false;
            if (glow) me.Glow.enabled = false;
            var was = RenderTexture.active;
            try { cam.Render(); }
            finally
            {
                RenderTexture.active = was;
                cam.targetTexture = null;
                if (body) me.Renderer.enabled = true;
                if (shadow) me.Shadow.enabled = true;
                if (glow) me.Glow.enabled = true;
            }
        }

        private static Camera WorldCamera()
        {
            if (Camera.main != null) return Camera.main;
            var all = Camera.allCameras;
            return all.Length > 0 ? all[0] : null;
        }

        private void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (instance == this) instance = null;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
