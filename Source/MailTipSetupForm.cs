using System;
using System.Drawing;
using System.Windows.Forms;

namespace MailTip
{
    internal sealed class MailTipSetupForm : Form
    {
        private readonly MailTipSettings settings;
        private readonly ComboBox protocolBox;
        private readonly TextBox hostBox;
        private readonly NumericUpDown portBox;
        private readonly CheckBox sslBox;
        private readonly TextBox userBox;
        private readonly TextBox passwordBox;

        internal MailTipSetupForm(MailTipSettings settings)
        {
            this.settings = settings;
            Text = "MailTip Account";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 270);

            AddLabel("Protocol:", 16, 18);
            protocolBox = new ComboBox();
            protocolBox.DropDownStyle = ComboBoxStyle.DropDownList;
            protocolBox.Items.Add("IMAP");
            protocolBox.Items.Add("POP3");
            protocolBox.SelectedItem = settings.Account.Protocol == "POP3" ? "POP3" : "IMAP";
            protocolBox.SetBounds(140, 16, 240, 24);
            Controls.Add(protocolBox);

            AddLabel("Server:", 16, 56);
            hostBox = new TextBox();
            hostBox.Text = settings.Account.Host;
            hostBox.SetBounds(140, 54, 240, 24);
            Controls.Add(hostBox);

            AddLabel("Port:", 16, 94);
            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = Math.Max(1, Math.Min(65535, settings.Account.Port));
            portBox.SetBounds(140, 92, 100, 24);
            Controls.Add(portBox);

            sslBox = new CheckBox();
            sslBox.Text = "Use SSL/TLS";
            sslBox.Checked = settings.Account.UseSsl;
            sslBox.SetBounds(260, 92, 120, 24);
            Controls.Add(sslBox);

            AddLabel("User:", 16, 132);
            userBox = new TextBox();
            userBox.Text = settings.Account.User;
            userBox.SetBounds(140, 130, 240, 24);
            Controls.Add(userBox);

            AddLabel("Password:", 16, 170);
            passwordBox = new TextBox();
            passwordBox.UseSystemPasswordChar = true;
            passwordBox.Text = settings.Account.GetPassword();
            passwordBox.SetBounds(140, 168, 240, 24);
            Controls.Add(passwordBox);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(200, 220, 90, 28);
            ok.Click += delegate
            {
                settings.Account.Protocol = (string)protocolBox.SelectedItem;
                settings.Account.Host = hostBox.Text.Trim();
                settings.Account.Port = (int)portBox.Value;
                settings.Account.UseSsl = sslBox.Checked;
                settings.Account.User = userBox.Text.Trim();
                settings.Account.SetPassword(passwordBox.Text);
                settings.Save();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(300, 220, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 120, 22);
            Controls.Add(label);
        }
    }
}
