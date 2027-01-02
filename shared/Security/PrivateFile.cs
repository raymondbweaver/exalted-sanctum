#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace ExaltedSanctum.Security
{
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static class PrivateFile
    {
        public static SecurityIdentifier Me { get { using (var me = WindowsIdentity.GetCurrent()) return me.User; } }
        public static SecurityIdentifier System { get { return new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null); } }
        public static SecurityIdentifier Administrators { get { return new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null); } }

        public static SecurityIdentifier Named(string account)
        {
            try { return (SecurityIdentifier)new NTAccount(account).Translate(typeof(SecurityIdentifier)); }
            catch (IdentityNotMappedException) { return null; }
        }

        public static void Write(string path, string text, bool replace, IEnumerable<SecurityIdentifier> readers)
        {
            var rules = new FileSecurity();
            rules.SetAccessRuleProtection(true, false);
            foreach (var reader in readers)
                if (reader != null) rules.AddAccessRule(new FileSystemAccessRule(reader, FileSystemRights.FullControl, AccessControlType.Allow));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileInfo(temporary).Create(FileMode.CreateNew, FileSystemRights.Write | FileSystemRights.ReadAttributes, FileShare.None, 4096, FileOptions.None, rules))
                {
                    var bytes = Encoding.UTF8.GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                }
                File.Move(temporary, path, replace);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        public static bool IsPrivate(string path, IEnumerable<SecurityIdentifier> readers)
        {
            var allowed = new HashSet<SecurityIdentifier>();
            foreach (var reader in readers) if (reader != null) allowed.Add(reader);
            var rules = new FileInfo(path).GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner);
            if (!rules.AreAccessRulesProtected) return false;
            var owner = (SecurityIdentifier)rules.GetOwner(typeof(SecurityIdentifier));
            if (owner == null || !allowed.Contains(owner)) return false;
            foreach (FileSystemAccessRule rule in rules.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Allow && !allowed.Contains((SecurityIdentifier)rule.IdentityReference)) return false;
            return true;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
