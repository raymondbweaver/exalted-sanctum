using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        internal const string StatusSheet = "exaltLofiInterface2";
        internal const string StatusSheet2 = "exaltLofiInterfaceBig";
        internal static string StatusSheetOf(int n) { return (n >= 40 && n <= 47) || (n >= 51 && n <= 58) ? StatusSheet2 : StatusSheet; }
        private static readonly int[] BoostCells = { 32, 33, 34, 35, 36, 38, 39, 37 };
        internal static readonly int[][] StatusIcons = BuildStatusIcons();
        private static int[][] BuildStatusIcons()
        {
            var t = new int[64][];
            t[2] = new[] { 32 };
            t[3] = new[] { 34, 35, 36, 37 };
            t[4] = new[] { 1 };
            t[5] = new[] { 39 };
            t[6] = new[] { 44 };
            t[7] = new[] { 45 };
            t[8] = new[] { 41 };
            t[9] = new[] { 42 };
            t[10] = new[] { 43 };
            t[11] = new[] { 2 };
            t[14] = new[] { 53, 54 };
            t[15] = new[] { 0 };
            t[16] = new[] { 46 };
            t[18] = new[] { 47 };
            t[19] = new[] { 49 };
            t[20] = new[] { 50 };
            t[25] = new[] { 17 };
            t[26] = new[] { 16 };
            t[27] = new[] { 55 };
            t[28] = new[] { 42 };
            t[30] = new[] { 56 };
            t[31] = new[] { 57 };
            t[38] = new[] { 58 };
            t[48] = new[] { 33 };
            t[49] = new[] { 59 };
            for (int i = 0; i < 8; i++) t[40 + i] = new[] { BoostCells[i] };
            t[50] = new[] { 60 };
            for (int i = 0; i < 8; i++) t[51 + i] = new[] { BoostCells[i] + 16 };
            t[59] = new[] { 62 };
            t[61] = new[] { 256 };
            t[62] = new[] { 257 };
            return t;
        }

        private static string HexSprite(int stacks)
        {
            return stacks >= 100 ? "Hex_100" : stacks >= 75 ? "Hex_75" : stacks >= 50 ? "Hex_50" : stacks >= 25 ? "Hex_25" : "Hex_0";
        }

        private const float HexIconTiles = 32f / 33f;

        private void DrawHexIcons(Camera cam)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            float size = HexIconTiles * WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            foreach (var e in world.Objects)
            {
                int stacks;
                if (e.Info == null || !e.Info.IsEnemy || e.Unseen || !e.Stats.TryGetValue(StatsType.HexStacks, out stacks) || stacks <= 0) continue;
                var tex = ExaltUi.Tex(HexSprite(stacks));
                if (tex == null) continue;
                var sc = DrunkBlur.Project(cam, WorldView.ToWorld(e.Position) + WorldView.Up * 0.4f);
                if (sc.z < 0) continue;
                GUI.color = Color.white;
                GuiBatch.DrawTexture(new Rect(sc.x - size / 2f, UnityEngine.Screen.height - sc.y - size / 2f, size, size), tex, ScaleMode.StretchToFill);
            }
            GUI.color = old;
        }

        private static readonly Vector2[] OutlineSteps = { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) };

        private readonly List<Sprite> statusCells = new List<Sprite>();

        private void DrawStatusIcons(Camera cam)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            Vector2 me = host.MyPosition;
            var q0 = DrunkBlur.Project(cam, WorldView.ToWorld(me)); var q1 = DrunkBlur.Project(cam, WorldView.ToWorld(me + Vector2.right));
            float k0 = Mathf.Max(8f, Vector2.Distance(new Vector2(q0.x, q0.y), new Vector2(q1.x, q1.y))) / 50f;
            float g = Mathf.Max(14f, 16f * k0);
            if (Options.Bool(OptionRows.SmallIconsOption, false)) g *= 0.5f;
            bool allyIcons = Options.Bool(OptionRows.BuffIconsOption, true);
            int frame = (int)(Time.time * 2f);
            var cells = statusCells;
            foreach (var e in world.Objects)
            {
                if (e.Info == null || e.Dead || e.Unseen || !(e.Info.IsEnemy || e.Info.IsPlayer)) continue;
                if (!allyIcons && e.Info.IsPlayer && e != host.Me) continue;
                int fx, fx2;
                e.Stats.TryGetValue(StatsType.Effects, out fx); e.Stats.TryGetValue(StatsType.Effects2, out fx2);
                if (fx == 0 && fx2 == 0) continue;
                cells.Clear();
                for (int bit = 1; bit < StatusIcons.Length; bit++)
                {
                    if (((bit < 32 ? fx >> (bit - 1) : fx2 >> (bit - 32)) & 1) == 0 || StatusIcons[bit] == null) continue;
                    var list = StatusIcons[bit];
                    var sp = sheets.Get(StatusSheetOf(bit), list[frame % list.Length]);
                    if (sp != null) cells.Add(sp);
                }
                if (cells.Count == 0) continue;
                var sc = DrunkBlur.Project(cam, WorldView.ToWorld(e.Position) + WorldView.Up * (WorldView.SpriteHeight(e)));
                if (sc.z < 0) continue;
                float x0 = sc.x - g * cells.Count / 2f, y = UnityEngine.Screen.height - sc.y - g * 1.4f;
                for (int i = 0; i < cells.Count; i++)
                {
                    var r = new Rect(x0 + i * g, y, g, g);
                    GUI.color = Color.black;
                    foreach (var d in OutlineSteps)
                        GuiBatch.DrawTexture(new Rect(r.x + d.x, r.y + d.y, g, g), cells[i].texture);
                    GUI.color = Color.white; GuiBatch.DrawTexture(r, cells[i].texture);
                }
            }
            GUI.color = old;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
