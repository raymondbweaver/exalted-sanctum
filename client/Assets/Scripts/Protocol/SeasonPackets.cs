using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExaltedSanctum.Protocol
{

    public sealed class ClaimPassPacket : ClientPacket
    {
        public const byte All = 255;
        public string Pass = "";
        public byte Milestone;
        public override PacketId Id { get { return PacketId.ClaimBattlePass; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Pass); w.Write(Milestone); }
    }

    public sealed class ClaimPassResultPacket : ServerPacket
    {
        public bool Success;
        public override PacketId Id { get { return PacketId.ClaimBattlePassResult; } }
        public override void Read(PacketReader r) { Success = r.ReadByte() != 0; }
    }

    public sealed class SeasonStatePacket : ServerPacket
    {
        public string Season = "", Pass = "", PassName = "", Claimed = "";
        public int SeasonSeconds, PassSeconds, Bxp;
        public override PacketId Id { get { return PacketId.SeasonState; } }
        public override void Read(PacketReader r)
        {
            Season = r.ReadUTF(); SeasonSeconds = r.ReadInt32();
            Pass = r.ReadUTF(); PassName = r.ReadUTF(); PassSeconds = r.ReadInt32();
            Bxp = r.ReadInt32(); Claimed = r.ReadUTF();
        }

        public HashSet<int> ClaimedNumbers()
        {
            return new HashSet<int>(Claimed.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(n => int.Parse(n, CultureInfo.InvariantCulture)));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
