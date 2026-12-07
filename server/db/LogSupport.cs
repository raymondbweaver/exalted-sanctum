using System;
using log4net.Appender;
using log4net.Core;
using log4net.Filter;

namespace db
{
    public static class PerfLog
    {
        public enum Modes { Off, File, On }

        public static volatile Modes Mode = Modes.Off;

        public static Modes Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Modes.Off;
            text = text.Trim();
            if (text.Equals("file", StringComparison.OrdinalIgnoreCase)) return Modes.File;
            return text.Equals("true", StringComparison.OrdinalIgnoreCase) ? Modes.On : Modes.Off;
        }

        public static bool IsPerf(LoggingEvent e)
        {
            var m = e.RenderedMessage;
            return m != null && m.StartsWith("[perf]", StringComparison.Ordinal);
        }
    }

    public class PerfFilter : FilterSkeleton
    {
        public string Target { get; set; }

        public override FilterDecision Decide(LoggingEvent e)
        {
            if (!PerfLog.IsPerf(e)) return Target == "perf" ? FilterDecision.Deny : FilterDecision.Neutral;
            if (Target == "console") return FilterDecision.Deny;
            var wanted = Target == "perf" ? PerfLog.Mode == PerfLog.Modes.File : PerfLog.Mode == PerfLog.Modes.On;
            return wanted ? FilterDecision.Neutral : FilterDecision.Deny;
        }
    }

    public class LevelColorConsoleAppender : AppenderSkeleton
    {
        private static readonly object gate = new object();

        protected override void Append(LoggingEvent e)
        {
            var text = RenderLoggingEvent(e);
            ConsoleColor? color = null;
            if (e.Level >= Level.Error) color = ConsoleColor.Red;
            else if (e.Level >= Level.Warn) color = ConsoleColor.Yellow;
            else if (PerfLog.IsPerf(e)) color = ConsoleColor.DarkGray;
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
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
