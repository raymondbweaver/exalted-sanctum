using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private static Texture2D RadialOverlay(Color start, Color end, float offset)
        {
            const int n = 128;
            Color rim = Color.Lerp(start, end, 1f - offset);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.Lerp(start, rim, r);
                    if (r > 1f) c.a = 0f;
                    px[y * n + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return tex;
        }

        private static Texture2D lowHpTexture, underwaterTexture, frostTexture;

        private float lowHpTime = -1f, lowHpSpeed = 1f, lowHpAt;

        public static float LowHpPulse(float t)
        {
            t = Mathf.Repeat(t, 2f);
            float k = t < 1f ? t : 2f - t;
            return 0.25f + 0.75f * k * k * (3f - 2f * k);
        }

        public static float LowHpSpeed(int hp, int maxHp, float last)
        {
            float speed = 0.2f * maxHp / Mathf.Max(hp, 0.001f);
            return speed >= 3f ? last : speed;
        }

        public static float UnderwaterAlpha(int breath, float seconds)
        {
            if (breath < 0 || breath > 99) return 0f;
            return breath < 20 ? Mathf.Abs(Mathf.Sin(seconds * 1000f / 300f)) : 20f / breath;
        }

        private int frostMeter = -1; private bool frostRising; private float frostAlpha;

        public static float FrostTarget(int meter, bool rising) { return !rising ? 0.25f : meter < 45 ? 0.5f : 0.7f; }

        private const float FrostChange = 2f;

        private void DrawScreenOverlays()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = Sidebar.Scale, canvasW = UnityEngine.Screen.width / k;
            var rect = new Rect(-150f * k, -200f * k, (0.812125f * canvasW + 300f) * k, 1000f * k);
            int breath;
            if (me.Stats.TryGetValue(StatsType.OxygenBar, out breath))
            {
                float alpha = UnderwaterAlpha(breath, Time.time);
                if (alpha > 0f)
                {
                    if (underwaterTexture == null) underwaterTexture = RadialOverlay(new Color(0f, 0.608f, 1f, 0.118f), new Color(0f, 0f, 0.92f, 0.451f), 0.25f);
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GuiBatch.DrawTexture(rect, underwaterTexture);
                }
            }
            int meter;
            if (me.Stats.TryGetValue(StatsType.Blizzard, out meter))
            {
                if (frostMeter < 0) { frostRising = false; frostAlpha = 0.25f; }
                else if (meter != frostMeter) frostRising = meter > frostMeter;
                frostMeter = meter;
                frostAlpha = Mathf.MoveTowards(frostAlpha, FrostTarget(meter, frostRising), Time.deltaTime * FrostChange);
                if (frostTexture == null) frostTexture = RadialOverlay(new Color(0.322f, 0.507f, 0.546f, 0.118f), new Color(0.82f, 0.969f, 1f, 0.451f), 0.25f);
                GUI.color = new Color(1f, 1f, 1f, frostAlpha);
                GuiBatch.DrawTexture(rect, frostTexture);
            }
            else frostMeter = -1;
            int hp = Stat(StatsType.HP), maxHp = Stat(StatsType.MaximumHP);
            if (maxHp > 0 && hp > 0 && hp <= maxHp * 0.2f)
            {
                if (lowHpTime < 0f) { lowHpTime = 0f; lowHpSpeed = 1f; }
                else lowHpTime += (Time.time - lowHpAt) * lowHpSpeed;
                lowHpAt = Time.time;
                lowHpSpeed = LowHpSpeed(hp, maxHp, lowHpSpeed);
                if (lowHpTexture == null) lowHpTexture = RadialOverlay(new Color(1f, 0f, 0f, 0f), new Color(1f, 0f, 0f, 0.451f), 0.35f);
                GUI.color = new Color(1f, 1f, 1f, LowHpPulse(lowHpTime));
                GuiBatch.DrawTexture(rect, lowHpTexture);
            }
            else lowHpTime = -1f;
        }

        private static Texture2D darknessTexture;

        private static Texture2D DarknessTexture()
        {
            if (darknessTexture != null) return darknessTexture;
            const int n = 256;
            darknessTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float mask = d < 0.19f ? 0.49f * Mathf.Pow(1f - d / 0.19f, 1.3f) : 0f;
                    px[y * n + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(0.984f * (1f - mask) * 255f));
                }
            darknessTexture.SetPixels32(px); darknessTexture.Apply(false, true);
            return darknessTexture;
        }

        private void DrawScreenEffects()
        {
            if (me == null) return;
            var area = new Rect(0, 0, UnityEngine.Screen.width - Sidebar.PixelWidth, UnityEngine.Screen.height);
            var old = GUI.color;
            int fx = Stat(StatsType.Effects);
            if ((fx & (1 << 21)) != 0)
            {
                GUI.color = new Color(0.5f, 0.52f, 0.58f, 0.55f); GuiBatch.DrawTexture(area, Texture2D.whiteTexture);
            }
            if ((fx & CombatSystem.FxDarkness) != 0)
            {
                var at = DrunkBlur.Project(cam, WorldView.ToWorld(me.Position));
                float cx = at.x, cy = UnityEngine.Screen.height - at.y;
                GUI.BeginGroup(area);
                GUI.color = Color.white;
                GuiBatch.DrawTexture(new Rect(cx - area.width, cy - area.height, area.width * 2f, area.height * 2f), DarknessTexture());
                GUI.EndGroup();
            }
            if ((fx & (1 << 7)) != 0)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.85f); GuiBatch.DrawTexture(area, Texture2D.whiteTexture);
            }
            DrawScreenOverlays();
            GUI.color = old;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
