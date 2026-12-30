using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        public readonly Particles Fx;

        public static float ScreenPixelsPerTile { get { return PixelsPerTile; } }

        public const float WallHeight = 1f;
        private const float ModelHeight = 1f;
        public static float Zoom = 1.5f;
        public const float SpriteUnit = 0.8f;
        public static float Yaw;
        public static float QuakeStart = -1f;
        private static Vector2 quakeAt, quakeGoal;
        private static float quakeNext;

        private const float CamDistance = 50f;

        public static Quaternion CamRotation { get { return Quaternion.Euler(0f, 0f, Yaw); } }
        public static Vector3 Up { get { return CamRotation * Vector3.up; } }
        public static Vector2 GroundUp { get { float r = Yaw * Mathf.Deg2Rad; return new Vector2(-Mathf.Sin(r), Mathf.Cos(r)); } }

        private static Sprite shadowSprite;
        internal static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.56f - 0.566f * d)));
                }
            t.Apply();
            shadowSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return shadowSprite;
        }

        public static float SizePercent(WorldObject o)
        {
            int s;
            if (SetLookHidden(o)) return o.Info != null ? Mathf.Max(0f, o.Info.Scale * 100f) : 100f;
            if (o.Stats.TryGetValue(StatsType.Size, out s)) return Mathf.Max(0, s);
            return o.Info != null ? Mathf.Max(0f, o.Info.Scale * 100f) : 100f;
        }
        private bool wallsDirty;
        private float wallsYaw = float.NaN;

        public static float PlayerScreenY { get { return UnityEngine.Screen.height * (Options.Bool("centerOnPlayer", true) ? 0.5f : 0.5f - OffCentre); } }
        public const float OffCentre = 3f / Options.ZoomTilesHigh;

        public static int ViewRadiusNeeded()
        {
            float ppt = PixelsPerTile * Zoom;
            if (ppt <= 0f) return MapSightRadius;
            float halfW = (UnityEngine.Screen.width - Sidebar.PixelWidth) / 2f / ppt;
            float up = PlayerScreenY / ppt, down = (UnityEngine.Screen.height - PlayerScreenY) / ppt;
            float v = Mathf.Max(up, down);
            return Mathf.CeilToInt(Mathf.Sqrt(halfW * halfW + v * v) + 1f);
        }

        public static void AimCamera(Camera cam, Vector3 target)
        {
            if (QuakeStart >= 0f)
            {
                if (Time.time >= quakeNext) { quakeGoal = Random.insideUnitCircle * 0.3f; quakeNext = Time.time + Random.Range(0.001f, 0.0683f); }
                quakeAt = Vector2.Lerp(quakeGoal, quakeAt, Mathf.Exp(-20f * Time.deltaTime));
                target += new Vector3(quakeAt.x, quakeAt.y, 0f);
            }
            target += PluginEffectsView.Shake;
            cam.orthographic = true;
            float size = Mathf.Max(1f, UnityEngine.Screen.height / 2f / (PixelsPerTile * Zoom));
            cam.orthographicSize = size;
            cam.transform.SetPositionAndRotation(CameraSpot(target) + new Vector3(0f, 0f, -CamDistance), CamRotation);
            {
                cam.transparencySortMode = TransparencySortMode.CustomAxis;
                cam.transparencySortAxis = GroundUp;
            }
            float widthTiles, f, below;
            ViewEdges(out widthTiles, out f, out below);
            var ortho = Matrix4x4.Ortho(-f * widthTiles, (1f - f) * widthTiles, -size + below, size + below, 0.1f, 200f);
            var shear = Matrix4x4.identity;
            shear.m12 = 1f;
            shear.m13 = CamDistance;
            cam.projectionMatrix = ortho * shear;
            priorityStep = 8f * PriorityPixels / (UnityEngine.Screen.height / (2f * size));
            Shader.SetGlobalFloat("_SpriteOutlinePixels", Mathf.Round(UnityEngine.Screen.height / (2f * size) / 47.06f));
            bool halos = GraphicsPreset.Halos;
            if (halos != halosShown || !halosSet) { halosShown = halos; halosSet = true; if (halos) Shader.DisableKeyword("ROTMG_NO_SHADOW"); else Shader.EnableKeyword("ROTMG_NO_SHADOW"); }
        }

        private static bool halosShown, halosSet;

        public static void AimSmall(Camera cam, Vector3 target, float w, float h)
        {
            cam.orthographic = true;
            cam.orthographicSize = h / 2f;
            cam.transform.SetPositionAndRotation(target + new Vector3(0f, 0f, -CamDistance), CamRotation);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = GroundUp;
            var shear = Matrix4x4.identity;
            shear.m12 = 1f; shear.m13 = CamDistance;
            cam.projectionMatrix = Matrix4x4.Ortho(-w / 2f, w / 2f, -h / 2f, h / 2f, 0.1f, 200f) * shear;
        }

        private static void ViewEdges(out float widthTiles, out float f, out float below)
        {
            widthTiles = UnityEngine.Screen.width / (PixelsPerTile * Zoom);
            f = (UnityEngine.Screen.width - Sidebar.PixelWidth) / 2f / UnityEngine.Screen.width;
            below = (UnityEngine.Screen.height / 2f - PlayerScreenY) / (PixelsPerTile * Zoom);
        }

        public static Vector3 CameraSpot(Vector3 target)
        {
            float ppt = PixelsPerTile * Zoom;
            float size = Mathf.Max(1f, UnityEngine.Screen.height / 2f / ppt);
            float widthTiles, f, below;
            ViewEdges(out widthTiles, out f, out below);
            var rot = CamRotation;
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up;
            float left = Vector3.Dot(target, right) - f * widthTiles, bottom = Vector3.Dot(target, up) - size + below;
            return target + right * (Mathf.Round(left * ppt) / ppt - left) + up * (Mathf.Round(bottom * ppt) / ppt - bottom);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
