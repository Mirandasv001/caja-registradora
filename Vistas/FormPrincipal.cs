using System;
using System.Drawing;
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
        private Button btnCerrar = null!;
        private Label lblUsuario = null!;
        private Label lblApp = null!;

        private UcCaja? _vistaCaja;
        private UcProductos? _vistaProductos;
        private UcHistorial? _vistaHistorial;

        public FormPrincipal()
        {
            Text = "Caja Registradora — Punto de Venta";
            Size = new Size(1100, 700);
            MinimumSize = new Size(950, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = EstiloUI.FondoClaro;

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
                TextAlign = ContentAlignment.MiddleLeft
            };

            btnCerrar = new Button
            {
                Text = "Cerrar Sesión",
                FlatStyle = FlatStyle.Flat,
                Size = new Size(110, 32),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0xC6, 0x28, 0x28),
                ForeColor = EstiloUI.Blanco,
                Font = EstiloUI.Etiqueta()
            };
            btnCerrar.FlatAppearance.BorderSize = 0;
            btnCerrar.Click += BtnCerrarSesion_Click;

            // --- Menú lateral ---
            btnCaja = CrearBotonMenu("Caja / Ventas");
            btnProductos = CrearBotonMenu("Productos");
            btnProductos.Visible = false;
            btnHistorial = CrearBotonMenu("Historial Ventas");

            btnCaja.Click += (_, _) => MostrarVistaCaja();
            btnProductos.Click += (_, _) => MostrarVistaProductos();
            btnHistorial.Click += (_, _) => MostrarVistaHistorial();

            // Agregar al formulario
            Controls.Add(panelMenu);
            Controls.Add(panelHeader);
            Controls.Add(panelContenedor);

            // Agregar al header
            panelHeader.Controls.Add(lblApp);
            panelHeader.Controls.Add(lblUsuario);

            // Agregar al menú
            panelMenu.Controls.Add(btnCaja);
            panelMenu.Controls.Add(btnProductos);
            panelMenu.Controls.Add(btnHistorial);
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

            // Labels del header
            lblApp.Left = 16;
            lblApp.Top = 10;
            lblApp.Width = panelHeader.Width - btnCerrar.Width - 40;
            lblApp.Height = 28;

            lblUsuario.Left = 16;
            lblUsuario.Top = 38;
            lblUsuario.Width = panelHeader.Width - btnCerrar.Width - 40;
            lblUsuario.Height = 20;

            // ══════════════════════════════════════════════════════════════
            // 2. Panel contenedor (debajo del header, a la derecha del menú)
            // ══════════════════════════════════════════════════════════════
            panelContenedor.Left = panelMenu.Right;
            panelContenedor.Top = panelHeader.Bottom;
            panelContenedor.Width = this.ClientSize.Width - panelMenu.Width;
            panelContenedor.Height = this.ClientSize.Height - panelHeader.Height;

            // ══════════════════════════════════════════════════════════════
            // 3. Botones del menú lateral (espaciados verticalmente)
            // ══════════════════════════════════════════════════════════════
            int btnTop = 60;
            btnCaja.Left = 0;
            btnCaja.Top = btnTop;
            btnCaja.Width = panelMenu.Width;
            btnCaja.Height = 50;

            btnProductos.Left = 0;
            btnProductos.Top = btnTop + 50;
            btnProductos.Width = panelMenu.Width;
            btnProductos.Height = 50;

            btnHistorial.Left = 0;
            btnHistorial.Top = btnTop + 100;
            btnHistorial.Width = panelMenu.Width;
            btnHistorial.Height = 50;

            // Botón Cerrar en menú lateral (abajo, centrado, margen 15px lados, 20px abajo)
            btnCerrar.Left = 15;
            btnCerrar.Top = panelMenu.Height - btnCerrar.Height - 20;
            btnCerrar.Width = panelMenu.Width - 30;
            btnCerrar.Height = 32;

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
            btn.MouseLeave += (_, _) => btn.BackColor = EstiloUI.FondoOscuro;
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
        }

        private void ResaltarBoton(Button activo)
        {
            foreach (var b in new[] { btnCaja, btnProductos, btnHistorial })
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

        public void NotificarVentaRegistrada()
        {
            _vistaHistorial?.Actualizar();
        }
    }
}
