using System;
using System.Linq;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool ChangeObject(Item item, ActivateEffect eff)
        {
            var areas = (eff.OnlyInArea ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(a => a.Trim()).ToArray();
            if (areas.Length > 0 && !areas.Contains(Owner.Name))
            {
                SendError("This item can only be used in " + string.Join(" or ", areas) + ".");
                return false;
            }
            ushort targetType, newType;
            if (eff.TargetId == null || eff.NewId == null || !Manager.GameData.IdToObjectType.TryGetValue(eff.TargetId, out targetType) ||
                !Manager.GameData.IdToObjectType.TryGetValue(eff.NewId, out newType))
            {
                SendError("This item cannot be used here yet.");
                return false;
            }
            float radius = eff.Radius > 0 ? eff.Radius : 25;
            Entity target = Owner.StaticObjects.Values.Where(o => o.ObjectType == targetType && o.Dist(this) <= radius)
                .OrderBy(o => o.Dist(this)).FirstOrDefault();
            if (target == null)
                target = Owner.Enemies.Values.Where(o => o.ObjectType == targetType && o.Dist(this) <= radius)
                    .OrderBy(o => o.Dist(this)).FirstOrDefault();
            if (target == null)
            {
                SendError("There is no " + (Manager.GameData.ObjectDescs[targetType].DisplayId ?? eff.TargetId) + " near.");
                return false;
            }

            var replacement = Resolve(Manager, newType);
            replacement.Move(target.X, target.Y);
            var oldPortal = target as Portal;
            var newPortal = replacement as Portal;
            if (newPortal != null)
            {
                newPortal.Usable = true;
                if (oldPortal != null && oldPortal.LeftMs > 0) newPortal.Open(oldPortal.LeftMs);
            }
            var world = Owner;
            world.LeaveWorld(target);
            world.EnterWorld(replacement);

            if (newPortal != null && Manager.GameData.ObjectTypeToElement[targetType].Element("LockedPortal") != null)
            {
                AnnounceUnlock(world, Manager.GameData.Portals[newType].DungeonName);
                return true;
            }

            string text = (eff.CustomString ?? (eff.NewId + " opened by")) + " " + Name;
            var notice = new NotificationPacket
            {
                Color = new ARGB(0x00FF00),
                Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"" + text + "\"}}",
                ObjectId = Id
            };
            if (eff.RetainItem)
            {
                var cellar = world as WineCellar;
                if (cellar != null) cellar.HoldRune(replacement, targetType, item, this);
                world.BroadcastPacket(new TypedNotificationPacket { Type = NoticeType.System, Flag = 2, Text = (eff.CustomString ?? eff.NewId) + " by " + Name }, null);
                world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.NovaNoAoe, TargetId = Id, PosA = new Position { X = 10 }, Color = new ARGB(0xFFFFFFFF) }, null);
                return true;
            }
            BroadcastSync(new Packet[]
            {
                notice,
                new TextPacket { BubbleTime = 0, Stars = -1, Name = "", Text = text + "." }
            });
            return true;
        }

        private void AnnounceUnlock(World world, string dungeon)
        {
            world.BroadcastPacket(new TypedNotificationPacket
            {
                Type = NoticeType.System,
                Flag = 2,
                Text = "{\"k\":\"s.dungeon_unlocked_by\",\"t\":{\"name\":\"" + dungeon + "\",\"player\":\"" + Name + "\",}}"
            }, null);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
