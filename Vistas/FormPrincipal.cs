using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CajaRegistradora.Controles;

namespace CajaRegistradora.Vistas
{
    /// <summary>
    /// Ventana principal: menú lateral + panel central donde se instancia el
    /// UserControl seleccionado (Caja, Productos, Historial).
    /// </summary>
    public class FormPrincipal : Form
    {
        private Panel panelMenu = null!;
        private Panel panelHeader = null!;
        private Panel panelContenedor = null!;
        private Button btnCaja = null!;
        private Button btnProductos = null!;
        private Button btnHistorial = null!;
        private Button btnSeguridad = null!;
        private Button btnCerrar = null!;
        private Label lblUsuario = null!;
        private Label lblApp = null!;
        private Panel panelMarcoLogo = null!;
        private PictureBox picLogo = null!;

        private UcCaja? _vistaCaja;
        private UcProductos? _vistaProductos;
        private UcHistorial? _vistaHistorial;
        private UcSeguridad? _vistaSeguridad;
        private Button? _botonActivo;

        public FormPrincipal()
        {
            Text = "CAJA REGISTRADORA — Punto de Venta";
            Size = new Size(1100, 700);
            MinimumSize = new Size(950, 600);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = EstiloUI.FondoClaro;
            var icono = EstiloUI.ObtenerIconoAplicacion();
            if (icono != null) Icon = icono;

            ConstruirInterfaz();
            AjustarDiseno();

            this.Load += (_, _) =>
            {
                AjustarDiseno();
                MostrarVistaCaja();
            };
            this.Resize += (_, _) => AjustarDiseno();
        }

        private void ConstruirInterfaz()
        {
            // --- Contenedores principales ---
            panelMenu = new Panel { BackColor = EstiloUI.FondoOscuro };
            panelHeader = new Panel { BackColor = EstiloUI.FondoOscuro };
            panelContenedor = new Panel { BackColor = EstiloUI.FondoClaro };

            // --- Header ---
            lblApp = new Label
            {
                Text = "CAJA REGISTRADORA",
                Font = new Font(EstiloUI.FuenteBase, 12f, FontStyle.Bold),
                ForeColor = EstiloUI.Blanco,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };

            lblUsuario = new Label
            {
                Text = $"Usuario: {SesionGlobal.NombreUsuario}",
                Font = EstiloUI.Etiqueta(),
                ForeColor = Color.LightGray,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };

            btnCerrar = new Button
            {
                Text = "Cerrar Sesión",
                FlatStyle = FlatStyle.Flat,
                Size = new Size(110, 36),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0x1E, 0x3A, 0x5F),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnCerrar.FlatAppearance.BorderSize = 1;
            btnCerrar.FlatAppearance.BorderColor = Color.FromArgb(0x3B, 0x59, 0x84);
            btnCerrar.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x27, 0x49, 0x75);
            btnCerrar.Click += BtnCerrarSesion_Click;

            // --- Menú lateral ---
            btnCaja = CrearBotonMenu("Caja / Ventas");
            btnProductos = CrearBotonMenu("Productos");
            btnProductos.Visible = false;
            btnHistorial = CrearBotonMenu("Historial Ventas");
            btnSeguridad = CrearBotonMenu("Cambiar Contraseña");

            btnCaja.Click += (_, _) => MostrarVistaCaja();
            btnProductos.Click += (_, _) => MostrarVistaProductos();
            btnHistorial.Click += (_, _) => MostrarVistaHistorial();
            btnSeguridad.Click += (_, _) => MostrarVistaSeguridad();

            // Agregar al formulario
            Controls.Add(panelMenu);
            Controls.Add(panelHeader);
            Controls.Add(panelContenedor);

