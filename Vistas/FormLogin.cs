using System;
using System.Drawing;
using System.Windows.Forms;

namespace CajaRegistradora.Vistas
{
    public class FormLogin : Form
    {
        private TextBox txtUsuario = null!;
        private TextBox txtPassword = null!;
        private Button btnIngresar = null!;
        private Button btnTogglePassword = null!;
        private LinkLabel lnkSalir = null!;

        public FormLogin()
        {
            InitializeComponent();
            AcceptButton = btnIngresar;
        }

        private void InitializeComponent()
        {
            Text = "Caja Registradora — Iniciar Sesión";
            ClientSize = new Size(400, 380);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = EstiloUI.FondoClaro;

            // ═════════════════════════════════════════════════════════════
            //  Título principal
            // ══════════════════════════════════════════════════════════════
            var lblTitulo = new Label
            {
                Text = "CAJA REGISTRADORA",
                Location = new Point(0, 26),
                Size = new Size(400, 36),
                Font = new Font(EstiloUI.FuenteBase, 15f, FontStyle.Bold),
                ForeColor = EstiloUI.FondoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(lblTitulo);

            // ══════════════════════════════════════════════════════════════
            //  Subtítulo
            // ══════════════════════════════════════════════════════════════
            var lblSubtitulo = new Label
            {
                Text = "Iniciar sesión",
                Location = new Point(0, 64),
                Size = new Size(400, 26),
                Font = EstiloUI.Subtitulo(),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(lblSubtitulo);

            // ══════════════════════════════════════════════════════════════
            //  Campos (x = 50, w = 300)
            // ═══════════════════════════════════════════════════════════════
            int x = 50;
            int w = 300;

            var lblUsuario = EstiloUI.CrearEtiqueta("Usuario:");
            lblUsuario.Location = new Point(x, 108);
            lblUsuario.Size = new Size(w, 20);
            lblUsuario.AutoSize = false;
            Controls.Add(lblUsuario);

            txtUsuario = new TextBox
            {
                Location = new Point(x, 130),
                Size = new Size(w, 28)
            };
            EstiloUI.EstilizarEntrada(txtUsuario);
            EstiloUI.EstablecerPlaceholder(txtUsuario, "Usuario");
            Controls.Add(txtUsuario);

            var lblPassword = EstiloUI.CrearEtiqueta("Contraseña:");
            lblPassword.Location = new Point(x, 170);
            lblPassword.Size = new Size(w, 20);
            lblPassword.AutoSize = false;
            Controls.Add(lblPassword);

            txtPassword = new TextBox
            {
                Location = new Point(x, 192),
                Size = new Size(w, 28),
                UseSystemPasswordChar = true
            };
            EstiloUI.EstilizarEntrada(txtPassword);
            EstiloUI.EstablecerPlaceholder(txtPassword, "Contraseña");
            Controls.Add(txtPassword);

            btnTogglePassword = new Button
            {
                Location = new Point(x + w - 32, 192),
                Size = new Size(32, 28),
                Text = "👁",
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.Blanco,
                ForeColor = EstiloUI.TextoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 10f)
            };
            btnTogglePassword.FlatAppearance.BorderSize = 0;
            btnTogglePassword.Click += BtnTogglePassword_Click;
            Controls.Add(btnTogglePassword);

            txtPassword.BringToFront();
            btnTogglePassword.BringToFront();

            // ══════════════════════════════════════════════════════════════
            //  Botón Ingresar
            // ══════════════════════════════════════════════════════════════
            btnIngresar = new Button
            {
                Text = "Ingresar",
                Location = new Point(x, 240),
                Size = new Size(w, 40),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0x14, 0x28, 0x4B),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 11f, FontStyle.Bold)
            };
            btnIngresar.FlatAppearance.BorderSize = 0;
            btnIngresar.Click += BtnIngresar_Click;
            Controls.Add(btnIngresar);

            // ══════════════════════════════════════════════════════════════
            //  Etiqueta de credenciales
            // ══════════════════════════════════════════════════════════════
            var lblCredenciales = new Label
            {
                Text = "Usuario: admin   |   Contraseña: 1234",
                Location = new Point(0, 292),
                Size = new Size(400, 20),
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Italic),
                ForeColor = Color.Gray,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(lblCredenciales);

            // ══════════════════════════════════════════════════════════════
            //  LinkLabel "Salir del sistema"
            // ═══════════════════════════════════════════════════════════════
            lnkSalir = new LinkLabel
            {
                Text = "Salir del sistema",
                Location = new Point(0, 326),
                Size = new Size(400, 22),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                LinkColor = EstiloUI.Acento,
                Font = EstiloUI.Etiqueta()
            };
            lnkSalir.LinkClicked += (_, _) => Application.Exit();
            Controls.Add(lnkSalir);
        }

        private void BtnTogglePassword_Click(object? sender, EventArgs? e)
        {
            txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
            btnTogglePassword.Text = txtPassword.UseSystemPasswordChar ? "👁" : "🔒";
        }

        private void BtnIngresar_Click(object? sender, EventArgs? e)
        {
            string usuario = txtUsuario.Text.Trim();
            string password = txtPassword.Text;

            if (usuario == "admin" && password == "1234")
            {
                SesionGlobal.NombreUsuario = "admin";
                AbrirPrincipal();
            }
            else
            {
                MessageBox.Show("Usuario o contraseña incorrectos.\n\nUsuario: admin\nContraseña: 1234", "Error de autenticación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Clear();
                txtPassword.Focus();
            }
        }

        private void AbrirPrincipal()
        {
            FormPrincipal principal = new FormPrincipal();
            principal.FormClosed += (_, _) => Application.Exit();
            principal.Show();
            Hide();
        }
    }
}
