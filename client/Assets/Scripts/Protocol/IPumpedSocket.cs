using System;

namespace ExaltedSanctum.Protocol
{
    public interface IPumpedSocket : IDisposable
    {
        int State { get; }
        string Error { get; }
        int Receive(byte[] buffer, int offset, int count);
        void Send(byte[] buffer, int offset, int count);
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
