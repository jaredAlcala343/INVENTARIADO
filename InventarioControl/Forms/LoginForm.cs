using System;
using System.Drawing;
using System.Windows.Forms;
using InventorySystem.Services;

namespace InventorySystem.Forms
{
    public class LoginForm : Form
    {
        private TextBox txtUsername, txtPassword;
        private Button btnLogin;
        private Label lblError;

        public LoginForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(380, 420);
            this.Text = "Control de Inventarios - Iniciar Sesión";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(240, 244, 248);

            // Header
            var header = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.FromArgb(30, 58, 138) };
            header.Controls.Add(new Label {
                Text = "📦", Font = new Font("Segoe UI", 28),
                ForeColor = Color.White, AutoSize = false,
                Dock = DockStyle.Left, Width = 80, TextAlign = ContentAlignment.MiddleCenter
            });
            header.Controls.Add(new Label {
                Text = "Control de Inventarios\nSistema Profesional",
                Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.White,
                AutoSize = false, Location = new Point(80, 0), Size = new Size(280, 100),
                TextAlign = ContentAlignment.MiddleLeft
            });

            // Card central
            var card = new Panel {
                Location = new Point(30, 120), Size = new Size(310, 220),
                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            };

            card.Controls.Add(new Label { Text = "Usuario", Font = new Font("Segoe UI", 9),
                Location = new Point(15, 20), AutoSize = true });
            txtUsername = new TextBox { Location = new Point(15, 40), Size = new Size(278, 28),
                Font = new Font("Segoe UI", 10), BorderStyle = BorderStyle.FixedSingle };
            card.Controls.Add(txtUsername);

            card.Controls.Add(new Label { Text = "Contraseña", Font = new Font("Segoe UI", 9),
                Location = new Point(15, 78), AutoSize = true });
            txtPassword = new TextBox { Location = new Point(15, 98), Size = new Size(278, 28),
                Font = new Font("Segoe UI", 10), UseSystemPasswordChar = true,
                BorderStyle = BorderStyle.FixedSingle };
            card.Controls.Add(txtPassword);

            btnLogin = new Button {
                Text = "INGRESAR →", Location = new Point(15, 142), Size = new Size(278, 42),
                BackColor = Color.FromArgb(30, 58, 138), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;
            card.Controls.Add(btnLogin);

            lblError = new Label { Location = new Point(15, 188), Size = new Size(278, 20),
                Font = new Font("Segoe UI", 8), ForeColor = Color.Red, Text = "" };
            card.Controls.Add(lblError);

            this.Controls.AddRange(new System.Windows.Forms.Control[] {
                header, card,
                new Label { Text = "Acceso inicial: admin / Admin123!",
                    Location = new Point(30, 352), AutoSize = true,
                    Font = new Font("Segoe UI", 8, FontStyle.Italic), ForeColor = Color.Gray }
            });
            this.AcceptButton = btnLogin;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            lblError.Text = "";
            if (string.IsNullOrWhiteSpace(txtUsername.Text)) { lblError.Text = "Ingrese su usuario."; return; }
            if (string.IsNullOrWhiteSpace(txtPassword.Text)) { lblError.Text = "Ingrese su contraseña."; return; }

            btnLogin.Enabled = false;
            btnLogin.Text = "Verificando...";
            Application.DoEvents();

            var result = AuthService.Login(txtUsername.Text.Trim(), txtPassword.Text);

            btnLogin.Enabled = true;
            btnLogin.Text = "INGRESAR →";

            if (result.Success)
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                lblError.Text = result.Message;
                txtPassword.Clear();
                txtPassword.Focus();
            }
        }
    }
}
