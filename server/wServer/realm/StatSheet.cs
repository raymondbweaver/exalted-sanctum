using System;
using System.Collections;
using System.Collections.Generic;

namespace wServer.realm
{
    internal sealed class StatSheet : IDictionary<StatsType, object>
    {
        private readonly short[] place = new short[256];
        private readonly KeyValuePair<StatsType, object>[] list = new KeyValuePair<StatsType, object>[256];

        public int Count { get; private set; }
        public KeyValuePair<StatsType, object> this[int at] { get { return list[at]; } }

        public object this[StatsType key]
        {
            get
            {
                int p = place[(byte) key];
                if (p == 0) throw new KeyNotFoundException("No stat " + key);
                return list[p - 1].Value;
            }
            set
            {
                int p = place[(byte) key];
                if (p == 0) place[(byte) key] = (short) (p = ++Count);
                list[p - 1] = new KeyValuePair<StatsType, object>(key, value);
            }
        }

        public void Clear()
        {
            for (int k = 0; k < Count; k++) place[(byte) list[k].Key] = 0;
            Array.Clear(list, 0, Count);
            Count = 0;
        }

        public KeyValuePair<StatsType, object>[] ToArray()
        {
            var all = new KeyValuePair<StatsType, object>[Count];
            Array.Copy(list, all, Count);
            return all;
        }

        public bool ContainsKey(StatsType key) { return place[(byte) key] != 0; }

        public bool TryGetValue(StatsType key, out object value)
        {
            int p = place[(byte) key];
            value = p == 0 ? null : list[p - 1].Value;
            return p != 0;
        }

        public void Add(StatsType key, object value)
        {
            if (ContainsKey(key)) throw new ArgumentException("Stat " + key + " is in already");
            this[key] = value;
        }

        public bool Remove(StatsType key)
        {
            int p = place[(byte) key];
            if (p == 0) return false;
            place[(byte) key] = 0;
            Count--;
            for (int k = p - 1; k < Count; k++)
            {
                list[k] = list[k + 1];
                place[(byte) list[k].Key] = (short) (k + 1);
            }
            list[Count] = default(KeyValuePair<StatsType, object>);
            return true;
        }

        public IEnumerator<KeyValuePair<StatsType, object>> GetEnumerator() { for (int k = 0; k < Count; k++) yield return list[k]; }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }

        bool ICollection<KeyValuePair<StatsType, object>>.IsReadOnly { get { return false; } }
        ICollection<StatsType> IDictionary<StatsType, object>.Keys { get { return Array.ConvertAll(ToArray(), kv => kv.Key); } }
        ICollection<object> IDictionary<StatsType, object>.Values { get { return Array.ConvertAll(ToArray(), kv => kv.Value); } }
        void ICollection<KeyValuePair<StatsType, object>>.Add(KeyValuePair<StatsType, object> item) { Add(item.Key, item.Value); }
        bool ICollection<KeyValuePair<StatsType, object>>.Contains(KeyValuePair<StatsType, object> item) { object v; return TryGetValue(item.Key, out v) && Equals(v, item.Value); }
        bool ICollection<KeyValuePair<StatsType, object>>.Remove(KeyValuePair<StatsType, object> item) { throw new NotSupportedException(); }
        void ICollection<KeyValuePair<StatsType, object>>.CopyTo(KeyValuePair<StatsType, object>[] array, int at) { Array.Copy(list, 0, array, at, Count); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
