using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private const int MiniBlock = 32, MiniBlocksAFrame = 8;
        private int miniBlocksX;
        private bool[] miniBlockDirty;
        private readonly List<int> miniDirtyBlocks = new List<int>();
        private Texture2D miniStaging;
        private readonly Color32[] miniStagingPixels = new Color32[MiniBlock * MiniBlock];

        internal const int MiniNearSize = 64;
        internal Texture2D MiniNear;
        internal Rect MiniNearRect;
        private bool miniNearStale;
        private static bool BlocksCopy { get { return (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic) != 0 && !MiniNoCopy; } }
        internal static bool MiniNoCopy;

        private void UpdateMiniNear(Vector2 at)
        {
            if (!hasMini || MiniTex == null || BlocksCopy) return;
            if (MiniNear == null)
            {
                MiniNear = new Texture2D(MiniNearSize, MiniNearSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                Debug.Log("minimap: no block copies on this GPU (" + SystemInfo.copyTextureSupport + "), the squares round the player have a picture of their own");
                miniNearStale = true;
            }
            int w = Mathf.Min(MiniNearSize, MapW), h = Mathf.Min(MiniNearSize, MapH);
            var c = MiniNearRect.center;
            bool moved = Mathf.Abs(at.x - c.x) > 8f || Mathf.Abs(at.y - c.y) > 8f;
            if (!miniNearStale && !moved) return;
            if (moved || MiniNearRect.width.CompareTo(w) != 0 || MiniNearRect.height.CompareTo(h) != 0 || MiniNearRect.xMax > MapW || MiniNearRect.yMax > MapH)
            {
                var next = new Rect(Mathf.Clamp(Mathf.FloorToInt(at.x) - w / 2, 0, MapW - w), Mathf.Clamp(Mathf.FloorToInt(at.y) - h / 2, 0, MapH - h), w, h);
                if (next == MiniNearRect && !miniNearStale) return;
                MiniNearRect = next;
            }
            miniNearStale = false;
            var to = MiniNear.GetPixelData<Color32>(0);
            int x0 = (int)MiniNearRect.xMin, row0 = MapH - (int)MiniNearRect.yMax;
            for (int r = 0; r < h; r++) Unity.Collections.NativeArray<Color32>.Copy(mini, (row0 + r) * MapW + x0, to, r * MiniNearSize, w);
            MiniNear.Apply(false);
        }

        private void MiniChanged(int i)
        {
            miniDirty = true;
            miniNearStale = true;
            int b = (i / MapW) / MiniBlock * miniBlocksX + (i % MapW) / MiniBlock;
            if (miniBlockDirty[b]) return;
            miniBlockDirty[b] = true;
            miniDirtyBlocks.Add(b);
        }

        private void SetMini(int x, int y, Color32 c)
        {
            if (!hasMini || x < 0 || y < 0 || x >= MapW || y >= MapH) return;
            c.a = 255;
            int i = (MapH - 1 - y) * MapW + x;
            byte s = miniState[i];
            miniState[i] = (byte)((s & MiniSeenBit) | MiniSentBit | (c.r & 3) | (c.g & 3) << 2 | (c.b & 3) << 4);
            mini[i] = (s & MiniSeenBit) != 0 ? c : Undiscovered(c);
            MiniChanged(i);
        }

        private static Color32 Undiscovered(Color32 c)
        {
            return new Color32((byte)(c.r / 4), (byte)(c.g / 4), (byte)(c.b / 4), 255);
        }

        private void MarkMiniSeen(int x, int y)
        {
            if (!hasMini || x < 0 || y < 0 || x >= MapW || y >= MapH) return;
            int i = (MapH - 1 - y) * MapW + x;
            byte s = miniState[i];
            if ((s & MiniSeenBit) != 0) return;
            miniState[i] = (byte)(s | MiniSeenBit);
            if ((s & MiniSentBit) == 0) return;
            var q = mini[i];
            mini[i] = new Color32((byte)(q.r * 4 | s & 3), (byte)(q.g * 4 | s >> 2 & 3), (byte)(q.b * 4 | s >> 4 & 3), 255);
            MiniChanged(i);
        }

        private static Color Average(Sprite sp, Color none)
        {
            if (sp == null) return Color.gray;
            float r = 0, g = 0, b = 0, n = 0;
            foreach (var p in sp.texture.GetPixels()) if (p.a > 0.5f) { r += p.r; g += p.g; b += p.b; n++; }
            return n > 0 ? new Color(r / n, g / n, b / n, 1f) : none;
        }

        private static Color Average(Sprite sp) { return Average(sp, Color.gray); }

        private Color32 GroundColor(int type)
        {
            Color32 c;
            if (groundColors.TryGetValue(type, out c)) return c;
            GroundInfo g;
            if (data.Grounds.TryGetValue(type, out g) && g.HasMapColor) c = g.MapColor;
            else c = g != null && g.Texture.IsValid ? (Color32)Average(sheets.Get(g.Texture.Sheet, g.Texture.Index), Color.black) : new Color32(60, 60, 60, 255);
            groundColors[type] = c;
            return c;
        }

        public Color MapColor(ObjectInfo info)
        {
            Color c;
            if (objectColors.TryGetValue(info.Type, out c)) return c;
            if (info.HasMapColor) c = info.MapColor;
            else c = info.Texture.IsValid ? Average(sheets.Get(info.Texture.Sheet, info.Texture.Index)) : Color.gray;
            objectColors[info.Type] = c;
            return c;
        }

        private void UpdateMiniTexture()
        {
            if (!miniDirty || MiniTex == null) return;
            bool blocks = BlocksCopy;
            if ((!blocks || MiniHalfSecond) && Time.time - miniApplied < 0.5f) return;
            miniApplied = Time.time;
            int n = blocks && !MiniHalfSecond ? Mathf.Min(MiniBlocksAFrame, miniDirtyBlocks.Count) : miniDirtyBlocks.Count;
            if (!blocks)
            {
                MiniTex.Apply();
            }
            else
            {
                if (miniStaging == null) miniStaging = new Texture2D(MiniBlock, MiniBlock, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int k = 0; k < n; k++)
                {
                    int b = miniDirtyBlocks[k];
                    int x0 = b % miniBlocksX * MiniBlock, row0 = b / miniBlocksX * MiniBlock;
                    int w = Mathf.Min(MiniBlock, MapW - x0), h = Mathf.Min(MiniBlock, MapH - row0);
                    for (int r = 0; r < h; r++) Unity.Collections.NativeArray<Color32>.Copy(mini, (row0 + r) * MapW + x0, miniStagingPixels, r * MiniBlock, w);
                    miniStaging.SetPixels32(miniStagingPixels);
                    miniStaging.Apply(false);
                    Graphics.CopyTexture(miniStaging, 0, 0, 0, 0, w, h, MiniTex, 0, 0, x0, row0);
                }
            }
            for (int k = 0; k < n; k++) miniBlockDirty[miniDirtyBlocks[k]] = false;
            miniDirtyBlocks.RemoveRange(0, n);
            miniDirty = miniDirtyBlocks.Count > 0;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
