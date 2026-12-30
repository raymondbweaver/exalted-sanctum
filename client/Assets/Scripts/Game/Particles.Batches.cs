using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Particles
    {

        private sealed class Batch
        {
            public GameObject Go; public Mesh Mesh; public MeshRenderer R;
            public Vert[] Data = new Vert[100];
            public int N, NI;
            public int Room = -1, RoomI;
            public int Order = int.MinValue;
            public int Idle;
            public bool Used;
        }

        private readonly Dictionary<int, Batch> batches = new Dictionary<int, Batch>();
        private readonly List<Batch> allBatches = new List<Batch>();
        private readonly List<Batch> usedBatches = new List<Batch>();
        private readonly Stack<Batch> freeBatches = new Stack<Batch>();
        private Batch lastBatch;
        private const int IdleFrames = 120;
        private static readonly bool OldFrameUpload = CombatSystem.OldFight;
        private Material squareMat;
        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 100000f);

        private Batch BatchFor(int order)
        {
            if (lastBatch != null && lastBatch.Order == order) return lastBatch;
            Batch b;
            if (!batches.TryGetValue(order, out b))
            {
                b = freeBatches.Count > 0 ? freeBatches.Pop() : null;
                if (b == null)
                {
                    if (squareMat == null) squareMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
                    b = new Batch { Go = new GameObject("particle") };
                    b.Go.transform.SetParent(root, false);
                    b.Mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    b.Mesh.MarkDynamic();
                    b.Go.AddComponent<MeshFilter>().sharedMesh = b.Mesh;
                    b.R = b.Go.AddComponent<MeshRenderer>();
                    b.R.sharedMaterial = squareMat;
                    b.R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.R.receiveShadows = false;
                    allBatches.Add(b);
                }
                b.Order = order;
                b.R.sortingOrder = order;
                batches[order] = b;
            }
            if (!b.Used) { b.Used = true; usedBatches.Add(b); }
            lastBatch = b;
            return b;
        }

        private static void Quad(Batch b, Vector3 c, Vector3 r, Vector3 u, float x0, float y0, float x1, float y1, Color32 col)
        {
            if (b.N + 4 > b.Data.Length) System.Array.Resize(ref b.Data, b.Data.Length * 2);
            int n = b.N;
            var d = b.Data;
            d[n].P = c + r * x0 + u * y0; d[n + 1].P = c + r * x0 + u * y1; d[n + 2].P = c + r * x1 + u * y1; d[n + 3].P = c + r * x1 + u * y0;
            d[n].C = d[n + 1].C = d[n + 2].C = d[n + 3].C = col;
            b.N = n + 4; b.NI += 6;
        }

        private void Square(Vector3 w, Vector3 r, Vector3 u, float size, Color c, int order)
        {
            var b = BatchFor(order);
            float h = size / 2000f, o = h + Border;
            var edge = new Color32(0, 0, 0, (byte)(0xCC * c.a));
            Color32 mid = c;
            if (b.N + 20 > b.Data.Length) System.Array.Resize(ref b.Data, b.Data.Length * 2);
            Vector3 a0 = w + r * -o, a1 = w + r * -h, a2 = w + r * h, a3 = w + r * o;
            Vector3 u0 = u * -o, u1 = u * -h, u2 = u * h, u3 = u * o;
            var v = b.Data;
            int n = b.N;
            v[n].P = a0 + u2; v[n + 1].P = a0 + u3; v[n + 2].P = a3 + u3; v[n + 3].P = a3 + u2;
            v[n + 4].P = a0 + u0; v[n + 5].P = a0 + u1; v[n + 6].P = a3 + u1; v[n + 7].P = a3 + u0;
            v[n + 8].P = a0 + u1; v[n + 9].P = a0 + u2; v[n + 10].P = a1 + u2; v[n + 11].P = a1 + u1;
            v[n + 12].P = a2 + u1; v[n + 13].P = a2 + u2; v[n + 14].P = a3 + u2; v[n + 15].P = a3 + u1;
            v[n + 16].P = a1 + u1; v[n + 17].P = a1 + u2; v[n + 18].P = a2 + u2; v[n + 19].P = a2 + u1;
            for (int k = 0; k < 16; k++) v[n + k].C = edge;
            v[n + 16].C = v[n + 17].C = v[n + 18].C = v[n + 19].C = mid;
            b.N = n + 20; b.NI += 30;
        }

        private struct Vert { public Vector3 P; public Color32 C; }
        private static readonly UnityEngine.Rendering.VertexAttributeDescriptor[] VertLayout =
        {
            new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position, UnityEngine.Rendering.VertexAttributeFormat.Float32, 3),
            new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Color, UnityEngine.Rendering.VertexAttributeFormat.UNorm8, 4),
        };
        private const UnityEngine.Rendering.MeshUpdateFlags Quiet = UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices
            | UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontNotifyMeshUsers
            | UnityEngine.Rendering.MeshUpdateFlags.DontResetBoneBounds;

        private static void Upload(Batch b)
        {
            var m = b.Mesh;
            if (b.N > b.Room)
            {
                b.Room = Mathf.Max(b.N, b.Data.Length);
                m.SetVertexBufferParams(b.Room, VertLayout);
            }
            if (b.NI > b.RoomI)
            {
                b.RoomI = Mathf.Max(b.NI, b.Data.Length / 4 * 6);
                m.SetIndexBufferParams(b.RoomI, UnityEngine.Rendering.IndexFormat.UInt32);
                m.subMeshCount = 1;
                m.SetIndexBufferData(QuadIndices(b.RoomI), 0, 0, b.RoomI, Quiet);
            }
            m.SetVertexBufferData(b.Data, 0, 0, b.N, 0, Quiet);
            m.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, b.NI) { vertexCount = b.N }, Quiet);
            m.bounds = Everywhere;
        }

        private static int[] quadIndices = new int[0];
        private static int[] QuadIndices(int count)
        {
            if (quadIndices.Length >= count) return quadIndices;
            var a = new int[Mathf.Max(count, quadIndices.Length * 2 + 6) / 6 * 6 + 6];
            for (int t = 0, q = 0; t + 5 < a.Length; t += 6, q += 4) { a[t] = q; a[t + 1] = q + 1; a[t + 2] = q + 2; a[t + 3] = q; a[t + 4] = q + 2; a[t + 5] = q + 3; }
            return quadIndices = a;
        }

        private void DrawSquares()
        {
            foreach (var b in usedBatches)
            {
                if (OldFrameUpload)
                {
                    b.Mesh.Clear(); b.Room = -1; b.RoomI = 0;
                    var vs = new Vector3[b.N]; var cs = new Color32[b.N];
                    for (int i = 0; i < b.N; i++) { vs[i] = b.Data[i].P; cs[i] = b.Data[i].C; }
                    b.Mesh.SetVertices(vs, 0, b.N); b.Mesh.SetColors(cs, 0, b.N); b.Mesh.SetTriangles(QuadIndices(b.NI), 0, b.NI, 0, false);
                    b.Mesh.bounds = Everywhere;
                }
                else Upload(b);
                if (!b.R.enabled) b.R.enabled = true;
                b.N = b.NI = 0;
            }
            foreach (var b in allBatches)
            {
                if (b.Used) { b.Used = false; b.Idle = 0; continue; }
                if (b.R.enabled) { b.R.enabled = false; if (OldFrameUpload) b.Mesh.Clear(); }
                if (b.Order != int.MinValue && ++b.Idle > IdleFrames) { batches.Remove(b.Order); b.Order = int.MinValue; freeBatches.Push(b); }
            }
            usedBatches.Clear();
            lastBatch = null;
        }

        private static Color Rgb(int c) { return new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f); }
        private static float Spread(float v) { return v * (2f * Random.value - 1f); }

        private void GiveRenderer(P p)
        {
            if (p.Go == null)
            {
                p.Go = new GameObject("particle");
                p.T = p.Go.transform; p.T.SetParent(root, false);
                p.Sr = p.Go.AddComponent<SpriteRenderer>();
            }
            if (!p.Go.activeSelf) p.Go.SetActive(true);
            p.Square = false;
            p.Sr.drawMode = SpriteDrawMode.Simple; p.Sr.color = p.Color;
            p.Sr.enabled = false;
            p.T.localScale = Vector3.one;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
