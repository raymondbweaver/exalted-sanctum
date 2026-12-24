using db;
using System;
using System.Collections;
using System.Collections.Generic;

namespace wServer.realm
{
    public interface IContainer
    {
        int[] SlotTypes { get; }
        Inventory Inventory { get; }
    }

    public class Inventory : IEnumerable<Item>
    {
        private Item[] items;

        public Inventory() : this(new Item[12], new ItemData[12])
        {
        }

        public Inventory(Item[] items, ItemData[] datas)
        {
            this.items = items;
            this.Data = datas;
        }

        public ItemData[] Data { get; set; }

        public int Length
        {
            get { return items.Length; }
        }

        public Item this[int index]
        {
            get { return items[index]; }
            set
            {
                if (items[index] != value)
                {
                    items[index] = value;
                    if (InventoryChanged != null)
                        InventoryChanged(this, EventArgs.Empty);
                }
            }
        }

        public IEnumerator<Item> GetEnumerator()
        {
            return ((IEnumerable<Item>) items).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return items.GetEnumerator();
        }

        public void SetItems(Item[] items)
        {
            this.items = items;
            if (InventoryChanged != null)
                InventoryChanged(this, EventArgs.Empty);
        }

        public event EventHandler InventoryChanged;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
