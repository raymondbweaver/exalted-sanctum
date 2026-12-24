using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace server
{
    public sealed class RegisterLimits
    {
        public const int PerAddressHour = 5, PerAddressDay = 10, AllPerHour = 100;
        public const string Refusal = "Too many accounts registered, try again later";

        private static readonly TimeSpan Hour = TimeSpan.FromHours(1), Day = TimeSpan.FromDays(1);
        private readonly int perAddressHour, perAddressDay, allPerHour;
        private readonly Func<DateTime> now;
        private readonly object gate = new object();
        private readonly Dictionary<string, List<DateTime>> byAddress = new Dictionary<string, List<DateTime>>();
        private readonly List<DateTime> all = new List<DateTime>();
        private DateTime swept;

        public RegisterLimits(int perAddressHour, int perAddressDay, int allPerHour, Func<DateTime> clock = null)
        {
            this.perAddressHour = perAddressHour;
            this.perAddressDay = perAddressDay;
            this.allPerHour = allPerHour;
            now = clock ?? (() => DateTime.UtcNow);
            swept = now();
        }

        public string Take(string caller)
        {
            string key = Key(caller);
            if (key == null) return null;
            lock (gate)
            {
                var time = now();
                Sweep(time);
                List<DateTime> own;
                if (!byAddress.TryGetValue(key, out own)) own = new List<DateTime>();
                own.RemoveAll(t => time - t >= Day);
                if (perAddressHour > 0 && own.FindAll(t => time - t < Hour).Count >= perAddressHour) return "registerPerAddressHour (" + perAddressHour + ")";
                if (perAddressDay > 0 && own.Count >= perAddressDay) return "registerPerAddressDay (" + perAddressDay + ")";
                all.RemoveAll(t => time - t >= Hour);
                if (allPerHour > 0 && all.Count >= allPerHour) return "registerAllHour (" + allPerHour + ")";
                own.Add(time);
                all.Add(time);
                byAddress[key] = own;
                return null;
            }
        }

        public void GiveBack(string caller)
        {
            string key = Key(caller);
            if (key == null) return;
            lock (gate)
            {
                List<DateTime> own;
                if (!byAddress.TryGetValue(key, out own) || own.Count == 0) return;
                all.Remove(own[own.Count - 1]);
                own.RemoveAt(own.Count - 1);
            }
        }

        private void Sweep(DateTime time)
        {
            if (time - swept < Hour) return;
            swept = time;
            var gone = new List<string>();
            foreach (var pair in byAddress)
                if (pair.Value.Count == 0 || time - pair.Value[pair.Value.Count - 1] >= Day) gone.Add(pair.Key);
            foreach (var key in gone) byAddress.Remove(key);
        }

        private static string Key(string caller)
        {
            IPAddress address;
            if (!IPAddress.TryParse(caller ?? "", out address)) return "unknown";
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (IPAddress.IsLoopback(address)) return null;
            if (address.AddressFamily != AddressFamily.InterNetworkV6) return address.ToString();
            var bytes = address.GetAddressBytes();
            Array.Clear(bytes, 8, 8);
            return new IPAddress(bytes) + "/64";
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
