using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CajaRegistradora.Vistas
{
    public class FormLogin : Form
    {
        private Panel panelMarca = null!;
        private Panel panelFormulario = null!;
        private Panel panelMarcoLogo = null!;
        private PictureBox picLogo = null!;

        private Panel cajaUsuario = null!;
        private Panel cajaPassword = null!;
        private TextBox txtUsuario = null!;
        private TextBox txtPassword = null!;
        private Button btnTogglePassword = null!;
        private Label lblError = null!;
        private Button btnIngresar = null!;
        private LinkLabel lnkSalir = null!;

        private bool _usuarioEnfocado;
        private bool _passwordEnfocado;

        public FormLogin()
        {
            InitializeComponent();
            AcceptButton = btnIngresar;
            Shown += (_, _) => txtUsuario.Focus();
        }

        private void InitializeComponent()
        {
            Text = "CAJA REGISTRADORA — Iniciar Sesión";
            ClientSize = new Size(680, 440);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = EstiloUI.Blanco;
            Font = EstiloUI.Etiqueta();
            var icono = EstiloUI.ObtenerIconoAplicacion();
            if (icono != null) Icon = icono;

            // ══════════════════════════════════════════════════════════════
            //  Panel Izquierdo — Identidad / Marca
            // ══════════════════════════════════════════════════════════════
            panelMarca = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(265, 440),
                BackColor = EstiloUI.FondoOscuro
            };
            Controls.Add(panelMarca);

            // Franja superior de acento sutil
            var franjaSuperior = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(265, 4),
                BackColor = EstiloUI.Acento
            };
            panelMarca.Controls.Add(franjaSuperior);

            // Marco para el logo
            panelMarcoLogo = new Panel
            {
                Size = new Size(136, 136),
                Location = new Point((265 - 136) / 2, 62),
                BackColor = Color.FromArgb(0x23, 0x35, 0x4E),
                Padding = new Padding(5)
            };
            panelMarcoLogo.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(0x4A, 0x62, 0x82), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, panelMarcoLogo.Width - 1, panelMarcoLogo.Height - 1);
            };
            panelMarca.Controls.Add(panelMarcoLogo);

            picLogo = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(0x1E, 0x29, 0x3B)
            };
            panelMarcoLogo.Controls.Add(picLogo);
            CargarLogo();

            var lblMarcaTitulo = new Label
            {
                Text = "CAJA REGISTRADORA",
                Location = new Point(16, 218),
                Size = new Size(233, 30),
                Font = new Font(EstiloUI.FuenteBase, 12.5f, FontStyle.Bold),
                ForeColor = EstiloUI.Blanco,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            panelMarca.Controls.Add(lblMarcaTitulo);

            var separadorMarca = new Panel
            {
                Location = new Point((265 - 48) / 2, 254),
                Size = new Size(48, 3),
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A)
            };
            panelMarca.Controls.Add(separadorMarca);

            var lblMarcaSub = new Label
            {
                Text = "Sistema de Punto de Venta\nControl rápido y seguro",
                Location = new Point(20, 268),
                Size = new Size(225, 44),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0xCB, 0xD5, 0xE1),
                AutoSize = false,
                TextAlign = ContentAlignment.TopCenter
            };
            panelMarca.Controls.Add(lblMarcaSub);

            var lblVersion = new Label
            {
                Text = "Acceso autorizado",
                Location = new Point(16, 396),
                Size = new Size(233, 22),
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x88, 0x99, 0xB0),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            panelMarca.Controls.Add(lblVersion);

            // ══════════════════════════════════════════════════════════════
            //  Panel Derecho — Formulario de Acceso
            // ══════════════════════════════════════════════════════════════
            panelFormulario = new Panel
            {
                Location = new Point(265, 0),
                Size = new Size(415, 440),
                BackColor = EstiloUI.Blanco
            };
            Controls.Add(panelFormulario);

            int x = 48;
            int w = 319;

            var lblBienvenida = new Label
            {
                Text = "Iniciar sesión",
                Location = new Point(x, 38),
                Size = new Size(w, 34),
                Font = new Font(EstiloUI.FuenteBase, 18f, FontStyle.Bold),
                ForeColor = EstiloUI.FondoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblBienvenida);

            var lblInstruccion = new Label
            {
                Text = "Ingresa tus credenciales para acceder al sistema.",
                Location = new Point(x, 74),
                Size = new Size(w, 22),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblInstruccion);

            // --- Campo Usuario ---
            var lblUsuario = new Label
            {
                Text = "Usuario",
                Location = new Point(x, 114),
                Size = new Size(w, 20),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblUsuario);

            cajaUsuario = CrearContenedorEntrada(new Point(x, 138), new Size(w, 40), () => _usuarioEnfocado);
            panelFormulario.Controls.Add(cajaUsuario);

            txtUsuario = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = EstiloUI.FondoClaro,
                ForeColor = EstiloUI.TextoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Regular),
                Location = new Point(12, 10),
                Size = new Size(w - 24, 22)
            };
            EstiloUI.EstablecerPlaceholder(txtUsuario, "Ingresa tu usuario");
            txtUsuario.Enter += (_, _) => { _usuarioEnfocado = true; cajaUsuario.Invalidate(); };
            txtUsuario.Leave += (_, _) => { _usuarioEnfocado = false; cajaUsuario.Invalidate(); };
            txtUsuario.TextChanged += (_, _) => OcultarError();
            cajaUsuario.Controls.Add(txtUsuario);
            cajaUsuario.Click += (_, _) => txtUsuario.Focus();

            // --- Campo Contraseña ---
            var lblPassword = new Label
            {
                Text = "Contraseña",
                Location = new Point(x, 192),
                Size = new Size(w, 20),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblPassword);

            cajaPassword = CrearContenedorEntrada(new Point(x, 216), new Size(w, 40), () => _passwordEnfocado);
            panelFormulario.Controls.Add(cajaPassword);

            txtPassword = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = EstiloUI.FondoClaro,
                ForeColor = EstiloUI.TextoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Regular),
                Location = new Point(12, 10),
                Size = new Size(w - 86, 22),
                UseSystemPasswordChar = true
            };
            EstiloUI.EstablecerPlaceholder(txtPassword, "Ingresa tu contraseña");
            txtPassword.Enter += (_, _) => { _passwordEnfocado = true; cajaPassword.Invalidate(); };
            txtPassword.Leave += (_, _) => { _passwordEnfocado = false; cajaPassword.Invalidate(); };
            txtPassword.TextChanged += (_, _) => OcultarError();
            cajaPassword.Controls.Add(txtPassword);
            cajaPassword.Click += (_, _) => txtPassword.Focus();

            btnTogglePassword = new Button
            {
                Text = "Mostrar",
                Location = new Point(w - 68, 5),
                Size = new Size(62, 30),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.FondoClaro,
                ForeColor = EstiloUI.Acento,
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Bold),
                TabStop = false
            };
            btnTogglePassword.FlatAppearance.BorderSize = 0;
            btnTogglePassword.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xE2, 0xE8, 0xF0);
            btnTogglePassword.Click += BtnTogglePassword_Click;
            cajaPassword.Controls.Add(btnTogglePassword);

            // --- Mensaje de error inline ---
            lblError = new Label
            {
                Text = "",
                Location = new Point(x, 262),
                Size = new Size(w, 20),
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0xC6, 0x28, 0x28),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            panelFormulario.Controls.Add(lblError);

            // --- Botón Ingresar ---
            btnIngresar = new Button
            {
                Text = "Ingresar",
                Location = new Point(x, 290),
                Size = new Size(w, 42),
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnIngresar.FlatAppearance.BorderSize = 0;
            btnIngresar.FlatAppearance.MouseOverBackColor = EstiloUI.HoverOscuro;
            btnIngresar.FlatAppearance.MouseDownBackColor = Color.FromArgb(0x14, 0x22, 0x36);
            btnIngresar.Click += BtnIngresar_Click;
            panelFormulario.Controls.Add(btnIngresar);

            // --- Tarjeta sutil de credenciales de acceso ---
            var panelCredenciales = new Panel
            {
                Location = new Point(x, 346),
                Size = new Size(w, 32),
                BackColor = EstiloUI.FondoClaro
            };
            panelCredenciales.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(0xE2, 0xE8, 0xF0), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, panelCredenciales.Width - 1, panelCredenciales.Height - 1);
            };
            panelFormulario.Controls.Add(panelCredenciales);

            var lblCredenciales = new Label
            {
                Text = "Demo  •  Usuario: admin   |   Contraseña: 1234",
                Dock = DockStyle.Fill,
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                TextAlign = ContentAlignment.MiddleCenter
            };
            panelCredenciales.Controls.Add(lblCredenciales);

            // --- Enlace Salir del sistema ---
            lnkSalir = new LinkLabel
            {
                Text = "Salir del sistema",
                Location = new Point(x, 392),
                Size = new Size(w, 24),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                LinkColor = EstiloUI.Acento,
                ActiveLinkColor = EstiloUI.FondoOscuro,
                VisitedLinkColor = EstiloUI.Acento,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular)
            };
            lnkSalir.LinkClicked += (_, _) => Application.Exit();
            panelFormulario.Controls.Add(lnkSalir);
        }

        private static Panel CrearContenedorEntrada(Point ubicacion, Size tamano, Func<bool> estaEnfocado)
        {
            var panel = new Panel
            {
                Location = ubicacion,
                Size = tamano,
                BackColor = EstiloUI.FondoClaro,
                Cursor = Cursors.IBeam
            };
            panel.Paint += (_, e) =>
            {
                Color colorBorde = estaEnfocado() ? EstiloUI.FondoOscuro : EstiloUI.GrisBorde;
                float grosor = estaEnfocado() ? 1.5f : 1f;
                using var pen = new Pen(colorBorde, grosor);
                e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            return panel;
        }

        private void CargarLogo()
        {
            try
            {
                string[] rutasCandidatas =
                {
                    Path.Combine(AppContext.BaseDirectory, "Imagen", "Logo.jpeg"),
                    Path.Combine(Directory.GetCurrentDirectory(), "Imagen", "Logo.jpeg")
                };

                foreach (var ruta in rutasCandidatas)
                {
                    if (File.Exists(ruta))
                    {
                        byte[] bytes = File.ReadAllBytes(ruta);
                        using var ms = new MemoryStream(bytes);
                        using var imgTemp = Image.FromStream(ms);
                        picLogo.Image?.Dispose();
                        picLogo.Image = new Bitmap(imgTemp);
                        return;
                    }
                }
            }
            catch
            {
                // Si falla la carga, se mantiene el marco sin interrumpir el inicio de sesión
            }
        }

        private void OcultarError()
        {
            if (lblError.Visible)
                lblError.Visible = false;
        }

        private void BtnTogglePassword_Click(object? sender, EventArgs? e)
        {
            txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
            btnTogglePassword.Text = txtPassword.UseSystemPasswordChar ? "Mostrar" : "Ocultar";
            txtPassword.Focus();
            txtPassword.SelectionStart = txtPassword.TextLength;
        }

        private void BtnIngresar_Click(object? sender, EventArgs? e)
        {
            string usuario = txtUsuario.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(password))
            {
                lblError.Text = "Por favor, completa usuario y contraseña.";
                lblError.Visible = true;
                if (string.IsNullOrEmpty(usuario)) txtUsuario.Focus();
                else txtPassword.Focus();
                return;
            }

            if (usuario == "admin" && password == "1234")
            {
                SesionGlobal.NombreUsuario = "admin";
                AbrirPrincipal();
            }
            else
            {
                lblError.Text = "Usuario o contraseña incorrectos.";
                lblError.Visible = true;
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
