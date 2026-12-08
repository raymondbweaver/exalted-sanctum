using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using log4net;
using wServer.realm.entities;

namespace wServer.realm
{
    internal static class ParallelNewTick
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ParallelNewTick));

        public static bool On = true;

        public const int MinPlayers = 12;

        private static readonly int Threads = Math.Max(1, Math.Min(8, Environment.ProcessorCount - 1));
        private static readonly ParallelOptions Options = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        private static readonly List<Player> due = new List<Player>();
        private static readonly Action<int> Build = k => BuildOne(due[k]);

        public static bool Use(World w)
        {
            return On && Threads > 1 && w.PlayerCount >= MinPlayers;
        }

        private static void BuildOne(Player p)
        {
            try { p.BuildDueNewTick(); }
            catch (Exception e) { RepeatedErrors.Error(log, "parallel NewTick|" + e.GetType().Name + "|" + e.Message, "Building a NewTick failed for " + p.Name, e); }
        }

        public static void Run(World w)
        {
            due.Clear();
            foreach (var kv in w.Players) due.Add(kv.Value);
            long t0 = Stopwatch.GetTimestamp(), a0 = TickJitter.Allocated();
            Entity.ParallelStats = true;
            try { Parallel.For(0, due.Count, Options, Build); }
            finally { Entity.ParallelStats = false; }
            long t1 = Stopwatch.GetTimestamp();
            foreach (var p in due)
            {
                try { p.SendBuiltNewTick(false); }
                catch (Exception e) { RepeatedErrors.Error(log, "parallel NewTick send|" + e.GetType().Name + "|" + e.Message, "Sending a NewTick failed for " + p.Name, e); }
            }
            long t2 = Stopwatch.GetTimestamp(), a2 = TickJitter.Allocated();
            due.Clear();
            TickProfile.UpdateTotal += t2 - t0;
            TickProfile.NewTickTotal += t2 - t0;
            TickProfile.NtExport += t1 - t0;
            TickProfile.NtSend += t2 - t1;
            TickProfile.AllocUpdate += a2 - a0;
            TickProfile.AllocNewTick += a2 - a0;
            TickProfile.ParallelNewTicks++;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
