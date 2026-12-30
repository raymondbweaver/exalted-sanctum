using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Jobs;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        internal const float ShotZ = 0.5f;

        private static AnimDef LoopAnim(ObjectInfo art)
        {
            foreach (var a in art.Animations)
                if (a.Id == null && a.PeriodMs == 0 && a.Prob >= 1f && a.Frames.Count > 0) return a;
            return null;
        }

        private Sprite[] LoopFrames(ObjectInfo art)
        {
            var a = LoopAnim(art);
            if (a == null) return null;
            var all = new Sprite[a.Frames.Count];
            for (int i = 0; i < all.Length; i++)
            {
                var t = a.Frames[i].Textures.Count > 0 ? a.Frames[i].Textures[0] : art.Texture;
                all[i] = sheets.Get(t);
                if (all[i] == null) return null;
            }
            return all;
        }

        private static float[] FrameEnds(ObjectInfo art)
        {
            var a = LoopAnim(art);
            var ends = new float[a.Frames.Count];
            float t = 0f;
            for (int i = 0; i < ends.Length; i++) { t += Mathf.Max(1, a.Frames[i].TimeMs) / 1000f; ends[i] = t; }
            return ends;
        }

        private void Animate(Bullet b)
        {
            if (b.Frames == null || b.Renderer == null) return;
            float loop = b.FrameEnds[b.FrameEnds.Length - 1], t = (Time.time - b.StartTime) % loop;
            int k = 0;
            while (k < b.FrameEnds.Length - 1 && t >= b.FrameEnds[k]) k++;
            if (k == b.Frame) return;
            b.Frame = k;
            b.Art = b.Frames[k];
            ShowArt(b);
        }

        private void Place(Bullet b)
        {
            if (b.Go == null) return;
            Animate(b);
            if (OldFight) { PlaceAsBefore(b); return; }
            var ground = WorldView.ToWorld(b.Position);
            var w = ground + new Vector3(0f, 0f, -b.Z);
            if (b.Info.SeenOver != null)
            {
                bool seen = world.ShotSeen(b.Info, b.Position.x, b.Position.y);
                if (b.Renderer != null) b.Renderer.enabled = seen;
                if (!seen) ground = new Vector3(-1000f, 1000f, 0f);
            }
            int order = WorldView.DepthOrder(w) + 3;
            if (order != b.Order && b.Renderer != null) { b.Order = order; b.Renderer.sortingOrder = order; }
            var turn = ShotTurn(b);
            if (deferPlace && b.Slot >= 0)
            {
                shotPos[b.Slot] = w; shotRot[b.Slot] = turn; shotMoved[b.Slot] = 1;
                if (shadowMesh != null) shadowGround[b.Slot] = ground;
                return;
            }
            FinishPlacing();
            b.Go.transform.SetPositionAndRotation(w, turn);
            PlaceShadow(b, ground);
        }

        private void Hide(Bullet b)
        {
            if (b.Go != null) b.Go.SetActive(false);
            if (shadowMesh != null && b.Slot >= 0 && shadowWidth[b.Slot] > 0f)
            {
                FinishPlacing();
                shadowWidth[b.Slot] = 0f;
                Quad(b.Slot, Vector3.zero, 0f, 1f, 0f, shadowVerts);
            }
        }

        private void DressShadow(Bullet b, ObjectInfo art, int artHeight)
        {
            bool on = art != null && art.ShadowSize > 0f && WorldView.DrawShadows && !ShotShadowsOff && b.Slot >= 0;
            if (b.Slot < 0 || (!on && shadowMesh == null)) return;
            if (shadowMesh == null) MakeShadowMesh();
            FinishPlacing();
            float w = on ? 1.2f * (artHeight / 8f) * art.ShadowSize / 400f : 0f;
            shadowWidth[b.Slot] = w;
            if (!on) return;
            int light = art.ShadowColor;
            var c = light == 0 ? new Color32(0, 0, 0, 255) : new Color32((byte)(light >> 16), (byte)(light >> 8), (byte)light, 255);
            for (int k = 0; k < 4; k++) shadowColors[b.Slot * 4 + k] = c;
            shadowColorsChanged = true;
        }

        private void PlaceShadow(Bullet b, Vector3 ground)
        {
            if (shadowMesh == null || b.Slot < 0) return;
            shadowGround[b.Slot] = ground;
            float yaw = WorldView.Yaw * Mathf.Deg2Rad;
            Quad(b.Slot, ground, shadowWidth[b.Slot], Mathf.Cos(yaw), Mathf.Sin(yaw), shadowVerts);
        }

        private static void Quad(int i, Vector3 g, float w, float cos, float sin, NativeArray<Vector3> v)
        {
            float hx = w * 0.5f, hy = w * 0.25f;
            float ax = cos * hx, ay = sin * hx, bx = -sin * hy, by = cos * hy;
            v[i * 4] = new Vector3(g.x - ax - bx, g.y - ay - by, g.z);
            v[i * 4 + 1] = new Vector3(g.x + ax - bx, g.y + ay - by, g.z);
            v[i * 4 + 2] = new Vector3(g.x - ax + bx, g.y - ay + by, g.z);
            v[i * 4 + 3] = new Vector3(g.x + ax + bx, g.y + ay + by, g.z);
        }

        private TransformAccessArray shotTransforms;
        private NativeArray<Vector3> shotPos;
        private NativeArray<Quaternion> shotRot;
        private NativeArray<byte> shotMoved;
        private JobHandle placing;
        private bool placingScheduled, deferPlace;

        private struct PlaceShots : IJobParallelForTransform
        {
            [ReadOnly] public NativeArray<Vector3> Pos;
            [ReadOnly] public NativeArray<Quaternion> Rot;
            public NativeArray<byte> Moved;
            public void Execute(int i, TransformAccess t)
            {
                if (Moved[i] == 0) return;
                Moved[i] = 0;
                t.SetPositionAndRotation(Pos[i], Rot[i]);
            }
        }

        private NativeArray<Vector3> shadowGround;
        private NativeArray<float> shadowWidth;
        private NativeArray<Vector3> shadowVerts;
        private NativeArray<Color32> shadowColors;
        private Mesh shadowMesh;
        private int shadowMeshQuads, shadowUploaded = -1;
        private bool shadowColorsChanged;

        private struct PlaceShadows : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Vector3> Ground;
            [ReadOnly] public NativeArray<float> Width;
            public float Cos, Sin;
            [NativeDisableParallelForRestriction] public NativeArray<Vector3> Verts;
            public void Execute(int i) { Quad(i, Ground[i], Width[i], Cos, Sin, Verts); }
        }

        private void MakeShadowMesh()
        {
            shadowMesh = new Mesh { name = "shot shadows", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            shadowMesh.MarkDynamic();
            var g = new GameObject("shot shadows");
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = shadowMesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(defaultShotMaterial) { mainTexture = WorldView.ShadowSprite().texture };
            r.sortingOrder = WorldView.ShadowOrder;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void UploadShadows()
        {
            if (shadowMesh == null || shadowUploaded == Time.frameCount) return;
            shadowUploaded = Time.frameCount;
            int quads = shotPos.Length;
            if (quads != shadowMeshQuads)
            {
                shadowMeshQuads = quads;
                shadowMesh.Clear();
                shadowMesh.SetVertices(shadowVerts, 0, quads * 4);
                var uv = new Vector2[quads * 4];
                var index = new int[quads * 6];
                for (int i = 0; i < quads; i++)
                {
                    uv[i * 4] = new Vector2(0f, 0f); uv[i * 4 + 1] = new Vector2(1f, 0f); uv[i * 4 + 2] = new Vector2(0f, 1f); uv[i * 4 + 3] = new Vector2(1f, 1f);
                    index[i * 6] = i * 4; index[i * 6 + 1] = i * 4 + 2; index[i * 6 + 2] = i * 4 + 1;
                    index[i * 6 + 3] = i * 4 + 2; index[i * 6 + 4] = i * 4 + 3; index[i * 6 + 5] = i * 4 + 1;
                }
                shadowMesh.SetUVs(0, uv);
                shadowMesh.SetColors(shadowColors, 0, quads * 4);
                shadowMesh.SetIndices(index, MeshTopology.Triangles, 0, false);
                shadowMesh.bounds = new Bounds(Vector3.zero, new Vector3(100000f, 100000f, 1000f));
                shadowColorsChanged = false;
                return;
            }
            shadowMesh.SetVertices(shadowVerts, 0, quads * 4, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices);
            if (shadowColorsChanged) { shadowColorsChanged = false; shadowMesh.SetColors(shadowColors, 0, quads * 4); }
        }

        private int AddSlot(Transform t)
        {
            FinishPlacing();
            if (!shotTransforms.isCreated) shotTransforms = new TransformAccessArray(256);
            int slot = shotTransforms.length;
            shotTransforms.Add(t);
            if (slot >= shotPos.Length)
            {
                int size = Mathf.Max(256, shotPos.Length * 2);
                Grow(ref shotPos, size); Grow(ref shotRot, size); Grow(ref shotMoved, size);
                Grow(ref shadowGround, size); Grow(ref shadowWidth, size); Grow(ref shadowVerts, size * 4); Grow(ref shadowColors, size * 4);
            }
            return slot;
        }

        private static void Grow<T>(ref NativeArray<T> a, int size) where T : struct
        {
            var bigger = new NativeArray<T>(size, Allocator.Persistent, NativeArrayOptions.ClearMemory);
            if (a.IsCreated) { NativeArray<T>.Copy(a, bigger, a.Length); a.Dispose(); }
            a = bigger;
        }

        private void FinishPlacing()
        {
            if (!placingScheduled) return;
            placingScheduled = false;
            placing.Complete();
        }

        private void DisposeSlots()
        {
            FinishPlacing();
            if (shotTransforms.isCreated) shotTransforms.Dispose();
            if (shotPos.IsCreated) shotPos.Dispose();
            if (shotRot.IsCreated) shotRot.Dispose();
            if (shotMoved.IsCreated) shotMoved.Dispose();
            if (shadowGround.IsCreated) shadowGround.Dispose();
            if (shadowWidth.IsCreated) shadowWidth.Dispose();
            if (shadowVerts.IsCreated) shadowVerts.Dispose();
            if (shadowColors.IsCreated) shadowColors.Dispose();
        }

        private static Quaternion ShotTurn(Bullet b)
        {
            float t = Time.time - b.StartTime;
            float spin = b.Spin != 0f ? t * 1000f / b.Spin * Mathf.Rad2Deg : 0f;
            float angle = FacingAt(b, t);
            return WorldView.CamRotation * Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg - WorldView.Yaw - b.Correction - spin);
        }

        private void PlaceAsBefore(Bullet b)
        {
            if (b.Go == null) return;
            b.Go.transform.position = WorldView.ToWorld(b.Position) + new Vector3(0f, 0f, -b.Z);
            if (b.Renderer != null)
            {
                b.Renderer.sortingOrder = WorldView.DepthOrder(b.Go.transform.position) + 3;
            }
            float t = Time.time - b.StartTime;
            float spin = b.Spin != 0f ? t * 1000f / b.Spin * Mathf.Rad2Deg : 0f;
            float angle = FacingAt(b, t);
            b.Go.transform.rotation = WorldView.CamRotation * Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg - WorldView.Yaw - b.Correction - spin);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
