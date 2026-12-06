using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using MediaPortal.Profile;

namespace MailTip
{
    internal sealed class MailAccount
    {
        public string Name { get; set; }
        public string Protocol { get; set; }
        public string Host { get; set; }
        public int Port { get; set; }
        public bool UseSsl { get; set; }
        public string User { get; set; }
        public string PasswordCipher { get; set; }
        public string ProviderImage { get; set; }
        public string TrashFolder { get; set; }
        public int MaxMessages { get; set; }
        public bool DownloadAttachments { get; set; }

        public MailAccount()
        {
            Name = string.Empty;
            Protocol = "IMAP";
            Host = string.Empty;
            Port = 993;
            UseSsl = true;
            User = string.Empty;
            PasswordCipher = string.Empty;
            ProviderImage = string.Empty;
            TrashFolder = string.Empty;
            MaxMessages = 25;
            DownloadAttachments = true;
        }

        internal string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(Name))
                {
                    return Name;
                }
                if (!string.IsNullOrEmpty(User))
                {
                    return User;
                }
                return Host;
            }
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

        internal MailAccount Clone()
        {
            return new MailAccount
            {
                Name = Name,
                Protocol = Protocol,
                Host = Host,
                Port = Port,
                UseSsl = UseSsl,
                User = User,
                PasswordCipher = PasswordCipher,
                ProviderImage = ProviderImage,
                TrashFolder = TrashFolder,
                MaxMessages = MaxMessages,
                DownloadAttachments = DownloadAttachments
            };
        }

        internal void Normalize()
        {
            if (string.IsNullOrEmpty(Protocol))
            {
                Protocol = "IMAP";
            }
            if (Port <= 0)
            {
                Port = Protocol == "POP3" ? (UseSsl ? 995 : 110) : (UseSsl ? 993 : 143);
            }
            if (MaxMessages < 1 || MaxMessages > 200)
            {
                MaxMessages = 25;
            }
        }
    }

    internal sealed class MailTipSettings
    {
        private const string Section = "MailTip";

        public List<MailAccount> Accounts { get; set; }
        public int ActiveAccountIndex { get; set; }
        public int RefreshSeconds { get; set; }
        public string SortOrder { get; set; }
        public string Filter { get; set; }

        internal MailTipSettings()
        {
            Accounts = new List<MailAccount>();
            ActiveAccountIndex = 0;
            RefreshSeconds = 5;
            SortOrder = "DateDesc";
            Filter = "All";
        }

        internal MailAccount ActiveAccount
        {
            get
            {
                Normalize();
                return Accounts[ActiveAccountIndex];
            }
        }

        internal void Normalize()
        {
            if (Accounts == null)
            {
                Accounts = new List<MailAccount>();
            }
            if (Accounts.Count == 0)
            {
                Accounts.Add(new MailAccount());
            }
            foreach (MailAccount account in Accounts)
            {
                account.Normalize();
            }
            if (ActiveAccountIndex < 0 || ActiveAccountIndex >= Accounts.Count)
            {
                ActiveAccountIndex = 0;
            }
            if (RefreshSeconds < 1 || RefreshSeconds > 3600)
            {
                RefreshSeconds = 5;
            }
            if (string.IsNullOrEmpty(SortOrder))
            {
                SortOrder = "DateDesc";
            }
            if (string.IsNullOrEmpty(Filter))
            {
                Filter = "All";
            }
        }

        internal static MailTipSettings Load()
        {
            MailTipSettings settings = new MailTipSettings();
            try
            {
                using (Settings reader = new MPSettings())
                {
                    string json = reader.GetValueAsString(Section, "accounts", string.Empty);
                    if (!string.IsNullOrEmpty(json))
                    {
                        List<MailAccount> accounts = new JavaScriptSerializer().Deserialize<List<MailAccount>>(json);
                        if (accounts != null)
                        {
                            settings.Accounts = accounts;
                        }
                    }
                    settings.ActiveAccountIndex = reader.GetValueAsInt(Section, "activeAccount", 0);
                    settings.RefreshSeconds = reader.GetValueAsInt(Section, "refreshSeconds", 5);
                    settings.SortOrder = reader.GetValueAsString(Section, "sortOrder", "DateDesc");
                    settings.Filter = reader.GetValueAsString(Section, "filter", "All");

                    if (settings.Accounts.Count == 0)
                    {
                        string legacy = reader.GetValueAsString(Section, "account", string.Empty);
                        if (!string.IsNullOrEmpty(legacy))
                        {
                            MailAccount account = new JavaScriptSerializer().Deserialize<MailAccount>(legacy);
                            if (account != null)
                            {
                                settings.Accounts.Add(account);
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            settings.Normalize();
            return settings;
        }

        internal void Save()
        {
            Normalize();
            string json = new JavaScriptSerializer().Serialize(Accounts);
            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "accounts", json);
                writer.SetValue(Section, "activeAccount", ActiveAccountIndex);
                writer.SetValue(Section, "refreshSeconds", RefreshSeconds);
                writer.SetValue(Section, "sortOrder", SortOrder);
                writer.SetValue(Section, "filter", Filter);
            }
        }
    }
}
