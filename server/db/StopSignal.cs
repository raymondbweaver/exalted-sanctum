using System;
using System.Threading;

namespace db
{
    public static class StopSignal
    {
        public static void Wait(Action<string> other = null)
        {
            if (Console.IsInputRedirected)
            {
                string line;
                while ((line = Console.In.ReadLine()) != null && line.Trim() != "stop") other?.Invoke(line);
                return;
            }
            try { while (Console.ReadKey(true).Key != ConsoleKey.Escape) { } }
            catch (InvalidOperationException) { Thread.Sleep(Timeout.Infinite); }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
