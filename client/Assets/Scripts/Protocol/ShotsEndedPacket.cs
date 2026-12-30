using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public sealed class ShotsEndedPacket : ServerPacket
    {
        public List<KeyValuePair<int, byte>> Shots { get; } = new List<KeyValuePair<int, byte>>();
        public override PacketId Id { get { return PacketId.ShotsEnded; } }
        public override void Read(PacketReader r)
        {
            int count = r.ReadInt16();
            for (int i = 0; i < count; i++)
            {
                int owner = r.ReadInt32();
                Shots.Add(new KeyValuePair<int, byte>(owner, r.ReadByte()));
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
