using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CajaRegistradora.Vistas;
using Microsoft.Data.Sqlite;
using static CajaRegistradora.Moneda;

namespace CajaRegistradora.Controles
{
    /// <summary>
    /// Punto de venta: buscador rápido de productos, carrito de compra con cálculo
    /// en tiempo real, campo "Paga con", cálculo de vuelto/falta y cobro transaccional.
    /// </summary>
    public class UcCaja : UserControl
    {
        private record LineaCarrito(int ProductoId, string Codigo, string Producto, decimal PrecioUnitario, int Cantidad, decimal Subtotal);

        private readonly List<LineaCarrito> _carrito = new();

        // Paneles principales
        private Panel panelProductos = null!;
        private Panel panelCarrito = null!;

        // Controles panel Productos
        private TextBox txtBuscar = null!;
        private DataGridView dgvProductos = null!;
        private Panel lineProductosFooter = null!;
        private Label lblInstruccion = null!;

        // Controles panel Carrito
        private DataGridView dgvCarrito = null!;
        private Label lblCarritoVacio = null!;
        private Panel cajaTotales = null!;
        private Label lblTotalesHeader = null!;
        private Panel lineHeader = null!;
        private Label lblTotalTitulo = null!;
        private Label lblTotalMonto = null!;
        private Panel lineTotal = null!;
        private Label lblPagaCon = null!;
        private TextBox txtPagaCon = null!;
        private Panel lineAgr = null!;
        private Label lblVueltoTitulo = null!;
        private Label lblVueltoMonto = null!;
        private Label lblFalta = null!;

        // Botones
        private Button btnCobrar = null!;
        private Button btnFiarVenta = null!;
        private Button btnLimpiarCarrito = null!;
        private Button btnAgregarProducto = null!;
        private Button btnEditarProducto = null!;
        private Button btnEliminarProducto = null!;
        private Button btnAgrMas = null!;
        private readonly Button[] _btnPagaRapida = new Button[5];
        private TextBox txtAgregado = null!;
        private Label lblAgregado = null!;

        public UcCaja()
        {
            ConstruirInterfaz();
            AjustarDiseno();

            // DoubleBuffered en DataGridViews
            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvProductos, true, null);
            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvCarrito, true, null);

            // Eventos
            txtBuscar.TextChanged += (_, _) => CargarProductosDisponibles();
            dgvProductos.CellDoubleClick += DgvProductos_CellDoubleClick;
            dgvProductos.CellFormatting += DgvProductos_CellFormatting;
            dgvCarrito.CellEndEdit += DgvCarrito_CellEndEdit;
            dgvCarrito.CellPainting += DgvCarrito_CellPainting;
            dgvCarrito.KeyDown += DgvCarrito_KeyDown;
            dgvCarrito.DataError += (_, e) => { e.ThrowException = false; };
            btnCobrar.Click += BtnCobrar_Click;
            btnFiarVenta.Click += BtnFiarVenta_Click;
            btnLimpiarCarrito.Click += (_, _) => LimpiarCarrito();
            txtPagaCon.TextChanged += (_, _) => CalcularVuelto();

