using System;
using System.Collections.Concurrent;
using System.Threading;
using log4net.Appender;
using log4net.Core;
using log4net.Filter;

namespace db
{
    public static class PerfLog
    {
        public enum Modes { Off, File, On }

        public static volatile Modes Mode = Modes.Off;

        public static volatile bool Minute;

        public static Modes Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Modes.Off;
            text = text.Trim();
            if (text.Equals("file", StringComparison.OrdinalIgnoreCase)) return Modes.File;
            return text.Equals("true", StringComparison.OrdinalIgnoreCase) ? Modes.On : Modes.Off;
        }

        public static bool IsPerf(LoggingEvent loggingEvent)
        {
            var m = loggingEvent.RenderedMessage;
            return m != null && m.StartsWith("[perf]", StringComparison.Ordinal);
        }

        public static bool InMainLog(LoggingEvent loggingEvent)
        {
            return Mode == Modes.On || (Mode == Modes.Off && Minute && loggingEvent.RenderedMessage.StartsWith("[perf] minute:", StringComparison.Ordinal));
        }
    }

    public class PerfFilter : FilterSkeleton
    {
        public string Target { get; set; }

        public override FilterDecision Decide(LoggingEvent loggingEvent)
        {
            if (!PerfLog.IsPerf(loggingEvent)) return Target == "perf" ? FilterDecision.Deny : FilterDecision.Neutral;
            if (Target == "console") return FilterDecision.Deny;
            var wanted = Target == "perf" ? PerfLog.Mode == PerfLog.Modes.File : PerfLog.InMainLog(loggingEvent);
            return wanted ? FilterDecision.Neutral : FilterDecision.Deny;
        }
    }

    public class LevelColorConsoleAppender : AppenderSkeleton
    {
        private static readonly object gate = new object();

        protected override void Append(LoggingEvent loggingEvent)
        {
            var text = RenderLoggingEvent(loggingEvent);
            ConsoleColor? color = null;
            if (loggingEvent.Level >= Level.Error) color = ConsoleColor.Red;
            else if (loggingEvent.Level >= Level.Warn) color = ConsoleColor.Yellow;
            else if (PerfLog.IsPerf(loggingEvent)) color = ConsoleColor.DarkGray;
            lock (gate)
            {
                try
                {
                    if (color.HasValue) Console.ForegroundColor = color.Value;
                    Console.Write(text);
                }
                catch (Exception) { }
                finally { if (color.HasValue) try { Console.ResetColor(); } catch (Exception) { } }
            }
        }
    }

    public sealed class QueuedForwardingAppender : ForwardingAppender
    {
        private BlockingCollection<LoggingEvent> queue;
        private Thread writer;
        private readonly object drained = new object();
        private long queued, written;

        public int Capacity { get; set; } = 50000;

        public override void ActivateOptions()
        {
            base.ActivateOptions();
            queue = new BlockingCollection<LoggingEvent>(new ConcurrentQueue<LoggingEvent>(), Capacity);
            writer = new Thread(Write) { IsBackground = true, Name = "log writer" };
            writer.Start();
        }

        protected override void Append(LoggingEvent loggingEvent)
        {
            var q = queue;
            if (q == null || q.IsAddingCompleted) { base.Append(loggingEvent); return; }
            loggingEvent.Fix = FixFlags.Partial;
            long mine = Interlocked.Increment(ref queued);
            try { q.Add(loggingEvent); }
            catch (InvalidOperationException) { Interlocked.Decrement(ref queued); base.Append(loggingEvent); return; }
            if (loggingEvent.Level >= Level.Error) WaitWritten(mine, 5000);
        }

        private void WaitWritten(long upTo, int ms)
        {
            var until = Environment.TickCount64 + ms;
            lock (drained)
                while (Interlocked.Read(ref written) < upTo)
                {
                    long left = until - Environment.TickCount64;
                    if (left <= 0 || !writer.IsAlive) return;
                    Monitor.Wait(drained, (int) Math.Min(left, 100));
                }
        }

        private void Write()
        {
            foreach (var e in queue.GetConsumingEnumerable())
            {
                try { base.Append(e); }
                catch (Exception) { }
                Interlocked.Increment(ref written);
                lock (drained) Monitor.PulseAll(drained);
            }
        }

        protected override void OnClose()
        {
            var q = queue;
            if (q != null)
            {
                q.CompleteAdding();
                writer?.Join(10000);
            }
            base.OnClose();
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
