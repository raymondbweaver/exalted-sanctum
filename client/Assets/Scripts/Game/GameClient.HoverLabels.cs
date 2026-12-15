using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        public const string ShowLootBagItemsOption = "showLootBagItems";
        private const float PreviewIcon = 0.4f, PreviewPitch = 0.45f, PreviewLowRow = 1.1f, PreviewHighRow = 1.6f, PortalNameAbove = 1.25f;
        private const int PreviewPerRow = 4;

        private readonly List<int> previewItems = new List<int>(8);

        private static bool HoverLabelled(WorldObject o)
        {
            if (o.Info == null || o.Dead || o.Unseen) return false;
            if (o.Info.Class == "Container" && o.Info.Loot) return true;
            return o.Info.DungeonPortal && !o.Info.NexusPortal;
        }

        internal static string HoverPortalName(WorldObject o)
        {
            string name = !string.IsNullOrEmpty(o.Name) ? o.Name : !string.IsNullOrEmpty(o.Info.DisplayId) ? o.Info.DisplayId : o.Info.Id;
            if (o.Info.Locked && name.StartsWith("Locked ")) name = name.Substring(7);
            return name;
        }

        private void DrawHoverLabels()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            if (me == null || menu.Open) return;
            bool held = Options.Held(Act.ContextualInteraction), always = Options.Bool(ShowLootBagItemsOption, false);
            Vector2 mouse = Event.current.mousePosition;
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            WorldObject hovered = null;
            float best = float.MaxValue;
            foreach (var o in world.Objects)
            {
                if (!HoverLabelled(o)) continue;
                var feet = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position));
                if (feet.z < 0) continue;
                float w = 0.8f * tile * WorldView.SizePercent(o) / 100f, gx = feet.x, gy = UnityEngine.Screen.height - feet.y;
                var pic = new Rect(gx - w / 2f, gy - w, w, w);
                if (pic.Contains(mouse))
                {
                    float d = (mouse - pic.center).sqrMagnitude;
                    if (d < best) { best = d; hovered = o; }
                }
            }
            foreach (var o in world.Objects)
            {
                if (!HoverLabelled(o)) continue;
                bool bag = o.Info.Class == "Container";
                if (!(o == hovered || held || always)) continue;
                var feet = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position));
                if (feet.z < 0) continue;
                float gx = feet.x, gy = UnityEngine.Screen.height - feet.y;
                if (bag) { if (!DrawBagPreview(o, gx, gy, tile)) continue; }
                else
                {
                    string name = HoverPortalName(o);
                    float px = UiText.Px(UiText.NameTag, tile);
                    var size = UiText.Measure(name, UiText.NameTag, px);
                    UiText.Draw(new Rect(gx - size.x / 2f, gy - PortalNameAbove * tile - size.y / 2f, size.x + 4, size.y), name, UiText.NameTag, Color.white, px);
                }
            }
        }

        private bool DrawBagPreview(WorldObject o, float gx, float gy, float tile)
        {
            previewItems.Clear();
            for (int i = 0; i < 8; i++)
            {
                int item;
                if (o.Stats.TryGetValue((StatsType)((int)StatsType.Inventory0 + i), out item) && item > 0 && item != 0xffff) previewItems.Add(item);
            }
            if (previewItems.Count == 0) return false;
            float icon = PreviewIcon * tile;
            for (int i = 0; i < previewItems.Count; i++)
            {
                int row = i / PreviewPerRow, inRow = Mathf.Min(PreviewPerRow, previewItems.Count - row * PreviewPerRow), col = i % PreviewPerRow;
                float cx = gx + (col - (inRow - 1) / 2f) * PreviewPitch * tile;
                float cy = gy - (previewItems.Count > PreviewPerRow && row == 0 ? PreviewHighRow : PreviewLowRow) * tile;
                sidebar.PreviewIcon(new Rect(cx - icon / 2f, cy - icon / 2f, icon, icon), previewItems[i]);
            }
            return true;
        }
    }
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
