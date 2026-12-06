using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public const string ShopTitle = "Shop", ShopText = "Click to open!";
        private const string ShopIconSheet = "exaltLofiObj4";
        private const int ShopIconIndex = 0xd8;

        private void DrawShopIcon(Rect r)
        {
            var sp = sheets.Get(ShopIconSheet, ShopIconIndex);
            if (sp != null) GuiBatch.DrawTexture(new Rect(r.center.x - 16f, r.center.y - 16f, 32f, 32f), sp.texture, ScaleMode.ScaleToFit);
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
