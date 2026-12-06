using System;
using System.Collections.Generic;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace MailTip
{
    public class MailTipWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 3364;

        [SkinControl(3)] protected GUIListControl messageList = null;
        [SkinControl(4)] protected GUILabelControl subjectLabel = null;
        [SkinControl(5)] protected GUITextScrollUpControl bodyText = null;
        [SkinControl(6)] protected GUILabelControl statusLabel = null;

        private MailTipSettings settings;
        private MailService service;
        private List<MailSummary> messages;
        private int selectedIndex;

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
            settings = MailTipSettings.Load();
            LoadMessages();
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            if (service != null)
            {
                service.Dispose();
                service = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void LoadMessages()
        {
            if (service != null)
            {
                service.Dispose();
                service = null;
            }
            if (string.IsNullOrEmpty(settings.Account.Host))
            {
                statusLabel.Label = "No account configured. Press MENU to set up the mailbox.";
                messageList.Clear();
                return;
            }

            GUIWaitCursor.Show();
            try
            {
                service = new MailService();
                service.Load(settings.Account, 20);
                messages = service.GetSummaries(20);
                messageList.Clear();
                for (int i = 0; i < messages.Count; i++)
                {
                    MailSummary message = messages[i];
                    GUIListItem item = new GUIListItem(message.Subject);
                    item.ItemId = i;
                    item.Label2 = message.From;
                    item.Label3 = message.Date == DateTime.MinValue ? string.Empty : message.Date.ToString("dd.MM. HH:mm");
                    item.OnItemSelected += OnItemSelected;
                    messageList.Add(item);
                }
                statusLabel.Label = messages.Count + " message(s) from " + settings.Account.Protocol + " " + settings.Account.Host;
                if (messages.Count > 0)
                {
                    messageList.SelectedListItemIndex = 0;
                    selectedIndex = 0;
                    DisplayMessage(0);
                }
                else
                {
                    subjectLabel.Label = "-";
                    bodyText.Label = "No messages.";
                }
            }
            catch (Exception error)
            {
                statusLabel.Label = "Mailbox error: " + error.Message;
            }
            finally
            {
                GUIWaitCursor.Hide();
            }
        }

        private void DisplayMessage(int index)
        {
            if (messages == null || index < 0 || index >= messages.Count)
            {
                return;
            }
            selectedIndex = index;
            MailSummary message = messages[index];
            string body = service.GetBody(message.Id);
            GUIPropertyManager.SetProperty("#MailTip.Count", messages.Count.ToString());
            GUIPropertyManager.SetProperty("#MailTip.Subject", message.Subject);
            GUIPropertyManager.SetProperty("#MailTip.From", message.From);
            GUIPropertyManager.SetProperty("#MailTip.Date", message.Date == DateTime.MinValue ? string.Empty : message.Date.ToString("dd.MM.yyyy HH:mm"));
            GUIPropertyManager.SetProperty("#MailTip.Body", body);
            subjectLabel.Label = message.Subject + "   |   " + message.From;
            bodyText.Label = body;
            statusLabel.Label = message.Date == DateTime.MinValue
                ? settings.Account.Protocol + " " + settings.Account.Host
                : message.Date.ToString("dd.MM.yyyy HH:mm") + "   |   " + settings.Account.Protocol + " " + settings.Account.Host;
        }

        private void OnItemSelected(GUIListItem item, GUIControl parent)
        {
            if (item != null)
            {
                DisplayMessage(item.ItemId);
            }
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            base.OnAction(action);

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                LoadMessages();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                using (MailTipSetupForm form = new MailTipSetupForm(MailTipSettings.Load()))
                {
                    if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        settings = MailTipSettings.Load();
                        LoadMessages();
                    }
                }
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_DELETE_ITEM ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_DELETE_SELECTED_ITEM)
            {
                DeleteSelected();
            }
        }

        private void DeleteSelected()
        {
            if (messages == null || messages.Count == 0 || service == null)
            {
                return;
            }
            GUIListItem item = messageList.SelectedListItem;
            if (item == null || item.ItemId < 0 || item.ItemId >= messages.Count)
            {
                return;
            }

            GUIDialogYesNo dialog = (GUIDialogYesNo)GUIWindowManager.GetWindow(
                (int)GUIWindow.Window.WINDOW_DIALOG_YES_NO);
            if (dialog == null)
            {
                return;
            }
            dialog.SetHeading("MailTip");
            dialog.SetLine(1, "Delete this message?");
            dialog.SetYesLabel("Delete");
            dialog.SetNoLabel("Cancel");
            dialog.DoModal(GetID);
            if (!dialog.IsConfirmed)
            {
                return;
            }

            try
            {
                service.Delete(messages[item.ItemId].Id);
                LoadMessages();
            }
            catch (Exception error)
            {
                statusLabel.Label = "Delete failed: " + error.Message;
            }
        }

        #region ISetupForm

        public string PluginName()
        {
            return "MailTip";
        }

        public string Description()
        {
            return "Read and delete mail from a POP3 or IMAP mailbox.";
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
}
