using System.Buffers.Text;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using ExaltedSanctum.Security;

namespace ExaltedSanctum.Platform.Admin;

public sealed class AdminKey
{
    private const string ServiceAccount = @"NT SERVICE\ExaltedSanctum";
    private const int NonceBytes = 12, TagBytes = 16;

    private readonly byte[] secrets, cookies;

    private AdminKey(byte[] master)
    {
        secrets = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, info: "authenticator secrets"u8.ToArray());
        cookies = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, info: "area cookies"u8.ToArray());
    }

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ExaltedSanctum", "admin.key");

    public static AdminKey Open(string path)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The admin area keeps its key by Windows file permissions.");
        var service = PrivateFile.Named(ServiceAccount);
        SecurityIdentifier[] readers = [service ?? PrivateFile.Me, PrivateFile.System, PrivateFile.Administrators];
        try
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                try { PrivateFile.Write(path, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), false, readers); }
                catch (IOException) when (File.Exists(path)) { }
            }
            if (!PrivateFile.IsPrivate(path, readers))
                throw new InvalidOperationException("The admin key " + path + " can be opened by other Windows accounts, or belongs to one. Delete it; the next start makes a new one, and each admin enrols again.");
            var master = Convert.FromBase64String(File.ReadAllText(path).Trim());
            if (master.Length != 32) throw new FormatException("not 32 bytes");
            return new AdminKey(master);
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException or FormatException)
        {
            throw new InvalidOperationException("The admin key " + path + " cannot be used (" + error.GetType().Name + ": " + error.Message + "). Enrol in a PowerShell run as administrator; the service reads it with its own account.", error);
        }
    }

    public string Seal(byte[] plain, int accountId)
    {
        var sealedBytes = new byte[NonceBytes + TagBytes + plain.Length];
        var nonce = sealedBytes.AsSpan(0, NonceBytes);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(secrets, TagBytes);
        aes.Encrypt(nonce, plain, sealedBytes.AsSpan(NonceBytes + TagBytes), sealedBytes.AsSpan(NonceBytes, TagBytes), Bound(accountId));
        return Convert.ToBase64String(sealedBytes);
    }

    public byte[]? Unseal(string text, int accountId)
    {
        try
        {
            var bytes = Convert.FromBase64String(text);
            if (bytes.Length <= NonceBytes + TagBytes) return null;
            var plain = new byte[bytes.Length - NonceBytes - TagBytes];
            using var aes = new AesGcm(secrets, TagBytes);
            aes.Decrypt(bytes.AsSpan(0, NonceBytes), bytes.AsSpan(NonceBytes + TagBytes), bytes.AsSpan(NonceBytes, TagBytes), plain, Bound(accountId));
            return plain;
        }
        catch (Exception error) when (error is CryptographicException or FormatException) { return null; }
    }

    private static byte[] Bound(int accountId) => Encoding.ASCII.GetBytes("account " + accountId);

    public string Sign(string use, string value) => value + "." + Base64Url.EncodeToString(Mac(use, value));

    public string? Signed(string use, string? cookie)
    {
        if (cookie is null or { Length: > 200 }) return null;
        var dot = cookie.IndexOf('.');
        if (dot <= 0) return null;
        var value = cookie[..dot];
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(cookie[(dot + 1)..]), Encoding.UTF8.GetBytes(Base64Url.EncodeToString(Mac(use, value)))) ? value : null;
    }

    private byte[] Mac(string use, string value) => HMACSHA256.HashData(cookies, Encoding.UTF8.GetBytes(use + "\n" + value));
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
