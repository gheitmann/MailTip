using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace MailTip
{
    public class MailTipWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 7970;

        [SkinControl(50)] protected GUIListControl messageList = null;

        private MailTipSettings settings;
        private MailService service;
        private List<MailMessageInfo> messages;
        private int selectedIndex;
        private bool german;
        private System.Windows.Forms.Timer refreshTimer;
        private volatile bool loading;
        private bool destroyed;

        public MailTipWindow()
        {
            GetID = WindowId;
        }

        public override int GetID
        {
            get { return WindowId; }
            set { }
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.Skin + @"\MailTip.xml");
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            destroyed = false;
            loading = false;
            settings = MailTipSettings.Load();
            german = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
            SetTranslations();
            LoadMessages(true);

            refreshTimer = new System.Windows.Forms.Timer();
            refreshTimer.Interval = Math.Max(5000, settings.RefreshSeconds * 1000);
            refreshTimer.Tick += delegate { LoadMessages(true); };
            refreshTimer.Start();
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            destroyed = true;
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
                refreshTimer = null;
            }
            if (service != null)
            {
                service.Dispose();
                service = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void LoadMessages(bool preserveSelection)
        {
            if (loading)
            {
                return;
            }

            string previousId = null;
            if (preserveSelection && messages != null && selectedIndex >= 0 && selectedIndex < messages.Count)
            {
                previousId = messages[selectedIndex].Id;
            }

            if (service != null)
            {
                service.Dispose();
                service = null;
            }
            messages = new List<MailMessageInfo>();
            selectedIndex = 0;

            MailAccount account = settings.ActiveAccount;
            Set("MailboxDescription", account.DisplayName);
            Set("MailboxIncomingHost", account.Host);
            Set("MailboxProviderImage", account.ProviderImage);

            if (string.IsNullOrEmpty(account.Host) || string.IsNullOrEmpty(account.User))
            {
                Set("Action", "Idle");
                Set("ReceiveProgress...", string.Empty);
                Set("MailCount", "0");
                Set("TranslationMailboxUndefined", T("Kein Postfach konfiguriert", "No mailbox configured"));
                if (messageList != null)
                {
                    messageList.Clear();
                }
                return;
            }

            loading = true;
            Set("Action", "Receive");
            Set("ReceiveProgress...", "...");

            MailLoadRequest pending = new MailLoadRequest();
            pending.Account = account;
            pending.PreviousId = previousId;

            // Talking to the mail server on the render thread froze MediaPortal
            // for the whole server timeout; the fetch now runs in the background.
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                MailService created = null;
                List<MailMessageInfo> loaded = null;
                Exception failure = null;
                try
                {
                    created = new MailService();
                    created.Load(pending.Account, pending.Account.MaxMessages, pending.Account.DownloadAttachments);
                    loaded = created.GetMessages();
                }
                catch (Exception error)
                {
                    failure = error;
                }
                pending.Service = created;
                pending.Messages = loaded;
                pending.Error = failure;
                try
                {
                    GUIWindowManager.SendThreadCallback(OnMessagesLoaded, 0, 0, pending);
                }
                catch
                {
                    loading = false;
                    if (created != null)
                    {
                        created.Dispose();
                    }
                }
            });
        }

        private sealed class MailLoadRequest
        {
            internal MailAccount Account;
            internal string PreviousId;
            internal MailService Service;
            internal List<MailMessageInfo> Messages;
            internal Exception Error;
        }

        private int OnMessagesLoaded(int param1, int param2, object data)
        {
            MailLoadRequest request = data as MailLoadRequest;
            loading = false;
            if (request == null)
            {
                return 0;
            }
            if (destroyed)
            {
                if (request.Service != null)
                {
                    request.Service.Dispose();
                }
                return 0;
            }

            if (request.Error != null)
            {
                Set("Action", "Idle");
                Set("ReceiveProgress...", string.Empty);
                Set("MailCount", "0");
                Set("MailboxDescription", request.Account.DisplayName);
                Set("MailboxIncomingHost", request.Account.Host);
                Set("MailboxProviderImage", request.Account.ProviderImage);
                Set("TranslationMailboxEmpty", T("Postfach konnte nicht geladen werden", "Mailbox could not be loaded"));
                if (messageList != null)
                {
                    messageList.Clear();
                }
                ClearMessageProperties();
                Log.Error("MailTip: " + request.Error);
                return 0;
            }

            service = request.Service;
            messages = ApplyFilterAndSort(request.Messages ?? new List<MailMessageInfo>());
            Log.Info("MailTip: loaded " + messages.Count + " message(s) from " + request.Account.Host);
            Set("Action", "Idle");
            Set("ReceiveProgress...", string.Empty);
            Set("MailCount", messages.Count.ToString(CultureInfo.InvariantCulture));
            PopulateList();
            if (messages.Count > 0)
            {
                int index = 0;
                if (request.PreviousId != null)
                {
                    for (int i = 0; i < messages.Count; i++)
                    {
                        if (messages[i].Id == request.PreviousId)
                        {
                            index = i;
                            break;
                        }
                    }
                }
                selectedIndex = index;
                if (messageList != null)
                {
                    messageList.SelectedListItemIndex = index;
                }
                DisplayMessage(index);
            }
            else
            {
                ClearMessageProperties();
            }
            return 0;
        }

        private List<MailMessageInfo> ApplyFilterAndSort(List<MailMessageInfo> source)
        {
            List<MailMessageInfo> result = new List<MailMessageInfo>();
            foreach (MailMessageInfo message in source)
            {
                if (settings.Filter == "Unread" && message.IsRead)
                {
                    continue;
                }
                if (settings.Filter == "HighPriority" && message.Priority != 2)
                {
                    continue;
                }
                if (settings.Filter == "WithAttachments" && !message.HasAttachments)
                {
                    continue;
                }
                result.Add(message);
            }

            result.Sort(delegate(MailMessageInfo a, MailMessageInfo b)
            {
                switch (settings.SortOrder)
                {
                    case "DateAsc":
                        return a.Date.CompareTo(b.Date);
                    case "Sender":
                        return string.Compare(a.From, b.From, StringComparison.CurrentCultureIgnoreCase);
                    case "Subject":
                        return string.Compare(a.Subject, b.Subject, StringComparison.CurrentCultureIgnoreCase);
                    default:
                        return b.Date.CompareTo(a.Date);
                }
            });
            return result;
        }

        private void PopulateList()
        {
            if (messageList == null)
            {
                return;
            }
            messageList.Clear();
            for (int i = 0; i < messages.Count; i++)
            {
                MailMessageInfo message = messages[i];
                GUIListItem item = new GUIListItem(message.Subject);
                item.ItemId = i;
                item.Label2 = message.From;
                item.Label3 = message.Date == DateTime.MinValue ? string.Empty : message.Date.ToString("dd.MM. HH:mm");
                item.IconImage = EnvelopeImage(message);
                item.OnItemSelected += OnItemSelected;
                messageList.Add(item);
            }
        }

        private void OnItemSelected(GUIListItem item, GUIControl parent)
        {
            if (item != null)
            {
                DisplayMessage(item.ItemId);
            }
        }

        private void DisplayMessage(int index)
        {
            if (messages == null || index < 0 || index >= messages.Count)
            {
                return;
            }
            selectedIndex = index;
            MailMessageInfo message = messages[index];
            Set("MailNumber", (index + 1).ToString(CultureInfo.InvariantCulture));
            Set("MailSender", message.From);
            Set("MailSubject", message.Subject);
            Set("MailDate", message.Date == DateTime.MinValue ? string.Empty : message.Date.ToString("dd.MM.yyyy"));
            Set("MailTime", message.Date == DateTime.MinValue ? string.Empty : message.Date.ToString("HH:mm"));
            Set("MailPriority", message.Priority == 2 ? T("hoch", "high") : (message.Priority == 0 ? T("niedrig", "low") : T("normal", "normal")));
            Set("MailSize", FormatSize(message.Size));
            Set("MailText", message.Body);
            Set("MailAttachment", message.AttachmentCount.ToString(CultureInfo.InvariantCulture));
            Set("MailEnvelopeImage", EnvelopeImage(message));
            Set("Action", "Idle");
            Set("ReceiveProgress...", string.Empty);
            Set("TranslationMailboxEmpty", T("Postfach ist leer", "Mailbox is empty"));
        }

        private void ClearMessageProperties()
        {
            Set("MailNumber", string.Empty);
            Set("MailSender", string.Empty);
            Set("MailSubject", string.Empty);
            Set("MailDate", string.Empty);
            Set("MailTime", string.Empty);
            Set("MailPriority", string.Empty);
            Set("MailSize", string.Empty);
            Set("MailText", string.Empty);
            Set("MailAttachment", "0");
            Set("MailEnvelopeImage", string.Empty);
        }

        private static string EnvelopeImage(MailMessageInfo message)
        {
            string priority = message.Priority == 2 ? "high" : (message.Priority == 0 ? "low" : "normal");
            return message.HasAttachments ? priority + "attachment.png" : priority + ".png";
        }

        private void ShowActionMenu()
        {
            GUIDialogMenu menu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
            if (menu == null)
            {
                return;
            }
            menu.Reset();
            menu.SetHeading("MailTip");
            menu.Add(T("Postfach wechseln", "Change mailbox"));
            menu.Add(T("Ausgewählte Nachricht löschen/verschieben", "Delete/trash selected message"));
            menu.Add(T("Alle Nachrichten löschen/verschieben", "Delete/trash all messages"));
            menu.Add(T("Anhänge speichern", "Save attachments"));
            menu.Add(T("Synchronisieren", "Synchronize"));
            menu.Add(T("Einstellungen", "Settings"));
            menu.DoModal(GetID);

            switch (menu.SelectedLabel)
            {
                case 0:
                    ShowMailboxMenu();
                    break;
                case 1:
                    DeleteSelected();
                    break;
                case 2:
                    DeleteAll();
                    break;
                case 3:
                    SaveAttachments();
                    break;
                case 4:
                    LoadMessages(true);
                    break;
                case 5:
                    OpenSettings();
                    break;
            }
        }

        private void OpenSettings()
        {
            using (MailTipSetupForm form = new MailTipSetupForm(settings))
            {
                if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    settings = MailTipSettings.Load();
                    SetTranslations();
                    LoadMessages(false);
                }
            }
        }

        private void ShowMailboxMenu()
        {
            GUIDialogMenu menu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
            if (menu == null)
            {
                return;
            }
            menu.Reset();
            menu.SetHeading(T("Postfach", "Mailbox"));
            foreach (MailAccount account in settings.Accounts)
            {
                menu.Add(account.DisplayName);
            }
            menu.DoModal(GetID);
            if (menu.SelectedLabel >= 0 && menu.SelectedLabel < settings.Accounts.Count)
            {
                settings.ActiveAccountIndex = menu.SelectedLabel;
                settings.Save();
                LoadMessages(false);
            }
        }

        private void DeleteSelected()
        {
            if (messages == null || messages.Count == 0 || service == null)
            {
                return;
            }
            if (selectedIndex < 0 || selectedIndex >= messages.Count)
            {
                return;
            }
            MailAccount account = settings.ActiveAccount;
            bool moveToTrash = account.Protocol == "IMAP" && !string.IsNullOrEmpty(account.TrashFolder);
            if (!Confirm(moveToTrash
                ? T("Ausgewählte Nachricht in den Papierkorb verschieben?", "Move selected message to trash?")
                : T("Ausgewählte Nachricht löschen?", "Delete selected message?")))
            {
                return;
            }
            try
            {
                service.Delete(messages[selectedIndex].Id, moveToTrash, account.TrashFolder);
                LoadMessages(true);
            }
            catch (Exception error)
            {
                Set("Action", "Idle");
                Set("ReceiveProgress...", T("Löschen fehlgeschlagen: ", "Delete failed: ") + error.Message);
            }
        }

        private void DeleteAll()
        {
            if (messages == null || messages.Count == 0 || service == null)
            {
                return;
            }
            MailAccount account = settings.ActiveAccount;
            bool moveToTrash = account.Protocol == "IMAP" && !string.IsNullOrEmpty(account.TrashFolder);
            if (!Confirm(moveToTrash
                ? T("Alle Nachrichten in den Papierkorb verschieben?", "Move all messages to trash?")
                : T("Alle Nachrichten löschen?", "Delete all messages?")))
            {
                return;
            }
            try
            {
                List<string> ids = new List<string>();
                foreach (MailMessageInfo message in messages)
                {
                    ids.Add(message.Id);
                }
                if (account.Protocol == "POP3")
                {
                    ids.Reverse();
                }
                foreach (string id in ids)
                {
                    service.Delete(id, moveToTrash, account.TrashFolder);
                }
                LoadMessages(false);
            }
            catch (Exception error)
            {
                Set("Action", "Idle");
                Set("ReceiveProgress...", T("Löschen fehlgeschlagen: ", "Delete failed: ") + error.Message);
            }
        }

        private void SaveAttachments()
        {
            if (messages == null || messages.Count == 0 || service == null ||
                selectedIndex < 0 || selectedIndex >= messages.Count)
            {
                return;
            }
            MailMessageInfo message = messages[selectedIndex];
            if (!message.HasAttachments)
            {
                Set("ReceiveProgress...", T("Keine Anhänge", "No attachments"));
                return;
            }
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "MailTip", SanitizeFileName(message.Subject));
            try
            {
                int saved = service.SaveAttachments(message.Id, folder);
                Set("ReceiveProgress...", saved + T(" Anhang/Anhänge gespeichert in ", " attachment(s) saved to ") + folder);
            }
            catch (Exception error)
            {
                Set("ReceiveProgress...", T("Anhänge speichern fehlgeschlagen: ", "Saving attachments failed: ") + error.Message);
            }
        }

        private bool Confirm(string text)
        {
            GUIDialogYesNo dialog = (GUIDialogYesNo)GUIWindowManager.GetWindow(
                (int)GUIWindow.Window.WINDOW_DIALOG_YES_NO);
            if (dialog == null)
            {
                return false;
            }
            dialog.SetHeading("MailTip");
            dialog.SetLine(1, text);
            dialog.SetYesLabel(T("Ja", "Yes"));
            dialog.SetNoLabel(T("Nein", "No"));
            dialog.DoModal(GetID);
            return dialog.IsConfirmed;
        }

        private static string SanitizeFileName(string text)
        {
            string value = string.IsNullOrEmpty(text) ? "mail" : text;
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(invalid, '_');
            }
            if (value.Length > 60)
            {
                value = value.Substring(0, 60);
            }
            return value;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes <= 0)
            {
                return "0 KB";
            }
            if (bytes >= 1024 * 1024)
            {
                return (bytes / 1024.0 / 1024.0).ToString("0.0") + " MB";
            }
            return (bytes / 1024.0).ToString("0.0") + " KB";
        }

        private void SetTranslations()
        {
            Set("TranslationAction", T("Aktion", "Action"));
            Set("TranslationAttachment", T("Anhang/Anhänge", "attachment(s)"));
            Set("TranslationMailboxEmpty", T("Postfach ist leer", "Mailbox is empty"));
            Set("TranslationMailboxUndefined", T("Kein Postfach konfiguriert", "No mailbox configured"));
            Set("TranslationNoAttachment", T("Keine Anhänge", "No attachments"));
            Set("TranslationOf", T("von", "of"));
            Set("TranslationPriority", T("Priorität", "Priority"));
            Set("FooterText", T("MENU: Einstellungen   INFO: Overlay   DELETE: löschen   BACK: zurück",
                "MENU: settings   INFO: overlay   DELETE: delete   BACK: exit"));
        }

        private void Set(string name, string value)
        {
            GUIPropertyManager.SetProperty("#MailTip." + name, value ?? string.Empty);
        }

        private string T(string de, string en)
        {
            return german ? de : en;
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                GUIWindowManager.ActivateWindow(79700);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                ShowActionMenu();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_DELETE_ITEM ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_DELETE_SELECTED_ITEM)
            {
                DeleteSelected();
                return;
            }

            base.OnAction(action);
        }

        protected override void OnClicked(int controlId, GUIControl control,
            MediaPortal.GUI.Library.Action.ActionType actionType)
        {
            switch (controlId)
            {
                case 2:
                    ShowMailboxMenu();
                    return;
                case 3:
                    DeleteSelected();
                    return;
                case 4:
                    DeleteAll();
                    return;
                case 5:
                    SaveAttachments();
                    return;
                case 9:
                    LoadMessages(true);
                    return;
            }
            base.OnClicked(controlId, control, actionType);
        }

        #region ISetupForm

        public string PluginName()
        {
            return "MailTip";
        }

        public string Description()
        {
            return "Read, trash and delete mail from up to ten POP3 or IMAP mailboxes, with attachments.";
        }

        public string Author()
        {
            return "Backdrop project";
        }

        public void ShowPlugin()
        {
            using (MailTipSetupForm form = new MailTipSetupForm(MailTipSettings.Load()))
            {
                form.ShowDialog();
            }
        }

        public bool CanEnable()
        {
            return true;
        }

        public int GetWindowId()
        {
            return WindowId;
        }

        public bool DefaultEnabled()
        {
            return true;
        }

        public bool HasSetup()
        {
            return true;
        }

        public bool GetHome(out string strButtonText, out string strButtonImage,
            out string strButtonImageFocus, out string strPictureImage)
        {
            strButtonText = PluginName();
            strButtonImage = string.Empty;
            strButtonImageFocus = string.Empty;
            strPictureImage = string.Empty;
            return true;
        }

        #endregion
    }

    public class MailTipOverlayWindow : GUIWindow
    {
        private const int OverlayId = 79700;

        public MailTipOverlayWindow()
        {
            GetID = OverlayId;
        }

        public override int GetID
        {
            get { return OverlayId; }
            set { }
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.Skin + @"\MailTipOverlay.xml");
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }
            base.OnAction(action);
        }
    }
}
