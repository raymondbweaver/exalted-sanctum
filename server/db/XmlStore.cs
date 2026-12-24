using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace db
{
public class XmlStore : IDictionary<ushort, XElement>
{
    private readonly Dictionary<ushort, byte[]> text = new Dictionary<ushort, byte[]>();

    private sealed class Cached
    {
        public ushort Key;
        public XElement Value;
    }

    private readonly Cached[] cache = new Cached[256];

    internal void Set(ushort type, XElement elem)
    {
        text[type] = Encoding.UTF8.GetBytes(Text(elem));
        cache[type & 0xff] = null;
    }

    private StringBuilder written;
    private XmlWriter writer;
    private string Text(XElement elem)
    {
        if (writer == null)
        {
            written = new StringBuilder(4096);
            writer = XmlWriter.Create(written, new XmlWriterSettings { OmitXmlDeclaration = true, ConformanceLevel = ConformanceLevel.Fragment });
        }
        written.Clear();
        elem.WriteTo(writer);
        writer.Flush();
        return written.ToString();
    }

    internal void DoneSetting() { writer = null; written = null; }

    private static XElement Parse(byte[] bytes)
    {
        using (var stream = new MemoryStream(bytes, false))
            return XElement.Load(stream);
    }

    private XElement Get(ushort type, byte[] bytes)
    {
        var c = cache[type & 0xff];
        if (c != null && c.Key == type) return c.Value;
        var e = Parse(bytes);
        cache[type & 0xff] = new Cached { Key = type, Value = e };
        return e;
    }

    public XElement this[ushort key]
    {
        get
        {
            byte[] bytes;
            if (!text.TryGetValue(key, out bytes)) throw new KeyNotFoundException("no element of type 0x" + key.ToString("x4"));
            return Get(key, bytes);
        }
        set { throw new NotSupportedException(); }
    }

    public bool TryGetValue(ushort key, out XElement value)
    {
        byte[] bytes;
        if (!text.TryGetValue(key, out bytes)) { value = null; return false; }
        value = Get(key, bytes);
        return true;
    }

    public bool ContainsKey(ushort key) { return text.ContainsKey(key); }
    public int Count { get { return text.Count; } }
    public bool IsReadOnly { get { return true; } }
    public ICollection<ushort> Keys { get { return text.Keys; } }

    public ICollection<XElement> Values
    {
        get
        {
            var list = new List<XElement>(text.Count);
            foreach (var kv in text) list.Add(Parse(kv.Value));
            return list;
        }
    }

    public List<XElement> ValuesContaining(string needle)
    {
        var bytes = Encoding.UTF8.GetBytes(needle);
        var list = new List<XElement>();
        foreach (var kv in text)
            if (kv.Value.AsSpan().IndexOf(bytes) >= 0) list.Add(Parse(kv.Value));
        return list;
    }

    public IEnumerator<KeyValuePair<ushort, XElement>> GetEnumerator()
    {
        foreach (var kv in text) yield return new KeyValuePair<ushort, XElement>(kv.Key, Parse(kv.Value));
    }

    IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }

    public bool Contains(KeyValuePair<ushort, XElement> item) { return text.ContainsKey(item.Key); }

    public void CopyTo(KeyValuePair<ushort, XElement>[] array, int arrayIndex)
    {
        foreach (var kv in this) array[arrayIndex++] = kv;
    }

    public void Add(ushort key, XElement value) { throw new NotSupportedException(); }
    public void Add(KeyValuePair<ushort, XElement> item) { throw new NotSupportedException(); }
    public bool Remove(ushort key) { throw new NotSupportedException(); }
    public bool Remove(KeyValuePair<ushort, XElement> item) { throw new NotSupportedException(); }
    public void Clear() { throw new NotSupportedException(); }
}
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
