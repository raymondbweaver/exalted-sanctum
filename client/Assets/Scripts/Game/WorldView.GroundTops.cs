using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private const int TopTileOrder = 31000;
        private readonly Dictionary<long, SpriteRenderer> groundTops = new Dictionary<long, SpriteRenderer>();
        private Transform topsRoot;

        private void RefreshTop(int x, int y, GroundInfo g)
        {
            long k = Key(x, y);
            SpriteRenderer sr;
            groundTops.TryGetValue(k, out sr);
            Sprite sp = null;
            if (g != null && g.Top.IsValid)
            {
                var picture = g.TopTextures.Count > 1 ? g.TopTextures[TileHash(x, y) % g.TopTextures.Count] : g.Top;
                sp = sheets.Get(picture.Sheet, picture.Index);
            }
            if (sp == null)
            {
                if (sr != null) { Object.Destroy(sr.gameObject); groundTops.Remove(k); }
                return;
            }
            if (sr == null)
            {
                if (topsRoot == null) { topsRoot = new GameObject("Ground tops").transform; topsRoot.SetParent(root, false); }
                var go = new GameObject("top");
                go.transform.SetParent(topsRoot, false);
                go.transform.localPosition = ToWorld(new Vector2(x + 0.5f, y + 0.5f)) + new Vector3(0f, 0f, -WallHeight);
                sr = go.AddComponent<SpriteRenderer>();
                groundTops[k] = sr;
            }
            sr.sprite = sp;
            sr.sharedMaterial = ModelData.MaterialFor(sp.texture);
            sr.sortingOrder = TopTileOrder;
        }

        private void SightTop(long k, Color32 c)
        {
            SpriteRenderer sr;
            if (groundTops.TryGetValue(k, out sr)) sr.color = c;
        }

        private void ClearTops()
        {
            if (topsRoot != null) Object.Destroy(topsRoot.gameObject);
            topsRoot = null;
            groundTops.Clear();
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
