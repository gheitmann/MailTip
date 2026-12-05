using System;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using MediaPortal.Profile;

namespace MailTip
{
    internal sealed class MailAccount
    {
        public string Protocol { get; set; }
        public string Host { get; set; }
        public int Port { get; set; }
        public bool UseSsl { get; set; }
        public string User { get; set; }
        public string PasswordCipher { get; set; }

        internal MailAccount()
        {
            Protocol = "IMAP";
            Host = string.Empty;
            Port = 993;
            UseSsl = true;
            User = string.Empty;
            PasswordCipher = string.Empty;
        }

        internal string GetPassword()
        {
            if (string.IsNullOrEmpty(PasswordCipher))
            {
                return string.Empty;
            }
            try
            {
                byte[] data = Convert.FromBase64String(PasswordCipher);
                byte[] plain = ProtectedData.Unprotect(data, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plain);
            }
            catch
            {
                return string.Empty;
            }
        }

        internal void SetPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                PasswordCipher = string.Empty;
                return;
            }
            byte[] plain = Encoding.UTF8.GetBytes(password);
            byte[] data = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            PasswordCipher = Convert.ToBase64String(data);
        }
    }

    internal sealed class MailTipSettings
    {
        private const string Section = "MailTip";

        public MailAccount Account { get; set; }

        internal MailTipSettings()
        {
            Account = new MailAccount();
        }

        internal static MailTipSettings Load()
        {
            MailTipSettings settings = new MailTipSettings();
            try
            {
                using (Settings reader = new MPSettings())
                {
                    string json = reader.GetValueAsString(Section, "account", string.Empty);
                    if (!string.IsNullOrEmpty(json))
                    {
                        MailAccount account = new JavaScriptSerializer().Deserialize<MailAccount>(json);
                        if (account != null)
                        {
                            settings.Account = account;
                        }
                    }
                }
            }
            catch
            {
            }
            if (settings.Account.Port <= 0)
            {
                settings.Account.Port = settings.Account.Protocol == "POP3" ? 995 : 993;
            }
            return settings;
        }

        internal void Save()
        {
            string json = new JavaScriptSerializer().Serialize(Account);
            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "account", json);
            }
        }
    }
}
