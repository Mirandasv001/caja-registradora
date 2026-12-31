using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CajaRegistradora.Controles
{
    /// <summary>
    /// Apartado para cambiar la contraseña del usuario en sesión
    /// validando la contraseña actual contra SQLite.
    /// </summary>
    public class UcSeguridad : UserControl
    {
        private Panel panelTarjeta = null!;

        private Panel cajaActual = null!;
        private Panel cajaNueva = null!;
        private Panel cajaConfirmar = null!;
        private TextBox txtActual = null!;
        private TextBox txtNueva = null!;
        private TextBox txtConfirmar = null!;
        private Button btnToggleActual = null!;
        private Button btnToggleNueva = null!;
        private Button btnToggleConfirmar = null!;

        private Label lblEstado = null!;
        private Button btnGuardar = null!;
        private Button btnLimpiar = null!;

        private bool _actualEnfocado;
        private bool _nuevaEnfocado;
        private bool _confirmarEnfocado;

        private static readonly Color ColorAzulAdmin = Color.FromArgb(0x1E, 0x40, 0xAF);
        private static readonly Color ColorAzulAdminHover = Color.FromArgb(0x1D, 0x4E, 0xD8);
        private static readonly Color ColorAzulAdminOscuro = Color.FromArgb(0x1E, 0x3A, 0x8A);
        private static readonly Color ColorCampoReposo = Color.FromArgb(0xF8, 0xFA, 0xFC);
        private static readonly Color ColorBordeReposo = Color.FromArgb(0xCB, 0xD5, 0xE1);
        private static readonly Color ColorError = Color.FromArgb(0xDC, 0x26, 0x26);
        private static readonly Color ColorExito = Color.FromArgb(0x15, 0x80, 0x3D);

        public UcSeguridad()
        {
            DoubleBuffered = true;
            BackColor = EstiloUI.FondoClaro;
            Font = EstiloUI.Etiqueta();
            ConstruirInterfaz();
            Resize += (_, _) => CentrarTarjeta();
        }

        private void ConstruirInterfaz()
        {
            panelTarjeta = new Panel
            {
                Size = new Size(680, 500),
                BackColor = EstiloUI.Blanco
            };
            panelTarjeta.Paint += (_, e) =>
            {
                using var pen = new Pen(EstiloUI.GrisBorde, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, panelTarjeta.Width - 1, panelTarjeta.Height - 1);
                using var barraTop = new SolidBrush(ColorAzulAdmin);
                e.Graphics.FillRectangle(barraTop, 0, 0, panelTarjeta.Width, 5);
            };
            Controls.Add(panelTarjeta);

            int x = 48;
            int w = 584;

            var lblTitulo = new Label
            {
                Text = "Cambiar Contraseña",
                Location = new Point(x, 32),
                Size = new Size(w, 38),
                Font = new Font(EstiloUI.FuenteBase, 16f, FontStyle.Bold),
                ForeColor = ColorAzulAdminOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelTarjeta.Controls.Add(lblTitulo);

            var separador = new Panel
            {
                Location = new Point(x, 78),
                Size = new Size(w, 1),
                BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0)
            };
            panelTarjeta.Controls.Add(separador);

            CrearGrupoPassword(
                "Contraseña actual",
                "Ingresa tu contraseña actual",
                x, 102, w,
                () => _actualEnfocado,
                v => _actualEnfocado = v,
                out cajaActual, out txtActual, out btnToggleActual);

            CrearGrupoPassword(
                $"Nueva contraseña (mínimo {RepositorioUsuarios.LongitudMinimaPassword} caracteres)",
                "Ingresa la nueva contraseña",
                x, 194, w,
                () => _nuevaEnfocado,
                v => _nuevaEnfocado = v,
                out cajaNueva, out txtNueva, out btnToggleNueva);

            CrearGrupoPassword(
                "Confirmar nueva contraseña",
                "Vuelve a escribir la nueva contraseña",
                x, 286, w,
                () => _confirmarEnfocado,
                v => _confirmarEnfocado = v,
                out cajaConfirmar, out txtConfirmar, out btnToggleConfirmar);

            lblEstado = new Label
            {
                Text = "",
                Location = new Point(x, 374),
                Size = new Size(w, 26),
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = ColorError,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            panelTarjeta.Controls.Add(lblEstado);

            btnGuardar = new Button
            {
                Text = "Guardar contraseña",
                Location = new Point(x, 412),
                Size = new Size(270, 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = ColorAzulAdmin,
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btnGuardar.FlatAppearance.BorderSize = 0;
            btnGuardar.FlatAppearance.MouseOverBackColor = ColorAzulAdminHover;
            btnGuardar.FlatAppearance.MouseDownBackColor = ColorAzulAdminOscuro;
            btnGuardar.MouseEnter += (_, _) => btnGuardar.BackColor = ColorAzulAdminHover;
            btnGuardar.MouseLeave += (_, _) => btnGuardar.BackColor = ColorAzulAdmin;
            btnGuardar.Click += BtnGuardar_Click;
            panelTarjeta.Controls.Add(btnGuardar);

            btnLimpiar = new Button
            {
                Text = "Limpiar",
                Location = new Point(x + 286, 412),
                Size = new Size(150, 48)
            };
            EstiloUI.EstilizarBotonContorno(
                btnLimpiar,
                colorTexto: ColorAzulAdmin,
                colorBorde: Color.FromArgb(0xBF, 0xDB, 0xFE),
                colorHover: Color.FromArgb(0xEF, 0xF6, 0xFF));
            btnLimpiar.Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold);
            btnLimpiar.Height = 48;
            btnLimpiar.Click += (_, _) => LimpiarFormulario(ocultarEstado: true);
            panelTarjeta.Controls.Add(btnLimpiar);

            txtConfirmar.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    BtnGuardar_Click(this, EventArgs.Empty);
                }
            };
        }

        private void CrearGrupoPassword(
            string etiqueta,
            string placeholder,
            int x,
            int y,
            int w,
            Func<bool> getFoco,
            Action<bool> setFoco,
            out Panel caja,
            out TextBox txt,
            out Button btnToggle)
        {
            var lbl = new Label
            {
                Text = etiqueta,
                Location = new Point(x, y),
                Size = new Size(w, 24),
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold),
                ForeColor = ColorAzulAdminOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelTarjeta.Controls.Add(lbl);

            var panel = new Panel
            {
                Location = new Point(x, y + 28),
                Size = new Size(w, 48),
                BackColor = EstiloUI.Blanco,
                Cursor = Cursors.IBeam
            };
            panel.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool foco = getFoco();
                Color fondo = foco ? EstiloUI.Blanco : ColorCampoReposo;
                Color borde = foco ? ColorAzulAdminHover : ColorBordeReposo;
                float grosor = foco ? 1.6f : 1f;

                var rect = new Rectangle(1, 1, panel.Width - 3, panel.Height - 3);
                using var ruta = CrearRutaRedondeada(rect, 6);
                using var brocha = new SolidBrush(fondo);
                using var pen = new Pen(borde, grosor);
                e.Graphics.FillPath(brocha, ruta);
                e.Graphics.DrawPath(pen, ruta);
            };
            panelTarjeta.Controls.Add(panel);

            var input = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = ColorCampoReposo,
                ForeColor = EstiloUI.TextoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 11f, FontStyle.Regular),
                Location = new Point(14, 13),
                Size = new Size(w - 112, 24),
                UseSystemPasswordChar = true
            };
            EstiloUI.EstablecerPlaceholder(input, placeholder);

            var toggle = new Button
            {
                Text = "Mostrar",
                Location = new Point(w - 92, 8),
                Size = new Size(82, 32),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = ColorCampoReposo,
                ForeColor = ColorAzulAdmin,
                Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = Padding.Empty,
                TabStop = false
            };
            toggle.FlatAppearance.BorderSize = 0;
            toggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xEF, 0xF6, 0xFF);

            input.Enter += (_, _) =>
            {
                setFoco(true);
                input.BackColor = EstiloUI.Blanco;
                toggle.BackColor = EstiloUI.Blanco;
                panel.Invalidate();
            };
            input.Leave += (_, _) =>
            {
                setFoco(false);
                input.BackColor = ColorCampoReposo;
                toggle.BackColor = ColorCampoReposo;
                panel.Invalidate();
            };
            input.TextChanged += (_, _) =>
            {
                if (lblEstado.Visible && lblEstado.ForeColor == ColorError)
                    lblEstado.Visible = false;
            };

            toggle.Click += (_, _) =>
            {
                input.UseSystemPasswordChar = !input.UseSystemPasswordChar;
                toggle.Text = input.UseSystemPasswordChar ? "Mostrar" : "Ocultar";
                input.Focus();
                input.SelectionStart = input.TextLength;
            };

            panel.Controls.Add(input);
            panel.Controls.Add(toggle);
            panel.Click += (_, _) => input.Focus();

            caja = panel;
            txt = input;
            btnToggle = toggle;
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

        private void CentrarTarjeta()
        {
            if (panelTarjeta == null) return;
            int left = Math.Max(24, (ClientSize.Width - panelTarjeta.Width) / 2);
            int top = Math.Max(24, (ClientSize.Height - panelTarjeta.Height) / 2);
            panelTarjeta.Location = new Point(left, top);
        }

        public void Actualizar()
        {
            LimpiarFormulario(ocultarEstado: true);
            CentrarTarjeta();
            txtActual.Focus();
        }

        private void LimpiarFormulario(bool ocultarEstado)
        {
            txtActual.Clear();
            txtNueva.Clear();
            txtConfirmar.Clear();

            txtActual.UseSystemPasswordChar = true;
            txtNueva.UseSystemPasswordChar = true;
            txtConfirmar.UseSystemPasswordChar = true;

            btnToggleActual.Text = "Mostrar";
            btnToggleNueva.Text = "Mostrar";
            btnToggleConfirmar.Text = "Mostrar";

            if (ocultarEstado)
                lblEstado.Visible = false;
        }

        private void MostrarEstado(string mensaje, bool esError)
        {
            lblEstado.Text = mensaje;
            lblEstado.ForeColor = esError ? ColorError : ColorExito;
            lblEstado.Visible = true;
        }

        private void BtnGuardar_Click(object? sender, EventArgs e)
        {
            string actual = txtActual.Text;
            string nueva = txtNueva.Text;
            string confirmar = txtConfirmar.Text;

            if (string.IsNullOrEmpty(actual))
            {
                MostrarEstado("Ingresa tu contraseña actual.", esError: true);
                txtActual.Focus();
                return;
            }

            if (nueva.Length < RepositorioUsuarios.LongitudMinimaPassword)
            {
                MostrarEstado($"La nueva contraseña debe tener al menos {RepositorioUsuarios.LongitudMinimaPassword} caracteres.", esError: true);
                txtNueva.Focus();
                return;
            }

            if (nueva != confirmar)
            {
                MostrarEstado("La confirmación no coincide con la nueva contraseña.", esError: true);
                txtConfirmar.Focus();
                txtConfirmar.SelectAll();
                return;
            }

            try
            {
                string usuario = string.IsNullOrEmpty(SesionGlobal.NombreUsuario) ? "admin" : SesionGlobal.NombreUsuario;
                bool ok = RepositorioUsuarios.CambiarPassword(usuario, actual, nueva, out string error);
                if (!ok)
                {
                    MostrarEstado(error, esError: true);
                    if (error.Contains("actual", StringComparison.OrdinalIgnoreCase))
                    {
                        txtActual.Focus();
                        txtActual.SelectAll();
                    }
                    return;
                }

                LimpiarFormulario(ocultarEstado: false);
                MostrarEstado("Contraseña actualizada correctamente.", esError: false);
            }
            catch (Exception ex)
            {
                MostrarEstado("Error al actualizar contraseña: " + ex.Message, esError: true);
            }
        }
    }
}
