using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private const int GroundOrder = -32000, FloorOrder = -30000, UnderOrder = -26100;
        internal const int ShadowOrder = -23190;

        public static int DepthOrder(Vector3 world) { return -(int)(Vector2.Dot(new Vector2(world.x, world.y), GroundUp) * 8f); }

        private void RefreshWalls()
        {
            wallsYaw = Yaw; wallsDirty = false;
            foreach (var k in rejoin)
            {
                WorldObject w;
                if (joinedWalls.TryGetValue(k, out w)) BuildJoinedWall(w);
            }
            rejoin.Clear();
            Shader.SetGlobalVector("_ModelView", new Vector4(GroundUp.x, GroundUp.y, 1f, 0f));
            foreach (var m in models)
            {
                if (m.Culled) continue;
                if (m.Info != null && m.Info.IsConnectedShape)
                {
                    int mx = Mathf.FloorToInt(m.Position.x), my = Mathf.FloorToInt(m.Position.y);
                    m.Model.BlackFacesToward((dx, dy) => !HasGround(mx + dx, my - dy));
                }
                m.Model.Refresh();
                m.ModelRenderer.sortingOrder = DepthOrder(ToWorld(m.Position)) + 1;
            }
            var fwd = -GroundUp;
            foreach (var w in walls)
            {
                if (w.Culled) continue;
                int order = DepthOrder(ToWorld(w.Position));
                int tx = Mathf.FloorToInt(w.Position.x), ty = Mathf.FloorToInt(w.Position.y);
                w.Faces[0].sortingOrder = order + 1;
                w.Faces[0].enabled = true; w.Faces[0].color = Color.white;
                for (int k = 0; k < 4; k++)
                {
                    var n = SideNormals[k];
                    int nx = tx + (int)n.x, ny = ty - (int)n.y;
                    bool visible = Vector2.Dot(n, fwd) > 0.001f && !wallTiles.Contains(Key(nx, ny));
                    w.Faces[k + 1].enabled = visible;
                    w.Faces[k + 1].color = HasGround(nx, ny) ? Color.white : Color.black;
                    w.Faces[k + 1].sortingOrder = order;
                }
            }
        }

        private bool HasGround(int x, int y) { int t; return groundAt.TryGetValue(Key(x, y), out t) && t != EmptyGround; }

        private void BuildJoinedWall(WorldObject o)
        {
            if (o.ModelRenderer == null) return;
            int x = Mathf.FloorToInt(o.Position.x), y = Mathf.FloorToInt(o.Position.y), turn;
            int shape = WallShapes.Pick(JoinsTo(o, x, y - 1), JoinsTo(o, x + 1, y), JoinsTo(o, x, y + 1), JoinsTo(o, x - 1, y), out turn);
            int code = shape * 4 + turn;
            if (code == o.ConnectShape) return;
            o.ConnectShape = code;
            if (o.Model != null) Object.Destroy(o.Model.Mesh);
            o.Model = o.Info.Class == "CaveWall" ? WallShapes.BuildCave(x, y, shape, turn) : WallShapes.BuildConnected(o.Info, shape, turn);
            o.ModelRenderer.GetComponent<MeshFilter>().sharedMesh = o.Model.Mesh;
            var side = sheets.Get(o.Info.TextureFor(o.Id));
            if (side == null) return;
            side.texture.wrapMode = o.Info.WallTextureRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var topRef = o.Info.ShapeTops[shape].IsValid ? o.Info.ShapeTops[shape] : o.Info.TopFor(o.Id);
            var top = sheets.Get(topRef.Sheet, topRef.Index) ?? side;
            o.ModelRenderer.sharedMaterials = new[] { ModelData.ModelMaterial(side.texture, null), ModelData.ModelMaterial(top.texture, null) };
        }

        private bool JoinsTo(WorldObject o, int x, int y)
        {
            if (joinedWalls.ContainsKey(Key(x, y))) return true;
            return o.Info.Class == "ConnectedWall" && o.Info.BaseHalf < 0.45f && wallTiles.Contains(Key(x, y));
        }

        private void RejoinBeside(int x, int y)
        {
            for (int i = 0; i < 4; i++)
            {
                long k = Key(x + (i == 1 ? 1 : i == 3 ? -1 : 0), y + (i == 0 ? -1 : i == 2 ? 1 : 0));
                if (joinedWalls.ContainsKey(k)) { rejoin.Add(k); wallsDirty = true; }
            }
        }

        private void JoinWall(int x, int y)
        {
            rejoin.Add(Key(x, y)); rejoin.Add(Key(x + 1, y)); rejoin.Add(Key(x - 1, y)); rejoin.Add(Key(x, y + 1)); rejoin.Add(Key(x, y - 1));
            wallsDirty = true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
