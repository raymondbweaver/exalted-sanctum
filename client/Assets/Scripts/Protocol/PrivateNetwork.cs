#nullable disable
using System;
using System.Net;
using System.Net.Sockets;

namespace ExaltedSanctum.Protocol
{
    public static class PrivateNetwork
    {
        public static bool IsPrivate(IPAddress address)
        {
            if (address == null) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (IPAddress.IsLoopback(address)) return true;
            if (address.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && (b[1] & 0xF0) == 16) || (b[0] == 192 && b[1] == 168);
        }

        public static IPAddress Resolve(string host)
        {
            if (string.IsNullOrWhiteSpace(host)) return null;
            host = host.Trim();
            IPAddress literal;
            if (IPAddress.TryParse(host, out literal)) return IsPrivate(literal) ? literal : null;
            IPAddress[] all;
            try { all = Dns.GetHostAddresses(host); }
            catch (SocketException) { return null; }
            catch (ArgumentException) { return null; }
            if (all.Length == 0) return null;
            IPAddress chosen = null;
            foreach (var address in all)
            {
                if (!IsPrivate(address)) return null;
                var v4 = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
                if (chosen == null || (v4.AddressFamily == AddressFamily.InterNetwork && chosen.AddressFamily != AddressFamily.InterNetwork)) chosen = v4;
            }
            return chosen;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
