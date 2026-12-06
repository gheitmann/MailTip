using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MailKit.Security;
using MimeKit;
using MimeKit.Text;

namespace MailTip
{
    internal sealed class MailAttachmentInfo
    {
        internal string FileName { get; set; }
        internal long Size { get; set; }
        internal string ContentType { get; set; }
    }

    internal sealed class MailMessageInfo
    {
        internal string Id { get; set; }
        internal string From { get; set; }
        internal string To { get; set; }
        internal string Cc { get; set; }
        internal string Subject { get; set; }
        internal DateTime Date { get; set; }
        internal int Priority { get; set; }
        internal long Size { get; set; }
        internal bool IsRead { get; set; }
        internal bool HasAttachments { get; set; }
        internal int AttachmentCount { get; set; }
        internal string Body { get; set; }
        internal List<MailAttachmentInfo> Attachments { get; set; }
        internal MimeMessage Message { get; set; }

        internal MailMessageInfo()
        {
            From = string.Empty;
            To = string.Empty;
            Cc = string.Empty;
            Subject = string.Empty;
            Body = string.Empty;
            Attachments = new List<MailAttachmentInfo>();
        }
    }

    internal sealed class MailService : IDisposable
    {
        private ImapClient imap;
        private Pop3Client pop3;
        private bool isImap;
        private readonly Dictionary<string, MailMessageInfo> cached = new Dictionary<string, MailMessageInfo>();

        internal void Load(MailAccount account, int max, bool downloadAttachments)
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
                imap.Inbox.Open(FolderAccess.ReadWrite);

                int count = imap.Inbox.Count;
                int start = Math.Max(0, count - max);
                if (count > 0)
                {
                    IList<IMessageSummary> summaries = imap.Inbox.Fetch(start, -1,
                        MessageSummaryItems.UniqueId | MessageSummaryItems.Flags | MessageSummaryItems.Size);
                    foreach (IMessageSummary summary in summaries)
                    {
                        try
                        {
                            MimeMessage message = imap.Inbox.GetMessage(summary.UniqueId);
                            bool isRead = summary.Flags.HasValue &&
                                          (summary.Flags.Value & MessageFlags.Seen) != 0;
                            MailMessageInfo info = FromMessage(message, summary.UniqueId.Id.ToString(),
                                summary.Size ?? 0, isRead);
                            cached[info.Id] = info;
                        }
                        catch
                        {
                        }
                    }
                }
            }
            else
            {
                pop3 = new Pop3Client();
                pop3.Timeout = 30000;
                pop3.Connect(account.Host, account.Port,
                    account.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);
                pop3.Authenticate(account.User, account.GetPassword());

                int count = pop3.Count;
                int start = Math.Max(0, count - max);
                for (int i = start; i < count; i++)
                {
                    try
                    {
                        MimeMessage message = pop3.GetMessage(i);
                        MailMessageInfo info = FromMessage(message, i.ToString(), 0, false);
                        cached[info.Id] = info;
                    }
                    catch
                    {
                    }
                }
            }
        }

        private MailMessageInfo FromMessage(MimeMessage message, string id, long size, bool isRead)
        {
            MailMessageInfo info = new MailMessageInfo();
            info.Id = id;
            info.From = FormatAddresses(message.From);
            info.To = FormatAddresses(message.To);
            info.Cc = FormatAddresses(message.Cc);
            info.Subject = string.IsNullOrEmpty(message.Subject) ? "(no subject)" : message.Subject;
            info.Date = message.Date.LocalDateTime;
            info.Priority = message.Priority == MessagePriority.Urgent ? 2 :
                            (message.Priority == MessagePriority.NonUrgent ? 0 : 1);
            info.Size = size > 0 ? size : message.ToString().Length;
            info.IsRead = isRead;
            info.Body = GetTextBody(message);
            info.Message = message;

            foreach (MimeEntity entity in message.Attachments)
            {
                MimePart part = entity as MimePart;
                MailAttachmentInfo attachment = new MailAttachmentInfo();
                attachment.FileName = part != null && !string.IsNullOrEmpty(part.FileName)
                    ? part.FileName
                    : "attachment";
                attachment.ContentType = part != null ? part.ContentType.MimeType : "application/octet-stream";
                try
                {
                    if (part != null && part.Content != null && part.Content.Stream != null)
                    {
                        attachment.Size = part.Content.Stream.Length;
                    }
                }
                catch
                {
                }
                info.Attachments.Add(attachment);
            }
            info.AttachmentCount = info.Attachments.Count;
            info.HasAttachments = info.AttachmentCount > 0;
            return info;
        }

        internal List<MailMessageInfo> GetMessages()
        {
            List<MailMessageInfo> result = new List<MailMessageInfo>(cached.Values);
            return result;
        }

        internal MailMessageInfo GetMessage(string id)
        {
            MailMessageInfo info;
            return cached.TryGetValue(id, out info) ? info : null;
        }

        internal string GetBody(string id)
        {
            MailMessageInfo info = GetMessage(id);
            return info == null ? string.Empty : info.Body;
        }

        internal void Delete(string id, bool moveToTrash, string trashFolder)
        {
            if (isImap)
            {
                UniqueId uid = new UniqueId(uint.Parse(id));
                if (moveToTrash && !string.IsNullOrEmpty(trashFolder))
                {
                    IMailFolder trash = imap.GetFolder(trashFolder);
                    if (trash != null)
                    {
                        imap.Inbox.MoveTo(uid, trash);
                        return;
                    }
                }
                imap.Inbox.AddFlags(uid, MessageFlags.Deleted, true);
                imap.Inbox.Expunge();
            }
            else
            {
                pop3.DeleteMessage(int.Parse(id));
                pop3.Disconnect(true);
                pop3 = null;
            }
            cached.Remove(id);
        }

        internal int SaveAttachments(string id, string folder)
        {
            MailMessageInfo info = GetMessage(id);
            if (info == null || info.Message == null)
            {
                return 0;
            }
            Directory.CreateDirectory(folder);
            int saved = 0;
            foreach (MimeEntity entity in info.Message.Attachments)
            {
                MimePart part = entity as MimePart;
                if (part == null)
                {
                    continue;
                }
                try
                {
                    string fileName = string.IsNullOrEmpty(part.FileName) ? "attachment" : part.FileName;
                    foreach (char invalid in Path.GetInvalidFileNameChars())
                    {
                        fileName = fileName.Replace(invalid, '_');
                    }
                    string path = Path.Combine(folder, fileName);
                    int suffix = 1;
                    while (File.Exists(path))
                    {
                        string baseName = Path.GetFileNameWithoutExtension(fileName);
                        string extension = Path.GetExtension(fileName);
                        path = Path.Combine(folder, baseName + " (" + suffix + ")" + extension);
                        suffix++;
                    }
                    using (FileStream stream = File.Create(path))
                    {
                        part.Content.DecodeTo(stream);
                    }
                    saved++;
                }
                catch
                {
                }
            }
            return saved;
        }

        private static string GetTextBody(MimeMessage message)
        {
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

        private static string FormatAddresses(InternetAddressList addresses)
        {
            if (addresses == null || addresses.Count == 0)
            {
                return string.Empty;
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
