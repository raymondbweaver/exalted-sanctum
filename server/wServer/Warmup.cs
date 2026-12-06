using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
            foreach (var type in types)
            {
                if (type.IsGenericTypeDefinition || type.ContainsGenericParameters || type.IsInterface) continue;
                MethodBase[] methods;
                try { methods = type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)).ToArray(); }
                catch (Exception) { skipped++; continue; }
                foreach (var m in methods)
                {
                    if (m.IsAbstract || m.IsGenericMethodDefinition || m.ContainsGenericParameters || (m.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) != 0) continue;
                    try { RuntimeHelpers.PrepareMethod(m.MethodHandle); done++; }
                    catch (Exception) { skipped++; }
                }
            }
            log.InfoFormat("Warmup (#1625): {0} methods compiled, {1} skipped, in {2} ms", done, skipped, t0.ElapsedMilliseconds);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
