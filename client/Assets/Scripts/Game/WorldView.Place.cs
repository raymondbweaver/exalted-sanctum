using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        internal static void AppearFactors(float t, out float fade, out float size, ref float start)
        {
            fade = Mathf.Clamp01(t / 0.5f);
            if (t >= 1f) { size = 1f; fade = 1f; start = -1f; return; }
            if (t < 0.5f) { float k = t / 0.5f; size = Mathf.Lerp(1f, 1.5f, 1f - (1f - k) * (1f - k)); }
            else { float k = (t - 0.5f) / 0.5f; size = Mathf.Lerp(1.5f, 1f, k * k); }
        }

        private static float priorityStep = 8f;
        internal static float PriorityStepForCheck { get { return priorityStep; } }
        private const float PriorityPixels = 144f;

        internal static bool MovingNow(WorldObject o) { return Time.time - o.LastMoveTime < 0.12f; }

        internal static float ZOf(WorldObject o)
        {
            var i = o.Info;
            if (i == null) return 0f;
            return i.HasWhileMoving && MovingNow(o) ? i.MovingZ : i.Z;
        }

        internal static bool FlyingNow(WorldObject o)
        {
            var i = o.Info;
            if (i == null) return false;
            return i.HasWhileMoving && MovingNow(o) ? i.MovingFlying : i.Flying;
        }

        private static readonly int GlowAlphaId = Shader.PropertyToID("_GlowAlpha"), OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineColor2Id = Shader.PropertyToID("_OutlineColor2");
        private static readonly int GreyscaleId = Shader.PropertyToID("_Greyscale");
        private static readonly Color ShockOutline = new Color(0f, 0f, 0f, 1f), ShockOutline2 = new Color(0.49f, 0.976f, 1f, 1f);

        private static void ApplyLook(WorldObject o)
        {
            if (flashBlock == null) flashBlock = new MaterialPropertyBlock();
            o.Renderer.GetPropertyBlock(flashBlock);
            if (o.Info.NoGlow) flashBlock.SetFloat(GlowAlphaId, 0f);
            if (o.Info.NoOutline) flashBlock.SetColor(OutlineColorId, Color.clear);
            if (o.ShockShown) { flashBlock.SetColor(OutlineColorId, ShockOutline); flashBlock.SetColor(OutlineColor2Id, ShockOutline2); }
            flashBlock.SetFloat(GreyscaleId, o.GreyShown ? 1f : 0f);
            if (Current != null) StyleLook(flashBlock, Current.data.ArcaneStyles.Find(o.StyleShown));
            if (o.StyleShown != 0) StyleRect(flashBlock, o);
            o.Renderer.SetPropertyBlock(flashBlock);
            o.LookApplied = true;
        }

        private static readonly int InnerGlowId = Shader.PropertyToID("_InnerGlow"), PulseColorId = Shader.PropertyToID("_PulseColor"),
            PulseSpeedId = Shader.PropertyToID("_PulseSpeed"), HoloColorId = Shader.PropertyToID("_HoloColor"),
            HoloFrequencyId = Shader.PropertyToID("_HoloFrequency"), HoloSpeedId = Shader.PropertyToID("_HoloSpeed");

        internal static void StyleLook(MaterialPropertyBlock block, ExaltedSanctum.Protocol.ArcaneStyles.Style s)
        {
            bool on = s != null && s.Drawable;
            block.SetColor(InnerGlowId, on ? StyleColour(s.InnerGlow) : Color.clear);
            block.SetColor(PulseColorId, on ? StyleColour(s.Pulse) : Color.clear);
            block.SetColor(HoloColorId, on ? StyleColour(s.Holo) : Color.clear);
            block.SetFloat(PulseSpeedId, on ? s.PulseSpeed : 1f);
            block.SetFloat(HoloFrequencyId, on ? s.HoloFrequency : 0.7f);
            block.SetFloat(HoloSpeedId, on ? s.HoloSpeed : 10f);
            ArcaneStyleLook.Set(block, on ? s : null);
        }

        internal static Color StyleColour(float[] c) { return c == null ? Color.clear : new Color(c[0], c[1], c[2], c[3]); }

        internal static bool OldPlace;
        private static bool drawShadows = true, hidePlayers;
        internal static bool DrawShadows { get { return drawShadows; } }

        private static void PlaceAt(WorldObject o, Vector3 pos, Transform t = null)
        {
            if (!OldPlace && pos.x.CompareTo(o.PlacedAt.x) == 0 && pos.y.CompareTo(o.PlacedAt.y) == 0 && pos.z.CompareTo(o.PlacedAt.z) == 0) return;
            (t != null ? t : o.Go.transform).position = pos; o.PlacedAt = pos;
        }

        private static bool Place(WorldObject o)
        {
            if (o.Go == null) return false;
            var at = ToWorld(o.Position);
            var pos = o.IsSelf ? CameraSpot(at) : at;
            if (o.Flat)
            {
                PlaceAt(o, pos);
                if (o.Info == null || !o.Info.DrawOnGround) return false;
                float size = ObjectScale(o);
                if (size.CompareTo(o.PlacedScale) != 0) { o.Go.transform.localScale = Vector3.one * size; o.PlacedScale = size; }
                return false;
            }
            float z = ZOf(o);
            if (z != 0f) pos += new Vector3(0f, 0f, -z);
            float now = Time.time;
            bool still = !OldPlace && o.Info != null && o.Info.Static && o.Anim == null && o.StyleAnim == null && o.Info.Animations.Count == 0 &&
                !o.Info.IsPlayer && !o.IsSelf && o.AppearStart < 0f && !Hallucinating && !o.ColorFlashing && now >= o.ColorFlashEnd &&
                o.Shocks <= 0 && !o.ShockShown && !IsMerchant(o);
            if (still && o.StillSeen == o.LookVersion && pos == o.StillAt && Mathf.Approximately(o.PlacedYaw, Yaw) &&
                o.StillShadows == drawShadows && Mathf.Approximately(o.StillStep, priorityStep) && o.StillCurrent == Current) return true;
            var t = o.Go.transform;
            float pop = 1f, fade = 1f;
            if (o.AppearStart >= 0f) AppearFactors(now - o.AppearStart, out fade, out pop, ref o.AppearStart);
            bool arriving = o.Info != null && o.Info.IsPlayer && EntranceFx.Arriving(o, ref fade, ref pop);
            if (o.Info != null)
            {
                var scale = Vector3.one * ObjectScale(o) * pop * SpriteUnit;
                if (OldPlace || scale.x.CompareTo(o.PlacedScale) != 0) { t.localScale = scale; o.PlacedScale = scale.x; }
            }
            bool hall = Hallucinating && o.Info != null && (o.Info.IsEnemy || o.Info.IsPlayer) && !o.IsSelf;
            if (hall) { if (Current != null) Current.Hallucinate(o); }
            else if (o.HallSprite != null) o.HallSprite = null;
            o.SinkDepth = Current != null ? SinkDepthOf(Current.SinkOf(o)) : 0f;
            if (o.Anim != null && !hall && o.StyleAnim == null)
            {
                var frame = AnimFrame(o);
                if (frame != null) ShowPicture(o, frame, SinkRows(o.SinkDepth, frame));
            }
            else if (!hall && o.Anim == null && o.BaseSprite != null && Current != null && o.Info != null && o.Info.Animations.Count == 0 && o.StyleAnim == null) ShowPicture(o, o.BaseSprite, SinkRows(o.SinkDepth, o.BaseSprite));
            int fx; float alpha = o.Info != null && o.Info.IsPlayer && o.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & (1 << 12)) != 0 ? 0.4f : 1f;
            alpha *= fade;
            if (hall)
            {
                var tint = Color.HSVToRGB(Mathf.Repeat(o.Id * 0.137f + now * 0.6f, 1f), 0.6f, 1f); tint.a = alpha;
                o.Renderer.color = tint; o.HallTint = true;
            }
            else if (o.HallTint)
            {
                o.HallTint = false; o.Alpha = -1f;
                if (o.Anim == null && o.BaseSprite != null) ShowPicture(o, o.BaseSprite);
            }
            bool pulsing = !hall && now < o.ColorFlashEnd;
            if (pulsing)
            {
                float since = (now - o.ColorFlashStart) / o.ColorFlashPeriod, phase = Mathf.Repeat(since, 1f);
                float k = now < o.ColorFlashStart ? 0f : o.ColorFlashBlink ? (((int)since & 1) == 0 ? 1f : 0f) : 0.5f * Mathf.Sin(Mathf.PI * phase);
                if (flashBlock == null) flashBlock = new MaterialPropertyBlock();
                o.Renderer.GetPropertyBlock(flashBlock);
                flashBlock.SetColor(FlashColorId, o.ColorFlashColor); flashBlock.SetFloat(FlashAmountId, k);
                o.Renderer.SetPropertyBlock(flashBlock);
                o.Renderer.color = new Color(1f, 1f, 1f, alpha); o.ColorFlashing = true;
            }
            else if (o.ColorFlashing) { o.ColorFlashing = false; o.Alpha = -1f; o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            if ((o.Shocks > 0) != o.ShockShown)
            {
                o.ShockShown = o.Shocks > 0;
                if (!o.ColorFlashing) { o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            }
            int style = o.Info != null && (o.Info.IsPlayer || o.Info.Class == "Pet") ? Stat(o, StatsType.ArcaneStyle, 0) : ObjectArcaneStyle(o);
            if (style != o.StyleShown)
            {
                o.StyleShown = style;
                if (!o.ColorFlashing) { o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            }
            if (o.StasisGrey != o.GreyShown)
            {
                o.GreyShown = o.StasisGrey;
                if (!o.ColorFlashing) { o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            }
            if (!o.LookApplied && o.Info != null && (o.Info.NoGlow || o.Info.NoOutline || o.ShockShown || o.StyleShown != 0 || o.GreyShown) && !o.ColorFlashing) ApplyLook(o);
            if (!hall && !pulsing && alpha.CompareTo(o.Alpha) != 0)
            {
                o.Alpha = alpha;
                o.Renderer.color = new Color(1f, 1f, 1f, alpha);
                if (o.Shadow != null) o.Shadow.color = new Color(o.ShadowBase.r, o.ShadowBase.g, o.ShadowBase.b, alpha);
            }
            bool turned = OldPlace || o.PlacedYaw.CompareTo(Yaw) != 0;
            if (turned) { t.rotation = CamRotation; o.PlacedYaw = Yaw; }
            int depth = DepthOrder(pos);
            int order = o.Info != null && o.Info.DrawUnder ? UnderOrder + depth / 8 : depth + (o.Info != null && o.Info.RenderPriority != 0 ? Mathf.RoundToInt(o.Info.RenderPriority * priorityStep) : 0);
            if (o.IsSelf && Current != null) order = Current.PlayerOnTopOrder(o.Position, order);
            if (OldPlace || order != o.PlacedOrder) { o.Renderer.sortingOrder = order; o.PlacedOrder = order; }
            var stillAt = pos;
            if (o.SinkDepth > 0f) pos += CamRotation * new Vector3(0f, SinkCutTiles(o) - o.SinkDepth, 0f);
            PlaceAt(o, pos, t);
            bool isPlayer = o.Info != null && o.Info.IsPlayer, show = !isPlayer || (!arriving && (o.IsSelf || !hidePlayers));
            if (o.Shadow != null)
            {
                if (turned || at.x.CompareTo(o.ShadowAt.x) != 0 || at.y.CompareTo(o.ShadowAt.y) != 0)
                {
                    o.Shadow.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, Yaw));
                    o.ShadowAt = at;
                    o.Shadow.sortingOrder = ShadowOrder;
                }
                bool shadow = drawShadows && show;
                if (o.ShadowOn != (shadow ? 1 : 0)) { o.ShadowOn = (sbyte)(shadow ? 1 : 0); o.Shadow.enabled = shadow; }
            }
            if (isPlayer && o.BodyOn != (show ? 1 : 0)) { o.BodyOn = (sbyte)(show ? 1 : 0); o.Renderer.enabled = show; }
            if (Current != null) Current.UpdateGlow(o);
            if (arriving && o.Glow != null) o.Glow.enabled = false;
            if (still) { o.StillSeen = o.LookVersion; o.StillAt = stillAt; o.StillShadows = drawShadows; o.StillStep = priorityStep; o.StillCurrent = Current; }
            else o.StillSeen = -1;
            return false;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
