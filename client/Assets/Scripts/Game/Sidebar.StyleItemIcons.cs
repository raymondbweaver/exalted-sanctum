using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private Dictionary<string, ArcaneStyles.Style> stylesByName;

        private ArcaneStyles.Style ItemStyle(ObjectInfo info)
        {
            if (info == null || data.ArcaneStyles == null) return null;
            var st = data.ArcaneStyles.Find(info.Type);
            if (st == null && info.Id != null && info.Id.EndsWith(" Style Stone"))
            {
                if (stylesByName == null)
                {
                    stylesByName = new Dictionary<string, ArcaneStyles.Style>();
                    foreach (var s in data.ArcaneStyles.All) stylesByName[s.Name] = s;
                }
                stylesByName.TryGetValue(info.Id.Substring(0, info.Id.Length - " Stone".Length), out st);
            }
            return st != null && st.Drawable ? st : null;
        }

        private bool StyledItemPicture(Rect r, ObjectInfo info, Sprite sp)
        {
            var st = ItemStyle(info);
            if (st == null || sp == null) return false;
            StylePicture(r, sp, st, GUI.color, false, null, false);
            return true;
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