            // Marco y logo en el menú lateral
            panelMarcoLogo = new Panel
            {
                BackColor = Color.FromArgb(0x23, 0x35, 0x4E),
                Padding = new Padding(4)
            };
            panelMarcoLogo.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(0x4A, 0x62, 0x82), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, panelMarcoLogo.Width - 1, panelMarcoLogo.Height - 1);
            };

            picLogo = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(0x1E, 0x29, 0x3B)
            };
            panelMarcoLogo.Controls.Add(picLogo);
            CargarLogo();

            // Agregar al menú lateral (título y logo arriba de los botones)
            panelMenu.Controls.Add(lblApp);
            panelMenu.Controls.Add(panelMarcoLogo);
            panelMenu.Controls.Add(lblUsuario);

            // Agregar al menú
            panelMenu.Controls.Add(btnCaja);
            panelMenu.Controls.Add(btnProductos);
            panelMenu.Controls.Add(btnHistorial);
            panelMenu.Controls.Add(btnSeguridad);
            panelMenu.Controls.Add(btnCerrar);
        }

        private void AjustarDiseno()
        {
            // ═════════════════════════════════════════════════════════════
            // 1. Áreas fijas base
            // ══════════════════════════════════════════════════════════════
            panelMenu.Left = 0;
            panelMenu.Top = 0;
            panelMenu.Width = 200;
            panelMenu.Height = this.ClientSize.Height;

            panelHeader.Left = panelMenu.Right;
            panelHeader.Top = 0;
            panelHeader.Width = this.ClientSize.Width - panelMenu.Width;
            panelHeader.Height = 60;

            // Título de la app en el menú lateral (arriba del logo)
            lblApp.Text = "CAJA REGISTRADORA";
            lblApp.Location = new Point(6, 12);
            lblApp.Width = panelMenu.Width - 12;
            lblApp.Height = 46;
            lblApp.AutoSize = false;
            lblApp.Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold);
            lblApp.ForeColor = Color.White;
            lblApp.TextAlign = ContentAlignment.MiddleCenter;

            // Marco con logo centrado entre el título y los botones
            int tamanoLogo = 140;
            panelMarcoLogo.Size = new Size(tamanoLogo, tamanoLogo);
            panelMarcoLogo.Location = new Point((panelMenu.Width - tamanoLogo) / 2, lblApp.Bottom + 10);
            panelMarcoLogo.Invalidate();

            // Ocultar/reducir la barra superior para aprovechar espacio
            panelHeader.Height = 0;
            panelHeader.Visible = false;

            // ══════════════════════════════════════════════════════════════
            // 2. Panel contenedor (ocupa todo el ancho a la derecha del menú)
            // ═══════════════════════════════════════════════════════════════
            panelContenedor.Left = panelMenu.Right;
            panelContenedor.Top = 0;
            panelContenedor.Width = this.ClientSize.Width - panelMenu.Width;
            panelContenedor.Height = this.ClientSize.Height;

            // ══════════════════════════════════════════════════════════════
            // 3. Botones del menú lateral (espaciados verticalmente)
            // ══════════════════════════════════════════════════════════════
            int btnTop = panelMarcoLogo.Bottom + 24;
            btnCaja.Left = 0;
            btnCaja.Top = btnTop;
            btnCaja.Width = panelMenu.Width;
            btnCaja.Height = 48;

            btnProductos.Left = 0;
            btnProductos.Top = btnTop + 48;
            btnProductos.Width = panelMenu.Width;
            btnProductos.Height = 48;

            btnHistorial.Left = 0;
            btnHistorial.Top = btnCaja.Bottom + 8;
            btnHistorial.Width = panelMenu.Width;
            btnHistorial.Height = 48;

            btnSeguridad.Left = 0;
            btnSeguridad.Top = btnHistorial.Bottom + 8;
            btnSeguridad.Width = panelMenu.Width;
            btnSeguridad.Height = 48;

            // Botón Cerrar en menú lateral (abajo, centrado, margen 16px lados, 20px abajo)
            btnCerrar.Height = 36;
            btnCerrar.Left = 16;
            btnCerrar.Top = panelMenu.Height - btnCerrar.Height - 20;
            btnCerrar.Width = panelMenu.Width - 32;

            // ══════════════════════════════════════════════════════════════
            // 4. Ajustar vistas internas (UcCaja, etc.)
            // ═══════════════════════════════════════════════════════════════
            _vistaCaja?.AjustarDiseno();
        }

        private Button CrearBotonMenu(string texto)
        {
            var btn = new Button
            {
                Text = texto,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = Color.WhiteSmoke,
                Font = EstiloUI.BotonMenu(),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(18, 0, 0, 0),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btn.MouseEnter += (_, _) => btn.BackColor = EstiloUI.HoverOscuro;
            btn.MouseLeave += (_, _) => btn.BackColor = ReferenceEquals(btn, _botonActivo) ? EstiloUI.HoverOscuro : EstiloUI.FondoOscuro;
            return btn;
        }

        private void BtnCerrarSesion_Click(object? sender, EventArgs e)
        {
            var resultado = MessageBox.Show(
                "¿Estás seguro que deseas cerrar la sesión actual?",
                "Cerrar Sesión", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (resultado == DialogResult.Yes)
            {
                SesionGlobal.CerrarSesion();
                Application.Restart();
            }
        }

        private void OcultarVistas()
        {
            _vistaCaja?.Hide();
            _vistaProductos?.Hide();
            _vistaHistorial?.Hide();
            _vistaSeguridad?.Hide();
        }

        private void ResaltarBoton(Button activo)
        {
            _botonActivo = activo;
            foreach (var b in new[] { btnCaja, btnProductos, btnHistorial, btnSeguridad })
            {
                bool esActivo = ReferenceEquals(b, activo);
                b.BackColor = esActivo ? EstiloUI.HoverOscuro : EstiloUI.FondoOscuro;
                b.ForeColor = esActivo ? EstiloUI.Blanco : Color.WhiteSmoke;
            }
        }

        private void MostrarVistaCaja()
        {
            if (_vistaCaja == null)
            {
                _vistaCaja = new UcCaja { Dock = DockStyle.Fill };
                panelContenedor.Controls.Add(_vistaCaja);
            }
            OcultarVistas();
            _vistaCaja.BringToFront();
            _vistaCaja.Show();
            _vistaCaja.Actualizar();
            ResaltarBoton(btnCaja);
        }

        private void MostrarVistaProductos()
        {
            if (_vistaProductos == null)
            {
                _vistaProductos = new UcProductos { Dock = DockStyle.Fill };
                panelContenedor.Controls.Add(_vistaProductos);
            }
            OcultarVistas();
            _vistaProductos.BringToFront();
            _vistaProductos.Show();
            _vistaProductos.Actualizar();
            ResaltarBoton(btnProductos);
        }

        private void MostrarVistaHistorial()
        {
            if (_vistaHistorial == null)
            {
                _vistaHistorial = new UcHistorial { Dock = DockStyle.Fill };
                panelContenedor.Controls.Add(_vistaHistorial);
            }
            OcultarVistas();
            _vistaHistorial.BringToFront();
            _vistaHistorial.Show();
            _vistaHistorial.Actualizar();
            ResaltarBoton(btnHistorial);
        }

        private void MostrarVistaSeguridad()
        {
            if (_vistaSeguridad == null)
            {
                _vistaSeguridad = new UcSeguridad { Dock = DockStyle.Fill };
                panelContenedor.Controls.Add(_vistaSeguridad);
            }
            OcultarVistas();
            _vistaSeguridad.BringToFront();
            _vistaSeguridad.Show();
            _vistaSeguridad.Actualizar();
            ResaltarBoton(btnSeguridad);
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
                // Si falla la carga, se mantiene el marco vacío sin interrumpir la app
            }
        }

        public void NotificarVentaRegistrada()
        {
            _vistaHistorial?.Actualizar();
        }
    }
}
