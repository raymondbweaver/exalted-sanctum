using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.networking.svrPackets;
using db;

namespace wServer.logic.behaviors
{
    internal class KitchenThrows : Behavior
    {
        internal struct Throw
        {
            public int AtMs;
            public string Child;
            public float X, Y, FromY;
        }

        private const int FlyMs = 1600;
        private readonly Throw[] throws;

        public KitchenThrows(params Throw[] throws)
        {
            this.throws = throws;
        }

        internal static Throw At(int ms, string child, float x, float y, bool north)
        {
            return new Throw { AtMs = ms, Child = child, X = x, Y = y, FromY = north ? y - 5.5f : y + 5.5f };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            XmlData data = host.Manager.GameData;
            foreach (Throw t in throws)
            {
                Throw th = t;
                world.Timers.Add(new WorldTimer(th.AtMs, (w, _) =>
                {
                    if (w != world || host.Owner != world) return;
                    ushort type = data.IdToObjectType[th.Child];
                    w.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.BeachBall,
                        Color = new ARGB(type),
                        TargetId = host.Id,
                        PosA = new Position { X = th.X, Y = th.Y },
                        PosB = new Position { X = th.X, Y = th.FromY },
                        Duration = FlyMs / 1000f
                    }, null);
                    w.Timers.Add(new WorldTimer(FlyMs, (w2, __) =>
                    {
                        Entity e = Entity.Resolve(w2.Manager, type);
                        e.Move(th.X, th.Y);
                        w2.EnterWorld(e);
                    }));
                }));
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal static class KitchenClassLoot
    {
        internal static readonly string[] Chests =
        {
            "Kitchen Loot Chest Staff", "Kitchen Loot Chest Sword", "Kitchen Loot Chest Bow", "Kitchen Loot Chest Katana",
            "Kitchen Loot Chest Wand", "Kitchen Loot Chest Dagger"
        };
        internal static readonly string[] CaptainBags = { "Kitchen Captain Loot", "Kitchen Captain Loot Heavy", "Kitchen Captain Loot Leather" };

        internal static ushort? Pick(RealmManager manager, Player player, string[] ids, int itemSlot, int playerSlot)
        {
            if (player.SlotTypes == null || player.SlotTypes.Length <= playerSlot) return null;
            int wanted = player.SlotTypes[playerSlot];
            foreach (string id in ids)
            {
                ushort type;
                if (!manager.GameData.IdToObjectType.TryGetValue(id, out type)) continue;
                var eq = manager.GameData.ObjectTypeToElement[type].Element("Equipment");
                if (eq == null) continue;
                ushort[] items = Utils.FromCommaSepString16(eq.Value);
                if (items.Length <= itemSlot || items[itemSlot] == 0xffff) continue;
                Item item;
                if (manager.GameData.Items.TryGetValue(items[itemSlot], out item) && item.SlotType == wanted) return type;
            }
            return null;
        }

        internal static void Place(World world, Player player, ushort type, float x, float y, int? lifeMs)
        {
            var c = new Container(world.Manager, type, lifeMs, lifeMs != null) { BagOwners = new[] { player.AccountId } };
            c.Move(x, y);
            world.EnterWorld(c);
        }
    }

    internal class KitchenCaptainLoot : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            XmlData data = host.Manager.GameData;
            if (world == null) return;
            foreach (Player p in world.Players.Values.ToArray())
            {
                ushort? bag = KitchenClassLoot.Pick(world.Manager, p, KitchenClassLoot.CaptainBags, 0, 2);
                if (bag != null) KitchenClassLoot.Place(world, p, bag.Value, host.X, host.Y, 60 * 1000);
            }
        }
    }

    internal class KitchenDone : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(host.Owner is wServer.realm.worlds.Kitchen)) return;
            foreach (Player p in host.Owner.Players.Values.ToArray())
                p.ReachTutorialStage(Player.StageKitchen);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
