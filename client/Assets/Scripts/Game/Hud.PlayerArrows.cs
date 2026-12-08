using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public const int StrangerArrowsMax = 6;
        public const float StrangerArrowW = 23f, StrangerArrowH = 14f, StrangerArrowMargin = 8f;
        private static readonly Color StrangerArrowColour = new Color32(0x8A, 0x83, 0x04, 255);
        private readonly List<WorldObject> strangers = new List<WorldObject>();
        public readonly List<Vector2> StrangerArrowsShown = new List<Vector2>();
        private Vector2 strangerFrom;
        private System.Comparison<WorldObject> byNearness;
        private int Nearer(WorldObject a, WorldObject b) { return (a.Position - strangerFrom).sqrMagnitude.CompareTo((b.Position - strangerFrom).sqrMagnitude); }

        public void DrawStrangerArrows(Camera cam, List<WorldObject> players, WorldObject me)
        {
            if (Event.current.type == EventType.Repaint) StrangerArrowsShown.Clear();
            if (cam == null || me == null) return;
            int party = Stat(me, StatsType.Party);
            strangers.Clear();
            foreach (var o in players)
                if (o != me && o.Info != null && !o.Dead && (party <= 0 || Stat(o, StatsType.Party) != party)) strangers.Add(o);
            if (strangers.Count == 0) return;
            if (strangers.Count > StrangerArrowsMax) { strangerFrom = me.Position; strangers.Sort(byNearness ?? (byNearness = Nearer)); }
            var sp = ExaltedSanctum.UI.UiAtlas.Get("quests_arrow");
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect;
            var uv = new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height);
            float k = Sidebar.Scale;
            float gameW = UnityEngine.Screen.width - Sidebar.PixelWidth, H = UnityEngine.Screen.height;
            var centre = new Vector2(gameW / 2f, H / 2f);
            float margin = StrangerArrowMargin * k;
            int drawn = 0;
            var oldColor = GUI.color; var matrix = GUI.matrix;
            foreach (var o in strangers)
            {
                if (drawn >= StrangerArrowsMax) break;
                var p = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position) + WorldView.Up * (WorldView.SpriteHeight(o) * 0.5f));
                var target = new Vector2(p.x, H - p.y);
                if (target.x >= 0f && target.x <= gameW && target.y >= 0f && target.y <= H) continue;
                var dir = target - centre; if (dir.sqrMagnitude < 1f) continue; dir.Normalize();
                float reach = Mathf.Min((gameW / 2f - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.x)), (H / 2f - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                var at = centre + dir * reach;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f, at);
                GUI.color = oldColor * StrangerArrowColour;
                GuiBatch.DrawTextureWithTexCoords(new Rect(at.x - StrangerArrowW * k / 2f, at.y - StrangerArrowH * k / 2f, StrangerArrowW * k, StrangerArrowH * k), t, uv);
                GUI.matrix = matrix;
                if (Event.current.type == EventType.Repaint) StrangerArrowsShown.Add(at);
                drawn++;
            }
            GUI.color = oldColor;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
