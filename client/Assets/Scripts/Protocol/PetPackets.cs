namespace ExaltedSanctum.Protocol
{

    public sealed class PetUpgradeRequestPacket : ClientPacket
    {
        public byte PetTransType, PaymentTransType = PetRules.PayFame;
        public int PidOne, PidTwo, ObjectId;
        public ObjectSlot[] Items = new ObjectSlot[0];
        public override PacketId Id { get { return PacketId.PetUpgradeRequest; } }
        public override void Write(PacketWriter w)
        {
            w.Write(PetTransType); w.Write(PidOne); w.Write(PidTwo); w.Write(ObjectId); w.Write(PaymentTransType);
            w.Write((short)Items.Length);
            foreach (var o in Items) o.Write(w);
        }
    }

    public sealed class ReskinPetPacket : ClientPacket
    {
        public int PetId, SkinType;
        public byte PaymentTransType = PetRules.PayFame;
        public override PacketId Id { get { return PacketId.ReskinPet; } }
        public override void Write(PacketWriter w) { w.Write(PetId); w.Write(SkinType); w.Write(PaymentTransType); }
    }

    public sealed class PetYardUpdatePacket : ServerPacket
    {
        public int Type;
        public int[] OwnedSkins = new int[0];
        public int Favorite;
        public override PacketId Id { get { return PacketId.PetYardUpdate; } }
        public override void Read(PacketReader r)
        {
            Type = r.ReadInt32();
            OwnedSkins = new int[r.ReadInt16()];
            for (int i = 0; i < OwnedSkins.Length; i++) OwnedSkins[i] = r.ReadInt32();
            Favorite = r.ReadInt32();
        }
    }

    public sealed class EvolvedPetPacket : ServerPacket
    {
        public int PetId, InitialSkin, FinalSkin;
        public override PacketId Id { get { return PacketId.EvolvedPet; } }
        public override void Read(PacketReader r) { PetId = r.ReadInt32(); InitialSkin = r.ReadInt32(); FinalSkin = r.ReadInt32(); }
    }

    public sealed class DeletePetPacket : ServerPacket
    {
        public int PetId;
        public override PacketId Id { get { return PacketId.DeletePet; } }
        public override void Read(PacketReader r) { PetId = r.ReadInt32(); }
    }

    public sealed class NewAbilityPacket : ServerPacket
    {
        public int Type;
        public override PacketId Id { get { return PacketId.NewAbility; } }
        public override void Read(PacketReader r) { Type = r.ReadInt32(); }
    }

    public sealed class PetUpgradeResultPacket : ServerPacket
    {
        public byte PetTransType;
        public bool Success;
        public int PetId;
        public string Message;
        public override PacketId Id { get { return PacketId.PetUpgradeResult; } }
        public override void Read(PacketReader r) { PetTransType = r.ReadByte(); Success = r.ReadByte() != 0; PetId = r.ReadInt32(); Message = r.ReadUTF(); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
