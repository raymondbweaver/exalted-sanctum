using System.Collections.Generic;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    public sealed class HiddenAreas
    {
        private readonly byte[] count;
        private readonly int width, height;

        internal HiddenAreas(int width, int height)
        {
            this.width = width;
            this.height = height;
            count = new byte[width * height];
        }

        public bool At(int x, int y) { return x >= 0 && y >= 0 && x < width && y < height && count[y * width + x] != 0; }
        public bool At(float x, float y) { return x >= 0 && y >= 0 && At((int)x, (int)y); }
        public bool At(Position p) { return At(p.X, p.Y); }

        internal List<IntPoint> Set(PluginHiddenArea area, bool hide)
        {
            var changed = new List<IntPoint>();
            foreach (int i in area.On(width))
            {
                if (hide) { if (count[i]++ != 0) continue; }
                else if (--count[i] != 0) continue;
                changed.Add(new IntPoint(i % width, i / width));
            }
            return changed;
        }
    }

    partial class PluginWorld
    {
        private HiddenAreas hiddenSquares;
        private readonly HashSet<string> hiddenNow = new HashSet<string>();

        private void HideAtStart()
        {
            if (def.Hidden.Count == 0) return;
            hiddenSquares = new HiddenAreas(Map.Width, Map.Height);
            foreach (var a in def.Hidden)
                if (a.Value.StartsHidden && hiddenNow.Add(a.Key)) hiddenSquares.Set(a.Value, true);
            Hidden = hiddenNow.Count > 0 ? hiddenSquares : null;
            KeepLooks();
        }

        private void SetHidden(string name, bool hide)
        {
            if (hide ? !hiddenNow.Add(name) : !hiddenNow.Remove(name)) return;
            var changed = hiddenSquares.Set(def.Hidden[name], hide);
            Hidden = hiddenNow.Count > 0 ? hiddenSquares : null;
            if (changed.Count == 0) return;
            foreach (var p in Players.Values)
            {
                if (p.Owner != this) continue;
                p.HiddenChanged(changed, hide);
                if (hide) LeaveHidden(p);
            }
            PluginEffects.HiddenChanged();
            KeepLooks();
        }

        private void LeaveHidden(Player p) { if (Hidden != null && Hidden.At(p.X, p.Y)) MoveOff(p); }
    }
}

namespace wServer.realm
{
    public abstract partial class World
    {
        internal plugins.HiddenAreas Hidden { get; private protected set; }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
