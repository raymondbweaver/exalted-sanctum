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

        public static void Run()
        {
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            int done = 0, skipped = 0;
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            Type[] types;
            try { types = typeof(Warmup).Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
            var work = new List<MethodBase>();
            foreach (var type in types)
            {
                if (type.IsGenericTypeDefinition || type.ContainsGenericParameters || type.IsInterface) continue;
                MethodBase[] methods;
                try { methods = type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)).ToArray(); }
                catch (Exception) { skipped++; continue; }
                foreach (var m in methods)
                    if (!m.IsAbstract && !m.IsGenericMethodDefinition && !m.ContainsGenericParameters && (m.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) == 0)
                        work.Add(m);
            }
            int threads = Math.Max(1, Environment.ProcessorCount);
            Parallel.ForEach(Partitioner.Create(0, work.Count, Math.Max(64, work.Count / (threads * 8) + 1)), new ParallelOptions { MaxDegreeOfParallelism = threads }, range =>
            {
                int ok = 0, failed = 0;
                for (int i = range.Item1; i < range.Item2; i++)
                {
                    try { RuntimeHelpers.PrepareMethod(work[i].MethodHandle); ok++; }
                    catch (Exception) { failed++; }
                }
                Interlocked.Add(ref done, ok);
                Interlocked.Add(ref skipped, failed);
            });
            log.InfoFormat("Warmup (#1625): {0} methods compiled, {1} skipped, in {2} ms on {3} threads", done, skipped, t0.ElapsedMilliseconds, threads);
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
