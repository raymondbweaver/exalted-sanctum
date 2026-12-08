using UnityEngine;
using UnityEngine.Rendering;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private static CommandBuffer sidebarMask;
        private static Mesh sidebarMaskMesh;
        private static Camera sidebarMaskCam;
        private static int sidebarMaskKeep, sidebarMaskWidth;
        private static bool sidebarMaskLooked;

        public static void CutAtSidebar(Camera cam, bool cut)
        {
            if (cam == null) return;
            int w = UnityEngine.Screen.width;
            int keep = Mathf.Clamp(Mathf.CeilToInt(w - Sidebar.PixelWidth), 1, w);
            if (keep >= w || !SidebarMaskReady()) cut = false;
            if (!cut)
            {
                if (sidebarMaskCam != null) { sidebarMaskCam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque, sidebarMask); sidebarMaskCam.ResetCullingMatrix(); sidebarMaskCam = null; }
                return;
            }
            if (keep != sidebarMaskKeep || w != sidebarMaskWidth)
            {
                float x0 = 2f * keep / w - 1f;
                sidebarMaskMesh.vertices = new[] { new Vector3(x0, -1f, 0f), new Vector3(x0, 1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(1f, -1f, 0f) };
                sidebarMaskMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
                sidebarMaskKeep = keep; sidebarMaskWidth = w;
            }
            if (sidebarMaskCam != cam)
            {
                if (sidebarMaskCam != null) { sidebarMaskCam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque, sidebarMask); sidebarMaskCam.ResetCullingMatrix(); }
                cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, sidebarMask);
                sidebarMaskCam = cam;
            }
            float s = (float)w / keep;
            var narrow = Matrix4x4.identity;
            narrow.m00 = s; narrow.m03 = s - 1f;
            cam.cullingMatrix = narrow * cam.projectionMatrix * cam.worldToCameraMatrix;
        }

        private static bool SidebarMaskReady()
        {
            if (sidebarMask != null) return true;
            if (sidebarMaskLooked) return false;
            sidebarMaskLooked = true;
            var shader = Shader.Find("Hidden/ExaltedSanctum/Sidebar Mask");
            if (shader == null || !shader.isSupported) { Debug.LogWarning("WorldView: no sidebar mask shader, the world is drawn under the sidebar"); return false; }
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            sidebarMaskMesh = new Mesh { name = "Sidebar mask", hideFlags = HideFlags.HideAndDontSave };
            sidebarMaskMesh.vertices = new Vector3[4];
            sidebarMaskMesh.SetIndices(new[] { 0, 1, 2, 0, 2, 3 }, MeshTopology.Triangles, 0);
            sidebarMaskMesh.MarkDynamic();
            sidebarMask = new CommandBuffer { name = "Sidebar mask (#2170)" };
            sidebarMask.DrawMesh(sidebarMaskMesh, Matrix4x4.identity, material, 0, 0);
            return true;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
