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
                if (oldPortal != null) newPortal.Modifiers = oldPortal.Modifiers;
                if (eff.InheritDungeonMods && Owner.Modifiers.Text.Length > 0) newPortal.Modifiers = Owner.Modifiers;
            }
            var world = Owner;
            world.LeaveWorld(target);
            world.EnterWorld(replacement);

            if (newPortal != null && (eff.CustomString == null || Manager.GameData.ObjectTypeToElement[targetType].Element("LockedPortal") != null))
            {
                AnnounceUnlock(world, Manager.GameData.Portals[newType].DungeonName);
                return true;
            }

            if (eff.RetainItem)
            {
                var cellar = world as WineCellar;
                if (cellar != null) cellar.HoldRune(replacement, targetType, item, this);
            }
            AnnounceByPlayer(world, eff.CustomString ?? Manager.GameData.ObjectDescs[newType].DisplayId ?? eff.NewId);
            if (eff.RetainItem)
                world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.NovaNoAoe, TargetId = Id, PosA = new Position { X = 10 }, Color = new ARGB(0xFFFFFFFF) }, null);
            return true;
        }

        private void AnnounceByPlayer(World world, string what)
        {
            world.BroadcastPacket(new TypedNotificationPacket
            {
                Type = NoticeType.System,
                Flag = 2,
                Text = "{\"k\":\"s.something_by_player\",\"t\":{\"name\":\"" + what + "\",\"player\":\"" + Name + "\",}}"
            }, null);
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
