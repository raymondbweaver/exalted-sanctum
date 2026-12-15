using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal void PreviewIcon(Rect r, int itemType)
        {
            ObjectInfo info;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out info) || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            if (sp == null) return;
            if (!StyledItemPicture(r, info, sp)) { ItemOutline.Fit(r, sp.texture); GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit); }
        }
    }
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
