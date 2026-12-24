using System.Collections.Generic;
using wServer.networking.svrPackets;

namespace wServer.realm.worlds
{
    public abstract class DrillCavern : DungeonWorld
    {
        protected readonly List<Entity> crystals = new List<Entity>();
        protected Entity dwarf;
        private int spoken = -1, extraBroken;

        protected abstract string[] Lines { get; }

        internal int Broken
        {
            get
            {
                int n = 0;
                foreach (var c in crystals) if (c.Owner != this) n++;
                return n + extraBroken;
            }
        }

        internal void AddCharge(int crystalsBroken)
        {
            extraBroken += crystalsBroken;
            if (spoken < 0) Speak(0);
        }

        protected void Speak(int line)
        {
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
