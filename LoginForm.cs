using System;
using System.Drawing;
using System.Windows.Forms;
using FitTrack.Models;
using FitTrack.Services;

namespace FitTrack
{
    public partial class LoginForm : Form
    {
        private TableLayoutPanel layout;
        private Label lblUsername, lblPassword, lblError;
        private TextBox txtUsername, txtPassword;
        private Button btnLogin;

        public LoginForm()
        {
            InitializeComponent();
            BuildUi();
        }

        private void BuildUi()
        {
            Text = "FitTrack - Login";
            ClientSize = new Size(480, 320);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(30),
                ColumnCount = 2,
                RowCount = 4
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            for (int i = 0; i < 4; i++)
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

            lblUsername = new Label { Name = "lblUsername", Text = "Username", Anchor = AnchorStyles.Left, AutoSize = true };
            txtUsername = new TextBox { Name = "txtUsername", Anchor = AnchorStyles.Left | AnchorStyles.Right, MaxLength = 50 };
            lblPassword = new Label { Name = "lblPassword", Text = "Password", Anchor = AnchorStyles.Left, AutoSize = true };
            txtPassword = new TextBox { Name = "txtPassword", Anchor = AnchorStyles.Left | AnchorStyles.Right, UseSystemPasswordChar = true, MaxLength = 100 };
            btnLogin = new Button { Name = "btnLogin", Text = "Login", Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 36 };
            lblError = new Label
            {
                Name = "lblError",
                Text = "",
                ForeColor = Color.Firebrick,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleCenter
            };

            btnLogin.Click += BtnLogin_Click;
            AcceptButton = btnLogin;

            layout.Controls.Add(lblUsername, 0, 0);
            layout.Controls.Add(txtUsername, 1, 0);
            layout.Controls.Add(lblPassword, 0, 1);
            layout.Controls.Add(txtPassword, 1, 1);
            layout.Controls.Add(btnLogin, 0, 2);
            layout.SetColumnSpan(btnLogin, 2);
            layout.Controls.Add(lblError, 0, 3);
            layout.SetColumnSpan(lblError, 2);

            Controls.Add(layout);
            ActiveControl = txtUsername;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            lblError.Text = "";
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (username.Length == 0 || password.Length == 0)
            {
                lblError.Text = "Username and password are required.";
                return;
            }

            btnLogin.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                SessionUser user = AuthService.Login(username, password);
                if (user == null)
                {
                    lblError.Text = "Invalid username or password.";
                    txtPassword.Clear();
                    txtPassword.Focus();
                    return;
                }

                Session.Start(user);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                lblError.Text = "Database error: " + ex.Message;
            }
            finally
            {
                btnLogin.Enabled = true;
                Cursor = Cursors.Default;
            }
        }
    }
}