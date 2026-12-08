using System.Runtime.Serialization;

namespace ExaltedSanctum.Protocol
{
    [DataContract] public sealed class AccountProfile
    {
        [DataMember(Name = "username")] public string Username { get; set; }
        [DataMember(Name = "email")] public string Email { get; set; }
        [DataMember(Name = "emailVerified")] public bool EmailVerified { get; set; }
        [DataMember(Name = "pendingEmail")] public string PendingEmail { get; set; }
        [DataMember(Name = "verificationRetryAfterSeconds")] public int VerificationRetryAfterSeconds { get; set; }
    }

    public sealed class AccountClient
    {
        [DataContract] private sealed class Message
        {
            [DataMember(Name = "message")] public string Text { get; set; }
        }
        [DataContract] private sealed class Verification
        {
            [DataMember(Name = "email")] public string Email;
            [DataMember(Name = "currentPassword")] public string Password;
        }
        [DataContract] private sealed class Recovery
        {
            [DataMember(Name = "username")] public string Username;
            [DataMember(Name = "email")] public string Email;
        }
        [DataContract] private sealed class Redemption
        {
            [DataMember(Name = "token")] public string Token;
            [DataMember(Name = "newPassword", EmitDefaultValue = false)] public string Password;
        }
        [DataContract] private sealed class PasswordChange
        {
            [DataMember(Name = "username")] public string Username;
            [DataMember(Name = "currentPassword")] public string Current;
            [DataMember(Name = "newPassword")] public string Next;
        }
        private readonly PlatformSession session;
        public AccountClient(PlatformSession session) { this.session = session; }
        public AccountClient(string host, int port) { session = new PlatformSession(host, port); }
        public AccountProfile Profile() { return session.AccountRequest<AccountProfile>("/api/v1/account/profile", null, true); }
        public void RequestVerification(string email, string currentPassword)
        {
            session.AccountRequest<Message>("/api/v1/account/request-verification", new Verification { Email = email, Password = currentPassword }, true);
        }
        public void RequestRecovery(string username, string email)
        {
            session.AccountRequest<Message>("/api/v1/recovery/request", new Recovery { Username = username, Email = email }, false);
        }
        public void VerifyEmail(string token)
        {
            session.AccountRequest<Message>("/api/v1/recovery/verify-email", new Redemption { Token = token }, false);
        }
        public void ResetPassword(string token, string password)
        {
            session.AccountRequest<Message>("/api/v1/recovery/reset-password", new Redemption { Token = token, Password = password }, false);
        }
        public void ChangePassword(string username, string currentPassword, string newPassword)
        {
            session.AccountRequest<Message>("/api/v1/auth/change-password", new PasswordChange { Username = username, Current = currentPassword, Next = newPassword }, false);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