            this.Load += (_, _) =>
            {
                CargarProductosDisponibles();
                txtBuscar.Focus();
                AjustarDiseno();
            };
            this.Resize += (_, _) => AjustarDiseno();
        }

        private void ConstruirInterfaz()
        {
            BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9);

            // ═════════════════════════════════════════════════════════════
            // Panel Productos (izquierda)
            // ═════════════════════════════════════════════════════════════
            panelProductos = new Panel
            {
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(panelProductos);

            var lblTituloIzq = new Label
            {
                Text = "Productos",
                Font = EstiloUI.Subtitulo(),
                ForeColor = EstiloUI.FondoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelProductos.Controls.Add(lblTituloIzq);

            var lblBuscar = EstiloUI.CrearEtiqueta("Buscar (código o nombre):");
            lblBuscar.AutoSize = false;
            lblBuscar.TextAlign = ContentAlignment.MiddleLeft;
            panelProductos.Controls.Add(lblBuscar);

            txtBuscar = new TextBox();
            EstiloUI.EstilizarEntrada(txtBuscar);
            EstiloUI.EstablecerPlaceholder(txtBuscar, "Ej. A001 o nombre del producto...");
            panelProductos.Controls.Add(txtBuscar);

            dgvProductos = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true
            };
            EstiloUI.EstilizarTablaModerna(dgvProductos);
            panelProductos.Controls.Add(dgvProductos);

            lineProductosFooter = new Panel { BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0) };
            panelProductos.Controls.Add(lineProductosFooter);

            lblInstruccion = new Label
            {
                Text = "Doble clic para agregar al carrito  •  Selecciona una fila para editar o eliminar",
                Font = new Font(EstiloUI.FuenteBase, 7.6f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x94, 0xA3, 0xB8),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelProductos.Controls.Add(lblInstruccion);

            btnAgregarProducto = new Button
            {
                Text = "+ Agregar Producto",
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnAgregarProducto.FlatAppearance.BorderSize = 0;
            btnAgregarProducto.FlatAppearance.MouseOverBackColor = EstiloUI.HoverOscuro;
            btnAgregarProducto.Click += (_, _) => AbrirFormularioProducto();
            panelProductos.Controls.Add(btnAgregarProducto);

            btnEditarProducto = new Button { Text = "Editar" };
            EstiloUI.EstilizarBotonContorno(btnEditarProducto);
            btnEditarProducto.Click += (_, _) => EditarProductoSeleccionado();
            panelProductos.Controls.Add(btnEditarProducto);

            btnEliminarProducto = new Button { Text = "Eliminar" };
            EstiloUI.EstilizarBotonContorno(
                btnEliminarProducto,
                colorTexto: Color.FromArgb(0xC6, 0x28, 0x28),
                colorBorde: Color.FromArgb(0xFC, 0xA5, 0xA5),
                colorHover: Color.FromArgb(0xFE, 0xF2, 0xF2));
            btnEliminarProducto.Click += (_, _) => EliminarProductoSeleccionado();
            panelProductos.Controls.Add(btnEliminarProducto);

            // ══════════════════════════════════════════════════════════════
            // Panel Carrito (derecha)
            // ══════════════════════════════════════════════════════════════
            panelCarrito = new Panel
            {
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(panelCarrito);

            var lblTituloDer = new Label
            {
                Text = "Carrito de Venta",
                Font = EstiloUI.Subtitulo(),
                ForeColor = EstiloUI.FondoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelCarrito.Controls.Add(lblTituloDer);

            dgvCarrito = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            EstiloUI.EstilizarTablaModerna(dgvCarrito);
            var colCodigo = new DataGridViewTextBoxColumn { Name = "Codigo", HeaderText = "Código", FillWeight = 12, ReadOnly = true };
            var colProducto = new DataGridViewTextBoxColumn { Name = "Producto", HeaderText = "Producto", FillWeight = 26, ReadOnly = true };
            var colPrecio = new DataGridViewTextBoxColumn { Name = "PrecioUnitario", HeaderText = "P. Unitario", FillWeight = 16, ReadOnly = true, DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight } };
            colPrecio.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            var colCantidad = new DataGridViewTextBoxColumn { Name = "Cantidad", HeaderText = "Cantidad", FillWeight = 22, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter, BackColor = Color.FromArgb(0xEF, 0xF6, 0xFF), ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A), SelectionBackColor = Color.FromArgb(0xDB, 0xEA, 0xFE), SelectionForeColor = Color.FromArgb(0x0F, 0x17, 0x2A), Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold), Padding = new Padding(26, 0, 0, 0) } };
            colCantidad.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            var colSubtotal = new DataGridViewTextBoxColumn { Name = "Subtotal", HeaderText = "Subtotal", FillWeight = 14, ReadOnly = true, DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight } };
            colSubtotal.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            var colQuitar = new DataGridViewButtonColumn { Name = "Quitar", HeaderText = "", FillWeight = 10, Text = "Quitar", UseColumnTextForButtonValue = true };
            dgvCarrito.Columns.AddRange(colCodigo, colProducto, colPrecio, colCantidad, colSubtotal, colQuitar);
            dgvCarrito.CellClick += DgvCarrito_CellClick;
            panelCarrito.Controls.Add(dgvCarrito);

            lblCarritoVacio = new Label
            {
                Text = "El carrito está vacío\nHaz doble clic en un producto de la izquierda para agregarlo",
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x94, 0xA3, 0xB8),
                BackColor = EstiloUI.Blanco,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = true
            };
            panelCarrito.Controls.Add(lblCarritoVacio);
            lblCarritoVacio.BringToFront();

            // ══════════════════════════════════════════════════════════════
            // Caja de Totales (dentro de panelCarrito)
            // ══════════════════════════════════════════════════════════════
            cajaTotales = new Panel
            {
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle
            };
            panelCarrito.Controls.Add(cajaTotales);

            lblTotalesHeader = new Label
            {
                Text = "TOTALES",
                Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x47, 0x55, 0x69),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblTotalesHeader);

            lineHeader = new Panel { BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0) };
            cajaTotales.Controls.Add(lineHeader);

            lblTotalTitulo = new Label
            {
                Text = "TOTAL A PAGAR:",
                Font = new Font(EstiloUI.FuenteBase, 14.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblTotalTitulo);

            lblTotalMonto = new Label
            {
                Text = "$0.00",
                Font = new Font(EstiloUI.FuenteBase, 20f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight
            };
            cajaTotales.Controls.Add(lblTotalMonto);

            lineTotal = new Panel { BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0) };
            cajaTotales.Controls.Add(lineTotal);

            lblPagaCon = new Label
            {
                Text = "Paga con:",
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblPagaCon);

            txtPagaCon = new TextBox();
            EstiloUI.EstilizarEntrada(txtPagaCon);
            txtPagaCon.Font = new Font(EstiloUI.FuenteBase, 11f, FontStyle.Regular);
            EstiloUI.EstablecerPlaceholder(txtPagaCon, "0.00");
            cajaTotales.Controls.Add(txtPagaCon);

            // ═════════════════════════════════════════════════════════════
            // Envase / Agregado (dentro de cajaTotales)
            // ═════════════════════════════════════════════════════════════
            lblAgregado = new Label
            {
                Text = "Envase / Agregado:",
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x33, 0x41, 0x55),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblAgregado);

            txtAgregado = new TextBox { Text = "0.00" };
            EstiloUI.EstilizarEntrada(txtAgregado);
            txtAgregado.Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Regular);
            txtAgregado.TextChanged += (_, _) => RecalcularTotalConAgregado();
            cajaTotales.Controls.Add(txtAgregado);

            btnAgrMas = new Button
            {
                Text = "+$0.10",
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.Blanco,
                ForeColor = EstiloUI.FondoOscuro,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnAgrMas.FlatAppearance.BorderSize = 1;
            btnAgrMas.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
            btnAgrMas.Click += (_, _) =>
            {
                decimal val = IntentarParsearMonto(txtAgregado.Text, out decimal parsed) && parsed >= 0m ? parsed : 0m;
                txtAgregado.Text = (val + 0.10m).ToString("0.00", CultureInfo.InvariantCulture);
            };
            cajaTotales.Controls.Add(btnAgrMas);

            lineAgr = new Panel { BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0) };
            cajaTotales.Controls.Add(lineAgr);

            lblVueltoTitulo = new Label
            {
                Text = "Vuelto:",
                Font = new Font(EstiloUI.FuenteBase, 14.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblVueltoTitulo);

            lblVueltoMonto = new Label
            {
                Text = "$0.00",
                Font = new Font(EstiloUI.FuenteBase, 19f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight
            };
            cajaTotales.Controls.Add(lblVueltoMonto);

            lblFalta = new Label
            {
                Text = "Falta: $0.00",
                Font = new Font(EstiloUI.FuenteBase, 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0xC6, 0x28, 0x28),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Visible = false
            };
            cajaTotales.Controls.Add(lblFalta);

            // ══════════════════════════════════════════════════════════════
            // Botones acciones (dentro de cajaTotales, anclados al fondo)
            // ══════════════════════════════════════════════════════════════
            btnCobrar = new Button
            {
                Text = "COBRAR / FINALIZAR VENTA",
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 11f, FontStyle.Bold)
            };
            btnCobrar.FlatAppearance.BorderSize = 0;
            cajaTotales.Controls.Add(btnCobrar);

            btnFiarVenta = new Button
            {
                Text = "Fiar Venta",
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0x1E, 0x40, 0xAF),
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold),
                Enabled = false,
                UseVisualStyleBackColor = false
            };
            btnFiarVenta.FlatAppearance.BorderSize = 0;
            btnFiarVenta.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x1D, 0x4E, 0xD8);
            cajaTotales.Controls.Add(btnFiarVenta);

            btnLimpiarCarrito = new Button
            {
                Text = "Limpiar Carrito",
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9),
                ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A),
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold)
            };
            btnLimpiarCarrito.FlatAppearance.BorderSize = 1;
            btnLimpiarCarrito.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
            cajaTotales.Controls.Add(btnLimpiarCarrito);

            // Botones rápidos de pago (debajo de Paga con)
            string[] montosRapidos = { "$5", "$10", "$20", "$50", "Exacto" };
            for (int i = 0; i < montosRapidos.Length; i++)
            {
                string monto = montosRapidos[i];
                _btnPagaRapida[i] = new Button
                {
                    Text = monto,
                    Size = new Size(60, 26),
                    Cursor = Cursors.Hand,
                    BackColor = EstiloUI.Blanco,
                    ForeColor = EstiloUI.FondoOscuro,
                    FlatStyle = FlatStyle.Flat,
                    Font = EstiloUI.Etiqueta()
                };
                _btnPagaRapida[i].FlatAppearance.BorderSize = 0;
                _btnPagaRapida[i].Click += (_, _) =>
                {
                    txtPagaCon.Text = monto == "Exacto" ? lblTotalMonto.Text : monto;
                    CalcularVuelto();
                };
                cajaTotales.Controls.Add(_btnPagaRapida[i]);
            }
        }

        public void AjustarDiseno()
        {
            int margen = 20;
            int gap = 15;
            int areaX = margen;
            int areaY = margen;
            int anchoUtil = this.ClientSize.Width - areaX - margen;
            int altoUtil = this.ClientSize.Height - areaY - margen;

            // --- Panel Productos (izquierda, 52%) ---
            panelProductos.Location = new Point(areaX, areaY);
            panelProductos.Width = (int)(anchoUtil * 0.52);
            panelProductos.Height = altoUtil;

            // Controles dentro de panelProductos
            int pad = 12;
            int anchoInternoIzq = panelProductos.ClientSize.Width - (pad * 2);

            var lblTituloIzq = panelProductos.Controls.OfType<Label>().FirstOrDefault(l => l.Text == "Productos");
            if (lblTituloIzq != null)
            {
                lblTituloIzq.Location = new Point(pad, pad);
                lblTituloIzq.Size = new Size(anchoInternoIzq, 30);
            }

            var lblBuscar = panelProductos.Controls.OfType<Label>().FirstOrDefault(l => l.Text == "Buscar (código o nombre):");
            if (lblBuscar != null)
            {
                lblBuscar.Location = new Point(pad, 50);
                lblBuscar.Size = new Size(anchoInternoIzq, 22);
            }

            txtBuscar.Location = new Point(pad, 74);
            txtBuscar.Size = new Size(anchoInternoIzq, 28);

            int btnAccionAlto = 34;
            int btnAccionGap = 10;
            int btnAccionTop = panelProductos.ClientSize.Height - pad - btnAccionAlto;
            int lblInstTop = btnAccionTop - 17;
            int lineFooterTop = lblInstTop - 4;

            dgvProductos.Location = new Point(pad, 108);
            dgvProductos.Size = new Size(anchoInternoIzq, Math.Max(120, lineFooterTop - 108 - 6));

            lineProductosFooter.Location = new Point(pad, lineFooterTop);
            lineProductosFooter.Size = new Size(anchoInternoIzq, 1);

            lblInstruccion.Location = new Point(pad, lblInstTop);
            lblInstruccion.Size = new Size(anchoInternoIzq, 15);

            int wAgregar = 162;
            int wEditar = 104;
            int wEliminar = 104;
            int rightEdge = pad + anchoInternoIzq;

            btnEliminarProducto.Size = new Size(wEliminar, btnAccionAlto);
            btnEliminarProducto.Location = new Point(rightEdge - wEliminar, btnAccionTop);

            btnEditarProducto.Size = new Size(wEditar, btnAccionAlto);
            btnEditarProducto.Location = new Point(btnEliminarProducto.Left - btnAccionGap - wEditar, btnAccionTop);

            btnAgregarProducto.Size = new Size(wAgregar, btnAccionAlto);
            btnAgregarProducto.Location = new Point(btnEditarProducto.Left - btnAccionGap - wAgregar, btnAccionTop);

            // --- Panel Carrito (derecha, resto del ancho) ---
            panelCarrito.Location = new Point(panelProductos.Right + gap, areaY);
            panelCarrito.Width = anchoUtil - panelProductos.Width - gap;
            panelCarrito.Height = altoUtil;

            int anchoInternoDer = panelCarrito.ClientSize.Width - (pad * 2);

            var lblTituloDer = panelCarrito.Controls.OfType<Label>().FirstOrDefault(l => l.Text == "Carrito de Venta");
            if (lblTituloDer != null)
            {
                lblTituloDer.Location = new Point(pad, pad);
                lblTituloDer.Size = new Size(anchoInternoDer, 30);
            }

            // Distribución proporcional entre carrito y caja de totales (aprovechando el espacio libre)
            int altoDisponibleDer = panelCarrito.ClientSize.Height - 48 - pad;
            int gapCarritoTotales = 14;
            int altoCajaTotales = Math.Clamp((int)(altoDisponibleDer * 0.65), 410, 580);
            int altoDgvCarrito = Math.Max(140, altoDisponibleDer - altoCajaTotales - gapCarritoTotales);
            altoCajaTotales = Math.Max(380, altoDisponibleDer - altoDgvCarrito - gapCarritoTotales);

            dgvCarrito.Location = new Point(pad, 48);
            dgvCarrito.Size = new Size(anchoInternoDer, altoDgvCarrito);

            if (lblCarritoVacio != null)
            {
                int headerH = dgvCarrito.ColumnHeadersHeight + 2;
                lblCarritoVacio.Location = new Point(dgvCarrito.Left + 8, dgvCarrito.Top + headerH);
                lblCarritoVacio.Size = new Size(Math.Max(100, dgvCarrito.Width - 16), Math.Max(48, dgvCarrito.Height - headerH - 4));
                lblCarritoVacio.BringToFront();
            }

            // --- Caja de Totales (3 zonas: Superior / Media / Inferior) ---
            cajaTotales.Location = new Point(pad, dgvCarrito.Bottom + gapCarritoTotales);
            cajaTotales.Width = anchoInternoDer;
            cajaTotales.Height = altoCajaTotales;

            int padX = 24;
            int padY = 18;
            int w = cajaTotales.ClientSize.Width - (padX * 2);
            int h = cajaTotales.ClientSize.Height;

            // ── ZONA SUPERIOR: Encabezado + TOTAL A PAGAR ──
            int yTop = padY;
            lblTotalesHeader.Location = new Point(padX, yTop);
            lblTotalesHeader.Size = new Size(w, 18);
            yTop = lblTotalesHeader.Bottom + 6;

            lineHeader.Location = new Point(padX, yTop);
            lineHeader.Size = new Size(w, 1);
            yTop = lineHeader.Bottom + 14;

            int mitadIzq = (int)(w * 0.55);
            lblTotalTitulo.Location = new Point(padX, yTop);
            lblTotalTitulo.Size = new Size(mitadIzq, 38);

            lblTotalMonto.Location = new Point(padX + mitadIzq, yTop);
            lblTotalMonto.Size = new Size(w - mitadIzq, 38);
            yTop = lblTotalTitulo.Bottom + 14;

            lineTotal.Location = new Point(padX, yTop);
            lineTotal.Size = new Size(w, 1);
            int limiteSuperiorMedio = lineTotal.Bottom;

            // ── ZONA INFERIOR: Botones de acción siempre anclados al fondo ──
            int altoBtnCobrar = 50;
            int altoBtnLimpiar = 38;
            int gapBotones = 10;
            int btnLimpiarTop = h - padY - altoBtnLimpiar;
            int btnCobrarTop = btnLimpiarTop - gapBotones - altoBtnCobrar;

            btnCobrar.Location = new Point(padX, btnCobrarTop);
            btnCobrar.Size = new Size(w, altoBtnCobrar);

            int wMitad = (w - gapBotones) / 2;
            btnFiarVenta.Location = new Point(padX, btnLimpiarTop);
            btnFiarVenta.Size = new Size(wMitad, altoBtnLimpiar);

            btnLimpiarCarrito.Location = new Point(padX + wMitad + gapBotones, btnLimpiarTop);
            btnLimpiarCarrito.Size = new Size(w - wMitad - gapBotones, altoBtnLimpiar);

            // ── ZONA MEDIA: Paga con + Botones rápidos + Envase/Agregado + Vuelto ──
            int espacioMedio = Math.Max(180, btnCobrarTop - limiteSuperiorMedio);
            int altoFilaCampo = 34;
            int altoBtnRapido = 42;
            int altoFilaVuelto = 38;
            int altoControlesMedio = altoFilaCampo + altoBtnRapido + altoFilaCampo + 1 + altoFilaVuelto;
            int gapMedio = Math.Clamp((espacioMedio - altoControlesMedio) / 6, 10, 26);
            int altoBloqueMedio = altoControlesMedio + (gapMedio * 4);
            int y = limiteSuperiorMedio + Math.Max(10, (espacioMedio - altoBloqueMedio) / 2);

            int anchoLabelCampo = 175;
            int anchoBtnMas = 88;
            int anchoInputMedio = Math.Clamp(w - anchoLabelCampo - anchoBtnMas - 20, 110, 210);

            // Paga con
            lblPagaCon.Location = new Point(padX, y);
            lblPagaCon.Size = new Size(anchoLabelCampo, altoFilaCampo);

            txtPagaCon.Location = new Point(padX + anchoLabelCampo + 8, y + 3);
            txtPagaCon.Size = new Size(anchoInputMedio, 28);
            y = lblPagaCon.Bottom + gapMedio;

            // Botones rápidos de pago distribuidos en todo el ancho
            int btnRapidoGap = 10;
            int btnRapidoAncho = (w - (btnRapidoGap * (_btnPagaRapida.Length - 1))) / _btnPagaRapida.Length;
            int btnRapidoX = padX;
            for (int i = 0; i < _btnPagaRapida.Length; i++)
            {
                int anchoActual = (i == _btnPagaRapida.Length - 1) ? (padX + w - btnRapidoX) : btnRapidoAncho;
                _btnPagaRapida[i].Location = new Point(btnRapidoX, y);
                _btnPagaRapida[i].Size = new Size(anchoActual, altoBtnRapido);
                _btnPagaRapida[i].Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold);
                _btnPagaRapida[i].BackColor = EstiloUI.Blanco;
                _btnPagaRapida[i].ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A);
                _btnPagaRapida[i].FlatStyle = FlatStyle.Flat;
                _btnPagaRapida[i].FlatAppearance.BorderSize = 1;
                _btnPagaRapida[i].FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
                btnRapidoX += anchoActual + btnRapidoGap;
            }
            y += altoBtnRapido + gapMedio;

            // Envase / Agregado (alineado verticalmente con Paga con)
            lblAgregado.Location = new Point(padX, y);
            lblAgregado.Size = new Size(anchoLabelCampo, altoFilaCampo);

            txtAgregado.Location = new Point(padX + anchoLabelCampo + 8, y + 3);
            txtAgregado.Size = new Size(anchoInputMedio, 28);

            btnAgrMas.Location = new Point(padX + w - anchoBtnMas, y);
            btnAgrMas.Size = new Size(anchoBtnMas, altoFilaCampo);
            y = lblAgregado.Bottom + gapMedio;

            lineAgr.Location = new Point(padX, y);
            lineAgr.Size = new Size(w, 1);
            y = lineAgr.Bottom + gapMedio;

            // Vuelto / Falta
            lblVueltoTitulo.Location = new Point(padX, y);
            lblVueltoTitulo.Size = new Size(140, altoFilaVuelto);

            lblVueltoMonto.Location = new Point(padX + 140, y);
            lblVueltoMonto.Size = new Size(w - 140, altoFilaVuelto);

            lblFalta.Location = new Point(padX + 140, y);
            lblFalta.Size = new Size(w - 140, altoFilaVuelto);
        }

        public void Actualizar()
        {
            CargarProductosDisponibles();
        }

        private void CargarProductosDisponibles()
        {
            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var comando = conexion.CreateCommand();
                string filtro = txtBuscar.Text.Trim();
                string sql = @"
                    SELECT Id, Codigo, Nombre, Precio, CASE WHEN Stock < 0 THEN 0 ELSE Stock END AS Stock
                    FROM Productos
                    WHERE Activo = 1";
                if (filtro.Length > 0)
                {
                    sql += " AND (Codigo LIKE $filtro OR Nombre LIKE $filtro)";
                    comando.Parameters.AddWithValue("$filtro", "%" + filtro + "%");
                }
                sql += " ORDER BY CAST(Codigo AS INTEGER) ASC, Codigo ASC LIMIT 100;";
                comando.CommandText = sql;

                var tabla = new DataTable();
                using (var lector = comando.ExecuteReader())
                    tabla.Load(lector);

                dgvProductos.DataSource = tabla;
                if (dgvProductos.Columns.Contains("Id"))
                    dgvProductos.Columns["Id"]!.Visible = false;
                if (dgvProductos.Columns.Contains("Codigo"))
                {
                    dgvProductos.Columns["Codigo"]!.HeaderText = "Código";
                    dgvProductos.Columns["Codigo"]!.FillWeight = 16;
                }
                if (dgvProductos.Columns.Contains("Nombre"))
                {
                    dgvProductos.Columns["Nombre"]!.FillWeight = 46;
                }
                if (dgvProductos.Columns.Contains("Precio"))
                {
                    var colP = dgvProductos.Columns["Precio"]!;
                    colP.FillWeight = 18;
                    colP.DefaultCellStyle.Format = "C2";
                    colP.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    colP.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (dgvProductos.Columns.Contains("Stock"))
                {
                    var colS = dgvProductos.Columns["Stock"]!;
                    colS.HeaderText = "Stock";
                    colS.FillWeight = 20;
                    colS.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    colS.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar productos: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvProductos_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvProductos.Rows.Count) return;
            var fila = dgvProductos.Rows[e.RowIndex];
            var valorStock = fila.Cells["Stock"]?.Value;
            if (valorStock == null || valorStock == DBNull.Value) return;

            int stock = Convert.ToInt32(valorStock);
            bool esColStock = dgvProductos.Columns[e.ColumnIndex].Name == "Stock";
            if (stock <= 0)
            {
                e.CellStyle!.BackColor = Color.FromArgb(0xFE, 0xE2, 0xE2);
                e.CellStyle.SelectionBackColor = Color.FromArgb(0xFE, 0xE2, 0xE2);
                if (esColStock)
                {
                    e.CellStyle.ForeColor = Color.FromArgb(0xB9, 0x1C, 0x1C);
                    e.CellStyle.SelectionForeColor = Color.FromArgb(0xB9, 0x1C, 0x1C);
                    e.CellStyle.Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Bold);
                    e.Value = "Agotado";
                    e.FormattingApplied = true;
                }
                else
                {
                    e.CellStyle.ForeColor = Color.FromArgb(0x99, 0x1B, 0x1B);
                    e.CellStyle.SelectionForeColor = Color.FromArgb(0x99, 0x1B, 0x1B);
                }
            }
            else if (stock <= 5)
            {
                e.CellStyle!.BackColor = Color.FromArgb(0xFE, 0xF9, 0xC3);
                e.CellStyle.SelectionBackColor = Color.FromArgb(0xFE, 0xF9, 0xC3);
                if (esColStock)
                {
                    e.CellStyle.ForeColor = Color.FromArgb(0x71, 0x3F, 0x12);
                    e.CellStyle.SelectionForeColor = Color.FromArgb(0x71, 0x3F, 0x12);
                    e.Value = stock.ToString(CultureInfo.InvariantCulture);
                    e.FormattingApplied = true;
                }
                else
                {
                    e.CellStyle.ForeColor = Color.FromArgb(0x71, 0x3F, 0x12);
                    e.CellStyle.SelectionForeColor = Color.FromArgb(0x71, 0x3F, 0x12);
                }
            }
        }

        private static int ObtenerStockActualEnDB(int productoId)
        {
            using var conexion = ConexionDB.ObtenerConexion();
            using var cmd = conexion.CreateCommand();
            cmd.CommandText = "SELECT Stock FROM Productos WHERE Id = $id AND Activo = 1;";
            cmd.Parameters.AddWithValue("$id", productoId);
            object? res = cmd.ExecuteScalar();
            if (res == null || res == DBNull.Value) return 0;
            int stock = Convert.ToInt32(res);
            return stock < 0 ? 0 : stock;
        }

        private void DgvProductos_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var fila = dgvProductos.Rows[e.RowIndex];
            int productoId = Convert.ToInt32(fila.Cells["Id"].Value);
            string codigo = fila.Cells["Codigo"].Value?.ToString() ?? "";
            string nombre = fila.Cells["Nombre"].Value?.ToString() ?? "";
            decimal precio = Convert.ToDecimal(fila.Cells["Precio"].Value);

            AgregarAlCarrito(productoId, codigo, nombre, precio);
        }

        private void AgregarAlCarrito(int productoId, string codigo, string nombre, decimal precio)
        {
            int stockDisponible = ObtenerStockActualEnDB(productoId);
            if (stockDisponible <= 0)
            {
                MessageBox.Show(
                    $"El producto \"{nombre}\" no tiene stock disponible (0).\nEdita el producto para agregar inventario antes de venderlo.",
                    "Sin stock disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var existente = _carrito.Find(l => l.ProductoId == productoId);
            int cantidadSolicitada = (existente?.Cantidad ?? 0) + 1;
            if (cantidadSolicitada > stockDisponible)
            {
                MessageBox.Show(
                    $"Stock insuficiente para \"{nombre}\".\nDisponible en inventario: {stockDisponible} unidad(es).",
                    "Stock insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (existente != null)
            {
                var actualizada = existente with { Cantidad = cantidadSolicitada, Subtotal = existente.PrecioUnitario * cantidadSolicitada };
                int idx = _carrito.IndexOf(existente);
                _carrito[idx] = actualizada;
            }
            else
            {
                _carrito.Add(new LineaCarrito(productoId, codigo, nombre, precio, 1, precio));
            }
            RefrescarCarrito();
        }

        private const int AnchoBotonesCantidad = 24;

        private void DgvCarrito_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (dgvCarrito.Columns[e.ColumnIndex].Name != "Cantidad") return;

            e.PaintBackground(e.ClipBounds, true);

            var rectCelda = e.CellBounds;
            using (var penBorde = new Pen(Color.FromArgb(0x93, 0xC5, 0xFD), 1f))
            {
                e.Graphics!.DrawRectangle(penBorde, rectCelda.X + 1, rectCelda.Y + 1, rectCelda.Width - 3, rectCelda.Height - 3);
            }

            int btnX = rectCelda.X + 1;
            int mitadH = (rectCelda.Height - 2) / 2;
            var rectArriba = new Rectangle(btnX, rectCelda.Y + 1, AnchoBotonesCantidad, mitadH);
            var rectAbajo = new Rectangle(btnX, rectCelda.Y + 1 + mitadH, AnchoBotonesCantidad, rectCelda.Height - 2 - mitadH);

            var rectContenido = new Rectangle(btnX + AnchoBotonesCantidad, rectCelda.Y, rectCelda.Width - AnchoBotonesCantidad - 2, rectCelda.Height);
            string texto = e.FormattedValue?.ToString() ?? "0";
            Color colorTexto = (e.State & DataGridViewElementStates.Selected) != 0 ? e.CellStyle!.SelectionForeColor : e.CellStyle!.ForeColor;
            TextRenderer.DrawText(e.Graphics!, texto, e.CellStyle!.Font, rectContenido, colorTexto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            using (var brushBtn = new SolidBrush(Color.FromArgb(0xDB, 0xEA, 0xFE)))
            using (var penDiv = new Pen(Color.FromArgb(0x93, 0xC5, 0xFD), 1f))
            {
                e.Graphics!.FillRectangle(brushBtn, rectArriba);
                e.Graphics.FillRectangle(brushBtn, rectAbajo);
                e.Graphics.DrawLine(penDiv, rectArriba.Right, rectCelda.Y + 1, rectArriba.Right, rectCelda.Bottom - 2);
                e.Graphics.DrawLine(penDiv, btnX, rectArriba.Bottom, rectArriba.Right, rectArriba.Bottom);
            }

            using var fontFlecha = new Font(EstiloUI.FuenteBase, 6.5f, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics!, "▲", fontFlecha, rectArriba, Color.FromArgb(0x1E, 0x29, 0x3B), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics!, "▼", fontFlecha, rectAbajo, Color.FromArgb(0x1E, 0x29, 0x3B), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            e.Handled = true;
        }

        private void DgvCarrito_KeyDown(object? sender, KeyEventArgs e)
        {
            if (dgvCarrito.CurrentCell == null) return;
            if (dgvCarrito.Columns[dgvCarrito.CurrentCell.ColumnIndex].Name != "Cantidad") return;
            int idx = dgvCarrito.CurrentCell.RowIndex;
            if (idx < 0 || idx >= _carrito.Count) return;

            if (e.KeyCode == Keys.Up)
            {
                CambiarCantidadCarrito(idx, _carrito[idx].Cantidad + 1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                CambiarCantidadCarrito(idx, Math.Max(0, _carrito[idx].Cantidad - 1));
                e.Handled = true;
            }
        }

        private void DgvCarrito_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _carrito.Count) return;
            if (dgvCarrito.Columns[e.ColumnIndex] is DataGridViewButtonColumn)
            {
                int idx = e.RowIndex;
                dgvCarrito.EndEdit();
                BeginInvoke(new Action(() =>
                {
                    if (idx >= 0 && idx < _carrito.Count)
                    {
                        _carrito.RemoveAt(idx);
                        RefrescarCarrito();
                    }
                }));
                return;
            }

            if (dgvCarrito.Columns[e.ColumnIndex].Name == "Cantidad")
            {
                var rectCelda = dgvCarrito.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
                var punto = dgvCarrito.PointToClient(Cursor.Position);
                if (punto.X <= rectCelda.Left + AnchoBotonesCantidad + 1)
                {
                    dgvCarrito.EndEdit();
                    int mitadY = rectCelda.Top + (rectCelda.Height / 2);
                    int delta = punto.Y < mitadY ? 1 : -1;
                    int nuevaCantidad = Math.Max(0, _carrito[e.RowIndex].Cantidad + delta);
                    CambiarCantidadCarrito(e.RowIndex, nuevaCantidad);
                }
            }
        }

        private void DgvCarrito_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _carrito.Count) return;
            if (dgvCarrito.Columns[e.ColumnIndex].Name != "Cantidad") return;

            var linea = _carrito[e.RowIndex];
            var filaGrid = dgvCarrito.Rows[e.RowIndex];
            string valor = filaGrid.Cells["Cantidad"].Value?.ToString()?.Trim() ?? "";

            if (!int.TryParse(valor, out int nuevaCantidad) || nuevaCantidad < 0)
            {
                filaGrid.Cells["Cantidad"].Value = linea.Cantidad;
                BeginInvoke(new Action(() =>
                    MessageBox.Show("La cantidad debe ser un número entero mayor o igual a 0.", "Cantidad inválida",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                return;
            }

            CambiarCantidadCarrito(e.RowIndex, nuevaCantidad);
        }

        private void CambiarCantidadCarrito(int rowIndex, int nuevaCantidad)
        {
            if (rowIndex < 0 || rowIndex >= _carrito.Count) return;
            var linea = _carrito[rowIndex];
            var filaGrid = dgvCarrito.Rows[rowIndex];

            if (nuevaCantidad < 0) nuevaCantidad = 0;

            if (nuevaCantidad > 0)
            {
                int stockDisponible = ObtenerStockActualEnDB(linea.ProductoId);
                if (nuevaCantidad > stockDisponible)
                {
                    filaGrid.Cells["Cantidad"].Value = linea.Cantidad;
                    BeginInvoke(new Action(() =>
                        MessageBox.Show(
                            $"No puedes vender {nuevaCantidad} unidad(es) de \"{linea.Producto}\".\nStock disponible: {stockDisponible} unidad(es).",
                            "Stock insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                    return;
                }
            }

            decimal nuevoSubtotal = linea.PrecioUnitario * nuevaCantidad;
            _carrito[rowIndex] = linea with { Cantidad = nuevaCantidad, Subtotal = nuevoSubtotal };
            filaGrid.Cells["Cantidad"].Value = nuevaCantidad;
            filaGrid.Cells["Subtotal"].Value = nuevoSubtotal;
            ActualizarTotalesCarrito();
        }

        private void RefrescarCarrito()
        {
            dgvCarrito.Rows.Clear();
            foreach (var l in _carrito)
            {
                dgvCarrito.Rows.Add(l.Codigo, l.Producto, l.PrecioUnitario, l.Cantidad, l.Subtotal, "Quitar");
            }
            if (lblCarritoVacio != null)
                lblCarritoVacio.Visible = _carrito.Count == 0;
            ActualizarTotalesCarrito();
        }

        private void ActualizarTotalesCarrito()
        {
            lblTotalMonto.Text = ObtenerTotalFinal().ToString("C2", new CultureInfo("es-MX"));
            if (btnFiarVenta != null)
                btnFiarVenta.Enabled = _carrito.Exists(l => l.Cantidad > 0);
            CalcularVuelto();
        }

        private decimal ObtenerTotalFinal()
        {
            decimal subtotal = 0;
            foreach (var l in _carrito) subtotal += l.Subtotal;
            decimal agregado = 0;
            if (!string.IsNullOrWhiteSpace(txtAgregado?.Text) && IntentarParsearMonto(txtAgregado.Text, out decimal parsed) && parsed > 0m)
                agregado = parsed;
            return subtotal + agregado;
        }

        private void CalcularVuelto()
        {
            if (txtPagaCon == null || lblVueltoMonto == null || lblFalta == null || btnCobrar == null) return;
            decimal total = ObtenerTotalFinal();

            if (string.IsNullOrWhiteSpace(txtPagaCon.Text))
            {
                lblVueltoMonto.Text = "$0.00";
                lblVueltoMonto.ForeColor = EstiloUI.VerdeExito;
                lblVueltoMonto.Visible = true;
                lblFalta.Visible = false;
                btnCobrar.Enabled = false;
                return;
            }

            if (!IntentarParsearMonto(txtPagaCon.Text, out decimal pagacon))
            {
                lblVueltoMonto.Text = "$0.00";
                lblVueltoMonto.Visible = true;
                lblFalta.Visible = false;
                btnCobrar.Enabled = false;
                return;
            }

            if (pagacon >= total && total > 0)
            {
                decimal vuelto = pagacon - total;
                lblVueltoMonto.Text = vuelto.ToString("C2", new CultureInfo("es-MX"));
                lblVueltoMonto.ForeColor = EstiloUI.VerdeExito;
                lblVueltoMonto.Visible = true;
                lblFalta.Visible = false;
                btnCobrar.Enabled = true;
            }
            else
            {
                lblVueltoMonto.Text = "$0.00";
                lblVueltoMonto.Visible = false;
                lblFalta.Text = $"Falta: {(total - pagacon).ToString("C2", new CultureInfo("es-MX"))}";
                lblFalta.Visible = true;
                btnCobrar.Enabled = false;
            }
        }

        private void LimpiarCarrito()
        {
            _carrito.Clear();
            dgvCarrito.Rows.Clear();
            if (lblCarritoVacio != null)
                lblCarritoVacio.Visible = true;
            lblTotalMonto.Text = "$0.00";
            lblVueltoMonto.Text = "$0.00";
            lblFalta.Visible = false;
            txtPagaCon.Clear();
            txtAgregado.Text = "0.00";
            btnCobrar.Enabled = false;
            if (btnFiarVenta != null) btnFiarVenta.Enabled = false;
        }

        private DataGridViewRow? ObtenerFilaProductoSeleccionada()
        {
            if (dgvProductos.SelectedRows.Count > 0)
                return dgvProductos.SelectedRows[0];
            return dgvProductos.CurrentRow;
        }

        private void EditarProductoSeleccionado()
        {
            var fila = ObtenerFilaProductoSeleccionada();
            if (fila == null)
            {
                MessageBox.Show("Selecciona una fila de la lista de productos para editar.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(fila.Cells["Id"].Value);
            string codigo = fila.Cells["Codigo"].Value?.ToString() ?? "";
            string nombre = fila.Cells["Nombre"].Value?.ToString() ?? "";
            decimal precio = Convert.ToDecimal(fila.Cells["Precio"].Value);
            int stock = Convert.ToInt32(fila.Cells["Stock"].Value);

            AbrirFormularioProducto(id, codigo, nombre, precio, stock);
        }

        private void EliminarProductoSeleccionado()
        {
            var fila = ObtenerFilaProductoSeleccionada();
            if (fila == null)
            {
                MessageBox.Show("Debes seleccionar una fila de la lista para eliminar un producto.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(fila.Cells["Id"].Value);
            string codigo = fila.Cells["Codigo"].Value?.ToString() ?? "";
            string nombre = fila.Cells["Nombre"].Value?.ToString() ?? "";

            var confirmar = MessageBox.Show(
                $"¿Estás seguro que deseas eliminar el producto \"{nombre}\" ({codigo})?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirmar != DialogResult.Yes) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var cmd = conexion.CreateCommand();
                cmd.CommandText = "UPDATE Productos SET Activo = 0 WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();

                if (_carrito.RemoveAll(l => l.ProductoId == id) > 0)
                    RefrescarCarrito();

                CargarProductosDisponibles();
                MessageBox.Show("Producto eliminado correctamente.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar el producto: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirFormularioProducto(int? productoId = null, string codigoInicial = "", string nombreInicial = "", decimal precioInicial = 0m, int stockInicial = 0)
        {
            bool esEdicion = productoId.HasValue;
            int pad = 24;
            int w = 312;

            using var frm = new Form
            {
                Text = esEdicion ? "Editar Producto" : "Agregar Producto",
                ClientSize = new Size(360, 306),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            var lblCodigo = EstiloUI.CrearEtiqueta("Código (SKU):");
            lblCodigo.Location = new Point(pad, 18);
            lblCodigo.AutoSize = true;

            var txtCodigo = new TextBox { Text = codigoInicial };
            EstiloUI.EstilizarEntrada(txtCodigo);
            EstiloUI.EstablecerPlaceholder(txtCodigo, "Ej. A001");
            txtCodigo.Location = new Point(pad, 38);
            txtCodigo.Size = new Size(w, 26);

            var lblNombre = EstiloUI.CrearEtiqueta("Nombre:");
            lblNombre.Location = new Point(pad, 72);
            lblNombre.AutoSize = true;

            var txtNombre = new TextBox { Text = nombreInicial };
            EstiloUI.EstilizarEntrada(txtNombre);
            EstiloUI.EstablecerPlaceholder(txtNombre, "Nombre del producto");
            txtNombre.Location = new Point(pad, 92);
            txtNombre.Size = new Size(w, 26);

            var lblPrecio = EstiloUI.CrearEtiqueta("Precio:");
            lblPrecio.Location = new Point(pad, 126);
            lblPrecio.AutoSize = true;

            var txtPrecio = new TextBox { Text = esEdicion ? precioInicial.ToString("0.00", CultureInfo.InvariantCulture) : "" };
            EstiloUI.EstilizarEntrada(txtPrecio);
            EstiloUI.EstablecerPlaceholder(txtPrecio, "0.00");
            txtPrecio.Location = new Point(pad, 146);
            txtPrecio.Size = new Size(w, 26);

            var lblStock = EstiloUI.CrearEtiqueta("Stock:");
            lblStock.Location = new Point(pad, 180);
            lblStock.AutoSize = true;

            var txtStock = new TextBox { Text = esEdicion ? stockInicial.ToString(CultureInfo.InvariantCulture) : "" };
            EstiloUI.EstilizarEntrada(txtStock);
            EstiloUI.EstablecerPlaceholder(txtStock, "0");
            txtStock.Location = new Point(pad, 200);
            txtStock.Size = new Size(w, 26);

            var btnGuardar = new Button
            {
                Text = esEdicion ? "Guardar cambios" : "Guardar",
                Location = new Point(pad, 246),
                Size = new Size(150, 36),
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnGuardar.FlatAppearance.BorderSize = 0;

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new Point(pad + 162, 246),
                Size = new Size(150, 36),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9),
                ForeColor = EstiloUI.FondoOscuro,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnCancelar.FlatAppearance.BorderSize = 1;
            btnCancelar.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);

            btnCancelar.Click += (_, _) => frm.Close();

            btnGuardar.Click += (_, _) =>
            {
                string codigo = txtCodigo.Text.Trim();
                string nombre = txtNombre.Text.Trim();

                if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(codigo))
                {
                    MessageBox.Show("Código y nombre son obligatorios.", "Datos incompletos",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!IntentarParsearMonto(txtPrecio.Text, out decimal precio) || precio <= 0)
                {
                    MessageBox.Show("El precio debe ser mayor a 0.", "Precio inválido",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                int stock = 0;
                if (!string.IsNullOrWhiteSpace(txtStock.Text) && (!int.TryParse(txtStock.Text.Trim(), out stock) || stock < 0))
                {
                    MessageBox.Show("El stock debe ser un número entero mayor o igual a 0.", "Stock inválido",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    using var conexion = ConexionDB.ObtenerConexion();
                    using var cmd = conexion.CreateCommand();
                    if (esEdicion)
                    {
                        cmd.CommandText = @"
                            UPDATE Productos
                            SET Codigo = $codigo, Nombre = $nombre, Precio = $precio, Stock = $stock
                            WHERE Id = $id;";
                        cmd.Parameters.AddWithValue("$id", productoId!.Value);
                    }
                    else
                    {
                        cmd.CommandText = @"
                            INSERT INTO Productos (Codigo, Nombre, Precio, Stock, Activo)
                            VALUES ($codigo, $nombre, $precio, $stock, $activo);";
                        cmd.Parameters.AddWithValue("$activo", 1);
                    }
                    cmd.Parameters.AddWithValue("$codigo", codigo);
                    cmd.Parameters.AddWithValue("$nombre", nombre);
                    cmd.Parameters.AddWithValue("$precio", precio);
                    cmd.Parameters.AddWithValue("$stock", stock);
                    cmd.ExecuteNonQuery();
                }
                catch (SqliteException ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Ya existe un producto con ese código.", "Código duplicado",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar: " + ex.Message, "Caja Registradora",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (esEdicion)
                {
                    int idx = _carrito.FindIndex(l => l.ProductoId == productoId!.Value);
                    if (idx >= 0)
                    {
                        var linea = _carrito[idx];
                        _carrito[idx] = linea with
                        {
                            Codigo = codigo,
                            Producto = nombre,
                            PrecioUnitario = precio,
                            Subtotal = precio * linea.Cantidad
                        };
                        RefrescarCarrito();
                    }
                }

                frm.Close();
                CargarProductosDisponibles();
                MessageBox.Show(esEdicion ? "Producto actualizado correctamente." : "Producto agregado correctamente.",
                    "Caja Registradora", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            frm.Controls.Add(lblCodigo);
            frm.Controls.Add(txtCodigo);
            frm.Controls.Add(lblNombre);
            frm.Controls.Add(txtNombre);
            frm.Controls.Add(lblPrecio);
            frm.Controls.Add(txtPrecio);
            frm.Controls.Add(lblStock);
            frm.Controls.Add(txtStock);
            frm.Controls.Add(btnGuardar);
            frm.Controls.Add(btnCancelar);

            frm.AcceptButton = btnGuardar;
            frm.CancelButton = btnCancelar;
            frm.ShowDialog(this);
        }

        private void RecalcularTotalConAgregado()
        {
            if (txtAgregado == null || lblTotalMonto == null) return;
            ActualizarTotalesCarrito();
        }

        private void BtnFiarVenta_Click(object? sender, EventArgs e)
        {
            var lineasAVender = _carrito.FindAll(l => l.Cantidad > 0);
            if (lineasAVender.Count == 0)
            {
                MessageBox.Show("Agrega al menos un producto al carrito para fiar la venta.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            decimal total = ObtenerTotalFinal();
            decimal agregado = 0m;
            if (!string.IsNullOrWhiteSpace(txtAgregado.Text) && IntentarParsearMonto(txtAgregado.Text, out decimal parsedAgr) && parsedAgr > 0m)
                agregado = parsedAgr;

            string? nombreCliente = SolicitarNombreFiador(total);
            if (string.IsNullOrWhiteSpace(nombreCliente)) return;

            var partesDetalle = new List<string>();
            foreach (var l in lineasAVender)
                partesDetalle.Add($"{l.Cantidad}x {l.Producto}");
            if (agregado > 0m)
                partesDetalle.Add($"Envase/Agr. {agregado.ToString("C2", new CultureInfo("es-MX"))}");
            string detalleTexto = string.Join(", ", partesDetalle);

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    foreach (var linea in lineasAVender)
                    {
                        using var cmdCheck = conexion.CreateCommand();
                        cmdCheck.Transaction = transaccion;
                        cmdCheck.CommandText = "SELECT Stock FROM Productos WHERE Id = $id AND Activo = 1;";
                        cmdCheck.Parameters.AddWithValue("$id", linea.ProductoId);
                        object? res = cmdCheck.ExecuteScalar();
                        int stockActual = (res == null || res == DBNull.Value) ? 0 : Math.Max(0, Convert.ToInt32(res));
                        if (linea.Cantidad > stockActual)
                        {
                            throw new InvalidOperationException(
                                $"Stock insuficiente para \"{linea.Producto}\". Solicitado: {linea.Cantidad}, disponible: {stockActual}.");
                        }
                    }

                    long fiadoId;
                    using (var cmdFiado = conexion.CreateCommand())
                    {
                        cmdFiado.Transaction = transaccion;
                        cmdFiado.CommandText = @"
                            INSERT INTO Fiados (Cliente, Fecha, Total, Detalle, Pagado, Agregado)
                            VALUES ($cliente, $fecha, $total, $detalle, 0, $agregado);
                            SELECT last_insert_rowid();";
                        cmdFiado.Parameters.AddWithValue("$cliente", nombreCliente.Trim());
                        cmdFiado.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                        cmdFiado.Parameters.AddWithValue("$total", total);
                        cmdFiado.Parameters.AddWithValue("$detalle", detalleTexto);
                        cmdFiado.Parameters.AddWithValue("$agregado", agregado);
                        fiadoId = (long)cmdFiado.ExecuteScalar()!;
                    }

                    foreach (var linea in lineasAVender)
                    {
                        using var cmdDet = conexion.CreateCommand();
                        cmdDet.Transaction = transaccion;
                        cmdDet.CommandText = @"
                            INSERT INTO DetalleFiados (FiadoId, ProductoId, Cantidad, PrecioUnitario, Subtotal)
                            VALUES ($fiadoId, $productoId, $cantidad, $precio, $subtotal);";
                        cmdDet.Parameters.AddWithValue("$fiadoId", fiadoId);
                        cmdDet.Parameters.AddWithValue("$productoId", linea.ProductoId);
                        cmdDet.Parameters.AddWithValue("$cantidad", linea.Cantidad);
                        cmdDet.Parameters.AddWithValue("$precio", linea.PrecioUnitario);
                        cmdDet.Parameters.AddWithValue("$subtotal", linea.Subtotal);
                        cmdDet.ExecuteNonQuery();

                        using var cmdStock = conexion.CreateCommand();
                        cmdStock.Transaction = transaccion;
                        cmdStock.CommandText = "UPDATE Productos SET Stock = Stock - $cantidad WHERE Id = $id AND Stock >= $cantidad;";
                        cmdStock.Parameters.AddWithValue("$cantidad", linea.Cantidad);
                        cmdStock.Parameters.AddWithValue("$id", linea.ProductoId);
                        if (cmdStock.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException($"Stock insuficiente para \"{linea.Producto}\".");
                    }

                    transaccion.Commit();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }

                MessageBox.Show(
                    $"Venta fiada registrada a nombre de {nombreCliente.Trim()}.\nTotal pendiente: {total.ToString("C2", new CultureInfo("es-MX"))}",
                    "Fiado registrado", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LimpiarCarrito();
                CargarProductosDisponibles();

                if (FindForm() is FormPrincipal principal)
                    principal.NotificarFiadoRegistrado();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar el fiado: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string? SolicitarNombreFiador(decimal total)
        {
            using var frm = new Form
            {
                Text = "Fiar Venta",
                ClientSize = new Size(370, 198),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = EstiloUI.Blanco
            };

            var lblInfo = new Label
            {
                Text = $"Total a fiar: {total.ToString("C2", new CultureInfo("es-MX"))}",
                Location = new Point(22, 16),
                Size = new Size(326, 24),
                Font = new Font(EstiloUI.FuenteBase, 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x1E, 0x3A, 0x8A)
            };

            var lblNombre = EstiloUI.CrearEtiqueta("Nombre del cliente / fiador:");
            lblNombre.Location = new Point(22, 48);
            lblNombre.AutoSize = true;

            var txtNombre = new TextBox { Location = new Point(22, 70), Size = new Size(326, 28) };
            EstiloUI.EstilizarEntrada(txtNombre);
            EstiloUI.EstablecerPlaceholder(txtNombre, "Ej. Juan Pérez");

            var btnOk = new Button
            {
                Text = "Guardar Fiado",
                Location = new Point(22, 124),
                Size = new Size(158, 38),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x1E, 0x40, 0xAF),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Location = new Point(190, 124),
                Size = new Size(158, 38),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9),
                ForeColor = EstiloUI.FondoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnCancel.FlatAppearance.BorderSize = 1;
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);

            string? resultado = null;
            btnOk.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(txtNombre.Text))
                {
                    MessageBox.Show("Ingresa el nombre de la persona que fía.", "Nombre requerido",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNombre.Focus();
                    return;
                }
                resultado = txtNombre.Text.Trim();
                frm.DialogResult = DialogResult.OK;
                frm.Close();
            };

            frm.Controls.AddRange(new Control[] { lblInfo, lblNombre, txtNombre, btnOk, btnCancel });
            frm.AcceptButton = btnOk;
            frm.CancelButton = btnCancel;
            frm.Shown += (_, _) => txtNombre.Focus();

            return frm.ShowDialog(this) == DialogResult.OK ? resultado : null;
        }

        private void BtnCobrar_Click(object? sender, EventArgs e)
        {
            if (_carrito.Count == 0) return;
            decimal subtotal = 0;
            foreach (var l in _carrito) subtotal += l.Subtotal;
            decimal agregado = 0;
            if (!string.IsNullOrWhiteSpace(txtAgregado.Text) && IntentarParsearMonto(txtAgregado.Text, out decimal parsed) && parsed > 0m)
                agregado = parsed;
            decimal total = subtotal + agregado;
            if (!IntentarParsearMonto(txtPagaCon.Text, out decimal pagacon) || pagacon < total) return;

            decimal vuelto = pagacon - total;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    var lineasAVender = _carrito.FindAll(l => l.Cantidad > 0);
                    if (lineasAVender.Count == 0)
                        throw new InvalidOperationException("No hay productos con cantidad mayor a 0 en el carrito.");

                    // Verificar stock real antes de registrar la venta
                    foreach (var linea in lineasAVender)
                    {
                        using var cmdCheck = conexion.CreateCommand();
                        cmdCheck.Transaction = transaccion;
                        cmdCheck.CommandText = "SELECT Stock FROM Productos WHERE Id = $id AND Activo = 1;";
                        cmdCheck.Parameters.AddWithValue("$id", linea.ProductoId);
                        object? res = cmdCheck.ExecuteScalar();
                        int stockActual = (res == null || res == DBNull.Value) ? 0 : Math.Max(0, Convert.ToInt32(res));
                        if (linea.Cantidad > stockActual)
                        {
                            throw new InvalidOperationException(
                                $"Stock insuficiente para \"{linea.Producto}\". Solicitado: {linea.Cantidad}, disponible: {stockActual}.");
                        }
                    }

                    using var cmdVenta = conexion.CreateCommand();
                    cmdVenta.Transaction = transaccion;
                    cmdVenta.CommandText = @"
                        INSERT INTO Ventas (Fecha, Total, MontoRecibido, Vuelto, Agregado)
                        VALUES ($fecha, $total, $monto, $vuelto, $agregado);
                        SELECT last_insert_rowid();";
                    cmdVenta.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    cmdVenta.Parameters.AddWithValue("$total", total);
                    cmdVenta.Parameters.AddWithValue("$monto", pagacon);
                    cmdVenta.Parameters.AddWithValue("$vuelto", vuelto);
                    cmdVenta.Parameters.AddWithValue("$agregado", agregado);
                    long ventaId = (long)cmdVenta.ExecuteScalar()!;

                    foreach (var linea in lineasAVender)
                    {
                        using var cmdDetalle = conexion.CreateCommand();
                        cmdDetalle.Transaction = transaccion;
                        cmdDetalle.CommandText = @"
                            INSERT INTO DetalleVentas (VentaId, ProductoId, Cantidad, PrecioUnitario, Subtotal)
                            VALUES ($ventaId, $productoId, $cantidad, $precio, $subtotal);";
                        cmdDetalle.Parameters.AddWithValue("$ventaId", ventaId);
                        cmdDetalle.Parameters.AddWithValue("$productoId", linea.ProductoId);
                        cmdDetalle.Parameters.AddWithValue("$cantidad", linea.Cantidad);
                        cmdDetalle.Parameters.AddWithValue("$precio", linea.PrecioUnitario);
                        cmdDetalle.Parameters.AddWithValue("$subtotal", linea.Subtotal);
                        cmdDetalle.ExecuteNonQuery();

                        using var cmdStock = conexion.CreateCommand();
                        cmdStock.Transaction = transaccion;
                        cmdStock.CommandText = "UPDATE Productos SET Stock = Stock - $cantidad WHERE Id = $id AND Stock >= $cantidad;";
                        cmdStock.Parameters.AddWithValue("$cantidad", linea.Cantidad);
                        cmdStock.Parameters.AddWithValue("$id", linea.ProductoId);
                        if (cmdStock.ExecuteNonQuery() == 0)
                        {
                            throw new InvalidOperationException($"Stock insuficiente para \"{linea.Producto}\".");
                        }
                    }

                    transaccion.Commit();

                    MessageBox.Show(
                        $"Venta finalizada.\nTotal: {total.ToString("C2", new CultureInfo("es-MX"))}\nPaga con: {pagacon.ToString("C2", new CultureInfo("es-MX"))}\nVuelto: {vuelto.ToString("C2", new CultureInfo("es-MX"))}",
                        "Venta Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    LimpiarCarrito();
                    CargarProductosDisponibles();

                    if (FindForm() is FormPrincipal principal)
                        principal.NotificarVentaRegistrada();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al finalizar la venta: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
