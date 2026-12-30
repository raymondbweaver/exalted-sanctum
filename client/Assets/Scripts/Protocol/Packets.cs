using System;
using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public struct Position
    {
        public float X, Y;
        public Position(float x, float y) { X = x; Y = y; }
        public static Position Read(PacketReader r) { return new Position(r.ReadSingle(), r.ReadSingle()); }
        public void Write(PacketWriter w) { w.Write(X); w.Write(Y); }
        public override string ToString() { return "(" + X + ", " + Y + ")"; }
    }

    public struct TimedPosition
    {
        public int Time;
        public Position Position;
        public void Write(PacketWriter w) { w.Write(Time); Position.Write(w); }
    }

    public struct TileData
    {
        public short X, Y;
        public ushort Tile;
    }

    public struct StatValue
    {
        public StatsType Type;
        public int Int;
        public string Str;
        public int Second;

        public bool IsText { get { return Str != null; } }
        public static bool IsQuickSlot(StatsType type) { return type >= StatsType.QuickSlot0 && type <= StatsType.QuickSlot2; }
    }

    public struct ObjectStats
    {
        public int Id;
        public Position Position;
        public StatValue[] Stats;

        public static ObjectStats Read(PacketReader r)
        {
            var o = new ObjectStats { Id = r.ReadCompressed(), Position = Position.Read(r) };
            o.Stats = new StatValue[r.ReadCount(r.ReadCompressed(), 2)];
            for (int i = 0; i < o.Stats.Length; i++)
            {
                var type = (StatsType)r.ReadByte();
                var v = new StatValue { Type = type };
                if (type == StatsType.Guild || type == StatsType.Name || type == StatsType.Effect || type == StatsType.BackpackData || type == StatsType.DungeonModifiers || (type >= StatsType.InvData0 && type <= StatsType.InvData11))
                    v.Str = r.ReadUTF();
                else
                {
                    v.Int = r.ReadCompressed();
                    if (StatValue.IsQuickSlot(type)) v.Second = r.ReadCompressed();
                }
                o.Stats[i] = v;
            }
            return o;
        }
    }

    public struct ObjectDef
    {
        public ushort ObjectType;
        public ObjectStats Stats;
        public static ObjectDef Read(PacketReader r) { return new ObjectDef { ObjectType = r.ReadUInt16(), Stats = ObjectStats.Read(r) }; }
    }

    public abstract class Packet
    {
        public abstract PacketId Id { get; }
    }

    public abstract class ClientPacket : Packet
    {
        public abstract void Write(PacketWriter w);
    }

    public abstract class ServerPacket : Packet
    {
        public int ArrivedMs;
        public abstract void Read(PacketReader r);
    }

    public sealed class HelloPacket : ClientPacket
    {
        public const string Copyright = "450d6aefthfasdt45z4asd78b8227atfh37xdff";
        public const string ClientTag = "bledixon.com";
        public const string BuildVersion = "reborn x2.3.0";

        public int GameId;
        public string Guid = "", Password = "", Secret = "";
        public int KeyTime;
        public byte[] Key = new byte[0];
        public string MapInfo = "";
        public string EntryTag = "", GameNetwork = "", GameNetworkUserId = "", PlayPlatform = "rotmg";
        public string ReleaseVersion = DefaultRelease;
        public static string DefaultRelease = RepositoryVersion();

        public string ContentRevision = DefaultContent ?? "";
        public static string DefaultContent;
        public const int ContentFailure = 20;

        private static string RepositoryVersion()
        {
#if NETCOREAPP
            try
            {
                for (var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                {
                    var file = System.IO.Path.Combine(dir.FullName, "VERSION");
                    if (System.IO.File.Exists(file) && System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "client"))) return System.IO.File.ReadAllText(file).Trim();
                }
            }
            catch (Exception) { }
#endif
            return "";
        }

        public override PacketId Id { get { return PacketId.Hello; } }

        public override void Write(PacketWriter w)
        {
            w.WriteUTF(Copyright);
            w.WriteUTF(ClientTag);
            w.WriteUTF(BuildVersion);
            w.Write(GameId);
            w.WriteUTF(Guid ?? "");
            w.WriteUTF(Password ?? "");
            w.WriteUTF(Secret ?? "");
            w.Write(KeyTime);
            w.Write((short)Key.Length);
            w.Write(Key);
            w.Write32UTF(MapInfo);
            w.WriteUTF(EntryTag);
            w.WriteUTF(GameNetwork);
            w.WriteUTF(GameNetworkUserId);
            w.WriteUTF(PlayPlatform);
            w.WriteUTF(ReleaseVersion ?? "");
            w.WriteUTF(ContentRevision ?? "");
        }
    }

    public sealed class LoadPacket : ClientPacket
    {
        public int CharacterId;
        public override PacketId Id { get { return PacketId.Load; } }
        public override void Write(PacketWriter w) { w.Write(CharacterId); }
    }

    public sealed class CreatePacket : ClientPacket
    {
        public ushort ObjectType;
        public ushort SkinType;
        public bool Seasonal;
        public bool Upgrades;
        public override PacketId Id { get { return PacketId.Create; } }
        public override void Write(PacketWriter w) { w.Write(ObjectType); w.Write(SkinType); w.Write(false); w.Write(Seasonal); w.Write(Upgrades); }
    }

    public sealed class MovePacket : ClientPacket
    {
        public int TickId, Time;
        public Position Position;
        public TimedPosition[] Records = new TimedPosition[0];
        public override PacketId Id { get { return PacketId.Move; } }
        public override void Write(PacketWriter w)
        {
            w.Write(TickId);
            w.Write(Time);
            Position.Write(w);
            w.Write((short)Records.Length);
            foreach (var r in Records) r.Write(w);
        }
    }

    public sealed class TeleportPacket : ClientPacket
    {
        public int ObjectId;
        public override PacketId Id { get { return PacketId.Teleport; } }
        public override void Write(PacketWriter w) { w.Write(ObjectId); }
    }

    public sealed class PongPacket : ClientPacket
    {
        public int Serial, Time;
        public override PacketId Id { get { return PacketId.Pong; } }
        public override void Write(PacketWriter w) { w.Write(Serial); w.Write(Time); }
    }

    public sealed class GotoAckPacket : ClientPacket
    {
        public int Time;
        public override PacketId Id { get { return PacketId.GotoAck; } }
        public override void Write(PacketWriter w) { w.Write(Time); }
    }

    public sealed class AOEAckPacket : ClientPacket
    {
        public int Time;
        public Position Position;
        public override PacketId Id { get { return PacketId.AOEAck; } }
        public override void Write(PacketWriter w) { w.Write(Time); Position.Write(w); }
    }

    public sealed class UpdateAckPacket : ClientPacket
    {
        public override PacketId Id { get { return PacketId.UpdateAck; } }
        public override void Write(PacketWriter w) { }
    }

    public sealed class ShotCountPacket : ClientPacket
    {
        public int Time;
        public short Count;
        public override PacketId Id { get { return PacketId.ShotCount; } }
        public override void Write(PacketWriter w) { w.Write(Time); w.Write(Count); }
    }

    public sealed class EscapePacket : ClientPacket
    {
        public override PacketId Id { get { return PacketId.Escape; } }
        public override void Write(PacketWriter w) { }
    }

    public sealed class SwitchAbilityPacket : ClientPacket
    {
        public int Time;
        public Position Position;
        public override PacketId Id { get { return PacketId.SwitchAbility; } }
        public override void Write(PacketWriter w) { w.Write(Time); Position.Write(w); }
    }

    public sealed class FriendOptionsPacket : ClientPacket
    {
        public bool TradeFriendsOnly, WhisperFriendsOnly;
        public override PacketId Id { get { return PacketId.FriendOptions; } }
        public override void Write(PacketWriter w) { w.Write(TradeFriendsOnly); w.Write(WhisperFriendsOnly); }
    }

    public sealed class DiscoverablePacket : ClientPacket
    {
        public bool Visible;
        public short Icon = 1;
        public override PacketId Id { get { return PacketId.Discoverable; } }
        public override void Write(PacketWriter w) { w.Write(Visible); w.Write(Icon); }
    }

    public sealed class ViewRadiusPacket : ClientPacket
    {
        public byte Radius;
        public override PacketId Id { get { return PacketId.ViewRadius; } }
        public override void Write(PacketWriter w) { w.Write(Radius); }
    }

    public sealed class DashStartPacket : ClientPacket
    {
        public int Time;
        public Position Start, End;
        public override PacketId Id { get { return PacketId.DashStart; } }
        public override void Write(PacketWriter w) { w.Write(Time); Start.Write(w); End.Write(w); }
    }

    public sealed class DashEndPacket : ClientPacket
    {
        public int Time;
        public override PacketId Id { get { return PacketId.DashEnd; } }
        public override void Write(PacketWriter w) { w.Write(Time); }
    }

    public sealed class CreepMovePacket : ClientPacket
    {
        public int ObjectId, Time;
        public Position Position;
        public bool Teleport;
        public override PacketId Id { get { return PacketId.CreepMove; } }
        public override void Write(PacketWriter w) { w.Write(ObjectId); w.Write(Time); Position.Write(w); w.Write(Teleport); }
    }

    public sealed class UsePortalPacket : ClientPacket
    {
        public int ObjectId;
        public override PacketId Id { get { return PacketId.UsePortal; } }
        public override void Write(PacketWriter w) { w.Write(ObjectId); }
    }

    public sealed class PlayerTextPacket : ClientPacket
    {
        public string Text = "";
        public override PacketId Id { get { return PacketId.PlayerText; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Text); }
    }

    public struct ObjectSlot
    {
        public int ObjectId;
        public byte SlotId;
        public short ObjectType;
        public void Write(PacketWriter w) { w.Write(ObjectId); w.Write(SlotId); w.Write(ObjectType); }
    }

    public sealed class InvSwapPacket : ClientPacket
    {
        public int Time;
        public Position Position;
        public ObjectSlot From, To;
        public override PacketId Id { get { return PacketId.InvSwap; } }
        public override void Write(PacketWriter w) { w.Write(Time); Position.Write(w); From.Write(w); To.Write(w); }
    }

    public sealed class BuyPacket : ClientPacket
    {
        public int ObjectId;
        public override PacketId Id { get { return PacketId.Buy; } }
        public override void Write(PacketWriter w) { w.Write(ObjectId); }
    }

    public sealed class BuyResultPacket : ServerPacket
    {
        public int Result;
        public string Message;
        public override PacketId Id { get { return PacketId.BuyResult; } }
        public override void Read(PacketReader r) { Result = r.ReadInt32(); Message = r.ReadUTF(); }
    }

    public sealed class InvDropPacket : ClientPacket
    {
        public ObjectSlot Slot;
        public override PacketId Id { get { return PacketId.InvDrop; } }
        public override void Write(PacketWriter w) { Slot.Write(w); }
    }

    public sealed class UseItemPacket : ClientPacket
    {
        public int Time;
        public ObjectSlot Slot;
        public Position Position;
        public byte UseType;
        public const byte UseStart = 1, UseEnd = 2;
        public override PacketId Id { get { return PacketId.UseItem; } }
        public override void Write(PacketWriter w) { w.Write(Time); Slot.Write(w); Position.Write(w); w.Write(UseType); }
    }

    public sealed class PlayerShootPacket : ClientPacket
    {
        public int Time;
        public byte BulletId;
        public ushort ContainerType;
        public Position Position;
        public float Angle;
        public byte Kind;
        public override PacketId Id { get { return PacketId.PlayerShoot; } }
        public override void Write(PacketWriter w) { w.Write(Time); w.Write(BulletId); w.Write(ContainerType); Position.Write(w); w.Write(Angle); w.Write(Kind); }
    }

    public sealed class EnemyHitPacket : ClientPacket
    {
        public int Time;
        public byte BulletId;
        public int TargetId;
        public bool Killed;
        public int Damage;
        public override PacketId Id { get { return PacketId.EnemyHit; } }
        public override void Write(PacketWriter w) { w.Write(Time); w.Write(BulletId); w.Write(TargetId); w.Write(Killed); w.Write(Damage); }
    }

    public sealed class PlayerHitPacket : ClientPacket
    {
        public byte BulletId;
        public int ObjectId;
        public override PacketId Id { get { return PacketId.PlayerHit; } }
        public override void Write(PacketWriter w) { w.Write(BulletId); w.Write(ObjectId); }
    }

    public sealed class RequestTradePacket : ClientPacket
    {
        public string Name = "";
        public override PacketId Id { get { return PacketId.RequestTrade; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); }
    }

    public sealed class ChangeTradePacket : ClientPacket
    {
        public bool[] Offers = new bool[0];
        public override PacketId Id { get { return PacketId.ChangeTrade; } }
        public override void Write(PacketWriter w) { TradeOffers.Write(w, Offers); }
    }

    public sealed class AcceptTradePacket : ClientPacket
    {
        public bool[] MyOffers = new bool[0], YourOffers = new bool[0];
        public override PacketId Id { get { return PacketId.AcceptTrade; } }
        public override void Write(PacketWriter w) { TradeOffers.Write(w, MyOffers); TradeOffers.Write(w, YourOffers); }
    }

    public sealed class GiveItemPacket : ClientPacket
    {
        public int ItemType;
        public string Data = "{}";
        public override PacketId Id { get { return PacketId.GiveItem; } }
        public override void Write(PacketWriter w) { w.Write(ItemType); w.WriteUTF(Data); }
    }

    public sealed class TextInputResultPacket : ClientPacket
    {
        public bool Success;
        public string Action = "", Input = "";
        public override PacketId Id { get { return PacketId.TextInputResult; } }
        public override void Write(PacketWriter w) { w.Write(Success); w.WriteUTF(Action); w.WriteUTF(Input); }
    }

    public sealed class TextBoxButtonPacket : ClientPacket
    {
        public int Button;
        public string Type = "";
        public override PacketId Id { get { return PacketId.TextBoxButton; } }
        public override void Write(PacketWriter w) { w.Write(Button); w.WriteUTF(Type); }
    }

    public sealed class CancelTradePacket : ClientPacket
    {
        public override PacketId Id { get { return PacketId.CancelTrade; } }
        public override void Write(PacketWriter w) { }
    }

    public sealed class PartyInvitePacket : ClientPacket
    {
        public string Name = "";
        public override PacketId Id { get { return PacketId.PartyInvite; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); }
    }

    public sealed class JoinPartyPacket : ClientPacket
    {
        public int PartyId;
        public override PacketId Id { get { return PacketId.JoinParty; } }
        public override void Write(PacketWriter w) { w.Write(PartyId); }
    }

    public static class PartyActions
    {
        public const byte Refresh = 0, Create = 1, Join = 2, Apply = 3, CancelApply = 4, AcceptRequest = 5, RejectRequest = 6,
            Invite = 7, CancelInvite = 8, AcceptInvite = 9, DeclineInvite = 10, Kick = 11, Promote = 12, Leave = 13,
            SetAllowInvites = 14, Browse = 15, JoinMember = 16;
    }

    public sealed class PartyActionPacket : ClientPacket
    {
        public byte Action;
        public int PartyId;
        public string Name = "", Activity = "", Description = "";
        public byte Privacy, MaxedStats, Size;
        public bool AllowInvites;
        public ushort PowerLevel;
        public override PacketId Id { get { return PacketId.PartyAction; } }
        public override void Write(PacketWriter w)
        {
            w.Write(Action); w.Write(PartyId); w.WriteUTF(Name ?? ""); w.WriteUTF(Activity ?? ""); w.WriteUTF(Description ?? "");
            w.Write(Privacy); w.Write(MaxedStats); w.Write(Size); w.Write(AllowInvites); w.Write(PowerLevel);
        }
    }

    public sealed class GuildInvitePacket : ClientPacket
    {
        public string Name = "";
        public override PacketId Id { get { return PacketId.GuildInvite; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); }
    }

    public sealed class JoinGuildPacket : ClientPacket
    {
        public string GuildName = "";
        public override PacketId Id { get { return PacketId.JoinGuild; } }
        public override void Write(PacketWriter w) { w.WriteUTF(GuildName); }
    }

    public sealed class GuildRemovePacket : ClientPacket
    {
        public string Name = "";
        public override PacketId Id { get { return PacketId.GuildRemove; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); }
    }

    public sealed class ChangeGuildRankPacket : ClientPacket
    {
        public string Name = "";
        public int GuildRank;
        public override PacketId Id { get { return PacketId.ChangeGuildRank; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); w.Write(GuildRank); }
    }

    public sealed class CreateGuildPacket : ClientPacket
    {
        public string Name = "";
        public override PacketId Id { get { return PacketId.CreateGuild; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); }
    }

    public sealed class ChooseNamePacket : ClientPacket
    {
        public string Name = "";
        public override PacketId Id { get { return PacketId.ChooseName; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Name); }
    }

    public sealed class ActivateCruciblePacket : ClientPacket
    {
        public string CrucibleId = "";
        public bool Activate;
        public byte Kind = BloodRitual.Kind;
        public override PacketId Id { get { return PacketId.ActivateCrucible; } }
        public override void Write(PacketWriter w) { w.WriteUTF(CrucibleId); w.Write(Activate); w.Write(Kind); }
    }

    public sealed class ConvertSeasonalPacket : ClientPacket
    {
        public override PacketId Id { get { return PacketId.ConvertSeasonal; } }
        public override void Write(PacketWriter w) { }
    }

    public sealed class ClaimExaltationRewardPacket : ClientPacket
    {
        public override PacketId Id { get { return PacketId.ClaimExaltationReward; } }
        public override void Write(PacketWriter w) { }
    }

    public sealed class ForgeRequestPacket : ClientPacket
    {
        public const byte Open = 0, Dismantle = 1, Craft = 2;
        public byte Mode;
        public int Target = -1;
        public ObjectSlot[] Offers = new ObjectSlot[0];
        public override PacketId Id { get { return PacketId.ForgeRequest; } }
        public override void Write(PacketWriter w)
        {
            w.Write(Mode);
            w.Write(Target);
            w.Write((short)Offers.Length);
            foreach (var o in Offers) o.Write(w);
        }
    }

    public sealed class ActivePetUpdateRequestPacket : ClientPacket
    {
        public const byte Follow = 1, Unfollow = 2, Release = 3, Favorite = 4;
        public byte CommandType;
        public int InstanceId;
        public override PacketId Id { get { return PacketId.ActivePetUpdateRequest; } }
        public override void Write(PacketWriter w) { w.Write(CommandType); w.Write(InstanceId); }
    }

    public sealed class EditAccountListPacket : ClientPacket
    {
        public const int Locked = 0, Ignored = 1;
        public int ListId;
        public bool Add;
        public int ObjectId;
        public override PacketId Id { get { return PacketId.EditAccountList; } }
        public override void Write(PacketWriter w) { w.Write(ListId); w.Write(Add); w.Write(ObjectId); }
    }

    public static class TradeOffers
    {
        public static void Write(PacketWriter w, bool[] offers)
        {
            w.Write((short)offers.Length);
            foreach (var o in offers) w.Write(o);
        }

        public static bool[] Read(PacketReader r)
        {
            var offers = new bool[r.ReadInt16()];
            for (int i = 0; i < offers.Length; i++) offers[i] = r.ReadBool();
            return offers;
        }
    }

    public struct TradeItem
    {
        public int Item;
        public string Data;
        public int SlotType;
        public bool Tradeable, Included;
        public static TradeItem Read(PacketReader r)
        {
            return new TradeItem { Item = r.ReadInt32(), Data = r.ReadUTF(), SlotType = r.ReadInt32(), Tradeable = r.ReadBool(), Included = r.ReadBool() };
        }

        public static TradeItem[] ReadAll(PacketReader r)
        {
            var items = new TradeItem[r.ReadInt16()];
            for (int i = 0; i < items.Length; i++) items[i] = Read(r);
            return items;
        }
    }

    public sealed class TradeRequestedPacket : ServerPacket
    {
        public string Name;
        public override PacketId Id { get { return PacketId.TradeRequested; } }
        public override void Read(PacketReader r) { Name = r.ReadUTF(); }
    }

    public sealed class TradeStartPacket : ServerPacket
    {
        public TradeItem[] MyItems, YourItems;
        public string YourName;
        public override PacketId Id { get { return PacketId.TradeStart; } }
        public override void Read(PacketReader r) { MyItems = TradeItem.ReadAll(r); YourName = r.ReadUTF(); YourItems = TradeItem.ReadAll(r); }
    }

    public sealed class TradeChangedPacket : ServerPacket
    {
        public bool[] Offers;
        public override PacketId Id { get { return PacketId.TradeChanged; } }
        public override void Read(PacketReader r) { Offers = TradeOffers.Read(r); }
    }

    public sealed class TradeAcceptedPacket : ServerPacket
    {
        public bool[] MyOffers, YourOffers;
        public override PacketId Id { get { return PacketId.TradeAccepted; } }
        public override void Read(PacketReader r) { MyOffers = TradeOffers.Read(r); YourOffers = TradeOffers.Read(r); }
    }

    public sealed class TradeDonePacket : ServerPacket
    {
        public int Result;
        public string Message;
        public override PacketId Id { get { return PacketId.TradeDone; } }
        public override void Read(PacketReader r) { Result = r.ReadInt32(); Message = r.ReadUTF(); }
    }

    public sealed class MarketCreatePacket : ClientPacket
    {
        public int[] Slots = new int[0], RequestItems = new int[0];
        public string[] RequestDatas = new string[0];
        public override PacketId Id { get { return PacketId.MarketCreate; } }
        public override void Write(PacketWriter w)
        {
            w.Write(Slots.Length); foreach (var s in Slots) w.Write(s);
            w.Write(RequestItems.Length); foreach (var i in RequestItems) w.Write(i);
            w.Write(RequestDatas.Length); foreach (var d in RequestDatas) w.WriteUTF(d);
        }
    }

    public sealed class MarketTradePacket : ClientPacket
    {
        public int TradeId;
        public override PacketId Id { get { return PacketId.MarketTrade; } }
        public override void Write(PacketWriter w) { w.Write(TradeId); }
    }

    public sealed class MarketTradeResultPacket : ServerPacket
    {
        public bool Success;
        public string Message;
        public override PacketId Id { get { return PacketId.MarketTradeResult; } }
        public override void Read(PacketReader r) { Success = r.ReadBool(); Message = r.ReadUTF(); }
    }

    public sealed class VaultContentPacket : ServerPacket
    {
        public int ObjectId;
        public int[] Items;
        public string[] Datas;
        public int UpgradeCost;
        public int UpgradeCurrency;
        public override PacketId Id { get { return PacketId.VaultContent; } }
        public override void Read(PacketReader r)
        {
            ObjectId = r.ReadInt32();
            Items = new int[r.ReadInt16()];
            Datas = new string[Items.Length];
            for (int i = 0; i < Items.Length; i++) { Items[i] = r.ReadInt32(); Datas[i] = r.ReadUTF(); }
            UpgradeCost = r.ReadInt32();
            UpgradeCurrency = r.ReadByte();
        }
    }

    public sealed class PotionContentPacket : ServerPacket
    {
        public int ObjectId;
        public int[] Items;
        public int NextMax = -1;
        public int UpgradeCost = -1;
        public override PacketId Id { get { return PacketId.PotionContent; } }
        public override void Read(PacketReader r)
        {
            ObjectId = r.ReadInt32();
            Items = new int[r.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = r.ReadInt32();
            NextMax = r.ReadInt32();
            UpgradeCost = r.ReadInt32();
        }
    }

    public sealed class GiftContentPacket : ServerPacket
    {
        public int ObjectId;
        public int[] Items;
        public string[] Datas;
        public int[] SecondsLeft;
        public override PacketId Id { get { return PacketId.GiftContent; } }
        public override void Read(PacketReader r)
        {
            ObjectId = r.ReadInt32();
            Items = new int[r.ReadInt16()];
            Datas = new string[Items.Length];
            SecondsLeft = new int[Items.Length];
            for (int i = 0; i < Items.Length; i++) { Items[i] = r.ReadInt32(); Datas[i] = r.ReadUTF(); SecondsLeft[i] = r.ReadInt32(); }
        }
    }
    public sealed class ForgeChestContentPacket : ServerPacket
    {
        public int ObjectId;
        public int[] Items;
        public string[] Datas;
        public int UpgradeCost = -1;
        public override PacketId Id { get { return PacketId.ForgeChestContent; } }
        public override void Read(PacketReader r)
        {
            ObjectId = r.ReadInt32();
            Items = new int[r.ReadInt16()];
            Datas = new string[Items.Length];
            for (int i = 0; i < Items.Length; i++) { Items[i] = r.ReadInt32(); Datas[i] = r.ReadUTF(); }
            UpgradeCost = r.ReadInt32();
        }
    }

    public sealed class ForgeResultPacket : ServerPacket
    {
        public bool Success;
        public string Message = "";
        public ObjectSlot[] Results = new ObjectSlot[0];
        public override PacketId Id { get { return PacketId.ForgeResult; } }
        public override void Read(PacketReader r)
        {
            Success = r.ReadBool();
            Message = r.ReadUTF();
            Results = new ObjectSlot[r.ReadInt16()];
            for (int i = 0; i < Results.Length; i++) Results[i] = new ObjectSlot { ObjectId = r.ReadInt32(), SlotId = r.ReadByte(), ObjectType = r.ReadInt16() };
        }
    }

    public sealed class ForgeUnlockedBlueprintsPacket : ServerPacket
    {
        public int[] Types = new int[0];
        public override PacketId Id { get { return PacketId.ForgeUnlockedBlueprints; } }
        public override void Read(PacketReader r)
        {
            Types = new int[r.ReadInt16()];
            for (int i = 0; i < Types.Length; i++) Types[i] = r.ReadInt32();
        }
    }

    public sealed class ForgeStatePacket : ServerPacket
    {
        public int Forgefire, ForgefireMax;
        public int[] Materials = new int[4], Caps = new int[4];
        public override PacketId Id { get { return PacketId.ForgeState; } }
        public override void Read(PacketReader r)
        {
            Forgefire = r.ReadInt32();
            ForgefireMax = r.ReadInt32();
            for (int m = 0; m < 4; m++) Materials[m] = r.ReadInt32();
            for (int m = 0; m < 4; m++) Caps[m] = r.ReadInt32();
        }
    }

    public sealed class HatchPetPacket : ServerPacket
    {
        public string PetName;
        public int PetSkin, ItemType;
        public override PacketId Id { get { return PacketId.HatchPet; } }
        public override void Read(PacketReader r) { PetName = r.ReadUTF(); PetSkin = r.ReadInt32(); ItemType = r.ReadInt32(); }
    }

    public sealed class ActivePetPacket : ServerPacket
    {
        public int InstanceId;
        public override PacketId Id { get { return PacketId.ActivePet; } }
        public override void Read(PacketReader r) { InstanceId = r.ReadInt32(); }
    }

    public sealed class InvitedToPartyPacket : ServerPacket
    {
        public string Name;
        public int PartyId;
        public override PacketId Id { get { return PacketId.InvitedToParty; } }
        public override void Read(PacketReader r) { Name = r.ReadUTF(); PartyId = r.ReadInt32(); }
    }

    public sealed class PartyEntry
    {
        public int Id;
        public string Leader, Activity, Description;
        public ushort LeaderType, PowerLevel;
        public byte Privacy, MaxedStats, Count, Size;

        public static PartyEntry Read(PacketReader r)
        {
            var e = new PartyEntry();
            e.Id = r.ReadInt32(); e.Leader = r.ReadUTF(); e.LeaderType = r.ReadUInt16(); e.Activity = r.ReadUTF(); e.Description = r.ReadUTF();
            e.Privacy = r.ReadByte(); e.MaxedStats = r.ReadByte(); e.Count = r.ReadByte(); e.Size = r.ReadByte(); e.PowerLevel = r.ReadUInt16();
            return e;
        }
    }

    public sealed class PartyPerson
    {
        public string Name;
        public ushort Type;
        public bool Leader;
        public string World = "";
        public bool CanJoin;
    }

    public sealed class PartyInfoPacket : ServerPacket
    {
        public PartyEntry Mine;
        public bool AllowInvites, HasBrowse;
        public List<PartyPerson> Members = new List<PartyPerson>(), Requests = new List<PartyPerson>(), Sent = new List<PartyPerson>();
        public List<PartyEntry> Invitations = new List<PartyEntry>(), Browse = new List<PartyEntry>();
        public override PacketId Id { get { return PacketId.PartyInfo; } }

        static void ReadPeople(PacketReader r, List<PartyPerson> list)
        {
            int n = r.ReadInt16();
            for (int i = 0; i < n; i++) list.Add(new PartyPerson { Name = r.ReadUTF(), Type = r.ReadUInt16(), Leader = r.ReadBool(), World = r.ReadUTF(), CanJoin = r.ReadBool() });
        }

        static void ReadEntries(PacketReader r, List<PartyEntry> list)
        {
            int n = r.ReadInt16();
            for (int i = 0; i < n; i++) list.Add(PartyEntry.Read(r));
        }

        public override void Read(PacketReader r)
        {
            if (r.ReadBool()) Mine = PartyEntry.Read(r);
            AllowInvites = r.ReadBool();
            ReadPeople(r, Members); ReadPeople(r, Requests); ReadPeople(r, Sent);
            ReadEntries(r, Invitations);
            HasBrowse = r.ReadBool();
            ReadEntries(r, Browse);
        }
    }

    public sealed class InvitedToGuildPacket : ServerPacket
    {
        public string Name, GuildName;
        public override PacketId Id { get { return PacketId.InvitedToGuild; } }
        public override void Read(PacketReader r) { Name = r.ReadUTF(); GuildName = r.ReadUTF(); }
    }

    public sealed class CreateGuildResultPacket : ServerPacket
    {
        public bool Success;
        public string Message;
        public override PacketId Id { get { return PacketId.CreateGuildResult; } }
        public override void Read(PacketReader r) { Success = r.ReadBool(); Message = r.ReadUTF(); }
    }

    public sealed class NameResultPacket : ServerPacket
    {
        public bool Success;
        public string Message;
        public override PacketId Id { get { return PacketId.NameResult; } }
        public override void Read(PacketReader r) { Success = r.ReadBool(); Message = r.ReadUTF(); }
    }

    public sealed class AccountListPacket : ServerPacket
    {
        public int ListId;
        public int[] AccountIds;
        public override PacketId Id { get { return PacketId.AccountList; } }
        public override void Read(PacketReader r)
        {
            ListId = r.ReadInt32();
            AccountIds = new int[r.ReadInt16()];
            for (int i = 0; i < AccountIds.Length; i++) AccountIds[i] = r.ReadInt32();
        }
    }

    public sealed class MultiShootPacket : ServerPacket
    {
        public byte BulletId;
        public int OwnerId;
        public byte BulletType;
        public Position Position;
        public float Angle;
        public short Damage;
        public byte NumShots;
        public float AngleIncrement;
        public override PacketId Id { get { return PacketId.MultiShoot; } }
        public override void Read(PacketReader r)
        {
            BulletId = r.ReadByte(); OwnerId = r.ReadInt32(); BulletType = r.ReadByte();
            Position = Position.Read(r); Angle = r.ReadSingle(); Damage = r.ReadInt16();
            NumShots = r.ReadByte(); AngleIncrement = r.ReadSingle();
        }
    }

    public sealed class ShootPacket : ServerPacket
    {
        public byte BulletId;
        public int OwnerId;
        public ushort ContainerType;
        public Position Position;
        public float Angle;
        public short Damage;
        public byte Kind;
        public override PacketId Id { get { return PacketId.Shoot; } }
        public override void Read(PacketReader r)
        {
            BulletId = r.ReadByte(); OwnerId = r.ReadInt32(); ContainerType = r.ReadUInt16(); Position = Position.Read(r); Angle = r.ReadSingle(); Damage = r.ReadInt16();
            if (r.Remaining >= 1) Kind = r.ReadByte();
        }
    }

    public sealed class AllyShootPacket : ServerPacket
    {
        public byte BulletId;
        public int OwnerId;
        public ushort ContainerType;
        public float Angle;
        public int Damage;
        public byte Kind;
        public bool HasPosition;
        public Position Position;
        public override PacketId Id { get { return PacketId.AllyShoot; } }
        public override void Read(PacketReader r)
        {
            BulletId = r.ReadByte(); OwnerId = r.ReadInt32(); ContainerType = r.ReadUInt16(); Angle = r.ReadSingle(); Damage = r.ReadInt32();
            if (r.Remaining >= 1) Kind = r.ReadByte();
            if (r.Remaining >= 8) { Position = Position.Read(r); HasPosition = true; }
        }
    }

    public sealed class ShowEffectPacket : ServerPacket
    {
        public byte EffectType;
        public int TargetId;
        public Position PosA, PosB;
        public byte A, R, G, B;
        public float Duration;
        public override PacketId Id { get { return PacketId.ShowEffect; } }
        public override void Read(PacketReader r)
        {
            EffectType = r.ReadByte(); TargetId = r.ReadInt32(); PosA = Position.Read(r); PosB = Position.Read(r);
            A = r.ReadByte(); R = r.ReadByte(); G = r.ReadByte(); B = r.ReadByte();
            if (r.Remaining >= 4) Duration = r.ReadSingle();
        }
    }

    public sealed class AOEPacket : ServerPacket
    {
        public Position Position;
        public float Radius;
        public ushort Damage;
        public byte Effect;
        public float EffectDuration;
        public ushort OriginType;
        public int Color = 0xFF0000;
        public bool ArmorPierce;
        public override PacketId Id { get { return PacketId.AOE; } }
        public override void Read(PacketReader r)
        {
            Position = Position.Read(r); Radius = r.ReadSingle(); Damage = r.ReadUInt16(); Effect = r.ReadByte();
            EffectDuration = r.ReadSingle(); OriginType = r.ReadUInt16();
            if (r.Remaining >= 5) { Color = r.ReadInt32(); ArmorPierce = r.ReadBool(); }
        }
    }

    public sealed class DamagePacket : ServerPacket
    {
        public int TargetId;
        public byte[] Effects;
        public ushort Damage;
        public bool Killed;
        public bool ArmorPierce;
        public byte BulletId;
        public int ObjectId;
        public override PacketId Id { get { return PacketId.Damage; } }
        public override void Read(PacketReader r)
        {
            TargetId = r.ReadInt32();
            Effects = r.ReadBytes(r.ReadByte());
            Damage = r.ReadUInt16();
            byte flags = r.ReadByte();
            Killed = (flags & 1) != 0; ArmorPierce = (flags & 2) != 0;
            BulletId = r.ReadByte(); ObjectId = r.ReadInt32();
        }
    }

    public sealed class InvResultPacket : ServerPacket
    {
        public int Result;
        public override PacketId Id { get { return PacketId.InvResult; } }
        public override void Read(PacketReader r) { Result = r.ReadInt32(); }
    }

    public sealed class PlaySoundPacket : ServerPacket
    {
        public int OwnerId;
        public byte SoundId;
        public override PacketId Id { get { return PacketId.PlaySound; } }
        public override void Read(PacketReader r) { OwnerId = r.ReadInt32(); SoundId = r.ReadByte(); }
    }

    public sealed class NotificationPacket : ServerPacket
    {
        public int ObjectId;
        public string Text;
        public byte A, R, G, B;
        public override PacketId Id { get { return PacketId.Notification; } }
        public override void Read(PacketReader r) { ObjectId = r.ReadInt32(); Text = r.ReadUTF(); A = r.ReadByte(); R = r.ReadByte(); G = r.ReadByte(); B = r.ReadByte(); }
    }

    public sealed class TypedNotificationPacket : ServerPacket
    {
        public byte Type, Flag;
        public string Text, Extra;
        public int A, B;
        public override PacketId Id { get { return PacketId.TypedNotification; } }
        public override void Read(PacketReader r) { Type = r.ReadByte(); Flag = r.ReadByte(); Text = r.ReadUTF(); Extra = r.ReadUTF(); A = r.ReadInt32(); B = r.ReadInt32(); }
    }

    public static class NoticeType
    {
        public const byte Player = 0, System = 1, Error = 2, Sticky = 3, Global = 4, RealmQueue = 5, Object = 6, PlayerDeath = 7, PortalOpened = 8,
            TeleportationError = 9, PlayerCallout = 10, ProgressBar = 11, Behavior = 12, Emote = 13, Victory = 14, MissionsRefresh = 15,
            CrucibleDataRefresh = 16, ItemBoughtForInventory = 17, TreeUnlocked = 18, MissionUnlocked = 19, BlueprintUnlock = 20, WithIcon = 21,
            FameBonus = 22, ForgeFire = 23, WindDirectionChange = 24, BloodRitualDataRefresh = 25;
    }

    public sealed class MissionProgressPacket : ServerPacket
    {
        public string Text;
        public override PacketId Id { get { return PacketId.MissionProgress; } }
        public override void Read(PacketReader r) { Text = r.ReadUTF(); }
    }

    public sealed class FailurePacket : ServerPacket
    {
        public int ErrorId;
        public string Message;
        public override PacketId Id { get { return PacketId.Failure; } }
        public override void Read(PacketReader r) { ErrorId = r.ReadInt32(); Message = r.ReadUTF(); }
    }

    public sealed class MapInfoPacket : ServerPacket
    {
        public int Width, Height;
        public string Name, ConMessage;
        public uint Seed;
        public int Background, Difficulty;
        public bool AllowTeleport, ShowDisplays;
        public byte Weather;
        public string Music;
        public string[] ClientXml, ExtraXml;
        public int MaxPlayers;
        public int KeyStars = StarRule.FromData;
        public string DungeonMods = "";
        public bool Winter;
        public override PacketId Id { get { return PacketId.MapInfo; } }
        public override void Read(PacketReader r)
        {
            Width = r.ReadInt32(); Height = r.ReadInt32();
            Name = r.ReadUTF(); ConMessage = r.ReadUTF();
            Seed = r.ReadUInt32();
            Background = r.ReadInt32(); Difficulty = r.ReadInt32();
            AllowTeleport = r.ReadBool(); ShowDisplays = r.ReadBool();
            Weather = r.ReadByte();
            Music = r.ReadUTF();
            ClientXml = new string[r.ReadInt16()];
            for (int i = 0; i < ClientXml.Length; i++) ClientXml[i] = r.Read32UTF();
            ExtraXml = new string[r.ReadInt16()];
            for (int i = 0; i < ExtraXml.Length; i++) ExtraXml[i] = r.Read32UTF();
            MaxPlayers = r.ReadInt32();
            KeyStars = r.ReadInt32();
            if (r.Remaining >= 2) DungeonMods = r.ReadUTF();
            if (r.Remaining >= 1) Winter = r.ReadBool();
        }
    }

    public sealed class CreateSuccessPacket : ServerPacket
    {
        public int ObjectId, CharacterId;
        public override PacketId Id { get { return PacketId.Create_Success; } }
        public override void Read(PacketReader r) { ObjectId = r.ReadInt32(); CharacterId = r.ReadInt32(); }
    }

    public sealed class UpdatePacket : ServerPacket
    {
        public TileData[] Tiles;
        public ObjectDef[] NewObjects;
        public int[] RemovedObjectIds;
        public override PacketId Id { get { return PacketId.Update; } }
        public override void Read(PacketReader r)
        {
            Tiles = new TileData[r.ReadCount(r.ReadCompressed(), 4)];
            int x = 0, y = 0;
            for (int i = 0; i < Tiles.Length; i++)
            {
                x += r.ReadCompressed();
                y += r.ReadCompressed();
                Tiles[i] = new TileData { X = (short)x, Y = (short)y, Tile = r.ReadUInt16() };
            }
            NewObjects = new ObjectDef[r.ReadCount(r.ReadCompressed(), 12)];
            for (int i = 0; i < NewObjects.Length; i++) NewObjects[i] = ObjectDef.Read(r);
            RemovedObjectIds = new int[r.ReadCount(r.ReadCompressed(), 1)];
            for (int i = 0; i < RemovedObjectIds.Length; i++) RemovedObjectIds[i] = r.ReadCompressed();
        }
    }

    public sealed class NewTickPacket : ServerPacket
    {
        public int TickId, TickTime;
        public int ServerRealTimeMs;
        public ushort ServerLastRttMs;
        public ObjectStats[] Statuses;
        public override PacketId Id { get { return PacketId.New_Tick; } }
        public override void Read(PacketReader r)
        {
            TickId = r.ReadInt32(); TickTime = r.ReadInt32();
            ServerRealTimeMs = r.ReadInt32(); ServerLastRttMs = r.ReadUInt16();
            Statuses = new ObjectStats[r.ReadInt16()];
            for (int i = 0; i < Statuses.Length; i++) Statuses[i] = ObjectStats.Read(r);
        }
    }

    public sealed class PingPacket : ServerPacket
    {
        public int Serial;
        public override PacketId Id { get { return PacketId.Ping; } }
        public override void Read(PacketReader r) { Serial = r.ReadInt32(); }
    }

    public sealed class GotoPacket : ServerPacket
    {
        public int ObjectId;
        public Position Position;
        public override PacketId Id { get { return PacketId.Goto; } }
        public override void Read(PacketReader r) { ObjectId = r.ReadInt32(); Position = Position.Read(r); }
    }

    public sealed class ReconnectPacket : ServerPacket
    {
        public string Name, Host;
        public int Port, GameId, KeyTime;
        public byte[] Key;
        public override PacketId Id { get { return PacketId.Reconnect; } }
        public override void Read(PacketReader r)
        {
            Name = r.ReadUTF(); Host = r.ReadUTF();
            Port = r.ReadInt32(); GameId = r.ReadInt32(); KeyTime = r.ReadInt32();
            Key = r.ReadBytes(r.ReadInt16());
        }
    }

    public sealed class TextPacket : ServerPacket
    {
        public string Name, Recipient, Text, CleanText;
        public int ObjectId, Stars;
        public byte BubbleTime;
        public override PacketId Id { get { return PacketId.Text; } }
        public override void Read(PacketReader r)
        {
            Name = r.ReadUTF(); ObjectId = r.ReadInt32(); Stars = r.ReadInt32(); BubbleTime = r.ReadByte();
            Recipient = r.ReadUTF(); Text = r.ReadUTF(); CleanText = r.ReadUTF();
        }
    }

    public sealed class QuestObjIdPacket : ServerPacket
    {
        public int ObjectId;
        public int[] Bars;
        public override PacketId Id { get { return PacketId.QuestObjId; } }
        public override void Read(PacketReader r)
        {
            ObjectId = r.ReadInt32();
            Bars = new int[r.ReadCount(r.ReadCompressed(), 1)];
            for (int i = 0; i < Bars.Length; i++) Bars[i] = r.ReadCompressed();
        }
    }

    public sealed class DeathPacket : ServerPacket
    {
        public int AccountId, CharId;
        public string Killer;
        public long AlxpBefore = -1, AlxpAfter = -1;
        public override PacketId Id { get { return PacketId.Death; } }
        public override void Read(PacketReader r)
        {
            AccountId = r.ReadInt32(); CharId = r.ReadInt32(); Killer = r.ReadUTF();
            if (r.Remaining >= 16) { AlxpBefore = r.ReadInt64(); AlxpAfter = r.ReadInt64(); }
        }
    }

    public sealed class ItemResultPacket : ServerPacket
    {
        public int ItemId;
        public string Data;
        public override PacketId Id { get { return PacketId.ItemResult; } }
        public override void Read(PacketReader r) { ItemId = r.ReadInt32(); Data = r.ReadUTF(); }
    }

    public sealed class GetTextInputPacket : ServerPacket
    {
        public string Name, Action;
        public override PacketId Id { get { return PacketId.GetTextInput; } }
        public override void Read(PacketReader r) { Name = r.ReadUTF(); Action = r.ReadUTF(); }
    }

    public static class ServerPackets
    {
        private static readonly Dictionary<PacketId, Func<ServerPacket>> factories = new Dictionary<PacketId, Func<ServerPacket>>
        {
            { PacketId.Failure, () => new FailurePacket() },
            { PacketId.MapInfo, () => new MapInfoPacket() },
            { PacketId.Create_Success, () => new CreateSuccessPacket() },
            { PacketId.Update, () => new UpdatePacket() },
            { PacketId.New_Tick, () => new NewTickPacket() },
            { PacketId.Ping, () => new PingPacket() },
            { PacketId.Goto, () => new GotoPacket() },
            { PacketId.Reconnect, () => new ReconnectPacket() },
            { PacketId.Text, () => new TextPacket() },
            { PacketId.Death, () => new DeathPacket() },
            { PacketId.QuestObjId, () => new QuestObjIdPacket() },
            { PacketId.MultiShoot, () => new MultiShootPacket() },
            { PacketId.AllyShoot, () => new AllyShootPacket() },
            { PacketId.ShowEffect, () => new ShowEffectPacket() },
            { PacketId.AOE, () => new AOEPacket() },
            { PacketId.Shoot, () => new ShootPacket() },
            { PacketId.Damage, () => new DamagePacket() },
            { PacketId.Notification, () => new NotificationPacket() },
            { PacketId.TypedNotification, () => new TypedNotificationPacket() },
            { PacketId.MissionProgress, () => new MissionProgressPacket() },
            { PacketId.BuyResult, () => new BuyResultPacket() },
            { PacketId.TradeRequested, () => new TradeRequestedPacket() },
            { PacketId.TradeStart, () => new TradeStartPacket() },
            { PacketId.TradeChanged, () => new TradeChangedPacket() },
            { PacketId.TradeAccepted, () => new TradeAcceptedPacket() },
            { PacketId.TradeDone, () => new TradeDonePacket() },
            { PacketId.MarketTradeResult, () => new MarketTradeResultPacket() },
            { PacketId.VaultContent, () => new VaultContentPacket() },
            { PacketId.PotionContent, () => new PotionContentPacket() },
            { PacketId.GiftContent, () => new GiftContentPacket() },
            { PacketId.ForgeResult, () => new ForgeResultPacket() },
            { PacketId.ForgeUnlockedBlueprints, () => new ForgeUnlockedBlueprintsPacket() },
            { PacketId.ForgeState, () => new ForgeStatePacket() },
            { PacketId.ForgeChestContent, () => new ForgeChestContentPacket() },
            { PacketId.ChestContents, () => new ChestContentsPacket() },
            { PacketId.ChestResult, () => new ChestResultPacket() },
            { PacketId.HatchPet, () => new HatchPetPacket() },
            { PacketId.ActivePet, () => new ActivePetPacket() },
            { PacketId.PetYardUpdate, () => new PetYardUpdatePacket() },
            { PacketId.EvolvedPet, () => new EvolvedPetPacket() },
            { PacketId.DeletePet, () => new DeletePetPacket() },
            { PacketId.NewAbility, () => new NewAbilityPacket() },
            { PacketId.PetUpgradeResult, () => new PetUpgradeResultPacket() },
            { PacketId.SkinResult, () => new SkinResultPacket() },
            { PacketId.WardrobeTabsState, () => new WardrobeTabsStatePacket() },
            { PacketId.OwnedEmotes, () => new OwnedEmotesPacket() },
            { PacketId.ShopResult, () => new ShopResultPacket() },
            { PacketId.Accelerators, () => new AcceleratorsPacket() },
            { PacketId.EmoteShow, () => new EmoteShowPacket() },
            { PacketId.EnchantState, () => new EnchantStatePacket() },
            { PacketId.EnchantResult, () => new EnchantResultPacket() },
            { PacketId.KeyRefineResult, () => new KeyRefineResultPacket() },
            { PacketId.DungeonEvents, () => new DungeonEventsPacket() },
            { PacketId.QuestFetchResponse, () => new QuestFetchResponsePacket() },
            { PacketId.QuestRedeemResponse, () => new QuestRedeemResponsePacket() },
            { PacketId.LoginCalendar, () => new LoginCalendarPacket() },
            { PacketId.AccountLevelRewardResult, () => new AccountLevelRewardResultPacket() },
            { PacketId.ClaimMissionResult, () => new ClaimMissionResultPacket() },
            { PacketId.MissionList, () => new MissionListPacket() },
            { PacketId.SeasonState, () => new SeasonStatePacket() },
            { PacketId.PluginEffect, () => new PluginEffectPacket() },
            { PacketId.ShotsEnded, () => new ShotsEndedPacket() },
            { PacketId.PluginLook, () => new PluginLookPacket() },
            { PacketId.PluginPanel, () => new PluginPanelPacket() },
            { PacketId.PluginBeneath, () => new PluginBeneathPacket() },
            { PacketId.PluginMusic, () => new PluginMusicPacket() },
            { PacketId.PluginTrail, () => new PluginTrailPacket() },
            { PacketId.ClaimBattlePassResult, () => new ClaimPassResultPacket() },
            { PacketId.CustomizeResult, () => new CustomizeResultPacket() },
            { PacketId.EntranceResult, () => new EntranceResultPacket() },
            { PacketId.InvitedToParty, () => new InvitedToPartyPacket() },
            { PacketId.PartyInfo, () => new PartyInfoPacket() },
            { PacketId.InvitedToGuild, () => new InvitedToGuildPacket() },
            { PacketId.CreateGuildResult, () => new CreateGuildResultPacket() },
            { PacketId.NameResult, () => new NameResultPacket() },
            { PacketId.AccountList, () => new AccountListPacket() },
            { PacketId.InvResult, () => new InvResultPacket() },
            { PacketId.PlaySound, () => new PlaySoundPacket() },
            { PacketId.ItemResult, () => new ItemResultPacket() },
            { PacketId.GetTextInput, () => new GetTextInputPacket() },
        };

        public static ServerPacket Create(PacketId id)
        {
            Func<ServerPacket> f;
            return factories.TryGetValue(id, out f) ? f() : null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
