using db;
namespace wServer.networking.svrPackets
{
    public class TypedNotificationPacket : ServerPacket
    {
        public byte Type { get; set; }
        public byte Flag { get; set; }
        public string Text { get; set; }
        public string Extra { get; set; }
        public int A { get; set; }
        public int B { get; set; }

        public override PacketID ID
        {
            get { return PacketID.TypedNotification; }
        }

        public override Packet CreateInstance()
        {
            return new TypedNotificationPacket();
        }

        protected override void Read(NReader rdr)
        {
            Type = rdr.ReadByte();
            Flag = rdr.ReadByte();
            Text = rdr.ReadUTF();
            Extra = rdr.ReadUTF();
            A = rdr.ReadInt32();
            B = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Type);
            wtr.Write(Flag);
            wtr.WriteUTF(Text ?? "");
            wtr.WriteUTF(Extra ?? "");
            wtr.Write(A);
            wtr.Write(B);
        }
    }

    public static class NoticeType
    {
        public const byte Player = 0, System = 1, Error = 2, Sticky = 3, Global = 4, RealmQueue = 5, Object = 6, PlayerDeath = 7, PortalOpened = 8,
            TeleportationError = 9, PlayerCallout = 10, ProgressBar = 11, Behavior = 12, Emote = 13, Victory = 14, MissionsRefresh = 15,
            CrucibleDataRefresh = 16, ItemBoughtForInventory = 17, TreeUnlocked = 18, MissionUnlocked = 19, BlueprintUnlock = 20, WithIcon = 21,
            FameBonus = 22, ForgeFire = 23, WindDirectionChange = 24, BloodRitualDataRefresh = 25;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
