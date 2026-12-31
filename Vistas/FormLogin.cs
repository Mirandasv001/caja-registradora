using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private Label lblSalir = null!;

        private bool _usuarioEnfocado;
        private bool _passwordEnfocado;
        private bool _btnIngresarHover;
        private bool _btnIngresarPressed;

        private static readonly Color ColorCampoReposo = Color.FromArgb(0xF8, 0xFA, 0xFC);
        private static readonly Color ColorBordeReposo = Color.FromArgb(0xCB, 0xD5, 0xE1);
        private static readonly Color ColorBordeFoco = Color.FromArgb(0x1E, 0x29, 0x3B);
        private static readonly Color ColorTextoSecundario = Color.FromArgb(0x64, 0x74, 0x8B);
        private static readonly Color ColorPeligro = Color.FromArgb(0xDC, 0x26, 0x26);

        public FormLogin()
        {
            DoubleBuffered = true;
            InitializeComponent();
            AcceptButton = btnIngresar;
            Shown += (_, _) => txtUsuario.Focus();
        }

        private void InitializeComponent()
        {
            Text = "CAJA REGISTRADORA — Iniciar Sesión";
            ClientSize = new Size(700, 450);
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
                Size = new Size(270, 450),
                BackColor = EstiloUI.FondoOscuro
            };
            Controls.Add(panelMarca);

            // Marco circular limpio para el logo
            panelMarcoLogo = new Panel
            {
                Size = new Size(144, 144),
                Location = new Point((270 - 144) / 2, 58),
                BackColor = EstiloUI.FondoOscuro
            };
            panelMarcoLogo.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(0x47, 0x55, 0x69), 1.6f);
                e.Graphics.DrawEllipse(pen, 2, 2, panelMarcoLogo.Width - 5, panelMarcoLogo.Height - 5);
            };
            panelMarca.Controls.Add(panelMarcoLogo);

            picLogo = new PictureBox
            {
                Location = new Point(6, 6),
                Size = new Size(132, 132),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(0x1E, 0x29, 0x3B)
            };
            using (var rutaCirculo = new GraphicsPath())
            {
                rutaCirculo.AddEllipse(0, 0, picLogo.Width, picLogo.Height);
                picLogo.Region = new Region(rutaCirculo);
            }
            panelMarcoLogo.Controls.Add(picLogo);
            CargarLogo();

            var lblMarcaTitulo = new Label
            {
                Text = "CAJA REGISTRADORA",
                Location = new Point(16, 222),
                Size = new Size(238, 30),
                Font = new Font(EstiloUI.FuenteBase, 12.5f, FontStyle.Bold),
                ForeColor = EstiloUI.Blanco,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            panelMarca.Controls.Add(lblMarcaTitulo);

            var separadorMarca = new Panel
            {
                Location = new Point((270 - 48) / 2, 258),
                Size = new Size(48, 3),
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A)
            };
            panelMarca.Controls.Add(separadorMarca);

            var lblMarcaSub = new Label
            {
                Text = "Sistema de Punto de Venta\nControl rápido y seguro",
                Location = new Point(20, 274),
                Size = new Size(230, 44),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0xCB, 0xD5, 0xE1),
                AutoSize = false,
                TextAlign = ContentAlignment.TopCenter
            };
            panelMarca.Controls.Add(lblMarcaSub);

            var lblVersion = new Label
            {
                Text = "Uso exclusivo de personal autorizado",
                Location = new Point(14, 404),
                Size = new Size(242, 22),
                Font = new Font(EstiloUI.FuenteBase, 8f, FontStyle.Regular),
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
                Location = new Point(270, 0),
                Size = new Size(430, 450),
                BackColor = EstiloUI.Blanco
            };
            Controls.Add(panelFormulario);

            int x = 48;
            int w = 334;

            var lblBienvenida = new Label
            {
                Text = "Iniciar sesión",
                Location = new Point(x, 42),
                Size = new Size(w, 36),
                Font = new Font(EstiloUI.FuenteBase, 18.5f, FontStyle.Bold),
                ForeColor = EstiloUI.FondoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblBienvenida);

            var lblInstruccion = new Label
            {
                Text = "Ingresa tus credenciales para continuar.",
                Location = new Point(x, 80),
                Size = new Size(w, 24),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                ForeColor = ColorTextoSecundario,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblInstruccion);

            // --- Campo Usuario ---
            var lblUsuario = new Label
            {
                Text = "Usuario",
                Location = new Point(x, 122),
                Size = new Size(w, 20),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblUsuario);

            cajaUsuario = CrearContenedorEntrada(new Point(x, 146), new Size(w, 42), () => _usuarioEnfocado);
            panelFormulario.Controls.Add(cajaUsuario);

            txtUsuario = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = ColorCampoReposo,
                ForeColor = EstiloUI.TextoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Regular),
                Location = new Point(12, 11),
                Size = new Size(w - 24, 22)
            };
            EstiloUI.EstablecerPlaceholder(txtUsuario, "Ingresa tu usuario");
            txtUsuario.Enter += (_, _) =>
            {
                _usuarioEnfocado = true;
                txtUsuario.BackColor = EstiloUI.Blanco;
                cajaUsuario.Invalidate();
            };
            txtUsuario.Leave += (_, _) =>
            {
                _usuarioEnfocado = false;
                txtUsuario.BackColor = ColorCampoReposo;
                cajaUsuario.Invalidate();
            };
            txtUsuario.TextChanged += (_, _) => OcultarError();
            cajaUsuario.Controls.Add(txtUsuario);
            cajaUsuario.Click += (_, _) => txtUsuario.Focus();

            // --- Campo Contraseña ---
            var lblPassword = new Label
            {
                Text = "Contraseña",
                Location = new Point(x, 202),
                Size = new Size(w, 20),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelFormulario.Controls.Add(lblPassword);

            cajaPassword = CrearContenedorEntrada(new Point(x, 226), new Size(w, 42), () => _passwordEnfocado);
            panelFormulario.Controls.Add(cajaPassword);

            txtPassword = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = ColorCampoReposo,
                ForeColor = EstiloUI.TextoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Regular),
                Location = new Point(12, 11),
                Size = new Size(w - 102, 22),
                UseSystemPasswordChar = true
            };
            EstiloUI.EstablecerPlaceholder(txtPassword, "Ingresa tu contraseña");
            txtPassword.Enter += (_, _) =>
            {
                _passwordEnfocado = true;
                txtPassword.BackColor = EstiloUI.Blanco;
                btnTogglePassword.BackColor = EstiloUI.Blanco;
                cajaPassword.Invalidate();
            };
            txtPassword.Leave += (_, _) =>
            {
                _passwordEnfocado = false;
                txtPassword.BackColor = ColorCampoReposo;
                btnTogglePassword.BackColor = ColorCampoReposo;
                cajaPassword.Invalidate();
            };
            txtPassword.TextChanged += (_, _) => OcultarError();
            cajaPassword.Controls.Add(txtPassword);
            cajaPassword.Click += (_, _) => txtPassword.Focus();

            btnTogglePassword = new Button
            {
                Text = "Mostrar",
                Location = new Point(w - 84, 6),
                Size = new Size(76, 30),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = ColorCampoReposo,
                ForeColor = Color.FromArgb(0x47, 0x55, 0x69),
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = Padding.Empty,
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
                Location = new Point(x, 274),
                Size = new Size(w, 22),
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Bold),
                ForeColor = ColorPeligro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            panelFormulario.Controls.Add(lblError);

            // --- Botón Ingresar (bordes redondeados con antialiasing) ---
            btnIngresar = new Button
            {
                Text = "Ingresar",
                Location = new Point(x, 304),
                Size = new Size(w, 44),
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.Blanco,
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnIngresar.FlatAppearance.BorderSize = 0;
            btnIngresar.FlatAppearance.MouseOverBackColor = EstiloUI.Blanco;
            btnIngresar.FlatAppearance.MouseDownBackColor = EstiloUI.Blanco;
            btnIngresar.MouseEnter += (_, _) => { _btnIngresarHover = true; btnIngresar.Invalidate(); };
            btnIngresar.MouseLeave += (_, _) => { _btnIngresarHover = false; _btnIngresarPressed = false; btnIngresar.Invalidate(); };
            btnIngresar.MouseDown += (_, _) => { _btnIngresarPressed = true; btnIngresar.Invalidate(); };
            btnIngresar.MouseUp += (_, _) => { _btnIngresarPressed = false; btnIngresar.Invalidate(); };
            btnIngresar.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(EstiloUI.Blanco);
                Color fondo = _btnIngresarPressed
                    ? Color.FromArgb(0x14, 0x22, 0x36)
                    : _btnIngresarHover
                        ? EstiloUI.HoverOscuro
                        : EstiloUI.FondoOscuro;
                var rect = new Rectangle(0, 0, btnIngresar.Width - 1, btnIngresar.Height - 1);
                using var ruta = CrearRutaRedondeada(rect, 7);
                using var brocha = new SolidBrush(fondo);
                e.Graphics.FillPath(brocha, ruta);
                TextRenderer.DrawText(
                    e.Graphics,
                    btnIngresar.Text,
                    btnIngresar.Font,
                    new Rectangle(0, 0, btnIngresar.Width, btnIngresar.Height),
                    EstiloUI.Blanco,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            btnIngresar.Click += BtnIngresar_Click;
            panelFormulario.Controls.Add(btnIngresar);

            // --- Enlace Salir del sistema ---
            lblSalir = new Label
            {
                Text = "Salir del sistema",
                Location = new Point(x, 368),
                Size = new Size(w, 26),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = ColorTextoSecundario,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            lblSalir.MouseEnter += (_, _) =>
            {
                lblSalir.ForeColor = ColorPeligro;
                lblSalir.Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Underline);
            };
            lblSalir.MouseLeave += (_, _) =>
            {
                lblSalir.ForeColor = ColorTextoSecundario;
                lblSalir.Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular);
            };
            lblSalir.Click += (_, _) => Application.Exit();
            panelFormulario.Controls.Add(lblSalir);
        }

        private static Panel CrearContenedorEntrada(Point ubicacion, Size tamano, Func<bool> estaEnfocado)
        {
            var panel = new Panel
            {
                Location = ubicacion,
                Size = tamano,
                BackColor = EstiloUI.Blanco,
                Cursor = Cursors.IBeam
            };
            panel.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool foco = estaEnfocado();
                Color fondo = foco ? EstiloUI.Blanco : ColorCampoReposo;
                Color colorBorde = foco ? ColorBordeFoco : ColorBordeReposo;
                float grosor = foco ? 1.6f : 1f;

                var rect = new Rectangle(1, 1, panel.Width - 3, panel.Height - 3);
                using var ruta = CrearRutaRedondeada(rect, 6);
                using var brocha = new SolidBrush(fondo);
                using var pen = new Pen(colorBorde, grosor);
                e.Graphics.FillPath(brocha, ruta);
                e.Graphics.DrawPath(pen, ruta);
            };
            return panel;
        }

        private static GraphicsPath CrearRutaRedondeada(Rectangle rect, int radio)
        {
            int d = radio * 2;
            var ruta = new GraphicsPath();
            ruta.AddArc(rect.X, rect.Y, d, d, 180, 90);
            ruta.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            ruta.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            ruta.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            ruta.CloseFigure();
            return ruta;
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

            try
            {
                if (RepositorioUsuarios.ValidarCredenciales(usuario, password, out string usuarioReal))
                {
                    SesionGlobal.NombreUsuario = usuarioReal;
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
            catch (Exception ex)
            {
                lblError.Text = "Error al verificar credenciales: " + ex.Message;
                lblError.Visible = true;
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
