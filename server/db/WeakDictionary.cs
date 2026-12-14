using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

namespace db
{
public class WeakReference<T> : WeakReference where T : class
{
    protected WeakReference(T target)
        : base(target, false)
    {
    }

    public new T Target
    {
        get { return (T) base.Target; }
    }

    public static WeakReference<T> Create(T target)
    {
        if (target == null)
            return WeakNullReference<T>.Singleton;

        return new WeakReference<T>(target);
    }
}

internal class WeakNullReference<T> : WeakReference<T> where T : class
{
    public static readonly WeakNullReference<T> Singleton = new WeakNullReference<T>();

    private WeakNullReference() : base(null)
    {
    }

    public override bool IsAlive
    {
        get { return true; }
    }
}

internal sealed class WeakKeyReference<T> : WeakReference<T> where T : class
{
    public readonly int HashCode;

    public WeakKeyReference(T key, WeakKeyComparer<T> comparer)
        : base(key)
    {
        HashCode = comparer.GetHashCode(key);
    }
}

internal sealed class WeakKeyComparer<T> : IEqualityComparer<object>
    where T : class
{
    private readonly IEqualityComparer<T> comparer;

    internal WeakKeyComparer(IEqualityComparer<T> comparer)
    {
        if (comparer == null)
            comparer = EqualityComparer<T>.Default;

        this.comparer = comparer;
    }

    public int GetHashCode(object obj)
    {
        var weakKey = obj as WeakKeyReference<T>;
        if (weakKey != null) return weakKey.HashCode;
        return comparer.GetHashCode((T) obj);
    }

    public new bool Equals(object x, object y)
    {
        bool xIsDead, yIsDead;
        T first = GetTarget(x, out xIsDead);
        T second = GetTarget(y, out yIsDead);

        if (xIsDead)
            return yIsDead ? x == y : false;

        if (yIsDead)
            return false;

        return comparer.Equals(first, second);
    }

    private static T GetTarget(object obj, out bool isDead)
    {
        var wref = obj as WeakKeyReference<T>;
        T target;
        if (wref != null)
        {
            target = wref.Target;
            isDead = !wref.IsAlive;
        }
        else
        {
            target = (T) obj;
            isDead = false;
        }
        return target;
    }
}

[DebuggerDisplay("Count = {Count}")]
[DebuggerTypeProxy(PREFIX + "DictionaryDebugView`2" + SUFFIX)]
public abstract class BaseDictionary<TKey, TValue> : IDictionary<TKey, TValue>
{
    private const string PREFIX = "System.Collections.Generic.Mscorlib_";
    private const string SUFFIX = ",mscorlib,Version=2.0.0.0,Culture=neutral,PublicKeyToken=b77a5c561934e089";

    private KeyCollection keys;
    private ValueCollection values;

    public abstract int Count { get; }
    public abstract void Clear();
    public abstract void Add(TKey key, TValue value);
    public abstract bool ContainsKey(TKey key);
    public abstract bool Remove(TKey key);
    public abstract bool TryGetValue(TKey key, out TValue value);
    public abstract IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator();

    public bool IsReadOnly
    {
        get { return false; }
    }

    public ICollection<TKey> Keys
    {
        get
        {
            if (keys == null)
                keys = new KeyCollection(this);

            return keys;
        }
    }

    public ICollection<TValue> Values
    {
        get
        {
            if (values == null)
                values = new ValueCollection(this);

            return values;
        }
    }

    public TValue this[TKey key]
    {
        get
        {
            TValue value;
            if (!TryGetValue(key, out value))
                throw new KeyNotFoundException();

            return value;
        }
        set { SetValue(key, value); }
    }

    public void Add(KeyValuePair<TKey, TValue> item)
    {
        Add(item.Key, item.Value);
    }

    public bool Contains(KeyValuePair<TKey, TValue> item)
    {
        TValue value;
        if (!TryGetValue(item.Key, out value))
            return false;

        return EqualityComparer<TValue>.Default.Equals(value, item.Value);
    }

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        Copy(this, array, arrayIndex);
    }

