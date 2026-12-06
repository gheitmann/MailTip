using System;
using System.Drawing;
using System.Windows.Forms;

namespace MailTip
{
    internal sealed class MailTipSetupForm : Form
    {
        private readonly MailTipSettings settings;
        private readonly ListBox accountList;
        private readonly TextBox nameBox;
        private readonly ComboBox protocolBox;
        private readonly TextBox hostBox;
        private readonly NumericUpDown portBox;
        private readonly CheckBox sslBox;
        private readonly TextBox userBox;
        private readonly TextBox passwordBox;
        private readonly TextBox providerBox;
        private readonly TextBox trashBox;
        private readonly NumericUpDown maxBox;
        private readonly CheckBox attachmentsBox;
        private readonly NumericUpDown refreshBox;
        private readonly ComboBox sortBox;
        private readonly ComboBox filterBox;
        private int currentIndex;
        private bool loading;

        internal MailTipSetupForm(MailTipSettings settings)
        {
            this.settings = settings;
            settings.Normalize();
            currentIndex = settings.ActiveAccountIndex;

            Text = "MailTip Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(760, 560);

            GroupBox accountsGroup = new GroupBox();
            accountsGroup.Text = "Mailboxes (up to 10)";
            accountsGroup.SetBounds(12, 10, 220, 500);
            Controls.Add(accountsGroup);

            accountList = new ListBox();
            accountList.SetBounds(12, 24, 196, 390);
            accountList.SelectedIndexChanged += delegate { OnAccountSelected(); };
            accountsGroup.Controls.Add(accountList);

            Button add = new Button();
            add.Text = "Add";
            add.SetBounds(12, 424, 92, 28);
            add.Click += delegate { AddAccount(); };
            accountsGroup.Controls.Add(add);

            Button remove = new Button();
            remove.Text = "Remove";
            remove.SetBounds(112, 424, 96, 28);
            remove.Click += delegate { RemoveAccount(); };
            accountsGroup.Controls.Add(remove);

            Button duplicate = new Button();
            duplicate.Text = "Duplicate";
            duplicate.SetBounds(12, 460, 92, 28);
            duplicate.Click += delegate { DuplicateAccount(); };
            accountsGroup.Controls.Add(duplicate);

            Button setActive = new Button();
            setActive.Text = "Set active";
            setActive.SetBounds(112, 460, 96, 28);
            setActive.Click += delegate { SetActive(); };
            accountsGroup.Controls.Add(setActive);

            GroupBox accountGroup = new GroupBox();
            accountGroup.Text = "Mailbox";
            accountGroup.SetBounds(244, 10, 504, 360);
            Controls.Add(accountGroup);

            Label nameLabel = new Label();
            nameLabel.Text = "Name:";
            nameLabel.SetBounds(14, 26, 80, 22);
            accountGroup.Controls.Add(nameLabel);

            nameBox = new TextBox();
            nameBox.SetBounds(100, 23, 180, 24);
            accountGroup.Controls.Add(nameBox);

            Label protocolLabel = new Label();
            protocolLabel.Text = "Protocol:";
            protocolLabel.SetBounds(296, 26, 70, 22);
            accountGroup.Controls.Add(protocolLabel);

            protocolBox = new ComboBox();
            protocolBox.DropDownStyle = ComboBoxStyle.DropDownList;
            protocolBox.SetBounds(370, 23, 120, 24);
            protocolBox.Items.Add("IMAP");
            protocolBox.Items.Add("POP3");
            protocolBox.SelectedIndexChanged += delegate { UpdateDefaultPort(); };
            accountGroup.Controls.Add(protocolBox);

            Label hostLabel = new Label();
            hostLabel.Text = "Server:";
            hostLabel.SetBounds(14, 60, 80, 22);
            accountGroup.Controls.Add(hostLabel);

            hostBox = new TextBox();
            hostBox.SetBounds(100, 57, 260, 24);
            accountGroup.Controls.Add(hostBox);

            Label portLabel = new Label();
            portLabel.Text = "Port:";
            portLabel.SetBounds(376, 60, 50, 22);
            accountGroup.Controls.Add(portLabel);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.SetBounds(430, 57, 60, 24);
            accountGroup.Controls.Add(portBox);

            sslBox = new CheckBox();
            sslBox.Text = "SSL/TLS";
            sslBox.SetBounds(14, 90, 120, 24);
            accountGroup.Controls.Add(sslBox);

            Label userLabel = new Label();
            userLabel.Text = "User:";
            userLabel.SetBounds(14, 124, 80, 22);
            accountGroup.Controls.Add(userLabel);

            userBox = new TextBox();
            userBox.SetBounds(100, 121, 390, 24);
            accountGroup.Controls.Add(userBox);

            Label passwordLabel = new Label();
            passwordLabel.Text = "Password:";
            passwordLabel.SetBounds(14, 158, 80, 22);
            accountGroup.Controls.Add(passwordLabel);

            passwordBox = new TextBox();
            passwordBox.SetBounds(100, 155, 390, 24);
            passwordBox.UseSystemPasswordChar = true;
            accountGroup.Controls.Add(passwordBox);

            Label providerLabel = new Label();
            providerLabel.Text = "Provider image:";
            providerLabel.SetBounds(14, 192, 100, 22);
            accountGroup.Controls.Add(providerLabel);

            providerBox = new TextBox();
            providerBox.SetBounds(120, 189, 160, 24);
            accountGroup.Controls.Add(providerBox);

            Label trashLabel = new Label();
            trashLabel.Text = "Trash folder (IMAP):";
            trashLabel.SetBounds(296, 192, 130, 22);
            accountGroup.Controls.Add(trashLabel);

            trashBox = new TextBox();
            trashBox.SetBounds(430, 189, 60, 24);
            accountGroup.Controls.Add(trashBox);

            Label maxLabel = new Label();
            maxLabel.Text = "Max messages:";
            maxLabel.SetBounds(14, 226, 100, 22);
            accountGroup.Controls.Add(maxLabel);

            maxBox = new NumericUpDown();
            maxBox.Minimum = 1;
            maxBox.Maximum = 200;
            maxBox.SetBounds(120, 223, 70, 24);
            accountGroup.Controls.Add(maxBox);

            attachmentsBox = new CheckBox();
            attachmentsBox.Text = "Download attachments";
            attachmentsBox.SetBounds(210, 223, 200, 24);
            accountGroup.Controls.Add(attachmentsBox);

            Label hint = new Label();
            hint.Text = "Passwords are stored with Windows DPAPI for the current user.";
            hint.SetBounds(14, 260, 480, 22);
            hint.ForeColor = Color.DimGray;
            accountGroup.Controls.Add(hint);

            GroupBox globalGroup = new GroupBox();
            globalGroup.Text = "General";
            globalGroup.SetBounds(244, 380, 504, 130);
            Controls.Add(globalGroup);

            Label refreshLabel = new Label();
            refreshLabel.Text = "Refresh (seconds):";
            refreshLabel.SetBounds(14, 26, 120, 22);
            globalGroup.Controls.Add(refreshLabel);

            refreshBox = new NumericUpDown();
            refreshBox.Minimum = 5;
            refreshBox.Maximum = 3600;
            refreshBox.SetBounds(140, 23, 80, 24);
            globalGroup.Controls.Add(refreshBox);

            Label sortLabel = new Label();
            sortLabel.Text = "Sort:";
            sortLabel.SetBounds(250, 26, 50, 22);
            globalGroup.Controls.Add(sortLabel);

            sortBox = new ComboBox();
            sortBox.DropDownStyle = ComboBoxStyle.DropDownList;
            sortBox.SetBounds(300, 23, 180, 24);
            sortBox.Items.Add("DateDesc");
            sortBox.Items.Add("DateAsc");
            sortBox.Items.Add("Sender");
            sortBox.Items.Add("Subject");
            globalGroup.Controls.Add(sortBox);

            Label filterLabel = new Label();
            filterLabel.Text = "Filter:";
            filterLabel.SetBounds(14, 62, 50, 22);
            globalGroup.Controls.Add(filterLabel);

            filterBox = new ComboBox();
            filterBox.DropDownStyle = ComboBoxStyle.DropDownList;
            filterBox.SetBounds(64, 59, 180, 24);
            filterBox.Items.Add("All");
            filterBox.Items.Add("Unread");
            filterBox.Items.Add("HighPriority");
            filterBox.Items.Add("WithAttachments");
            globalGroup.Controls.Add(filterBox);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(552, 522, 90, 28);
            ok.Click += delegate { CommitAndClose(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(648, 522, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            LoadAccounts();
        }

        private void LoadAccounts()
        {
            loading = true;
            accountList.Items.Clear();
            for (int i = 0; i < settings.Accounts.Count; i++)
            {
                MailAccount account = settings.Accounts[i];
                string marker = i == settings.ActiveAccountIndex ? "* " : "  ";
                accountList.Items.Add(marker + account.DisplayName);
            }
            if (currentIndex < 0 || currentIndex >= accountList.Items.Count)
            {
                currentIndex = 0;
            }
            accountList.SelectedIndex = currentIndex;
            LoadAccount(currentIndex);
            loading = false;
        }

        private void OnAccountSelected()
        {
            if (loading)
            {
                return;
            }
            int selected = accountList.SelectedIndex;
            if (selected < 0 || selected == currentIndex)
            {
                return;
            }
            CommitEditor();
            currentIndex = selected;
            LoadAccount(currentIndex);
        }

        private void LoadAccount(int index)
        {
            loading = true;
            MailAccount account = settings.Accounts[index];
            nameBox.Text = account.Name;
            protocolBox.SelectedItem = account.Protocol;
            if (protocolBox.SelectedIndex < 0)
            {
                protocolBox.SelectedIndex = 0;
            }
            hostBox.Text = account.Host;
            portBox.Value = account.Port <= 0 ? 993 : account.Port;
            sslBox.Checked = account.UseSsl;
            userBox.Text = account.User;
            passwordBox.Text = account.GetPassword();
            providerBox.Text = account.ProviderImage;
            trashBox.Text = account.TrashFolder;
            maxBox.Value = account.MaxMessages < 1 ? 25 : account.MaxMessages;
            attachmentsBox.Checked = account.DownloadAttachments;
            refreshBox.Value = settings.RefreshSeconds;
            sortBox.SelectedItem = settings.SortOrder;
            if (sortBox.SelectedIndex < 0)
            {
                sortBox.SelectedIndex = 0;
            }
            filterBox.SelectedItem = settings.Filter;
            if (filterBox.SelectedIndex < 0)
            {
                filterBox.SelectedIndex = 0;
            }
            loading = false;
        }

        private void CommitEditor()
        {
            if (loading || currentIndex < 0 || currentIndex >= settings.Accounts.Count)
            {
                return;
            }
            MailAccount account = settings.Accounts[currentIndex];
            account.Name = nameBox.Text.Trim();
            account.Protocol = protocolBox.SelectedItem == null ? "IMAP" : protocolBox.SelectedItem.ToString();
            account.Host = hostBox.Text.Trim();
            account.Port = (int)portBox.Value;
            account.UseSsl = sslBox.Checked;
            account.User = userBox.Text.Trim();
            account.SetPassword(passwordBox.Text);
            account.ProviderImage = providerBox.Text.Trim();
            account.TrashFolder = trashBox.Text.Trim();
            account.MaxMessages = (int)maxBox.Value;
            account.DownloadAttachments = attachmentsBox.Checked;
            account.Normalize();
        }

        private void UpdateDefaultPort()
        {
            if (loading)
            {
                return;
            }
            bool pop3 = protocolBox.SelectedItem != null && protocolBox.SelectedItem.ToString() == "POP3";
            if (pop3 && portBox.Value == 993)
            {
                portBox.Value = 995;
            }
            else if (!pop3 && portBox.Value == 995)
            {
                portBox.Value = 993;
            }
        }

        private void AddAccount()
        {
            CommitEditor();
            if (settings.Accounts.Count >= 10)
            {
                MessageBox.Show("A maximum of ten mailboxes is supported.", "MailTip",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            MailAccount account = new MailAccount();
            account.Name = "New mailbox";
            settings.Accounts.Add(account);
            currentIndex = settings.Accounts.Count - 1;
            LoadAccounts();
        }

        private void RemoveAccount()
        {
            if (settings.Accounts.Count <= 1)
            {
                MessageBox.Show("At least one mailbox is required.", "MailTip",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Remove this mailbox?", "MailTip", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            settings.Accounts.RemoveAt(currentIndex);
            if (currentIndex >= settings.Accounts.Count)
            {
                currentIndex = settings.Accounts.Count - 1;
            }
            if (settings.ActiveAccountIndex >= settings.Accounts.Count)
            {
                settings.ActiveAccountIndex = 0;
            }
            LoadAccounts();
        }

        private void DuplicateAccount()
        {
            CommitEditor();
            if (settings.Accounts.Count >= 10)
            {
                return;
            }
            MailAccount copy = settings.Accounts[currentIndex].Clone();
            copy.Name = copy.Name + " copy";
            settings.Accounts.Add(copy);
            currentIndex = settings.Accounts.Count - 1;
            LoadAccounts();
        }

        private void SetActive()
        {
            CommitEditor();
            settings.ActiveAccountIndex = currentIndex;
            LoadAccounts();
        }

        private void CommitAndClose()
        {
            CommitEditor();
            settings.RefreshSeconds = (int)refreshBox.Value;
            settings.SortOrder = sortBox.SelectedItem == null ? "DateDesc" : sortBox.SelectedItem.ToString();
            settings.Filter = filterBox.SelectedItem == null ? "All" : filterBox.SelectedItem.ToString();
            if (settings.ActiveAccountIndex < 0 || settings.ActiveAccountIndex >= settings.Accounts.Count)
            {
                settings.ActiveAccountIndex = 0;
            }
            settings.Normalize();
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
