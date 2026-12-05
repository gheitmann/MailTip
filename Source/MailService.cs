using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MailKit.Security;
using MimeKit;
using MimeKit.Text;

namespace MailTip
{
    internal sealed class MailSummary
    {
        internal string Id { get; set; }
        internal string From { get; set; }
        internal string Subject { get; set; }
        internal DateTime Date { get; set; }
        internal int Size { get; set; }
    }

    internal sealed class MailService : IDisposable
    {
        private ImapClient imap;
        private Pop3Client pop3;
        private bool isImap;
        private readonly Dictionary<string, MimeMessage> cached = new Dictionary<string, MimeMessage>();

        internal void Load(MailAccount account, int max)
        {
            Dispose();
            cached.Clear();
            isImap = account.Protocol == "IMAP";

            if (isImap)
            {
                imap = new ImapClient();
                imap.Timeout = 30000;
                imap.Connect(account.Host, account.Port,
                    account.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);
                imap.Authenticate(account.User, account.GetPassword());
                imap.Inbox.Open(FolderAccess.ReadOnly);
            }
            else
            {
                pop3 = new Pop3Client();
                pop3.Timeout = 30000;
                pop3.Connect(account.Host, account.Port,
                    account.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);
                pop3.Authenticate(account.User, account.GetPassword());
            }
        }

        internal List<MailSummary> GetSummaries(int max)
        {
            List<MailSummary> result = new List<MailSummary>();
            if (isImap)
            {
                if (imap == null || imap.Inbox == null)
                {
                    return result;
                }
                IList<IMessageSummary> messages = imap.Inbox.Fetch(0, -1,
                    MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope |
                    MessageSummaryItems.InternalDate | MessageSummaryItems.Size);
                int start = Math.Max(0, messages.Count - max);
                for (int i = messages.Count - 1; i >= start; i--)
                {
                    IMessageSummary summary = messages[i];
                    MailSummary item = new MailSummary();
                    item.Id = summary.UniqueId.Id.ToString();
                    item.From = FormatAddresses(summary.Envelope.From);
                    item.Subject = summary.Envelope.Subject ?? "(no subject)";
                    item.Date = summary.Envelope.Date.HasValue
                        ? summary.Envelope.Date.Value.DateTime
                        : (summary.InternalDate.HasValue ? summary.InternalDate.Value.DateTime : DateTime.MinValue);
                    item.Size = (int)(summary.Size ?? 0);
                    result.Add(item);
                }
            }
            else
            {
                if (pop3 == null)
                {
                    return result;
                }
                int count = pop3.Count;
                int start = Math.Max(0, count - max);
                for (int i = count - 1; i >= start; i--)
                {
                    MimeMessage message = pop3.GetMessage(i);
                    string id = i.ToString();
                    cached[id] = message;
                    MailSummary item = new MailSummary();
                    item.Id = id;
                    item.From = FormatAddresses(message.From);
                    item.Subject = message.Subject ?? "(no subject)";
                    item.Date = message.Date.LocalDateTime;
                    item.Size = message.ToString().Length;
                    result.Add(item);
                }
            }
            return result;
        }

        internal string GetBody(string id)
        {
            try
            {
                MimeMessage message;
                if (!cached.TryGetValue(id, out message))
                {
                    if (isImap)
                    {
                        message = imap.Inbox.GetMessage(new UniqueId(uint.Parse(id)));
                    }
                    else
                    {
                        message = pop3.GetMessage(int.Parse(id));
                    }
                    cached[id] = message;
                }

                string text = message.GetTextBody(TextFormat.Plain);
                if (string.IsNullOrEmpty(text))
                {
                    text = message.HtmlBody ?? string.Empty;
                    text = Regex.Replace(text, "<[^>]+>", " ");
                    text = System.Net.WebUtility.HtmlDecode(text);
                    text = Regex.Replace(text, @"\s+", " ").Trim();
                }
                return text;
            }
            catch (Exception error)
            {
                return "Could not load the message body: " + error.Message;
            }
        }

        internal void Delete(string id)
        {
            if (isImap)
            {
                UniqueId uid = new UniqueId(uint.Parse(id));
                imap.Inbox.AddFlags(uid, MessageFlags.Deleted, true);
                imap.Inbox.Expunge();
            }
            else
            {
                pop3.DeleteMessage(int.Parse(id));
                pop3.Disconnect(true);
                pop3 = null;
            }
        }

        private static string FormatAddresses(InternetAddressList addresses)
        {
            if (addresses == null || addresses.Count == 0)
            {
                return "(unknown)";
            }
            List<string> values = new List<string>();
            foreach (InternetAddress address in addresses)
            {
                MailboxAddress mailbox = address as MailboxAddress;
                if (mailbox != null)
                {
                    values.Add(string.IsNullOrEmpty(mailbox.Name)
                        ? mailbox.Address
                        : mailbox.Name + " <" + mailbox.Address + ">");
                }
                else
                {
                    values.Add(address.ToString());
                }
            }
            return string.Join(", ", values.ToArray());
        }

        public void Dispose()
        {
            if (imap != null)
            {
                try { imap.Disconnect(true); } catch { }
                imap.Dispose();
                imap = null;
            }
            if (pop3 != null)
            {
                try { pop3.Disconnect(true); } catch { }
                pop3.Dispose();
                pop3 = null;
            }
        }
    }
}