    public bool Remove(KeyValuePair<TKey, TValue> item)
    {
        if (!Contains(item))
            return false;

        return Remove(item.Key);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    protected abstract void SetValue(TKey key, TValue value);

    private static void Copy<T>(ICollection<T> source, T[] array, int arrayIndex)
    {
        if (array == null)
            throw new ArgumentNullException("array");

        if (arrayIndex < 0 || arrayIndex > array.Length)
            throw new ArgumentOutOfRangeException("arrayIndex");

        if ((array.Length - arrayIndex) < source.Count)
            throw new ArgumentException("Destination array is not large enough. Check array.Length and arrayIndex.");

        foreach (T item in source)
            array[arrayIndex++] = item;
    }

    private abstract class Collection<T> : ICollection<T>
    {
        protected readonly IDictionary<TKey, TValue> dictionary;

        protected Collection(IDictionary<TKey, TValue> dictionary)
        {
            this.dictionary = dictionary;
        }

        public int Count
        {
            get { return dictionary.Count; }
        }

        public bool IsReadOnly
        {
            get { return true; }
        }

        public void CopyTo(T[] array, int arrayIndex)
        {
            Copy(this, array, arrayIndex);
        }

        public virtual bool Contains(T item)
        {
            foreach (T element in this)
                if (EqualityComparer<T>.Default.Equals(element, item))
                    return true;
            return false;
        }

        public IEnumerator<T> GetEnumerator()
        {
            foreach (var pair in dictionary)
                yield return GetItem(pair);
        }

        public bool Remove(T item)
        {
            throw new NotSupportedException("Collection is read-only.");
        }

        public void Add(T item)
        {
            throw new NotSupportedException("Collection is read-only.");
        }

        public void Clear()
        {
            throw new NotSupportedException("Collection is read-only.");
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        protected abstract T GetItem(KeyValuePair<TKey, TValue> pair);
    }

    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(PREFIX + "DictionaryKeyCollectionDebugView`2" + SUFFIX)]
    private class KeyCollection : Collection<TKey>
    {
        public KeyCollection(IDictionary<TKey, TValue> dictionary)
            : base(dictionary)
        {
        }

        protected override TKey GetItem(KeyValuePair<TKey, TValue> pair)
        {
            return pair.Key;
        }

        public override bool Contains(TKey item)
        {
            return dictionary.ContainsKey(item);
        }
    }

    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(PREFIX + "DictionaryValueCollectionDebugView`2" + SUFFIX)]
    private class ValueCollection : Collection<TValue>
    {
        public ValueCollection(IDictionary<TKey, TValue> dictionary)
            : base(dictionary)
        {
        }

        protected override TValue GetItem(KeyValuePair<TKey, TValue> pair)
        {
            return pair.Value;
        }
    }
}

public sealed class WeakDictionary<TKey, TValue> : BaseDictionary<TKey, TValue>
    where TKey : class
{
    private readonly WeakKeyComparer<TKey> comparer;
    private readonly Dictionary<object, TValue> dictionary;

    public WeakDictionary()
        : this(0, null)
    {
    }

    public WeakDictionary(int capacity)
        : this(capacity, null)
    {
    }

    public WeakDictionary(IEqualityComparer<TKey> comparer)
        : this(0, comparer)
    {
    }

    public WeakDictionary(int capacity, IEqualityComparer<TKey> comparer)
    {
        this.comparer = new WeakKeyComparer<TKey>(comparer);
        dictionary = new Dictionary<object, TValue>(capacity, this.comparer);
    }

    public override int Count
    {
        get { return dictionary.Count; }
    }

    public override void Add(TKey key, TValue value)
    {
        if (key == null) throw new ArgumentNullException("key");
        WeakReference<TKey> weakKey = new WeakKeyReference<TKey>(key, comparer);
        dictionary.Add(weakKey, value);
    }

    public override bool ContainsKey(TKey key)
    {
        return dictionary.ContainsKey(key);
    }

    public override bool Remove(TKey key)
    {
        return dictionary.Remove(key);
    }

    public override bool TryGetValue(TKey key, out TValue value)
    {
        TValue weakValue;
        if (dictionary.TryGetValue(key, out weakValue))
        {
            value = weakValue;
            return true;
        }
        value = default(TValue);
        return false;
    }

    protected override void SetValue(TKey key, TValue value)
    {
        WeakReference<TKey> weakKey = new WeakKeyReference<TKey>(key, comparer);
        dictionary[weakKey] = value;
    }

    public override void Clear()
    {
        dictionary.Clear();
    }

    public override IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        foreach (var kvp in dictionary)
        {
            var weakKey = (WeakReference<TKey>) (kvp.Key);
            TValue value = kvp.Value;
            TKey key = weakKey.Target;
            if (weakKey.IsAlive)
                yield return new KeyValuePair<TKey, TValue>(key, value);
        }
    }

    public void RemoveCollectedEntries()
    {
        List<object> toRemove = null;
        foreach (var pair in dictionary)
        {
            var weakKey = (WeakReference<TKey>) (pair.Key);

            if (!weakKey.IsAlive)
            {
                if (toRemove == null)
                    toRemove = new List<object>();
                toRemove.Add(weakKey);
            }
        }

        if (toRemove != null)
        {
            foreach (object key in toRemove)
                dictionary.Remove(key);
        }
    }
}
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
