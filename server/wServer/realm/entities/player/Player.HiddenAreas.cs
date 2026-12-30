using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.terrain;

namespace wServer.realm.entities
{
    public partial class Player
    {
        internal bool Withheld(Entity e)
        {
            var hidden = Owner?.Hidden;
            return hidden != null && e != this && hidden.At(e.X, e.Y);
        }

        internal void HiddenChanged(List<IntPoint> squares, bool hide)
        {
            if (Owner == null || tiles == null) return;
            lastScanX = -1;
            fillX = -1;
            scannedMap = null;
            seenPlayersVersion = -1;
            if (hide)
            {
                var ids = new List<int>();
                var list = new List<UpdatePacket.TileData>();
                foreach (var i in squares)
                {
                    SentStatic was;
                    if (clientStatic.TryGetValue(i, out was)) { ids.Add(was.ObjId); clientStatic.Remove(i); }
                    if (tiles[i.X, i.Y] == 0) continue;
                    tiles[i.X, i.Y] = 0;
                    list.Add(new UpdatePacket.TileData { X = (short)i.X, Y = (short)i.Y, Tile = (Tile)0xff });
                }
                if (ids.Count > 0) client.SendPacket(new UpdatePacket { Tiles = new UpdatePacket.TileData[0], NewObjects = new ObjectDef[0], RemovedObjectIds = ids.ToArray() });
                if (list.Count > 0) client.SendPacket(new UpdatePacket { Tiles = list.ToArray(), NewObjects = new ObjectDef[0], RemovedObjectIds = new int[0] });
            }
            if (toldBars != null) TellQuest();
        }

        internal Packet Shown(Packet packet, plugins.HiddenAreas hidden)
        {
            switch (packet)
            {
                case UpdatePacket _:
                case NewTickPacket _:
                case PluginEffectPacket _:
                case PluginLookPacket _:
                case PluginBeneathPacket _:
                case PluginTrailPacket _:
                case PluginMusicPacket _:
                case PluginPanelPacket _: return packet;
                case ShotsEndedPacket p: return p.Without(owner => IsWithheld(owner, hidden));
                case MultiShootPacket p: return hidden.At(p.Position) || IsWithheld(p.OwnerId, hidden) ? null : p;
                case AllyShootPacket p: return p.OwnerId != Id && (hidden.At(p.Position) || IsWithheld(p.OwnerId, hidden)) ? null : p;
                case ShootPacket p: return p.OwnerId != Id && (hidden.At(p.Position) || IsWithheld(p.OwnerId, hidden)) ? null : p;
                case AOEPacket p: return hidden.At(p.Position) ? null : p;
                case GotoPacket p: return p.ObjectId != Id && (hidden.At(p.Position) || IsWithheld(p.ObjectId, hidden)) ? null : p;
                case ShowEffectPacket p: return IsWithheld(p.TargetId, hidden) || EffectIn(p, hidden) ? null : p;
                case NotificationPacket p: return IsWithheld(p.ObjectId, hidden) ? null : p;
                case PlaySoundPacket p: return IsWithheld(p.OwnerId, hidden) ? null : p;
                case EmoteShowPacket p: return IsWithheld(p.ObjectId, hidden) ? null : p;
                case DamagePacket p:
                    if (IsWithheld(p.TargetId, hidden)) return null;
                    return !IsWithheld(p.ObjectId, hidden) ? p : new DamagePacket
                    {
                        TargetId = p.TargetId, Effects = p.Effects, Damage = p.Damage, Killed = p.Killed, ArmorPierce = p.ArmorPierce, BulletId = p.BulletId, ObjectId = 0
                    };
                case TextPacket p:
                    if (!IsWithheld(p.ObjectId, hidden)) return p;
                    if (!(Owner?.GetEntity(p.ObjectId) is Player)) return null;
                    return new TextPacket
                    {
                        Name = p.Name, ObjectId = -1, Stars = p.Stars, BubbleTime = 0, Recipient = p.Recipient, Text = p.Text, CleanText = p.CleanText
                    };
                case QuestObjIdPacket p:
                    if (!IsWithheld(p.ObjectID, hidden) && !p.Bars.Any(b => IsWithheld(b, hidden))) return p;
                    return new QuestObjIdPacket { ObjectID = IsWithheld(p.ObjectID, hidden) ? -1 : p.ObjectID, Bars = p.Bars.Where(b => !IsWithheld(b, hidden)).ToArray() };
                default: return packet;
            }
        }

        private bool IsWithheld(int id, plugins.HiddenAreas hidden)
        {
            if (id <= 0 || id == Id) return false;
            var w = Owner;
            if (w == null) return false;
            var e = w.GetEntity(id);
            Entity pet;
            if (e == null && w.Pets.TryGetValue(id, out pet)) e = pet;
            if (e != null) return hidden.At(e.X, e.Y);
            if (!LogicTicker.IsLogicThread) return true;
            foreach (var held in clientEntities) if (held.Id == id) return hidden.At(held.X, held.Y);
            foreach (var held in clientStatic.Values) if (held.ObjId == id) return false;
            return true;
        }

        private static bool EffectIn(ShowEffectPacket p, plugins.HiddenAreas hidden)
        {
            switch (p.EffectType)
            {
                case EffectType.Teleport:
                case EffectType.Stream:
                case EffectType.Throw:
                case EffectType.Trail:
                case EffectType.Diffuse:
                case EffectType.Flow:
                case EffectType.Concentrate:
                case EffectType.BeachBall:
                    return Place(p.PosA, hidden) || Place(p.PosB, hidden);
                case EffectType.Lightning:
                case EffectType.BlastWave:
                case EffectType.Summon:
                    return Place(p.PosA, hidden);
                default: return false;
            }
        }

        private static bool Place(Position p, plugins.HiddenAreas hidden) { return (p.X > 0 || p.Y > 0) && hidden.At(p); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
