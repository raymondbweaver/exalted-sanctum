using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{

    public sealed class KeyRefinePacket : ClientPacket
    {
        public int ObjectId, SlotId, ItemType;
        public byte Unknown, Action;
        public List<byte> Locked = new List<byte>();
        public override PacketId Id { get { return PacketId.KeyRefine; } }
        public override void Write(PacketWriter w)
        {
            w.Write(ObjectId); w.Write(SlotId); w.Write(ItemType); w.Write(Unknown); w.Write(Action);
            w.Write((byte)Locked.Count);
            foreach (var l in Locked) w.Write(l);
        }
    }

    public sealed class KeyRefineResultPacket : ServerPacket
    {
        public bool Success;
        public int ObjectId, SlotId, ItemType;
        public string Data = "";
        public override PacketId Id { get { return PacketId.KeyRefineResult; } }
        public override void Read(PacketReader r)
        {
            Success = r.ReadBool(); ObjectId = r.ReadInt32(); SlotId = r.ReadInt32(); ItemType = r.ReadInt32(); Data = r.ReadUTF();
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
