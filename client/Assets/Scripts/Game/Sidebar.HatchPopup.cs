using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal const float HatchOpen = 0.1f, HatchEggIn = 0.12f, HatchPulseAt = 0.75f, HatchRaysAt = 1.32f, HatchFlashAt = 1.39f,
            HatchFlashHold = 1.46f, HatchFlashGone = 1.53f, HatchPetSettled = 1.76f, HatchRaysGone = 2.15f;
        private const float HatchPetStart = 3.5f, HatchEggGrow = 1.5f;
        private bool hatchedNewSkin;
        internal bool HatchSkinLineForCheck;
        private static Texture2D hatchRays;
        private float hatchFrozenAt = -1f;

        public void OnHatchPet(HatchPetPacket p)
        {
            hatched = p;
            hatchedAt = Time.unscaledTime;
            hatchFrozenAt = -1f;
            hatchedNewSkin = !ownedSkins.Contains(p.PetSkin);
            ownedSkins.Add(p.PetSkin);
            PetTutorialHatched();
            AudioManager.Play("button_click");
        }

        internal static string HatchStage(float t, out float petScale)
        {
            petScale = 0f;
            if (t < HatchRaysAt) return "egg";
            if (t < HatchFlashAt) return "rays";
            float k = Mathf.Clamp01((t - HatchFlashAt) / (HatchPetSettled - HatchFlashAt));
            petScale = Mathf.Lerp(HatchPetStart, 1f, 1f - (1f - k) * (1f - k));
            if (t < HatchFlashGone) return "flash";
            return t < HatchRaysGone ? "pet+rays" : "pet";
        }

        public void DrawHatchPopup()
        {
            if (hatched == null) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return)) { hatched = null; e.Use(); return; }
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            var savedColour = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            float t = hatchFrozenAt >= 0f ? hatchFrozenAt : Time.unscaledTime - hatchedAt;

            var r = new Rect(MenuUi.W / 2f - 250f, MenuUi.H / 2f - 180f, 500f, 360f);
            float open = Mathf.Clamp01(t / HatchOpen);
            GUI.color = new Color(savedColour.r, savedColour.g, savedColour.b, savedColour.a * open);
            var body = MenuUi.Popup(r, "Pet hatching!");
            var c = r.center;
            float petScale;
            string stage = HatchStage(t, out petScale);

            if (t >= HatchRaysAt && t < HatchRaysGone)
            {
                float a = t < HatchFlashAt + 0.03f ? 1f : 1f - (t - HatchFlashAt - 0.03f) / (HatchRaysGone - HatchFlashAt - 0.03f);
                MenuUi.Picture(body, HatchRays(), new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }

            ObjectInfo egg;
            Sprite eggPic = data.Objects.TryGetValue(hatched.ItemType, out egg) ? world.PictureOfInfo(egg) : null;
            if (stage == "egg" || stage == "rays")
            {
                float scale = stage == "rays" ? HatchEggGrow : (t >= HatchPulseAt && t < HatchPulseAt + 0.07f ? 1.25f : 1f);
                float angle = stage == "rays" ? 0f : Mathf.Sin(t * Mathf.PI * 5f) * 8f;
                var er = new Rect(c.x - 48f * scale, c.y + 44f - 48f - 48f * scale, 96f * scale, 96f * scale);
                if (eggPic != null)
                {
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(angle, MenuUi.Px(er).center);
                    MenuUi.Picture(er, eggPic.texture, new Color(1f, 1f, 1f, Mathf.Clamp01(t / HatchEggIn)));
                    GUI.matrix = m;
                }
            }
            else
            {
                ObjectInfo skin;
                if (data.Objects.TryGetValue(hatched.PetSkin, out skin))
                {
                    var sp = world.PictureOfInfo(skin);
                    if (sp != null) MenuUi.Picture(new Rect(c.x - 48f * petScale, c.y - 4f - 48f * petScale, 96f * petScale, 96f * petScale), sp.texture);
                }
                DrawHatchBurst(t - HatchFlashAt, c, eggPic);
                MenuUi.Text(new Rect(r.x + 16f, c.y - 88f - 16f, r.width - 32f, 32f), hatched.PetName, 32f, Color.white, TextAnchor.MiddleCenter);
                HatchSkinLineForCheck = hatchedNewSkin;
                if (hatchedNewSkin)
                    MenuUi.Text(new Rect(c.x - 200f, c.y + 80f - 30f, 400f, 60f), "New Pet Skin added to your Wardrobe!", 24f, Color.white, TextAnchor.MiddleCenter, true);
                if (MenuUi.Button(new Rect(c.x - 90f, r.yMax - 40f - 16f, 180f, 32f), "Send to yard")) hatched = null;
                if (t < HatchFlashGone)
                {
                    float a = t < HatchFlashHold ? 1f : 1f - (t - HatchFlashHold) / (HatchFlashGone - HatchFlashHold);
                    MenuUi.Fill(body, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            }
            if (e.type == EventType.MouseDown && r.Contains(MenuUi.Mouse)) e.Use();
            GUI.color = savedColour;
            GUI.matrix = saved;
        }

        private static void DrawHatchBurst(float s, Vector2 c, Sprite eggPic)
        {
            if (s < 0f) return;
            for (int k = 0; k < 12 && eggPic != null && s < 0.35f; k++)
            {
                float ang = k * 30f + 11f * (k % 3), dist = 40f + s * (380f + 40f * (k % 4));
                float size = 34f - 8f * (k % 3);
                var at = c + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * dist;
                var uv = new Rect(0.25f + 0.125f * (k % 4), 0.25f + 0.125f * ((k / 4) % 4), 0.125f, 0.125f);
                var old = GUI.color;
                GUI.color = new Color(old.r, old.g, old.b, old.a * (1f - s / 0.35f));
                GuiBatch.DrawTextureWithTexCoords(MenuUi.Px(new Rect(at.x - size / 2f, at.y - size / 2f, size, size)), eggPic.texture, uv);
                GUI.color = old;
            }
            for (int k = 0; k < 10 && s < 0.7f; k++)
            {
                float ang = k * 36f + 17f, dist = 60f + s * (160f + 25f * (k % 3));
                var at = c + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * dist;
                MenuUi.Fill(new Rect(at.x - 5f, at.y - 5f, 10f, 10f), new Color(1f, 0.94f, 0.5f, 1f - s / 0.7f));
            }
        }

        private static Texture2D HatchRays()
        {
            if (hatchRays != null) return hatchRays;
            const int w = 250, h = 160;
            hatchRays = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = Mathf.Atan2(y - h / 2f, x - w / 2f) / (2f * Mathf.PI) * 18f;
                    bool lit = a - Mathf.Floor(a) < 0.5f;
                    px[y * w + x] = lit ? new Color32(255, 255, 255, 46) : new Color32(0, 0, 0, 40);
                }
            hatchRays.SetPixels32(px);
            hatchRays.Apply();
            return hatchRays;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
