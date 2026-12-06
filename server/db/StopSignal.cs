using System;
using System.Threading;

namespace db
{
    public static class StopSignal
    {
        public static void Wait()
        {
            if (Console.IsInputRedirected)
            {
                string line;
                while ((line = Console.In.ReadLine()) != null && line.Trim() != "stop") { }
                return;
            }
            try { while (Console.ReadKey(true).Key != ConsoleKey.Escape) { } }
            catch (InvalidOperationException) { Thread.Sleep(Timeout.Infinite); }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
