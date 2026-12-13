using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class ModelData
    {
        private static readonly Dictionary<string, ModelData> cache = new Dictionary<string, ModelData>();
        private static readonly Dictionary<Texture, Material> materials = new Dictionary<Texture, Material>();
        private static readonly Dictionary<string, Dictionary<Texture, Material>> modelMaterials = new Dictionary<string, Dictionary<Texture, Material>>();
        private static readonly HashSet<string> alphaModels = new HashSet<string> { "Candy Col Broken", "Candy Col Whole", "Column One and a Half",
            "Gate", "Gate End 1", "Gate End 2", "Gate Entry", "Gate Entry 2", "Light Shaft Quad", "Web" };
        private static readonly HashSet<string> advanceModels = new HashSet<string> { "GasEmitter", "Jacko", "Large Monument 1", "Large Monument 2",
            "Large Monument 3", "Monument 1", "Monument 2", "Monument 3", "Obelisk", "Pet Upgrader Obj", "Shatters Throne" };

        public Mesh Mesh;
        private readonly List<int[]> faceTriangles = new List<int[]>();
        private readonly List<Vector3> faceNormals = new List<Vector3>();
        private readonly List<bool> faceTwoSided = new List<bool>();
        private readonly List<int> faceSubmesh = new List<int>();
        private bool[] faceBlack;
        private readonly List<int> faceFirstVertex = new List<int>(), faceVertexCount = new List<int>();
        private List<Color> vertexColors;
        public bool OwnMesh;
        private float shownYaw = float.NaN;

        public static ModelData Get(string name, float rotation = 0f)
        {
            if (string.IsNullOrEmpty(name)) return null;
            ModelData m;
            string key = rotation == 0f ? name : name + "@" + rotation.ToString(CultureInfo.InvariantCulture);
            if (cache.TryGetValue(key, out m)) return m;
            var path = "Models/" + name + ".obj";
            m = AssetFiles.Exists(path) ? Parse(AssetFiles.ReadLines(path), rotation) : null;
            cache[key] = m;
            return m;
        }

        public static Material MaterialFor(Texture texture)
        {
            Material mat;
            if (materials.TryGetValue(texture, out mat)) return mat;
            mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = texture;
            materials[texture] = mat;
            return mat;
        }

        public static Material ModelMaterial(Texture texture, string model)
        {
            if (model == "Ico") return MaterialFor(texture);
            string shader = model != null && alphaModels.Contains(model) ? "ExaltedSanctum/Model Alpha Light"
                : model != null && advanceModels.Contains(model) ? "ExaltedSanctum/Model Advance Light" : "ExaltedSanctum/Model Light";
            Dictionary<Texture, Material> byTexture;
            if (!modelMaterials.TryGetValue(shader, out byTexture)) modelMaterials[shader] = byTexture = new Dictionary<Texture, Material>();
            Material mat;
            if (byTexture.TryGetValue(texture, out mat)) return mat;
            mat = new Material(Shader.Find(shader)) { mainTexture = texture };
            if (shader == "ExaltedSanctum/Model Alpha Light") mat.color = new Color(0.972f, 0.972f, 0.972f, 1f);
            byTexture[texture] = mat;
            return mat;
        }

        private static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        private static ModelData Parse(string[] lines, float rotation)
        {
            var turn = Quaternion.Euler(0f, 0f, -rotation);
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<string[]>();
            foreach (var raw in lines)
            {
                var t = raw.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (t.Length == 0) continue;
                if (t[0] == "v" && t.Length >= 4) pos.Add(turn * new Vector3(F(t[1]), -F(t[2]), -F(t[3])));
                else if (t[0] == "vt" && t.Length >= 3) uv.Add(new Vector2(F(t[1]), 1f - F(t[2])));
                else if (t[0] == "f" && t.Length >= 4) faces.Add(t);
            }
            if (pos.Count == 0 || faces.Count == 0) return null;

            var centre = Vector3.zero;
            foreach (var p in pos) centre += p;
            centre /= pos.Count;

            var m = new ModelData();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var wound = new List<Vector3>();
            int agree = 0, disagree = 0;
            foreach (var f in faces)
            {
                int start = verts.Count;
                for (int i = 1; i < f.Length; i++)
                {
                    var parts = f[i].Split('/');
                    int vi = int.Parse(parts[0]) - 1;
                    int ti = parts.Length > 1 && parts[1].Length > 0 ? int.Parse(parts[1]) - 1 : -1;
                    verts.Add(pos[vi]);
                    uvs.Add(ti >= 0 && ti < uv.Count ? uv[ti] : Vector2.zero);
                }
                int n = verts.Count - start;
                WrapFace(uvs, start, n);
                var tris = new List<int>();
                for (int i = 1; i + 1 < n; i++) { tris.Add(start); tris.Add(start + i); tris.Add(start + i + 1); }
                var normal = Vector3.Cross(verts[start + 1] - verts[start], verts[start + 2] - verts[start]).normalized;
                var mid = Vector3.zero;
                for (int i = 0; i < n; i++) mid += verts[start + i];
                mid /= n;
                wound.Add(normal);
                float side = Vector3.Dot(normal, mid - centre);
                bool thin = Mathf.Abs(side) < 0.02f;
                if (!thin) { if (side > 0) agree++; else disagree++; }
                if (side < 0) normal = -normal;
                for (int i = 0; i < n; i++) colors.Add(Color.white);
                m.faceTriangles.Add(tris.ToArray());
                m.faceNormals.Add(normal);
                m.faceTwoSided.Add(thin);
            }
            if (agree + disagree > 0)
                for (int i = 0; i < m.faceTwoSided.Count; i++)
                    if (m.faceTwoSided[i]) { m.faceNormals[i] = agree >= disagree ? wound[i] : -wound[i]; m.faceTwoSided[i] = false; }
            m.Mesh = new Mesh();
            m.Mesh.SetVertices(verts);
            m.Mesh.SetUVs(0, uvs);
            m.Mesh.SetColors(colors);
            return m;
        }

        private static void WrapFace(List<Vector2> uvs, int start, int n)
        {
            float minU = float.MaxValue, minV = float.MaxValue, maxU = float.MinValue, maxV = float.MinValue;
            for (int i = start; i < start + n; i++)
            {
                minU = Mathf.Min(minU, uvs[i].x); maxU = Mathf.Max(maxU, uvs[i].x);
                minV = Mathf.Min(minV, uvs[i].y); maxV = Mathf.Max(maxV, uvs[i].y);
            }
            const float slack = 0.001f;
            float du = minU >= -slack && maxU <= 1f + slack || maxU - minU > 1f + slack ? 0f : -Mathf.Floor(minU + slack);
            float dv = minV >= -slack && maxV <= 1f + slack || maxV - minV > 1f + slack ? 0f : -Mathf.Floor(minV + slack);
            if (du == 0f && dv == 0f) return;
            for (int i = start; i < start + n; i++) uvs[i] = new Vector2(uvs[i].x + du, uvs[i].y + dv);
        }

        public sealed class Face { public Vector3[] Corners; public Vector2[] Uv; public int Submesh; }

        public static ModelData FromFaces(List<Face> faces, int submeshes)
        {
            var m = new ModelData { OwnMesh = true };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var centre = Vector3.zero;
            int count = 0;
            foreach (var f in faces) foreach (var c in f.Corners) { centre += c; count++; }
            centre /= Mathf.Max(1, count);
            foreach (var f in faces)
            {
                int start = verts.Count, n = f.Corners.Length;
                verts.AddRange(f.Corners); uvs.AddRange(f.Uv);
                var normal = Vector3.Cross(f.Corners[1] - f.Corners[0], f.Corners[n - 1] - f.Corners[0]).normalized;
                var mid = Vector3.zero;
                foreach (var c in f.Corners) mid += c;
                mid /= n;
                if (Vector3.Dot(normal, mid - centre) < 0f) normal = -normal;
                var shade = Color.white;
                for (int i = 0; i < n; i++) colors.Add(shade);
                var tris = new List<int>();
                if (n <= 4) for (int i = 1; i + 1 < n; i++) { tris.Add(start); tris.Add(start + i); tris.Add(start + i + 1); }
                else
                {
                    int hub = verts.Count;
                    var uvMid = Vector2.zero;
                    foreach (var u in f.Uv) uvMid += u;
                    verts.Add(new Vector3(0f, 0f, mid.z)); uvs.Add(uvMid / n); colors.Add(shade);
                    for (int i = 0; i < n; i++) { tris.Add(hub); tris.Add(start + i); tris.Add(start + (i + 1) % n); }
                }
                m.faceTriangles.Add(tris.ToArray());
                m.faceNormals.Add(normal);
                m.faceTwoSided.Add(false);
                m.faceSubmesh.Add(f.Submesh);
                m.faceFirstVertex.Add(start); m.faceVertexCount.Add(verts.Count - start);
            }
            m.vertexColors = colors;
            m.Mesh = new Mesh();
            m.Mesh.subMeshCount = submeshes;
            m.Mesh.SetVertices(verts);
            m.Mesh.SetUVs(0, uvs);
            m.Mesh.SetColors(colors);
            return m;
        }

        public void BlackFacesToward(System.Func<int, int, bool> noGround)
        {
            if (vertexColors == null) return;
            if (faceBlack == null) faceBlack = new bool[faceNormals.Count];
            bool changed = false;
            for (int i = 0; i < faceNormals.Count; i++)
            {
                var n = faceNormals[i];
                int dx = n.x > 0.4f ? 1 : n.x < -0.4f ? -1 : 0, dy = n.y > 0.4f ? 1 : n.y < -0.4f ? -1 : 0;
                bool black = (dx != 0 || dy != 0) && noGround(dx, dy);
                if (black == faceBlack[i]) continue;
                faceBlack[i] = black; changed = true;
                for (int v = faceFirstVertex[i], end = v + faceVertexCount[i]; v < end; v++) vertexColors[v] = black ? Color.black : Color.white;
            }
            if (changed) Mesh.SetColors(vertexColors);
        }

        public void Refresh()
        {
            if (shownYaw.CompareTo(WorldView.Yaw) == 0) return;
            shownYaw = WorldView.Yaw;
            var up = WorldView.GroundUp;
            var view = new Vector3(up.x, up.y, 1f);
            for (int sub = 0; sub < Mesh.subMeshCount; sub++)
            {
                var tris = new List<int>();
                for (int i = 0; i < faceTriangles.Count; i++)
                    if ((i < faceSubmesh.Count ? faceSubmesh[i] : 0) == sub
                        && (faceTwoSided[i] || Vector3.Dot(faceNormals[i], view) < 0f)) tris.AddRange(faceTriangles[i]);
                Mesh.SetTriangles(tris, sub);
            }
            Mesh.RecalculateBounds();
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
