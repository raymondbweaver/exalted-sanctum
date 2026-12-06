using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class WallShapes
    {
        public const int Dot = 0, ShortLine = 1, L = 2, Line = 3, T = 4, Cross = 5;

        public static int Pick(bool north, bool east, bool south, bool west, out int rotation)
        {
            rotation = 0;
            if (north && east && south && west) return Cross;
            if (west && east && north) return T;
            if (north && south && east) { rotation = 1; return T; }
            if (west && east && south) { rotation = 2; return T; }
            if (north && south && west) { rotation = 3; return T; }
            if (north && south) return Line;
            if (west && east) { rotation = 1; return Line; }
            if (north && east) return L;
            if (east && south) { rotation = 1; return L; }
            if (south && west) { rotation = 2; return L; }
            if (west && north) { rotation = 3; return L; }
            if (north) return ShortLine;
            if (east) { rotation = 1; return ShortLine; }
            if (south) { rotation = 2; return ShortLine; }
            if (west) { rotation = 3; return ShortLine; }
            return Dot;
        }

        private sealed class Builder
        {
            public readonly List<ModelData.Face> Faces = new List<ModelData.Face>();
            public int Rotation;

            public Vector3 Place(Vector3 p)
            {
                float x = p.x, y = p.y;
                for (int i = 0; i < Rotation; i++) { float t = x; x = -y; y = t; }
                return new Vector3(x, -y, -p.z);
            }

            public void Add(int submesh, Vector2[] uv, params Vector3[] corners)
            {
                var placed = new Vector3[corners.Length];
                for (int i = 0; i < corners.Length; i++) placed[i] = Place(corners[i]);
                Faces.Add(new ModelData.Face { Corners = placed, Uv = uv, Submesh = submesh });
            }

            public void Top(Vector3[] corners, Vector2 uv0, Vector2 uv1, Vector2 uvLast)
            {
                Vector2 a = corners[1] - corners[0], b = corners[corners.Length - 1] - corners[0];
                float det = a.x * b.y - a.y * b.x;
                var uv = new Vector2[corners.Length];
                for (int i = 0; i < corners.Length; i++)
                {
                    Vector2 d = corners[i] - corners[0];
                    float s = (d.x * b.y - d.y * b.x) / det, t = (a.x * d.y - a.y * d.x) / det;
                    uv[i] = uv0 + (uv1 - uv0) * s + (uvLast - uv0) * t;
                }
                Add(1, uv, corners);
            }
        }

        private static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        private sealed class Connected
        {
            public readonly Builder B = new Builder();
            public float Foot, Head;

            public void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool leanA, bool leanB)
            {
                float lean = Foot - Head;
                float u = leanA ? -lean / ((1f - lean) - (leanB ? lean : 0f)) : 0f;
                B.Add(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(u, 1) }, a, b, c, d);
            }

            public void Corner(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool first)
            {
                var uv = first
                    ? new[] { new Vector2(Head - 0.5f, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(Foot - 0.5f, 1) }
                    : new[] { new Vector2(1, 0), new Vector2(1.5f - Head, 0), new Vector2(1.5f - Foot, 1), new Vector2(1, 1) };
                B.Add(0, uv, a, b, c, d);
            }
        }

        public static ModelData BuildConnected(ObjectInfo info, int shape, int rotation)
        {
            float f = info.BaseHalf, r = info.TopHalf, h = info.WallTall;
            var w = new Connected { Foot = f, Head = r };
            w.B.Rotation = rotation;
            var b = w.B;
            Vector2 topA = new Vector2(0.25f, 0.25f), topB = new Vector2(0.75f, 0.25f), topC = new Vector2(0.25f, 0.75f);
            switch (shape)
            {
                case Dot:
                {
                    Vector3 p1 = V(-f, -f, 0), p2 = V(f, -f, 0), p3 = V(f, f, 0), p4 = V(-f, f, 0), t1 = V(-r, -r, h), t2 = V(r, -r, h), t3 = V(r, r, h), t4 = V(-r, r, h);
                    w.Side(t2, t1, p1, p2, true, true); w.Side(t3, t2, p2, p3, true, true); w.Side(t1, t4, p4, p1, true, true); w.Side(t4, t3, p3, p4, true, true);
                    b.Top(new[] { t1, t2, t3, t4 }, topA, topB, topC);
                    break;
                }
                case ShortLine:
                {
                    Vector3 p1 = V(-f, -0.5f, 0), p2 = V(f, -0.5f, 0), p3 = V(f, f, 0), p4 = V(-f, f, 0), t1 = V(-r, -0.5f, h), t2 = V(r, -0.5f, h), t3 = V(r, r, h), t4 = V(-r, r, h);
                    w.Side(t3, t2, p2, p3, true, false); w.Side(t1, t4, p4, p1, false, true); w.Side(t4, t3, p3, p4, true, true);
                    b.Top(new[] { t1, t2, t3, t4 }, new Vector2(0.25f, 0), new Vector2(0.75f, 0), topC);
                    break;
                }
                case L:
                {
                    Vector3 p1 = V(-f, -0.5f, 0), p2 = V(f, -0.5f, 0), p3 = V(f, -f, 0), p4 = V(0.5f, -f, 0), p5 = V(0.5f, f, 0), p6 = V(-f, f, 0);
                    Vector3 t1 = V(-r, -0.5f, h), t2 = V(r, -0.5f, h), t3 = V(r, -r, h), t4 = V(0.5f, -r, h), t5 = V(0.5f, r, h), t6 = V(-r, r, h);
                    w.Corner(t3, t2, p2, p3, true); w.Corner(t4, t3, p3, p4, false);
                    w.Side(t6, t5, p5, p6, true, false); w.Side(t1, t6, p6, p1, false, true);
                    b.Top(new[] { t1, t2, t3, t4, t5, t6 }, new Vector2(0.25f, 0), new Vector2(0.75f, 0), topC);
                    break;
                }
                case Line:
                {
                    Vector3 p1 = V(-f, -0.5f, 0), p2 = V(f, -0.5f, 0), p3 = V(f, 0.5f, 0), p4 = V(-f, 0.5f, 0), t1 = V(-r, -0.5f, h), t2 = V(r, -0.5f, h), t3 = V(r, 0.5f, h), t4 = V(-r, 0.5f, h);
                    w.Side(t3, t2, p2, p3, false, false); w.Side(t1, t4, p4, p1, false, false);
                    b.Top(new[] { t1, t2, t3, t4 }, new Vector2(0.25f, 0), new Vector2(0.75f, 0), new Vector2(0.25f, 1));
                    break;
                }
                case T:
                {
                    Vector3 p1 = V(-f, -0.5f, 0), p2 = V(f, -0.5f, 0), p3 = V(f, -f, 0), p4 = V(0.5f, -f, 0), p5 = V(0.5f, f, 0), p6 = V(-0.5f, f, 0), p7 = V(-0.5f, -f, 0), p8 = V(-f, -f, 0);
                    Vector3 t1 = V(-r, -0.5f, h), t2 = V(r, -0.5f, h), t3 = V(r, -r, h), t4 = V(0.5f, -r, h), t5 = V(0.5f, r, h), t6 = V(-0.5f, r, h), t7 = V(-0.5f, -r, h), t8 = V(-r, -r, h);
                    w.Corner(t3, t2, p2, p3, true); w.Corner(t4, t3, p3, p4, false);
                    w.Side(t6, t5, p5, p6, false, false);
                    w.Corner(t8, t7, p7, p8, true); w.Corner(t1, t8, p8, p1, false);
                    b.Top(new[] { t1, t2, t3, t4, t5, t6, t7, t8 }, new Vector2(0.25f, 0), new Vector2(0.75f, 0), new Vector2(0.25f, 0.25f));
                    break;
                }
                default:
                {
                    Vector3 p1 = V(-f, -0.5f, 0), p2 = V(f, -0.5f, 0), p3 = V(f, -f, 0), p4 = V(0.5f, -f, 0), p5 = V(0.5f, f, 0), p6 = V(f, f, 0);
                    Vector3 p7 = V(f, 0.5f, 0), p8 = V(-f, 0.5f, 0), p9 = V(-f, f, 0), p10 = V(-0.5f, f, 0), p11 = V(-0.5f, -f, 0), p12 = V(-f, -f, 0);
                    Vector3 t1 = V(-r, -0.5f, h), t2 = V(r, -0.5f, h), t3 = V(r, -r, h), t4 = V(0.5f, -r, h), t5 = V(0.5f, r, h), t6 = V(r, r, h);
                    Vector3 t7 = V(r, 0.5f, h), t8 = V(-r, 0.5f, h), t9 = V(-r, r, h), t10 = V(-0.5f, r, h), t11 = V(-0.5f, -r, h), t12 = V(-r, -r, h);
                    w.Corner(t3, t2, p2, p3, true); w.Corner(t4, t3, p3, p4, false);
                    w.Corner(t6, t5, p5, p6, true); w.Corner(t7, t6, p6, p7, false);
                    w.Corner(t9, t8, p8, p9, true); w.Corner(t10, t9, p9, p10, false);
                    w.Corner(t12, t11, p11, p12, true); w.Corner(t1, t12, p12, p1, false);
                    b.Top(new[] { t1, t2, t3, t4, t5, t6, t7, t8, t9, t10, t11, t12 }, new Vector2(0.25f, 0), new Vector2(0.75f, 0), new Vector2(0.25f, 0.25f));
                    break;
                }
            }
            return ModelData.FromFaces(b.Faces, 2);
        }

        private sealed class Cave
        {
            public readonly Builder B = new Builder();
            public int X, Y, Rotation;
            public System.Random Rng;

            public float Rand() { return (float)Rng.NextDouble(); }

            public Vector3 Edge(int side, int which)
            {
                int x = X, y = Y;
                int turned = (side + Rotation) % 4;
                if (turned == 1) x++;
                else if (turned == 2) y++;
                int spread = which == 0 || which == 3 ? 15 + Hash(x * 1259 ^ y * 2957) : 3 + Hash(x * 2179 ^ y * 1237);
                float along = (which == 0 || which == 1 ? -spread : spread) / 100f, z = which == 0 || which == 3 ? 0f : 1f;
                switch (side)
                {
                    case 0: return new Vector3(along, -0.5f, z);
                    case 1: return new Vector3(0.5f, along, z);
                    case 2: return new Vector3(along, 0.5f, z);
                    default: return new Vector3(-0.5f, along, z);
                }
            }

            private static int Hash(int v) { return ((v % 35) + 35) % 35; }

            public void Face(params Vector3[] corners)
            {
                Vector2[] uv;
                switch (corners.Length)
                {
                    case 3: uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) }; break;
                    case 4: uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; break;
                    case 5: uv = new[] { new Vector2(0.2f, 0), new Vector2(0.8f, 0), new Vector2(1, 0.2f), new Vector2(1, 0.8f), new Vector2(0, 0.8f) }; break;
                    case 6: uv = new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(1, 0.2f), new Vector2(1, 0.8f), new Vector2(0, 0.8f), new Vector2(0, 0.2f) }; break;
                    default: uv = new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(1, 0.2f), new Vector2(1, 0.8f), new Vector2(0.8f, 1), new Vector2(0.2f, 1), new Vector2(0, 0.8f), new Vector2(0, 0.2f) }; break;
                }
                bool top = true;
                foreach (var p in corners) if (Mathf.Abs(p.z) < 0.001f) { top = false; break; }
                B.Add(top ? 1 : 0, uv, corners);
            }
        }

        public static ModelData BuildCave(int tileX, int tileY, int shape, int rotation)
        {
            var c = new Cave { X = tileX, Y = tileY, Rotation = rotation, Rng = new System.Random(tileX * 73856093 ^ tileY * 19349663) };
            c.B.Rotation = rotation;
            switch (shape)
            {
                case Dot:
                {
                    Vector3 p1 = V(-0.25f - c.Rand() * 0.25f, -0.25f - c.Rand() * 0.25f, 0), p2 = V(0.25f + c.Rand() * 0.25f, -0.25f - c.Rand() * 0.25f, 0);
                    Vector3 p3 = V(0.25f + c.Rand() * 0.25f, 0.25f + c.Rand() * 0.25f, 0), p4 = V(-0.25f - c.Rand() * 0.25f, 0.25f + c.Rand() * 0.25f, 0);
                    Vector3 top = V(-0.25f + c.Rand() * 0.5f, -0.25f + c.Rand() * 0.5f, 1);
                    c.Face(top, p1, p2); c.Face(top, p2, p3); c.Face(top, p3, p4); c.Face(top, p4, p1);
                    break;
                }
                case ShortLine:
                {
                    Vector3 p1 = c.Edge(0, 0), p2 = c.Edge(0, 3), p3 = V(0.25f + c.Rand() * 0.25f, 0.25f + c.Rand() * 0.25f, 0), p4 = V(-0.25f - c.Rand() * 0.25f, 0.25f + c.Rand() * 0.25f, 0);
                    Vector3 p5 = c.Edge(0, 1), p6 = c.Edge(0, 2), p7 = V(c.Rand() * 0.25f, c.Rand() * 0.25f, 0.5f), p8 = V(-c.Rand() * 0.25f, c.Rand() * 0.25f, 0.5f);
                    c.Face(p5, p8, p4, p1); c.Face(p8, p7, p3, p4); c.Face(p7, p6, p2, p3); c.Face(p5, p6, p7, p8);
                    break;
                }
                case L:
                {
                    Vector3 p1 = c.Edge(0, 0), p2 = c.Edge(0, 3), p3 = c.Edge(1, 0), p4 = c.Edge(1, 3), p5 = V(-c.Rand() * 0.25f, c.Rand() * 0.25f, 0);
                    Vector3 p6 = c.Edge(0, 1), p7 = c.Edge(0, 2), p8 = c.Edge(1, 1), p9 = c.Edge(1, 2), p10 = V(c.Rand() * 0.25f, -c.Rand() * 0.25f, 1);
                    c.Face(p6, p10, p5, p1); c.Face(p10, p9, p4, p5); c.Face(p8, p7, p2, p3); c.Face(p6, p7, p8, p9, p10);
                    break;
                }
                case Line:
                {
                    Vector3 p1 = c.Edge(0, 0), p2 = c.Edge(0, 3), p3 = c.Edge(2, 3), p4 = c.Edge(2, 0), p5 = c.Edge(0, 1), p6 = c.Edge(0, 2), p7 = c.Edge(2, 2), p8 = c.Edge(2, 1);
                    c.Face(p5, p8, p4, p1); c.Face(p7, p6, p2, p3); c.Face(p5, p6, p7, p8);
                    break;
                }
                case T:
                {
                    Vector3 p1 = c.Edge(0, 0), p2 = c.Edge(0, 3), p3 = c.Edge(1, 0), p4 = c.Edge(1, 3), p5 = c.Edge(3, 3), p6 = c.Edge(3, 0);
                    Vector3 p7 = c.Edge(0, 1), p8 = c.Edge(0, 2), p9 = c.Edge(1, 1), p10 = c.Edge(1, 2), p11 = c.Edge(3, 2), p12 = c.Edge(3, 1);
                    c.Face(p9, p8, p2, p3); c.Face(p11, p10, p4, p5); c.Face(p7, p12, p6, p1); c.Face(p7, p8, p9, p10, p11, p12);
                    break;
                }
                default:
                {
                    Vector3 p1 = c.Edge(0, 0), p2 = c.Edge(0, 3), p3 = c.Edge(1, 0), p4 = c.Edge(1, 3), p5 = c.Edge(2, 3), p6 = c.Edge(2, 0), p7 = c.Edge(3, 3), p8 = c.Edge(3, 0);
                    Vector3 p9 = c.Edge(0, 1), p10 = c.Edge(0, 2), p11 = c.Edge(1, 1), p12 = c.Edge(1, 2), p13 = c.Edge(2, 2), p14 = c.Edge(2, 1), p15 = c.Edge(3, 2), p16 = c.Edge(3, 1);
                    c.Face(p11, p10, p2, p3); c.Face(p13, p12, p4, p5); c.Face(p15, p14, p6, p7); c.Face(p9, p16, p8, p1);
                    c.Face(p9, p10, p11, p12, p13, p14, p15, p16);
                    break;
                }
            }
            return ModelData.FromFaces(c.B.Faces, 2);
        }

        public static ModelData BuildStalagmite(int seed)
        {
            var rng = new System.Random(seed);
            const float b = Mathf.PI / 6f, s = Mathf.PI / 3f;
            float a1 = b + s * (float)rng.NextDouble(), a2 = 2f * s + b + s * (float)rng.NextDouble(), a3 = 4f * s + b + s * (float)rng.NextDouble();
            Vector3 p1 = V(Mathf.Cos(a1) * 0.3f, Mathf.Sin(a1) * 0.3f, 0), p2 = V(Mathf.Cos(a2) * 0.3f, Mathf.Sin(a2) * 0.3f, 0), p3 = V(Mathf.Cos(a3) * 0.3f, Mathf.Sin(a3) * 0.3f, 0);
            Vector3 tip = V(0, 0, 0.6f + 0.6f * (float)rng.NextDouble());
            var builder = new Builder();
            Vector2 uvA = new Vector2(0, 0), uvB = new Vector2(0.5f, 0), uvC = new Vector2(1, 0), uvTip = new Vector2(0.5f, 1);
            builder.Add(0, new[] { uvA, uvB, uvTip }, p1, p2, tip);
            builder.Add(0, new[] { uvB, uvC, uvTip }, p2, p3, tip);
            builder.Add(0, new[] { uvC, uvA, uvTip }, p3, p1, tip);
            return ModelData.FromFaces(builder.Faces, 1);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
