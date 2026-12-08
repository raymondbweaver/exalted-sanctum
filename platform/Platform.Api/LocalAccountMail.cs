using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;

namespace ExaltedSanctum.Platform;

public sealed record AccountMail(string To, string Subject, string Purpose, string Link, string Code, DateTime ExpiresAt, string Username)
{
    public static AccountMail Compose(Uri actionUrl, string email, string purpose, string token, DateTime expires, string username)
    {
        var link = actionUrl.AbsoluteUri + "#purpose=" + Uri.EscapeDataString(purpose) + "&token=" + Uri.EscapeDataString(token);
        return new AccountMail(email, purpose == "reset" ? "Reset your Exalted Sanctum password" : "Verify your Exalted Sanctum email", purpose, link, token, expires, username);
    }
}

public interface IAccountMail
{
    Task Deliver(string email, string purpose, string token, DateTime expires, string username);
}

public sealed class LocalAccountMail : IAccountMail
{
    private readonly string directory;
    private readonly Uri actionUrl;

    public LocalAccountMail(string directory, string actionUrl)
    {
        this.directory = Path.GetFullPath(directory);
        this.actionUrl = new Uri(actionUrl);
        bool plainPrivate = this.actionUrl.Scheme == "http" &&
            System.Net.IPAddress.TryParse(this.actionUrl.Host, out var address) && ExaltedSanctum.Protocol.PrivateNetwork.IsPrivate(address);
        bool publicHttps = this.actionUrl.Scheme == "https" && this.actionUrl.HostNameType == UriHostNameType.Dns;
        if (!(plainPrivate || publicHttps) || this.actionUrl.Query.Length != 0 || this.actionUrl.Fragment.Length != 0)
            throw new InvalidOperationException("The local outbox requires a loopback or home-network action URL, or https on the public name.");
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The local account outbox requires Windows user permissions.");
        Directory.CreateDirectory(this.directory);
        var permissions = new DirectorySecurity();
        permissions.SetAccessRuleProtection(true, false);
        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("No Windows user identity.");
        foreach (var owner in new[] { user, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null) })
            permissions.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        try { new DirectoryInfo(this.directory).SetAccessControl(permissions); }
        catch (UnauthorizedAccessException)
        {
            if (!AlreadyPrivate(this.directory, user))
                throw new UnauthorizedAccessException("The account outbox " + this.directory + " belongs to another Windows user and this one (" +
                    WindowsIdentity.GetCurrent().Name + ") cannot make it private: give the folder to this user, or delete it and the platform makes it again.");
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static bool AlreadyPrivate(string directory, SecurityIdentifier user)
    {
        try
        {
            var rules = new DirectoryInfo(directory).GetAccessControl();
            if (!rules.AreAccessRulesProtected) return false;
            var allowed = new[] { user, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) };
            foreach (FileSystemAccessRule rule in rules.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Allow && !allowed.Contains((SecurityIdentifier)rule.IdentityReference)) return false;
            var probe = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".probe");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException) { return false; }
    }

    public async Task Deliver(string email, string purpose, string token, DateTime expires, string username)
    {
        var mail = AccountMail.Compose(actionUrl, email, purpose, token, expires, username);
        var path = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".json");
        var temporary = path + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await JsonSerializer.SerializeAsync(stream, mail, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
