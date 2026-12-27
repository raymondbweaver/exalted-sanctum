using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;

namespace wServer.realm.worlds
{
    public abstract class DrillCavern : DungeonWorld
    {
        protected readonly List<Entity> crystals = new List<Entity>();
        protected Entity dwarf;
        private int spoken = -1, extraBroken;

        internal const double DrillReach = 16.0;

        protected int DrillClock(Entity drill, int drillMs, int ms)
        {
            return drill == null || drill.Owner != this || PlayerNear(drill, DrillReach) ? drillMs + ms : Math.Max(0, drillMs - ms);
        }

        protected abstract string[] Lines { get; }

        private bool PoweredUp { get { return Modifiers.Has("POWEREDUP"); } }

        internal int Broken
        {
            get
            {
                int n = 0;
                foreach (var c in crystals) if (c.Owner != this) n++;
                return n + extraBroken + (PoweredUp ? 20 : 0);
            }
        }

        internal void AddCharge(int crystalsBroken)
        {
            extraBroken += crystalsBroken;
            if (spoken < 0) Speak(0);
        }

        protected void Speak(int line)
        {
            if (PoweredUp)
            {
                if (line != 0) return;
                line = Lines.Length - 1;
            }
            if (line <= spoken) return;
            spoken = line;
            if (dwarf == null || dwarf.Owner != this) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (dwarf.ObjectDesc.DisplayId ?? dwarf.ObjectDesc.ObjectId),
                ObjectId = dwarf.Id, Stars = -1, BubbleTime = 10, Recipient = "", Text = Lines[line], CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
