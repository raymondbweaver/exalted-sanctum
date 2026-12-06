using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static Rect VaultDropPanelRect { get { return new Rect(0f, Height - 100f, Width, 100f); } }
        private static Rect VaultDropBox { get { var p = VaultDropPanelRect; return new Rect(p.x + 16f, p.y + 13.75f - 2.25f, p.width - 32f, p.height - 27.5f); } }

        private static readonly Color DropMark = new Color32(0x60, 0x60, 0x60, 255);

        private bool VaultDropShown { get { return dragSlot >= 0 && IsCarried(dragSlot) && (VaultOpen || ForgeChestOpen); } }

        private bool VaultDropFull { get { return VaultOpen ? FreeVaultSlot() < 0 : FreeForgeChestSlot() < 0; } }

        private void DrawVaultDrop()
        {
            var p = VaultDropPanelRect;
            Fill(p, new Color32(0x36, 0x36, 0x36, 255));
            var box = VaultDropBox;
            HudArt.Sliced(box, "slot_off", new Color(44f / 65f, 44f / 65f, 44f / 65f, 1f));
            DrawTiledBorder(box, "slot_drop", 22f * 100f / 150f, 60f * 100f / 150f, new Color(91f / 236f, 91f / 236f, 91f / 236f, 1f));
            bool full = VaultDropFull;
            HudArt.Draw(new Rect(box.center.x - 10f, box.center.y - 13.75f - 12f, 20f, 24f), full ? "slot_drop_full" : "slot_drop_arrow", DropMark);
            HudArt.Text(new Rect(box.x, box.yMax - 16f - 8f, box.width, 16f), full ? "Vault is Full" : "Drop here to store Item", 16f, DropMark,
                TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
        }

        private bool DropOnVaultDrop(WorldObject me, Vector2 myPos, Vector2 mouse, int dragged)
        {
            if (!VaultDropShown || !VaultDropPanelRect.Contains(mouse)) return false;
            if (VaultOpen)
            {
                int to = FreeVaultSlot();
                if (to >= 0) SwapSlots(me, myPos, dragged, to);
                else AudioManager.Play("error");
            }
            else
            {
                int to = FreeForgeChestSlot();
                if (ForgeStorable(ItemAt(dragged)) && to >= 0) SwapForgeChest(myPos, to, dragged, true);
                else AudioManager.Play("error");
            }
            return true;
        }

        private static void DrawTiledBorder(Rect r, string sprite, float border, float size, Color tint)
        {
            var t = HudArt.Texture(sprite);
            if (t == null) return;
            float b = Mathf.Min(border, Mathf.Min(r.width, r.height) / 2f), ub = border / size, mid = size - 2f * border, umid = 1f - 2f * ub;
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, r.y, b, b), t, new Rect(0f, 1f - ub, ub, ub));
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.xMax - b, r.y, b, b), t, new Rect(1f - ub, 1f - ub, ub, ub));
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - b, b, b), t, new Rect(0f, 0f, ub, ub));
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.xMax - b, r.yMax - b, b, b), t, new Rect(1f - ub, 0f, ub, ub));
            for (float x = r.x + b; x < r.xMax - b - 0.01f; x += mid)
            {
                float w = Mathf.Min(mid, r.xMax - b - x), uw = umid * w / mid;
                GuiBatch.DrawTextureWithTexCoords(new Rect(x, r.y, w, b), t, new Rect(ub, 1f - ub, uw, ub));
                GuiBatch.DrawTextureWithTexCoords(new Rect(x, r.yMax - b, w, b), t, new Rect(ub, 0f, uw, ub));
            }
            for (float y = r.y + b; y < r.yMax - b - 0.01f; y += mid)
            {
                float h = Mathf.Min(mid, r.yMax - b - y), uh = umid * h / mid;
                GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, y, b, h), t, new Rect(0f, 1f - ub - uh, ub, uh));
                GuiBatch.DrawTextureWithTexCoords(new Rect(r.xMax - b, y, b, h), t, new Rect(1f - ub, 1f - ub - uh, ub, uh));
            }
            GUI.color = old;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
