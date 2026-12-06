namespace wServer.networking.svrPackets
{
    public abstract class ServerPacket : Packet
    {
        public override void Crypt(Client client, byte[] dat, int offset, int len)
        {
            client.SendKey.Crypt(dat, offset, len);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
