using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace ExaltedSanctum.Platform;

public sealed record SmtpSettings(string Host, int Port, string User, string Password, string From, string FromName, string? CertificateSha256);

public sealed class SmtpAccountMail : IAccountMail
{
    private readonly SmtpSettings settings;
    private readonly Uri actionUrl;
    private readonly ILogger logger;
    private readonly MailboxAddress from;

    public SmtpAccountMail(SmtpSettings settings, string actionUrl, ILogger logger)
    {
        this.settings = settings;
        this.logger = logger;
        this.actionUrl = new Uri(actionUrl);
        if (string.IsNullOrWhiteSpace(settings.Host) || settings.Port <= 0 || settings.Port > 65535)
            throw new InvalidOperationException("mailMode:Smtp needs smtpHost and smtpPort (587).");
        if (string.IsNullOrWhiteSpace(settings.User) || string.IsNullOrWhiteSpace(settings.Password) || settings.Password == "CHANGE_ME")
            throw new InvalidOperationException("mailMode:Smtp needs smtpUser and smtpPassword (the provider's SMTP credentials).");
        if (!MailboxAddress.TryParse(settings.From, out var parsedFrom) || parsedFrom.Address.IndexOf('@') <= 0)
            throw new InvalidOperationException("mailFrom must be an address at the sending domain, such as noreply@exaltedsanctum.com.");
        from = new MailboxAddress(string.IsNullOrWhiteSpace(settings.FromName) ? "Exalted Sanctum" : settings.FromName.Trim(), parsedFrom.Address);
        if (!string.IsNullOrEmpty(settings.CertificateSha256) && !(settings.CertificateSha256.Length == 64 && settings.CertificateSha256.All(Uri.IsHexDigit)))
            throw new InvalidOperationException("smtpCertificateSha256 is the certificate's SHA-256 thumbprint as 64 hex digits, or empty.");
        if (this.actionUrl.Query.Length != 0 || this.actionUrl.Fragment.Length != 0)
            throw new InvalidOperationException("The mail action URL may carry no query or fragment.");
        if (!(this.actionUrl.Scheme == "https" && this.actionUrl.HostNameType == UriHostNameType.Dns))
            logger.LogWarning("Account mail links point at {ActionUrl}, which only this network can open; set publicHost and httpsPort for players", this.actionUrl);
    }

    public async Task Deliver(string email, string purpose, string token, DateTime expires, string username) => await Send(email, purpose, token, expires, username);

    public async Task<string> Send(string email, string purpose, string token, DateTime expires, string username)
    {
        var mail = AccountMail.Compose(actionUrl, email, purpose, token, expires, username);
        var message = new MimeMessage();
        message.From.Add(from);
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = mail.Subject;
        message.Body = Body(mail);
        using var client = new SmtpClient { Timeout = 30_000 };
        client.ServerCertificateValidationCallback = Validate;
        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(settings.User, settings.Password);
            var reply = (await client.SendAsync(message)).ResponseText;
            await client.DisconnectAsync(true);
            logger.LogInformation("Account mail ({Purpose}) sent through {Host}: {Reply}", purpose, settings.Host, reply);
            return reply;
        }
        catch (Exception error)
        {
            var detail = error switch
            {
                SmtpCommandException command => $"{(int)command.StatusCode} {command.ErrorCode}",
                SmtpProtocolException => "protocol error",
                AuthenticationException => "authentication refused",
                _ => error.GetType().Name
            };
            logger.LogError("Account mail ({Purpose}) through {Host}:{Port} failed: {Detail}", purpose, settings.Host, settings.Port, detail);
            throw;
        }
    }

    private bool Validate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        if (certificate == null) return false;
        if (string.IsNullOrEmpty(settings.CertificateSha256)) return errors == SslPolicyErrors.None;
        return string.Equals(Convert.ToHexString(SHA256.HashData(certificate.GetRawCertData())), settings.CertificateSha256, StringComparison.OrdinalIgnoreCase);
    }

    private static MimeEntity Body(AccountMail mail)
    {
        bool reset = mail.Purpose == "reset";
        var what = reset ? "reset your Exalted Sanctum password" : "verify the email address of your Exalted Sanctum account";
        var until = mail.ExpiresAt.ToUniversalTime().ToString("d MMMM yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
        var ignore = reset ? "If you did not ask for a reset, ignore this mail; your password stays as it is."
            : "If you did not ask for this, ignore this mail.";
        var builder = new BodyBuilder
        {
            TextBody = $"Hello {mail.Username},\r\n\r\nOpen this link to {what}:\r\n{mail.Link}\r\n\r\n" +
                $"Or paste this code where the game asks for it:\r\n{mail.Code}\r\n\r\nThe link and the code work until {until}. {ignore}\r\n",
            HtmlBody = $"<!doctype html><html><body style=\"font-family:sans-serif;font-size:15px;color:#222\">" +
                $"<p>Hello {WebUtility.HtmlEncode(mail.Username)},</p>" +
                $"<p>Open this link to {what}:<br><a href=\"{WebUtility.HtmlEncode(mail.Link)}\">{WebUtility.HtmlEncode(mail.Link)}</a></p>" +
                $"<p>Or paste this code where the game asks for it:<br><code>{mail.Code}</code></p>" +
                $"<p>The link and the code work until {until}. {ignore}</p></body></html>"
        };
        return builder.ToMessageBody();
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
