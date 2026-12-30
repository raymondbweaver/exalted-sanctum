using db;
namespace wServer.networking.cliPackets
{
    public class HelloPacket : ClientPacket
    {
        public string Copyright { get; set; }
        public string _5c2_ { get; set; }
        public string BuildVersion { get; set; }
        public int GameId { get; set; }
        public string GUID { get; set; }
        public string Password { get; set; }
        public string Secret { get; set; }
        public int KeyTime { get; set; }
        public byte[] Key { get; set; }
        public string MapInfo { get; set; }
        public string __Rw { get; set; }
        public string __06U { get; set; }
        public string __LK { get; set; }
        public string PlayPlatform { get; set; }
        public string ReleaseVersion { get; set; }
        public string ContentRevision { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Hello; }
        }

        public override Packet CreateInstance()
        {
            return new HelloPacket();
        }

        protected override void Read(NReader rdr)
        {
            Copyright = rdr.ReadUTF();
            _5c2_ = rdr.ReadUTF();
            BuildVersion = rdr.ReadUTF();
            GameId = rdr.ReadInt32();
            GUID = rdr.ReadUTF();
            Password = rdr.ReadUTF();
            Secret = rdr.ReadUTF();
            KeyTime = rdr.ReadInt32();
            Key = rdr.ReadBytes(rdr.ReadInt16());
            MapInfo = rdr.Read32UTF();
            __Rw = rdr.ReadUTF();
            __06U = rdr.ReadUTF();
            __LK = rdr.ReadUTF();
            PlayPlatform = rdr.ReadUTF();
            ReleaseVersion = rdr.BaseStream.Length - rdr.BaseStream.Position >= 2 ? rdr.ReadUTF() : "";
            ContentRevision = rdr.BaseStream.Length - rdr.BaseStream.Position >= 2 ? rdr.ReadUTF() : "";
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Copyright);
            wtr.WriteUTF(_5c2_);
            wtr.WriteUTF(BuildVersion);
            wtr.Write(GameId);
            wtr.WriteUTF(GUID ?? "");
            wtr.WriteUTF(Password ?? "");
            wtr.WriteUTF(Secret ?? "");
            wtr.Write(KeyTime);
            wtr.Write((short) Key.Length);
            wtr.Write(Key);
            wtr.Write32UTF(MapInfo);
            wtr.WriteUTF(__Rw);
            wtr.WriteUTF(__06U);
            wtr.WriteUTF(__LK);
            wtr.WriteUTF(PlayPlatform);
            wtr.WriteUTF(ReleaseVersion ?? "");
            wtr.WriteUTF(ContentRevision ?? "");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
