using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using db;

namespace wServer.realm.entities
{
    public class Container : StaticObject, IContainer
    {
        public Container(RealmManager manager, ushort objType, int? life, bool dying, bool permanent = false)
            : base(manager, objType, life, false, dying, false)
        {
            Inventory = new Inventory();
            SlotTypes = new int[12];
            BagOwners = new int[0];
            Permanent = permanent;

            for (int i = 0; i < SlotTypes.Length; i++)
                if (SlotTypes[i] == 0) SlotTypes[i] = 10;

            XElement node = manager.GameData.ObjectTypeToElement[ObjectType];
            SlotTypes = Utils.FromCommaSepString32(node.Element("SlotTypes").Value);
            TakesNormal = node.Element("CanPutNormalObjects") != null;
            TakesSoulbound = node.Element("CanPutSoulboundObjects") != null;
            IsLootBag = node.Element("Loot") != null;
            XElement eq = node.Element("Equipment");
            if (eq != null)
            {
                Item[] inv =
                    Utils.FromCommaSepString16(eq.Value)
                        .Select(_ => _ == 0xffff ? null : manager.GameData.Items[_])
                        .ToArray();
                Array.Resize(ref inv, 12);
                Inventory.SetItems(inv);
            }
        }

        public Container(RealmManager manager, ushort id, bool permanent = false)
            : this(manager, id, null, false, permanent)
        {
        }

        public int[] BagOwners { get; set; }

        public bool TakesNormal { get; private set; }
        public bool TakesSoulbound { get; private set; }
        public bool IsLootBag { get; private set; }

        public bool RefusesSoulbound { get { return TakesNormal && !TakesSoulbound; } }
        public bool Permanent { get; set; }
        public int[] SlotTypes { get; private set; }
        public Inventory Inventory { get; private set; }

        protected void Resize(int n)
        {
            var items = new Item[n];
            var datas = new db.ItemData[n];
            for (int i = 0; i < Math.Min(n, Inventory.Length); i++)
            {
                items[i] = Inventory[i];
                datas[i] = Inventory.Data[i];
            }
            Inventory = new Inventory(items, datas);
            SlotTypes = new int[n];
        }

        protected virtual bool SlotsAsStats { get { return true; } }

        public virtual bool Accepts(Item item) { return true; }

        public virtual string Refusal { get { return "You can only store Potions here!"; } }

        private readonly db.ItemData.JsonCache[] invJson = Player.NewJsonCaches(8);

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            if (!SlotsAsStats)
            {
                base.ExportStats(stats);
                return;
            }
            stats[StatsType.Inventory0] = StatBox.Int((Inventory[0] != null ? Inventory[0].ObjectType : -1));
            stats[StatsType.Inventory1] = StatBox.Int((Inventory[1] != null ? Inventory[1].ObjectType : -1));
            stats[StatsType.Inventory2] = StatBox.Int((Inventory[2] != null ? Inventory[2].ObjectType : -1));
            stats[StatsType.Inventory3] = StatBox.Int((Inventory[3] != null ? Inventory[3].ObjectType : -1));
            stats[StatsType.Inventory4] = StatBox.Int((Inventory[4] != null ? Inventory[4].ObjectType : -1));
            stats[StatsType.Inventory5] = StatBox.Int((Inventory[5] != null ? Inventory[5].ObjectType : -1));
            stats[StatsType.Inventory6] = StatBox.Int((Inventory[6] != null ? Inventory[6].ObjectType : -1));
            stats[StatsType.Inventory7] = StatBox.Int((Inventory[7] != null ? Inventory[7].ObjectType : -1));

            for (int i = 0; i < 8; i++)
                stats[(StatsType)((int)StatsType.InvData0 + i)] = invJson[i].Get(Inventory.Data[i]);

            if (!Permanent)
                stats[StatsType.OwnerAccountId] = StatBox.Int(BagOwners.Length == 1 ? BagOwners[0] : -1);
            base.ExportStats(stats);
        }

        public override void Tick(RealmTime time)
        {
            if (ObjectType == 0x504 || Permanent)
                return;
            bool hasItem = false;
            for (int i = 0; i < Inventory.Length; i++)
                if (Inventory[i] != null)
                {
                    hasItem = true;
                    break;
                }
            if (!hasItem)
                Owner.LeaveWorld(this);
            base.Tick(time);
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            return false;
        }

        internal Container CopyForSwap()
        {
            var bag = new Container(Manager, ObjectType, Vulnerable ? HP : (int?)null, Dying) { BagOwners = BagOwners, Size = Size };
            bag.TakeClockFrom(this);
            for (int i = 0; i < Math.Min(Inventory.Length, bag.Inventory.Length); i++)
            {
                bag.Inventory[i] = Inventory[i];
                bag.Inventory.Data[i] = Inventory.Data[i];
            }
            return bag;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
