using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml.Linq;

namespace ExaltedSanctum.Game
{
    public static class DataCache
    {
        private const int Magic = 0x43445345, Format = 1;

        public static string KeyOf(string[] names, byte[][] bytes, string stamp)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < names.Length; i++)
            {
                h = Mix(h, StableHash(names[i]));
                byte[] b = bytes[i];
                if (b == null) { h = Mix(h, 0xFFFFFFFFUL); continue; }
                h = Mix(h, (ulong)b.Length);
                var words = MemoryMarshal.Cast<byte, ulong>(new ReadOnlySpan<byte>(b));
                for (int w = 0; w < words.Length; w++) h = Mix(h, words[w]);
                for (int t = words.Length * 8; t < b.Length; t++) h = Mix(h, b[t]);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2:x16}|{3}", Format, stamp, h, names.Length);
        }

        public static string KeyOfBuild(string[] names, string stamp)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < names.Length; i++) h = Mix(h, StableHash(names[i]));
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|packs {2:x16}|{3}", Format, stamp, h, names.Length);
        }

        private static ulong Mix(ulong h, ulong v)
        {
            h ^= v; h *= 0x100000001B3UL;
            return (h << 29) | (h >> 35);
        }

        private static uint StableHash(string s)
        {
            unchecked { uint h = 23; foreach (char c in s) h = h * 31 + c; return h; }
        }

        public static GameData TryRead(string path, string key, out string why)
        {
            if (!File.Exists(path)) { why = "no cache yet"; return null; }
            byte[] file;
            try { file = File.ReadAllBytes(path); }
            catch (Exception e) { why = "unreadable: " + e.Message; return null; }
            return FromBytes(file, key, out why);
        }

        public static GameData FromBytes(byte[] file, string key, out string why)
        {
            try
            {
                var r = new Reader(file);
                if (r.Int() != Magic || r.Int() != Format) { why = "another format"; return null; }
                if (r.RawString() != key) { why = "the data or the client changed"; return null; }
                int length = r.Int();
                if (length != file.Length - r.Pos - 4 || BitConverter.ToInt32(file, file.Length - 4) != Magic) { why = "cut short"; return null; }
                var data = (GameData)r.Value(typeof(GameData));
                if (r.Pos != file.Length - 4) { why = "did not end where it should"; return null; }
                why = null;
                data.Compact();
                return data;
            }
            catch (Exception e) { why = "damaged (" + Why(e) + ")"; return null; }
        }

        public static bool Write(GameData data, string path, string key, out string why)
        {
            string tmp = null;
            try
            {
                byte[] body = Serialize(data, key);
                tmp = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
                File.WriteAllBytes(tmp, body);
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null); }
                    catch (Exception) { if (File.Exists(path)) File.Delete(path); File.Move(tmp, path); }
                }
                else File.Move(tmp, path);
                why = null;
                Prune(Path.GetDirectoryName(path), path, DateTime.UtcNow - KeepUnused);
                return true;
            }
            catch (Exception e)
            {
                if (tmp != null) { try { File.Delete(tmp); } catch (Exception) { } }
                why = Why(e); return false;
            }
        }

        public static string PathFor(string dir, string buildFolder)
        {
            string folder = (buildFolder ?? "").Replace('\\', '/').TrimEnd('/').ToLowerInvariant();
            return Path.Combine(dir, string.Format(CultureInfo.InvariantCulture, "{0}{1:x8}.bin", FilePrefix, StableHash(folder)));
        }

        public const string FilePrefix = "data-cache-";
        public static readonly TimeSpan KeepUnused = TimeSpan.FromDays(14);

        public static int Prune(string dir, string keep, DateTime olderThanUtc)
        {
            int gone = 0;
            try
            {
                foreach (var f in Directory.GetFiles(dir, "data-cache*"))
                {
                    if (string.Equals(f, keep, StringComparison.OrdinalIgnoreCase)) continue;
                    string name = Path.GetFileName(f);
                    if (File.GetLastWriteTimeUtc(f) >= olderThanUtc || !(name.StartsWith(FilePrefix, StringComparison.Ordinal) || name.StartsWith("data-cache.", StringComparison.Ordinal))) continue;
                    try { File.Delete(f); gone++; } catch (Exception) { }
                }
            }
            catch (Exception) { }
            return gone;
        }

        private static string Why(Exception e)
        {
            var trace = (e.StackTrace ?? "").Trim().Split('\n');
            return e.GetType().Name + ": " + e.Message + (trace[0].Length > 0 ? " " + trace[0].Trim() : "");
        }

        public static byte[] Serialize(GameData data, string key)
        {
            var body = new Writer();
            body.Value(typeof(GameData), data);
            var w = new Writer();
            w.Int(Magic); w.Int(Format); w.RawString(key);
            w.Int(body.Length);
            w.Bytes(body.Buffer, body.Length);
            w.Int(Magic);
            var all = new byte[w.Length];
            Buffer.BlockCopy(w.Buffer, 0, all, 0, w.Length);
            return all;
        }

        private enum Kind : byte { Bool, Byte, SByte, Short, UShort, Int, UInt, Long, ULong, Float, Double, Char, String, Enum, DateTime, Nullable, Struct, Ref }
        private enum RefKind : byte { Class, Array, List, Dict, Set, Xml }

        private sealed class TypeInfo
        {
            public Type Type;
            public Kind Kind;
            public RefKind Ref;
            public FieldInfo[] Fields;
            public TypeInfo[] FieldTypes;
            public Access[] Access;
            public object Template;
            public object[] TemplateValues;
            public Func<object> New;
            public Type Elem, Key;
            public Coll Coll;
        }

        private abstract class Coll
        {
            public abstract object New(int size, object comparer);
            public abstract int Count(object c);
            public abstract object Comparer(object c);
            public abstract object DefaultComparer { get; }
            public virtual void Add(object c, object x) { throw new NotSupportedException(); }
        }

        private sealed class ListColl<T> : Coll
        {
            public override object New(int size, object comparer) { return new List<T>(size); }
            public override int Count(object c) { return ((List<T>)c).Count; }
            public override object Comparer(object c) { return null; }
            public override object DefaultComparer { get { return null; } }
        }

        private sealed class DictColl<K, V> : Coll
        {
            public override object New(int size, object comparer) { return new Dictionary<K, V>(size, (IEqualityComparer<K>)comparer); }
            public override int Count(object c) { return ((Dictionary<K, V>)c).Count; }
            public override object Comparer(object c) { return ((Dictionary<K, V>)c).Comparer; }
            public override object DefaultComparer { get { return EqualityComparer<K>.Default; } }
        }

        private sealed class SetColl<T> : Coll
        {
            public override object New(int size, object comparer) { return new HashSet<T>((IEqualityComparer<T>)comparer); }
            public override int Count(object c) { return ((HashSet<T>)c).Count; }
            public override object Comparer(object c) { return ((HashSet<T>)c).Comparer; }
            public override object DefaultComparer { get { return EqualityComparer<T>.Default; } }
            public override void Add(object c, object x) { ((HashSet<T>)c).Add((T)x); }
        }

        private sealed class Access
        {
            public Func<object, object> Get;
            public Action<object, object> Set;
            public Action<object, int> SetInt;
            public Action<object, float> SetFloat;
            public Action<object, bool> SetBool;
        }

        private static readonly bool canEmit = CanEmit();

        private static bool CanEmit()
        {
            try
            {
                if (!RuntimeFeature.IsDynamicCodeSupported) return false;
                var dm = new DynamicMethod("probe", typeof(int), Type.EmptyTypes, typeof(DataCache).Module, true);
                var il = dm.GetILGenerator();
                il.Emit(OpCodes.Ldc_I4_7); il.Emit(OpCodes.Ret);
                return ((Func<int>)dm.CreateDelegate(typeof(Func<int>)))() == 7;
            }
            catch (Exception) { return false; }
        }

        private static readonly Dictionary<Type, TypeInfo> infos = new Dictionary<Type, TypeInfo>();

        private static TypeInfo Info(Type t)
        {
            lock (infos)
            {
                TypeInfo i;
                if (infos.TryGetValue(t, out i)) return i;
                i = new TypeInfo { Type = t };
                infos[t] = i;
                if (t == typeof(bool)) i.Kind = Kind.Bool;
                else if (t == typeof(byte)) i.Kind = Kind.Byte;
                else if (t == typeof(sbyte)) i.Kind = Kind.SByte;
                else if (t == typeof(short)) i.Kind = Kind.Short;
                else if (t == typeof(ushort)) i.Kind = Kind.UShort;
                else if (t == typeof(int)) i.Kind = Kind.Int;
                else if (t == typeof(uint)) i.Kind = Kind.UInt;
                else if (t == typeof(long)) i.Kind = Kind.Long;
                else if (t == typeof(ulong)) i.Kind = Kind.ULong;
                else if (t == typeof(float)) i.Kind = Kind.Float;
                else if (t == typeof(double)) i.Kind = Kind.Double;
                else if (t == typeof(char)) i.Kind = Kind.Char;
                else if (t == typeof(string)) i.Kind = Kind.String;
                else if (t.IsEnum) { i.Kind = Kind.Enum; i.Elem = Enum.GetUnderlyingType(t); }
                else if (t == typeof(DateTime)) i.Kind = Kind.DateTime;
                else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>)) { i.Kind = Kind.Nullable; i.Elem = t.GetGenericArguments()[0]; }
                else if (t.IsValueType)
                {
                    if (t.IsPrimitive || t.IsPointer || t == typeof(IntPtr) || t == typeof(decimal)) throw Unsupported(t);
                    i.Kind = Kind.Struct;
                    SetFields(i);
                    i.New = MakeNew(t, null);
                }
                else
                {
                    i.Kind = Kind.Ref;
                    if (t.IsArray) { i.Ref = RefKind.Array; i.Elem = t.GetElementType(); }
                    else if (t == typeof(XElement)) i.Ref = RefKind.Xml;
                    else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
                    {
                        i.Ref = RefKind.List; i.Elem = t.GetGenericArguments()[0];
                        i.Coll = (Coll)Activator.CreateInstance(typeof(ListColl<>).MakeGenericType(i.Elem));
                    }
                    else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>))
                    {
                        i.Ref = RefKind.Dict; i.Key = t.GetGenericArguments()[0]; i.Elem = t.GetGenericArguments()[1];
                        i.Coll = (Coll)Activator.CreateInstance(typeof(DictColl<,>).MakeGenericType(i.Key, i.Elem));
                    }
                    else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(HashSet<>))
                    {
                        i.Ref = RefKind.Set; i.Elem = t.GetGenericArguments()[0];
                        i.Coll = (Coll)Activator.CreateInstance(typeof(SetColl<>).MakeGenericType(i.Elem));
                    }
                    else if (t.Namespace != null && t.Namespace.StartsWith("ExaltedSanctum", StringComparison.Ordinal) && !typeof(Delegate).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface)
                    {
                        i.Ref = RefKind.Class;
                        SetFields(i);
                        var ctor = t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                        if (ctor != null)
                        {
                            i.New = MakeNew(t, ctor);
                            i.Template = i.New();
                            i.TemplateValues = new object[i.Fields.Length];
                            for (int f = 0; f < i.Fields.Length; f++) i.TemplateValues[f] = i.Fields[f].GetValue(i.Template);
                        }
                        else i.New = () => System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
                    }
                    else throw Unsupported(t);
                }
                return i;
            }
        }

        private static Exception Unsupported(Type t) { return new NotSupportedException("the cache cannot hold a " + t.FullName); }

        private static void SetFields(TypeInfo i)
        {
            var list = new List<FieldInfo>();
            for (var t = i.Type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!f.IsNotSerialized) list.Add(f);
            list.Sort((a, b) => { int c = string.CompareOrdinal(a.DeclaringType.FullName, b.DeclaringType.FullName); return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name); });
            i.Fields = list.ToArray();
            i.FieldTypes = new TypeInfo[i.Fields.Length];
            i.Access = new Access[i.Fields.Length];
        }

        private static TypeInfo FieldType(TypeInfo owner, int f)
        {
            var ft = owner.FieldTypes[f];
            if (ft == null) owner.FieldTypes[f] = ft = Info(owner.Fields[f].FieldType);
            return ft;
        }

        private static Access FieldAccess(TypeInfo owner, int f)
        {
            var a = owner.Access[f];
            if (a == null) owner.Access[f] = a = MakeAccess(owner.Type, owner.Fields[f]);
            return a;
        }

        private static Func<object> MakeNew(Type t, ConstructorInfo ctor)
        {
            if (canEmit)
            {
                try
                {
                    var dm = new DynamicMethod("new", typeof(object), Type.EmptyTypes, typeof(DataCache).Module, true);
                    var il = dm.GetILGenerator();
                    if (ctor != null) il.Emit(OpCodes.Newobj, ctor);
                    else { var l = il.DeclareLocal(t); il.Emit(OpCodes.Ldloca_S, l); il.Emit(OpCodes.Initobj, t); il.Emit(OpCodes.Ldloc, l); il.Emit(OpCodes.Box, t); }
                    il.Emit(OpCodes.Ret);
                    return (Func<object>)dm.CreateDelegate(typeof(Func<object>));
                }
                catch (Exception) { }
            }
            if (ctor != null) return () => ctor.Invoke(null);
            return () => Activator.CreateInstance(t);
        }

        private static Access MakeAccess(Type owner, FieldInfo f)
        {
            var a = new Access();
            if (canEmit)
            {
                try
                {
                    a.Get = (Func<object, object>)Getter(owner, f).CreateDelegate(typeof(Func<object, object>));
                    a.Set = (Action<object, object>)Setter(owner, f, typeof(object)).CreateDelegate(typeof(Action<object, object>));
                    if (f.FieldType == typeof(int)) a.SetInt = (Action<object, int>)Setter(owner, f, typeof(int)).CreateDelegate(typeof(Action<object, int>));
                    if (f.FieldType == typeof(float)) a.SetFloat = (Action<object, float>)Setter(owner, f, typeof(float)).CreateDelegate(typeof(Action<object, float>));
                    if (f.FieldType == typeof(bool)) a.SetBool = (Action<object, bool>)Setter(owner, f, typeof(bool)).CreateDelegate(typeof(Action<object, bool>));
                    return a;
                }
                catch (Exception) { a = new Access(); }
            }
            a.Get = f.GetValue;
            a.Set = f.SetValue;
            a.SetInt = (o, v) => f.SetValue(o, v);
            a.SetFloat = (o, v) => f.SetValue(o, v);
            a.SetBool = (o, v) => f.SetValue(o, v);
            return a;
        }

        private static DynamicMethod Getter(Type owner, FieldInfo f)
        {
            var dm = new DynamicMethod("get", typeof(object), new[] { typeof(object) }, typeof(DataCache).Module, true);
            var il = dm.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(owner.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, owner);
            il.Emit(OpCodes.Ldfld, f);
            if (f.FieldType.IsValueType) il.Emit(OpCodes.Box, f.FieldType);
            il.Emit(OpCodes.Ret);
            return dm;
        }

        private static DynamicMethod Setter(Type owner, FieldInfo f, Type value)
        {
            var dm = new DynamicMethod("set", null, new[] { typeof(object), value }, typeof(DataCache).Module, true);
            var il = dm.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(owner.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, owner);
            il.Emit(OpCodes.Ldarg_1);
            if (value == typeof(object)) il.Emit(f.FieldType.IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, f.FieldType);
            il.Emit(OpCodes.Stfld, f);
            il.Emit(OpCodes.Ret);
            return dm;
        }

        private static int ComparerCode(TypeInfo coll, object c)
        {
            object comparer = coll.Coll.Comparer(c);
            if (comparer == null || comparer.Equals(coll.Coll.DefaultComparer)) return 0;
            if ((coll.Ref == RefKind.Dict ? coll.Key : coll.Elem) == typeof(string))
            {
                if (comparer.Equals(StringComparer.Ordinal)) return 1;
                if (comparer.Equals(StringComparer.OrdinalIgnoreCase)) return 2;
                if (comparer.Equals(StringComparer.InvariantCulture)) return 3;
                if (comparer.Equals(StringComparer.InvariantCultureIgnoreCase)) return 4;
            }
            throw new NotSupportedException("the cache cannot hold the comparer " + comparer.GetType().FullName);
        }

        private static object ComparerOf(int code)
        {
            switch (code)
            {
                case 1: return StringComparer.Ordinal;
                case 2: return StringComparer.OrdinalIgnoreCase;
                case 3: return StringComparer.InvariantCulture;
                case 4: return StringComparer.InvariantCultureIgnoreCase;
            }
            return null;
        }

        private static bool Same(TypeInfo i, object a, object b)
        {
            switch (i.Kind)
            {
                case Kind.Float: return BitConverter.SingleToInt32Bits((float)a) == BitConverter.SingleToInt32Bits((float)b);
                case Kind.Double: return BitConverter.DoubleToInt64Bits((double)a) == BitConverter.DoubleToInt64Bits((double)b);
                case Kind.String: return string.Equals((string)a, (string)b, StringComparison.Ordinal);
                case Kind.Nullable:
                    if (a == null || b == null) return a == null && b == null;
                    return Same(Info(i.Elem), a, b);
                case Kind.Struct:
                    for (int f = 0; f < i.Fields.Length; f++)
                    {
                        var ft = FieldType(i, f);
                        var get = FieldAccess(i, f).Get;
                        if (ft.Kind == Kind.Ref) { if (!ReferenceEquals(get(a), get(b))) return false; }
                        else if (!Same(ft, get(a), get(b))) return false;
                    }
                    return true;
            }
            return Equals(a, b);
        }

        private sealed class RefComparer : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) { return ReferenceEquals(a, b); }
            public int GetHashCode(object o) { return RuntimeHelpers.GetHashCode(o); }
        }

        private sealed class Writer
        {
            public byte[] Buffer = new byte[1 << 20];
            public int Length;
            private readonly Dictionary<string, int> strings = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<object, int> refs = new Dictionary<object, int>(new RefComparer());
            private readonly Dictionary<Type, int> types = new Dictionary<Type, int>();

            private void Room(int n)
            {
                if (Length + n <= Buffer.Length) return;
                var b = new byte[Math.Max(Buffer.Length * 2, Length + n)];
                System.Buffer.BlockCopy(Buffer, 0, b, 0, Length);
                Buffer = b;
            }

            public void Byte(byte v) { Room(1); Buffer[Length++] = v; }
            public void Int(int v) { Room(4); Buffer[Length++] = (byte)v; Buffer[Length++] = (byte)(v >> 8); Buffer[Length++] = (byte)(v >> 16); Buffer[Length++] = (byte)(v >> 24); }
            public void Long(long v) { Int((int)v); Int((int)(v >> 32)); }
            public void Bytes(byte[] b, int n) { Room(n); System.Buffer.BlockCopy(b, 0, Buffer, Length, n); Length += n; }

            public void Count(int v)
            {
                uint u = (uint)v;
                while (u >= 0x80) { Byte((byte)(u | 0x80)); u >>= 7; }
                Byte((byte)u);
            }

            public void RawString(string s) { var b = Encoding.UTF8.GetBytes(s); Count(b.Length); Bytes(b, b.Length); }

            private void String(string s)
            {
                if (s == null) { Count(0); return; }
                int id;
                if (strings.TryGetValue(s, out id)) { Count(id); return; }
                strings[s] = id = strings.Count + 2;
                Count(1);
                RawString(s);
            }

            public void Value(Type declared, object v) { Value(Info(declared), v); }

            private void Value(TypeInfo i, object v)
            {
                switch (i.Kind)
                {
                    case Kind.Bool: Byte((bool)v ? (byte)1 : (byte)0); return;
                    case Kind.Byte: Byte((byte)v); return;
                    case Kind.SByte: Byte((byte)(sbyte)v); return;
                    case Kind.Short: Int((short)v); return;
                    case Kind.UShort: Int((ushort)v); return;
                    case Kind.Int: Int((int)v); return;
                    case Kind.UInt: Int((int)(uint)v); return;
                    case Kind.Long: Long((long)v); return;
                    case Kind.ULong: Long((long)(ulong)v); return;
                    case Kind.Float: Int(BitConverter.SingleToInt32Bits((float)v)); return;
                    case Kind.Double: Long(BitConverter.DoubleToInt64Bits((double)v)); return;
                    case Kind.Char: Int((char)v); return;
                    case Kind.String: String((string)v); return;
                    case Kind.Enum: Long(Convert.ToInt64(v, CultureInfo.InvariantCulture)); return;
                    case Kind.DateTime: Long(((DateTime)v).ToBinary()); return;
                    case Kind.Nullable:
                        if (v == null) { Byte(0); return; }
                        Byte(1); Value(Info(i.Elem), v); return;
                    case Kind.Struct:
                        for (int f = 0; f < i.Fields.Length; f++) Value(FieldType(i, f), FieldAccess(i, f).Get(v));
                        return;
                }
                Ref(i, v);
            }

            private void Ref(TypeInfo declared, object v)
            {
                if (v == null) { Count(0); return; }
                int id;
                if (refs.TryGetValue(v, out id)) { Count(1); Count(id); return; }
                refs[v] = refs.Count;
                Count(2);
                var t = v.GetType();
                var i = t == declared.Type ? declared : Info(t);
                int tid;
                if (types.TryGetValue(t, out tid)) Count(tid + 1);
                else { types[t] = types.Count; Count(0); RawString(t.AssemblyQualifiedName); }
                switch (i.Ref)
                {
                    case RefKind.Xml: String(((XElement)v).ToString(SaveOptions.DisableFormatting)); return;
                    case RefKind.Array:
                    {
                        var a = (Array)v;
                        var e = Info(i.Elem);
                        Count(a.Rank);
                        for (int d = 0; d < a.Rank; d++) Count(a.GetLength(d));
                        if (a.Rank == 1) for (int n = 0; n < a.Length; n++) Value(e, a.GetValue(n));
                        else foreach (var x in a) Value(e, x);
                        return;
                    }
                    case RefKind.List:
                    {
                        var l = (IList)v;
                        var e = Info(i.Elem);
                        Count(l.Count);
                        for (int n = 0; n < l.Count; n++) Value(e, l[n]);
                        return;
                    }
                    case RefKind.Dict:
                    {
                        var d = (IDictionary)v;
                        Count(ComparerCode(i, v));
                        Count(d.Count);
                        var k = Info(i.Key); var e = Info(i.Elem);
                        var en = d.GetEnumerator();
                        while (en.MoveNext()) { Value(k, en.Key); Value(e, en.Value); }
                        return;
                    }
                    case RefKind.Set:
                    {
                        Count(ComparerCode(i, v));
                        Count(i.Coll.Count(v));
                        var e = Info(i.Elem);
                        foreach (var x in (IEnumerable)v) Value(e, x);
                        return;
                    }
                }
                for (int f = 0; f < i.Fields.Length; f++)
                {
                    var ft = FieldType(i, f);
                    object x = FieldAccess(i, f).Get(v);
                    if (i.TemplateValues != null && Unchanged(ft, x, i.TemplateValues[f])) continue;
                    Count(f + 1);
                    Value(ft, x);
                }
                Count(0);
            }

            private static bool Unchanged(TypeInfo ft, object x, object tx)
            {
                if (ft.Kind != Kind.Ref) return Same(ft, x, tx);
                if (x == null || tx == null) return x == null && tx == null;
                if (x.GetType() != tx.GetType()) return false;
                var ri = x.GetType() == ft.Type ? ft : Info(x.GetType());
                if (ri.Coll == null || ri.Coll.Count(x) != 0 || ri.Coll.Count(tx) != 0) return false;
                return ri.Ref == RefKind.List || ComparerCode(ri, x) == ComparerCode(ri, tx);
            }
        }

        private sealed class Reader
        {
            private readonly byte[] b;
            public int Pos;
            private readonly List<string> strings = new List<string>();
            private readonly List<object> refs = new List<object>();
            private readonly List<TypeInfo> types = new List<TypeInfo>();

            public Reader(byte[] bytes) { b = bytes; }

            public byte Byte() { return b[Pos++]; }
            public int Int() { int v = b[Pos] | (b[Pos + 1] << 8) | (b[Pos + 2] << 16) | (b[Pos + 3] << 24); Pos += 4; return v; }
            public long Long() { uint lo = (uint)Int(); return ((long)Int() << 32) | lo; }
            private float Float() { return BitConverter.Int32BitsToSingle(Int()); }

            public int Count()
            {
                int v = 0, shift = 0;
                byte x;
                do { x = b[Pos++]; v |= (x & 0x7F) << shift; shift += 7; } while ((x & 0x80) != 0);
                return v;
            }

            public string RawString() { int n = Count(); var s = Encoding.UTF8.GetString(b, Pos, n); Pos += n; return s; }

            private string String()
            {
                int id = Count();
                if (id == 0) return null;
                if (id == 1) { var s = RawString(); strings.Add(s); return s; }
                return strings[id - 2];
            }

            public object Value(Type declared) { return Value(Info(declared)); }

            private object Value(TypeInfo i)
            {
                switch (i.Kind)
                {
                    case Kind.Bool: return Byte() != 0;
                    case Kind.Byte: return Byte();
                    case Kind.SByte: return (sbyte)Byte();
                    case Kind.Short: return (short)Int();
                    case Kind.UShort: return (ushort)Int();
                    case Kind.Int: return Int();
                    case Kind.UInt: return (uint)Int();
                    case Kind.Long: return Long();
                    case Kind.ULong: return (ulong)Long();
                    case Kind.Float: return Float();
                    case Kind.Double: return BitConverter.Int64BitsToDouble(Long());
                    case Kind.Char: return (char)Int();
                    case Kind.String: return String();
                    case Kind.Enum: return Enum.ToObject(i.Type, Long());
                    case Kind.DateTime: return DateTime.FromBinary(Long());
                    case Kind.Nullable: return Byte() == 0 ? null : Value(Info(i.Elem));
                    case Kind.Struct:
                    {
                        object s = i.New();
                        for (int f = 0; f < i.Fields.Length; f++) SetField(i, f, s);
                        return s;
                    }
                }
                return Ref();
            }

            private void SetField(TypeInfo owner, int f, object o)
            {
                var ft = FieldType(owner, f);
                var a = FieldAccess(owner, f);
                switch (ft.Kind)
                {
                    case Kind.Int: a.SetInt(o, Int()); return;
                    case Kind.Float: a.SetFloat(o, Float()); return;
                    case Kind.Bool: a.SetBool(o, Byte() != 0); return;
                }
                a.Set(o, Value(ft));
            }

            private object Ref()
            {
                int mark = Count();
                if (mark == 0) return null;
                if (mark == 1) return refs[Count()];
                int tid = Count();
                TypeInfo i;
                if (tid == 0)
                {
                    var t = Type.GetType(RawString(), true);
                    i = Info(t);
                    types.Add(i);
                }
                else i = types[tid - 1];
                int at = refs.Count;
                refs.Add(null);
                switch (i.Ref)
                {
                    case RefKind.Xml: { var x = XElement.Parse(String()); refs[at] = x; return x; }
                    case RefKind.Array:
                    {
                        int rank = Count();
                        var lengths = new int[rank];
                        for (int d = 0; d < rank; d++) lengths[d] = Count();
                        var e = Info(i.Elem);
                        var a = Array.CreateInstance(i.Elem, lengths);
                        refs[at] = a;
                        if (rank == 1) for (int n = 0; n < lengths[0]; n++) a.SetValue(Value(e), n);
                        else
                        {
                            var idx = new int[rank];
                            for (int n = 0; n < a.Length; n++)
                            {
                                a.SetValue(Value(e), idx);
                                for (int d = rank - 1; d >= 0; d--) { if (++idx[d] < lengths[d]) break; idx[d] = 0; }
                            }
                        }
                        return a;
                    }
                    case RefKind.List:
                    {
                        int n = Count();
                        var l = (IList)i.Coll.New(n, null);
                        refs[at] = l;
                        var e = Info(i.Elem);
                        for (int k = 0; k < n; k++) l.Add(Value(e));
                        return l;
                    }
                    case RefKind.Dict:
                    {
                        object cmp = ComparerOf(Count());
                        int n = Count();
                        var d = (IDictionary)i.Coll.New(n, cmp);
                        refs[at] = d;
                        var k = Info(i.Key); var e = Info(i.Elem);
                        for (int c = 0; c < n; c++) { var key = Value(k); d.Add(key, Value(e)); }
                        return d;
                    }
                    case RefKind.Set:
                    {
                        object cmp = ComparerOf(Count());
                        int n = Count();
                        var s = i.Coll.New(0, cmp);
                        refs[at] = s;
                        var e = Info(i.Elem);
                        for (int c = 0; c < n; c++) i.Coll.Add(s, Value(e));
                        return s;
                    }
                }
                object o = i.New();
                refs[at] = o;
                for (int f = Count(); f != 0; f = Count()) SetField(i, f - 1, o);
                return o;
            }
        }

        public static bool SameData(object a, object b, out string diff, out int fields)
        {
            var seen = new Dictionary<object, object>(new RefComparer());
            int count = 0;
            diff = Compare(Info(a.GetType()), a, b, "data", seen, ref count);
            fields = count;
            return diff == null;
        }

        private static string Compare(TypeInfo i, object a, object b, string at, Dictionary<object, object> seen, ref int count)
        {
            count++;
            if (i.Kind != Kind.Ref && i.Kind != Kind.Struct)
                return Same(i, a, b) ? null : at + ": " + Show(a) + " against " + Show(b);
            if (i.Kind == Kind.Struct)
            {
                for (int f = 0; f < i.Fields.Length; f++)
                {
                    var d = Compare(FieldType(i, f), i.Fields[f].GetValue(a), i.Fields[f].GetValue(b), at + "." + i.Fields[f].Name, seen, ref count);
                    if (d != null) return d;
                }
                return null;
            }
            if (a == null || b == null) return a == null && b == null ? null : at + ": " + (a == null ? "null" : "set") + " against " + (b == null ? "null" : "set");
            object pair;
            if (seen.TryGetValue(a, out pair)) return ReferenceEquals(pair, b) ? null : at + ": shared differently";
            seen[a] = b;
            if (a.GetType() != b.GetType()) return at + ": " + a.GetType().Name + " against " + b.GetType().Name;
            var ri = Info(a.GetType());
            switch (ri.Ref)
            {
                case RefKind.Xml: return XNode.DeepEquals((XElement)a, (XElement)b) ? null : at + ": the XML differs";
                case RefKind.Array:
                {
                    Array x = (Array)a, y = (Array)b;
                    if (x.Rank != y.Rank || x.Length != y.Length) return at + ": " + x.Length + " items against " + y.Length;
                    for (int d = 0; d < x.Rank; d++) if (x.GetLength(d) != y.GetLength(d)) return at + ": another shape";
                    var e = Info(ri.Elem);
                    IEnumerator ex = x.GetEnumerator(), ey = y.GetEnumerator();
                    for (int n = 0; ex.MoveNext() && ey.MoveNext(); n++) { var d = Compare(e, ex.Current, ey.Current, at + "[" + n + "]", seen, ref count); if (d != null) return d; }
                    return null;
                }
                case RefKind.List:
                {
                    IList x = (IList)a, y = (IList)b;
                    if (x.Count != y.Count) return at + ": " + x.Count + " items against " + y.Count;
                    var e = Info(ri.Elem);
                    for (int n = 0; n < x.Count; n++) { var d = Compare(e, x[n], y[n], at + "[" + n + "]", seen, ref count); if (d != null) return d; }
                    return null;
                }
                case RefKind.Dict:
                {
                    IDictionary x = (IDictionary)a, y = (IDictionary)b;
                    if (ComparerCode(ri, a) != ComparerCode(ri, b)) return at + ": another comparer";
                    if (x.Count != y.Count) return at + ": " + x.Count + " entries against " + y.Count;
                    IDictionaryEnumerator ex = x.GetEnumerator(), ey = y.GetEnumerator();
                    var k = Info(ri.Key); var e = Info(ri.Elem);
                    while (ex.MoveNext() && ey.MoveNext())
                    {
                        var d = Compare(k, ex.Key, ey.Key, at + " key", seen, ref count) ?? Compare(e, ex.Value, ey.Value, at + "[" + Show(ex.Key) + "]", seen, ref count);
                        if (d != null) return d;
                    }
                    return null;
                }
                case RefKind.Set:
                {
                    if (ComparerCode(ri, a) != ComparerCode(ri, b)) return at + ": another comparer";
                    IEnumerator ex = ((IEnumerable)a).GetEnumerator(), ey = ((IEnumerable)b).GetEnumerator();
                    var e = Info(ri.Elem);
                    int n = 0;
                    while (true)
                    {
                        bool mx = ex.MoveNext(), my = ey.MoveNext();
                        if (mx != my) return at + ": another count";
                        if (!mx) return null;
                        var d = Compare(e, ex.Current, ey.Current, at + "{" + n++ + "}", seen, ref count);
                        if (d != null) return d;
                    }
                }
            }
            for (int f = 0; f < ri.Fields.Length; f++)
            {
                var d = Compare(FieldType(ri, f), ri.Fields[f].GetValue(a), ri.Fields[f].GetValue(b), at + "." + ri.Fields[f].Name, seen, ref count);
                if (d != null) return d;
            }
            return null;
        }

        private static string Show(object v) { return v == null ? "null" : v is string ? "\"" + v + "\"" : Convert.ToString(v, CultureInfo.InvariantCulture); }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
