using System.Collections.Generic;
using db;

namespace wServer.networking.svrPackets
{
    public class PartyEntry
    {
        public int Id;
        public string Leader = "", Activity = "", Description = "";
        public byte Privacy, MaxedStats, Count, Size;
        public ushort LeaderType, PowerLevel;

        public void Read(NReader rdr)
        {
            Id = rdr.ReadInt32();
            Leader = rdr.ReadUTF();
            LeaderType = rdr.ReadUInt16();
            Activity = rdr.ReadUTF();
            Description = rdr.ReadUTF();
            Privacy = rdr.ReadByte();
            MaxedStats = rdr.ReadByte();
            Count = rdr.ReadByte();
            Size = rdr.ReadByte();
            PowerLevel = rdr.ReadUInt16();
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(Id);
            wtr.WriteUTF(Leader);
            wtr.Write(LeaderType);
            wtr.WriteUTF(Activity);
            wtr.WriteUTF(Description);
            wtr.Write(Privacy);
            wtr.Write(MaxedStats);
            wtr.Write(Count);
            wtr.Write(Size);
            wtr.Write(PowerLevel);
        }
    }

    public class PartyPerson
    {
        public string Name = "";
        public ushort Type;
        public bool Leader;
        public string World = "";
        public bool CanJoin;
    }

    public class PartyInfoPacket : ServerPacket
    {
        public PartyEntry Mine;
        public bool AllowInvites;
        public List<PartyPerson> Members = new List<PartyPerson>(), Requests = new List<PartyPerson>(), Sent = new List<PartyPerson>();
        public List<PartyEntry> Invitations = new List<PartyEntry>();
        public bool HasBrowse;
        public List<PartyEntry> Browse = new List<PartyEntry>();

        public override PacketID ID
        {
            get { return PacketID.PartyInfo; }
        }

        public override Packet CreateInstance()
        {
            return new PartyInfoPacket();
        }

        static void ReadPeople(NReader rdr, List<PartyPerson> list)
        {
            int n = rdr.ReadInt16();
            for (int i = 0; i < n; i++)
                list.Add(new PartyPerson { Name = rdr.ReadUTF(), Type = rdr.ReadUInt16(), Leader = rdr.ReadBoolean(), World = rdr.ReadUTF(), CanJoin = rdr.ReadBoolean() });
        }

        static void WritePeople(NWriter wtr, List<PartyPerson> list)
        {
            wtr.Write((short) list.Count);
            foreach (var p in list)
            {
                wtr.WriteUTF(p.Name);
                wtr.Write(p.Type);
                wtr.Write(p.Leader);
                wtr.WriteUTF(p.World ?? "");
                wtr.Write(p.CanJoin);
            }
        }

        static void ReadEntries(NReader rdr, List<PartyEntry> list)
        {
            int n = rdr.ReadInt16();
            for (int i = 0; i < n; i++)
            {
                var e = new PartyEntry();
                e.Read(rdr);
                list.Add(e);
            }
        }

        static void WriteEntries(NWriter wtr, List<PartyEntry> list)
        {
            wtr.Write((short) list.Count);
            foreach (var e in list) e.Write(wtr);
        }

        protected override void Read(NReader rdr)
        {
            if (rdr.ReadBoolean())
            {
                Mine = new PartyEntry();
                Mine.Read(rdr);
            }
            AllowInvites = rdr.ReadBoolean();
            ReadPeople(rdr, Members);
            ReadPeople(rdr, Requests);
            ReadPeople(rdr, Sent);
            ReadEntries(rdr, Invitations);
            HasBrowse = rdr.ReadBoolean();
            ReadEntries(rdr, Browse);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mine != null);
            if (Mine != null) Mine.Write(wtr);
            wtr.Write(AllowInvites);
            WritePeople(wtr, Members);
            WritePeople(wtr, Requests);
            WritePeople(wtr, Sent);
            WriteEntries(wtr, Invitations);
            wtr.Write(HasBrowse);
            WriteEntries(wtr, Browse);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
