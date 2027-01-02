using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ExaltedSanctum.Platform.Admin;

public static class Totp
{
    public const int StepSeconds = 30, Digits = 6, SecretBytes = 20;
    private const int Drift = 1;

    public static long StepAt(DateTime utc) => (long)Math.Floor((utc - DateTime.UnixEpoch).TotalSeconds / StepSeconds);

    public static string Code(byte[] secret, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        Span<byte> hash = stackalloc byte[HMACSHA1.HashSizeInBytes];
        HMACSHA1.HashData(secret, counter, hash);
        int offset = hash[^1] & 0x0F;
        int number = BinaryPrimitives.ReadInt32BigEndian(hash.Slice(offset, 4)) & 0x7FFFFFFF;
        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    public static long? Match(byte[] secret, string code, DateTime utc)
    {
        var typed = Encoding.UTF8.GetBytes(code);
        long now = StepAt(utc);
        long? found = null;
        for (long step = now - Drift; step <= now + Drift; step++)
            if (CryptographicOperations.FixedTimeEquals(typed, Encoding.ASCII.GetBytes(Code(secret, step)))) found = step;
        return found;
    }

    public static string? Typed(string? text)
    {
        if (text is null or { Length: > 20 }) return null;
        var digits = text.Replace(" ", "", StringComparison.Ordinal);
        return digits.Length == Digits && digits.All(char.IsAsciiDigit) ? digits : null;
    }

    public static string Base32(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var text = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                text.Append(alphabet[(buffer >> bits) & 31]);
            }
            buffer &= (1 << bits) - 1;
        }
        if (bits > 0) text.Append(alphabet[(buffer << (5 - bits)) & 31]);
        return text.ToString();
    }

    public static string Address(string account, byte[] secret) =>
        "otpauth://totp/Exalted%20Sanctum:" + Uri.EscapeDataString(account) + "?secret=" + Base32(secret) + "&issuer=Exalted%20Sanctum";
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
