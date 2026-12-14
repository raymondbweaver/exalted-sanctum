using db;
namespace wServer.networking.svrPackets
{
    public class QuestRedeemResponsePacket : ServerPacket
    {
        public bool Ok { get; set; }
        public string Message { get; set; }

        public override PacketID ID
        {
            get { return PacketID.QuestRedeemResponse; }
        }

        public override Packet CreateInstance()
        {
            return new QuestRedeemResponsePacket();
        }

        protected override void Read(NReader rdr)
        {
            Ok = rdr.ReadBoolean();
            Message = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Ok);
            wtr.WriteUTF(Message ?? "");
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
