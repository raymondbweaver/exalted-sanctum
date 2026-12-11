using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using log4net;

namespace wServer
{
    internal static class Warmup
    {
        private static readonly ILog log = LogManager.GetLogger("Warmup");
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        public static void Run()
        {
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            int done = 0, skipped = 0;
            var ours = new[] { typeof(Warmup).Assembly, typeof(db.Database).Assembly };
            var types = ours.SelectMany(TypesOf).ToArray();
            var work = new List<Tuple<MethodBase, RuntimeTypeHandle[]>>();
            foreach (var type in types)
            {
                if (type.IsGenericTypeDefinition || type.ContainsGenericParameters || type.IsInterface) continue;
                AddMethods(work, type, null, ref skipped);
            }
            var closed = new ConcurrentDictionary<Type, byte>();
            Parallel.ForEach(types, type =>
            {
                try
                {
                    foreach (var f in type.GetFields(All)) AddClosed(closed, ours, f.FieldType);
                    foreach (var m in type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)))
                    {
                        var mi = m as MethodInfo;
                        if (mi != null) AddClosed(closed, ours, mi.ReturnType);
                        foreach (var p in m.GetParameters()) AddClosed(closed, ours, p.ParameterType);
                        var body = m.GetMethodBody();
                        if (body != null) foreach (var l in body.LocalVariables) AddClosed(closed, ours, l.LocalType);
                    }
                }
                catch (Exception) { }
            });
            int generic = 0;
            foreach (var t in closed.Keys.ToList())
            {
                var args = t.GenericTypeArguments;
                foreach (var nested in t.GetGenericTypeDefinition().GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                    if (nested.IsGenericTypeDefinition && nested.GetGenericArguments().Length == args.Length)
                        try { closed.TryAdd(nested.MakeGenericType(args), 0); } catch (Exception) { }
            }
            foreach (var t in closed.Keys)
            {
                if (t.IsInterface) continue;
                int before = work.Count;
                AddMethods(work, t, t.GenericTypeArguments.Select(a => a.TypeHandle).ToArray(), ref skipped);
                generic += work.Count - before;
            }
            int threads = Math.Max(1, Environment.ProcessorCount);
            Parallel.ForEach(Partitioner.Create(0, work.Count, Math.Max(64, work.Count / (threads * 8) + 1)), new ParallelOptions { MaxDegreeOfParallelism = threads }, range =>
            {
                int ok = 0, failed = 0;
                for (int i = range.Item1; i < range.Item2; i++)
                {
                    try
                    {
                        if (work[i].Item2 == null) RuntimeHelpers.PrepareMethod(work[i].Item1.MethodHandle);
                        else RuntimeHelpers.PrepareMethod(work[i].Item1.MethodHandle, work[i].Item2);
                        ok++;
                    }
                    catch (Exception) { failed++; }
                }
                Interlocked.Add(ref done, ok);
                Interlocked.Add(ref skipped, failed);
            });
            try { db.ItemDataList.CreateData(db.ItemDataList.GetJson(new[] { new db.ItemData() })); }
            catch (Exception ex) { log.Warn("Warmup: the item data round trip failed", ex); }
            log.InfoFormat("Warmup (#1625): {0} methods compiled ({1} of them in {2} generic instantiations over our types), {3} skipped, in {4} ms on {5} threads",
                done, generic, closed.Count, skipped, t0.ElapsedMilliseconds, threads);
        }

        private static IEnumerable<Type> TypesOf(Assembly a)
        {
            try { return a.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null); }
        }

        private static void AddMethods(List<Tuple<MethodBase, RuntimeTypeHandle[]>> work, Type type, RuntimeTypeHandle[] instantiation, ref int skipped)
        {
            MethodBase[] methods;
            try { methods = type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)).ToArray(); }
            catch (Exception) { skipped++; return; }
            foreach (var m in methods)
                if (!m.IsAbstract && !m.IsGenericMethodDefinition && (instantiation != null || !m.ContainsGenericParameters) &&
                    (m.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) == 0)
                    work.Add(Tuple.Create(m, instantiation));
        }

        private static void AddClosed(ConcurrentDictionary<Type, byte> closed, Assembly[] ours, Type t)
        {
            while (t.HasElementType) t = t.GetElementType();
            if (!t.IsGenericType || t.ContainsGenericParameters) return;
            var args = t.GenericTypeArguments;
            if ((ours.Contains(t.Assembly) || args.Any(a => a.IsValueType)) && !closed.TryAdd(t, 0)) return;
            foreach (var a in args) AddClosed(closed, ours, a);
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
