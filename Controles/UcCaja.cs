using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using CajaRegistradora.Vistas;
using Microsoft.Data.Sqlite;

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

        // Controles panel Carrito
        private DataGridView dgvCarrito = null!;
        private Panel cajaTotales = null!;
        private Label lblTotalTitulo = null!;
        private Label lblTotalMonto = null!;
        private Label lblPagaCon = null!;
        private TextBox txtPagaCon = null!;
        private Label lblVueltoTitulo = null!;
        private Label lblVueltoMonto = null!;
        private Label lblFalta = null!;

        // Botones
        private Button btnCobrar = null!;
        private Button btnLimpiarCarrito = null!;
        private Button btnAgregarProducto = null!;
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
            dgvCarrito.CellEndEdit += DgvCarrito_CellEndEdit;
            btnCobrar.Click += BtnCobrar_Click;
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

            btnAgregarProducto = new Button
            {
                Text = "+ Agregar producto",
                Location = new Point(12, 10),
                Size = new Size(145, 30),
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.Acento,
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = EstiloUI.Etiqueta(),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Visible = true
            };
            btnAgregarProducto.FlatAppearance.BorderSize = 0;
            btnAgregarProducto.Click += (_, _) => AbrirFormularioAgregarProducto();
            btnAgregarProducto.BringToFront();
            panelProductos.Controls.Add(btnAgregarProducto);

            dgvProductos = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                EnableHeadersVisualStyles = false,
                MultiSelect = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 36 },
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(0xE2, 0xE8, 0xF0),
                AlternatingRowsDefaultCellStyle = { BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC) },
                DefaultCellStyle = { SelectionBackColor = Color.FromArgb(0xDB, 0xEA, 0xFE), SelectionForeColor = Color.FromArgb(0x0F, 0x17, 0x2A) },
                ColumnHeadersDefaultCellStyle = { BackColor = Color.FromArgb(0x1E, 0x29, 0x3B), ForeColor = EstiloUI.Blanco, Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold), Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            panelProductos.Controls.Add(dgvProductos);

            var lblInstruccion = new Label
            {
                Text = "Doble clic en un producto para agregar al carrito",
                Font = EstiloUI.Etiqueta(),
                ForeColor = Color.Gray,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelProductos.Controls.Add(lblInstruccion);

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
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                EnableHeadersVisualStyles = false,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 36 },
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(0xE2, 0xE8, 0xF0),
                AlternatingRowsDefaultCellStyle = { BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC) },
                DefaultCellStyle = { SelectionBackColor = Color.FromArgb(0xDB, 0xEA, 0xFE), SelectionForeColor = Color.FromArgb(0x0F, 0x17, 0x2A) },
                ColumnHeadersDefaultCellStyle = { BackColor = Color.FromArgb(0x1E, 0x29, 0x3B), ForeColor = EstiloUI.Blanco, Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold), Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            var colCodigo = new DataGridViewTextBoxColumn { Name = "Codigo", HeaderText = "Código", FillWeight = 15, ReadOnly = true };
            var colProducto = new DataGridViewTextBoxColumn { Name = "Producto", HeaderText = "Producto", FillWeight = 30, ReadOnly = true };
            var colPrecio = new DataGridViewTextBoxColumn { Name = "PrecioUnitario", HeaderText = "P. Unitario", FillWeight = 20, ReadOnly = true, DefaultCellStyle = { Format = "C2" } };
            var colCantidad = new DataGridViewTextBoxColumn { Name = "Cantidad", HeaderText = "Cant.", FillWeight = 10, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } };
            var colSubtotal = new DataGridViewTextBoxColumn { Name = "Subtotal", HeaderText = "Subtotal", FillWeight = 15, ReadOnly = true, DefaultCellStyle = { Format = "C2" } };
            var colQuitar = new DataGridViewButtonColumn { Name = "Quitar", HeaderText = "", FillWeight = 10, Text = "Quitar", UseColumnTextForButtonValue = true };
            dgvCarrito.Columns.AddRange(colCodigo, colProducto, colPrecio, colCantidad, colSubtotal, colQuitar);
            dgvCarrito.CellClick += DgvCarrito_CellClick;
            panelCarrito.Controls.Add(dgvCarrito);

            // ══════════════════════════════════════════════════════════════
            // Caja de Totales (dentro de panelCarrito)
            // ══════════════════════════════════════════════════════════════
            cajaTotales = new Panel
            {
                BackColor = EstiloUI.FondoClaro,
                BorderStyle = BorderStyle.FixedSingle
            };
            panelCarrito.Controls.Add(cajaTotales);

            lblTotalTitulo = new Label
            {
                Text = "TOTAL A PAGAR:",
                Font = EstiloUI.TituloSeccion(),
                ForeColor = EstiloUI.FondoOscuro,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblTotalTitulo);

            lblTotalMonto = new Label
            {
                Text = "$0.00",
                Font = EstiloUI.TextoGrande(),
                ForeColor = EstiloUI.VerdeExito,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight
            };
            cajaTotales.Controls.Add(lblTotalMonto);

            lblPagaCon = new Label
            {
                Text = "Paga con:",
                Font = EstiloUI.Etiqueta(),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblPagaCon);

            txtPagaCon = new TextBox();
            EstiloUI.EstilizarEntrada(txtPagaCon);
            EstiloUI.EstablecerPlaceholder(txtPagaCon, "0.00");
            cajaTotales.Controls.Add(txtPagaCon);

            lblVueltoTitulo = new Label
            {
                Text = "Vuelto:",
                Font = EstiloUI.TextoGrande(),
                ForeColor = EstiloUI.VerdeExito,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            cajaTotales.Controls.Add(lblVueltoTitulo);

            lblVueltoMonto = new Label
            {
                Text = "$0.00",
                Font = EstiloUI.TextoGrande(),
                ForeColor = EstiloUI.VerdeExito,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight
            };
            cajaTotales.Controls.Add(lblVueltoMonto);

            // ═════════════════════════════════════════════════════════════
            // Envase / Agregado (dentro de cajaTotales)
            // ═════════════════════════════════════════════════════════════
            lblAgregado = new Label
            {
                Text = "Envase / Agrado (opcional)",
                Font = EstiloUI.Etiqueta(),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(15, 162)
            };
            cajaTotales.Controls.Add(lblAgregado);

            txtAgregado = new TextBox
            {
                Location = new Point(lblAgregado.Right + 10, 162),
                Size = new Size(100, 27),
                Text = "0.00"
            };
            EstiloUI.EstilizarEntrada(txtAgregado);
            txtAgregado.TextChanged += (_, _) => RecalcularTotalConAgregado();
            cajaTotales.Controls.Add(txtAgregado);

            var btnAgrMas = new Button
            {
                Text = "+$0.10",
                Size = new Size(68, 27),
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.Blanco,
                ForeColor = EstiloUI.FondoOscuro,
                FlatStyle = FlatStyle.Flat,
                Font = EstiloUI.Etiqueta()
            };
            btnAgrMas.FlatAppearance.BorderSize = 0;
            btnAgrMas.Click += (_, _) =>
            {
                if (decimal.TryParse(txtAgregado.Text.Replace("$", "").Trim(), NumberStyles.Any, null, out decimal val))
                    txtAgregado.Text = (val + 0.10m).ToString("0.00");
            };
            btnAgrMas.Location = new Point(txtAgregado.Right + 10, 162);
            cajaTotales.Controls.Add(btnAgrMas);

            lblFalta = new Label
            {
                Text = "Falta: $0.00",
                Font = EstiloUI.TextoGrande(),
                ForeColor = Color.FromArgb(0xC6, 0x28, 0x28),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Visible = false
            };
            cajaTotales.Controls.Add(lblFalta);

            // ══════════════════════════════════════════════════════════════
            // Botones acciones (dentro de panelCarrito, debajo de cajaTotales)
            // ══════════════════════════════════════════════════════════════
            btnCobrar = new Button
            {
                Text = "COBRAR / FINALIZAR VENTA",
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(EstiloUI.FuenteBase, 12f, FontStyle.Bold)
            };
            btnCobrar.FlatAppearance.BorderSize = 0;
            btnCobrar.Click += BtnCobrar_Click;
            panelCarrito.Controls.Add(btnCobrar);

            btnLimpiarCarrito = new Button
            {
                Text = "Limpiar Carrito",
                Cursor = Cursors.Hand
            };
            EstiloUI.EstilizarBotonSecundario(btnLimpiarCarrito);
            panelCarrito.Controls.Add(btnLimpiarCarrito);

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

            dgvProductos.Location = new Point(pad, 108);
            dgvProductos.Size = new Size(anchoInternoIzq, altoUtil - 108 - 30);

            var lblInstruccion = panelProductos.Controls.OfType<Label>().FirstOrDefault(l => l.Text == "Doble clic en un producto para agregar al carrito");
            if (lblInstruccion != null)
            {
                lblInstruccion.Location = new Point(pad, dgvProductos.Bottom + 8);
                lblInstruccion.Size = new Size(anchoInternoIzq, 22);
            }

            btnAgregarProducto.Top = 10;
            btnAgregarProducto.Left = panelProductos.ClientSize.Width - btnAgregarProducto.Width - 15;
            btnAgregarProducto.Size = new Size(145, 30);
            btnAgregarProducto.BringToFront();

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

            dgvCarrito.Location = new Point(pad, 48);
            dgvCarrito.Size = new Size(anchoInternoDer, 220);

            // --- Caja de Totales ---
            cajaTotales.Location = new Point(pad, 280);
            cajaTotales.Width = anchoInternoDer;
            cajaTotales.Height = panelCarrito.ClientSize.Height - cajaTotales.Top - 12;
            cajaTotales.BackColor = Color.FromArgb(0xFF, 0xFF, 0xFF);
            cajaTotales.BorderStyle = BorderStyle.FixedSingle;

            int pad2 = 20;
            int w = cajaTotales.ClientSize.Width - (pad2 * 2);

            // Bloque 1: Encabezado de sección (Top = 14)
            var lblTotalesHeader = new Label
            {
                Text = "TOTALES",
                Location = new Point(pad2, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x47, 0x55, 0x69)
            };
            cajaTotales.Controls.Add(lblTotalesHeader);

            var lineHeader = new Panel
            {
                Location = new Point(pad2, 36),
                Size = new Size(w, 1),
                BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0)
            };
            cajaTotales.Controls.Add(lineHeader);

            // Fila TOTAL A PAGAR (Top = 48)
            lblTotalTitulo.Location = new Point(pad2, 48);
            lblTotalTitulo.Size = new Size(200, 24);
            lblTotalTitulo.AutoSize = true;
            lblTotalTitulo.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblTotalTitulo.ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A);
            lblTotalTitulo.TextAlign = ContentAlignment.MiddleLeft;

            lblTotalMonto.Text = lblTotalMonto.Text; // fuerza refresco
            lblTotalMonto.AutoSize = true;
            lblTotalMonto.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            lblTotalMonto.ForeColor = Color.FromArgb(0x16, 0xA3, 0x4A);
            lblTotalMonto.TextAlign = ContentAlignment.MiddleRight;
            lblTotalMonto.Location = new Point(pad2 + w - lblTotalMonto.Width, 48);
            lblTotalMonto.Top = 48;

            var lineTotal = new Panel
            {
                Location = new Point(pad2, 90),
                Size = new Size(w, 1),
                BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0)
            };
            cajaTotales.Controls.Add(lineTotal);

            // Fila Paga con (Top = 108)
            lblPagaCon.Location = new Point(pad2, 108);
            lblPagaCon.Size = new Size(90, 22);
            lblPagaCon.AutoSize = true;
            lblPagaCon.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblPagaCon.ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A);
            lblPagaCon.TextAlign = ContentAlignment.MiddleLeft;

            txtPagaCon.Left = lblPagaCon.Right + 12;
            txtPagaCon.Top = 108;
            txtPagaCon.Size = new Size(115, 30);
            txtPagaCon.Font = new Font("Segoe UI", 11f, FontStyle.Regular);

            // Fila de botones rápidos (Top = 152)
            int btnRapidoY = 152;
            int btnRapidoGap = 8;
            int btnRapidoAncho = (w - (btnRapidoGap * 4)) / _btnPagaRapida.Length;
            int btnRapidoX = pad2;
            for (int i = 0; i < _btnPagaRapida.Length; i++)
            {
                _btnPagaRapida[i].Location = new Point(btnRapidoX, btnRapidoY);
                _btnPagaRapida[i].Size = new Size(btnRapidoAncho, 36);
                _btnPagaRapida[i].Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                _btnPagaRapida[i].BackColor = EstiloUI.Blanco;
                _btnPagaRapida[i].ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A);
                _btnPagaRapida[i].FlatStyle = FlatStyle.Flat;
                _btnPagaRapida[i].FlatAppearance.BorderSize = 1;
                _btnPagaRapida[i].FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
                btnRapidoX += btnRapidoAncho + btnRapidoGap;
            }

            // Fila Envase / Agrado (Top = 204)
            int btnAgrY = 204;
            lblAgregado.Location = new Point(pad2, btnAgrY);
            lblAgregado.Size = new Size(200, 22);
            lblAgregado.AutoSize = true;
            lblAgregado.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            lblAgregado.ForeColor = Color.FromArgb(0x33, 0x41, 0x55);
            lblAgregado.TextAlign = ContentAlignment.MiddleLeft;

            txtAgregado.Left = lblAgregado.Right + 10;
            txtAgregado.Top = btnAgrY;
            txtAgregado.Size = new Size(85, 30);
            txtAgregado.Font = new Font("Segoe UI", 10.5f, FontStyle.Regular);

            var btnAgrMas = cajaTotales.Controls.OfType<Button>().FirstOrDefault(b => b.Text == "+$0.10");
            if (btnAgrMas != null)
            {
                btnAgrMas.Location = new Point(pad2 + w - 76, btnAgrY);
                btnAgrMas.Size = new Size(76, 32);
                btnAgrMas.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                btnAgrMas.BackColor = EstiloUI.Blanco;
                btnAgrMas.ForeColor = EstiloUI.FondoOscuro;
                btnAgrMas.FlatStyle = FlatStyle.Flat;
                btnAgrMas.FlatAppearance.BorderSize = 1;
                btnAgrMas.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
            }

            var lineAgr = new Panel
            {
                Location = new Point(pad2, 248),
                Size = new Size(w, 1),
                BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0)
            };
            cajaTotales.Controls.Add(lineAgr);

            // Fila Vuelto (Top = 262)
            int btnVueltoY = 262;
            lblVueltoTitulo.Location = new Point(pad2, btnVueltoY);
            lblVueltoTitulo.Size = new Size(200, 24);
            lblVueltoTitulo.AutoSize = true;
            lblVueltoTitulo.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lblVueltoTitulo.ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A);
            lblVueltoTitulo.TextAlign = ContentAlignment.MiddleLeft;

            lblVueltoMonto.AutoSize = true;
            lblVueltoMonto.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            lblVueltoMonto.ForeColor = Color.FromArgb(0x16, 0xA3, 0x4A);
            lblVueltoMonto.TextAlign = ContentAlignment.MiddleRight;
            lblVueltoMonto.Location = new Point(pad2 + w - lblVueltoMonto.Width, btnVueltoY);
            lblVueltoMonto.Top = btnVueltoY;

            lblFalta.Location = new Point(pad2 + w - lblFalta.Width, btnVueltoY);
            lblFalta.Top = btnVueltoY;
            lblFalta.Size = new Size(145, 30);

            // Botones de acción (anclados al fondo)
            btnCobrar.Parent = cajaTotales;
            btnCobrar.Location = new Point(pad2, 310);
            btnCobrar.Size = new Size(w, 44);
            btnCobrar.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnCobrar.BackColor = Color.FromArgb(0x16, 0xA3, 0x4A);
            btnCobrar.ForeColor = EstiloUI.Blanco;
            btnCobrar.FlatStyle = FlatStyle.Flat;
            btnCobrar.FlatAppearance.BorderSize = 0;
            btnCobrar.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnCobrar.BringToFront();

            btnLimpiarCarrito.Parent = cajaTotales;
            btnLimpiarCarrito.Location = new Point(pad2, 362);
            btnLimpiarCarrito.Size = new Size(w, 34);
            btnLimpiarCarrito.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnLimpiarCarrito.BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9);
            btnLimpiarCarrito.ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A);
            btnLimpiarCarrito.FlatStyle = FlatStyle.Flat;
            btnLimpiarCarrito.FlatAppearance.BorderSize = 1;
            btnLimpiarCarrito.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
            btnLimpiarCarrito.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnLimpiarCarrito.BringToFront();

            // BringToFront de etiquetas y textbox para evitar recortes por Z-order
            lblTotalTitulo.BringToFront();
            lblTotalMonto.BringToFront();
            lblPagaCon.BringToFront();
            txtPagaCon.BringToFront();
            lblAgregado.BringToFront();
            txtAgregado.BringToFront();
            lblVueltoTitulo.BringToFront();
            lblVueltoMonto.BringToFront();
            lblFalta.BringToFront();
            btnCobrar.BringToFront();
            btnLimpiarCarrito.BringToFront();
        }

        public void Actualizar()
        {
            CargarProductosDisponibles();
            LimpiarCarrito();
        }

        private void CargarProductosDisponibles()
        {
            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var comando = conexion.CreateCommand();
                string filtro = txtBuscar.Text.Trim();
                string sql = @"
                    SELECT Id, Codigo, Nombre, Precio, Stock
                    FROM Productos
                    WHERE Activo = 1 AND Stock > 0";
                if (filtro.Length > 0)
                {
                    sql += " AND (Codigo LIKE $filtro OR Nombre LIKE $filtro)";
                    comando.Parameters.AddWithValue("$filtro", "%" + filtro + "%");
                }
                sql += " ORDER BY Nombre LIMIT 50;";
                comando.CommandText = sql;

                var tabla = new DataTable();
                using (var lector = comando.ExecuteReader())
                    tabla.Load(lector);

                dgvProductos.DataSource = tabla;
                if (dgvProductos.Columns.Contains("Id"))
                    dgvProductos.Columns["Id"]!.Visible = false;
                if (dgvProductos.Columns.Contains("Precio"))
                    dgvProductos.Columns["Precio"]!.DefaultCellStyle.Format = "C2";
                if (dgvProductos.Columns.Contains("Stock"))
                    dgvProductos.Columns["Stock"]!.HeaderText = "Stock";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar productos: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
            var existente = _carrito.Find(l => l.ProductoId == productoId);
            if (existente != null)
            {
                var actualizada = existente with { Cantidad = existente.Cantidad + 1, Subtotal = existente.PrecioUnitario * (existente.Cantidad + 1) };
                int idx = _carrito.IndexOf(existente);
                _carrito[idx] = actualizada;
            }
            else
            {
                _carrito.Add(new LineaCarrito(productoId, codigo, nombre, precio, 1, precio));
            }
            RefrescarCarrito();
        }

        private void DgvCarrito_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvCarrito.Columns[e.ColumnIndex] is DataGridViewButtonColumn)
            {
                _carrito.RemoveAt(e.RowIndex);
                RefrescarCarrito();
            }
        }

        private void DgvCarrito_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _carrito.Count) return;
            if (dgvCarrito.Columns[e.ColumnIndex].Name != "Cantidad") return;

            string valor = dgvCarrito.Rows[e.RowIndex].Cells["Cantidad"].Value?.ToString() ?? "";
            if (!int.TryParse(valor, out int nuevaCantidad) || nuevaCantidad < 1)
            {
                MessageBox.Show("La cantidad debe ser un número mayor a 0.", "Cantidad inválida",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefrescarCarrito();
                return;
            }

            var linea = _carrito[e.RowIndex];
            _carrito[e.RowIndex] = linea with { Cantidad = nuevaCantidad, Subtotal = linea.PrecioUnitario * nuevaCantidad };
            RefrescarCarrito();
        }

        private void RefrescarCarrito()
        {
            dgvCarrito.Rows.Clear();
            decimal total = 0;
            foreach (var l in _carrito)
            {
                int fila = dgvCarrito.Rows.Add(l.Codigo, l.Producto, l.PrecioUnitario.ToString("C2"), l.Cantidad, l.Subtotal.ToString("C2"), "Quitar");
                dgvCarrito.Rows[fila].Cells["PrecioUnitario"].Value = l.PrecioUnitario;
                total += l.Subtotal;
            }
            lblTotalMonto.Text = total.ToString("C2", new CultureInfo("es-MX"));
            CalcularVuelto();
        }

        private decimal ObtenerTotalFinal()
        {
            decimal subtotal = 0;
            foreach (var l in _carrito) subtotal += l.Subtotal;
            decimal agregado = 0;
            if (!string.IsNullOrWhiteSpace(txtAgregado?.Text))
                decimal.TryParse(txtAgregado.Text.Replace("$", "").Trim(), NumberStyles.Any, null, out agregado);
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
                lblFalta.Visible = false;
                btnCobrar.Enabled = _carrito.Count > 0;
                return;
            }

            if (!decimal.TryParse(txtPagaCon.Text.Trim(), NumberStyles.Any, null, out decimal pagacon))
            {
                lblVueltoMonto.Text = "$0.00";
                lblFalta.Visible = false;
                btnCobrar.Enabled = false;
                return;
            }

            if (pagacon >= total && total > 0)
            {
                decimal vuelto = pagacon - total;
                lblVueltoMonto.Text = vuelto.ToString("C2", new CultureInfo("es-MX"));
                lblVueltoMonto.ForeColor = EstiloUI.VerdeExito;
                lblFalta.Visible = false;
                btnCobrar.Enabled = true;
            }
            else
            {
                lblVueltoMonto.Text = "$0.00";
                lblFalta.Text = $"Falta: {(total - pagacon).ToString("C2", new CultureInfo("es-MX"))}";
                lblFalta.Visible = true;
                btnCobrar.Enabled = false;
            }
        }

        private void LimpiarCarrito()
        {
            _carrito.Clear();
            dgvCarrito.Rows.Clear();
            lblTotalMonto.Text = "$0.00";
            lblVueltoMonto.Text = "$0.00";
            lblFalta.Visible = false;
            txtPagaCon.Clear();
            txtAgregado.Text = "0.00";
            btnCobrar.Enabled = false;
        }

        private void AbrirFormularioAgregarProducto()
        {
            int pad = 24;
            int w = 312;

            using var frm = new Form
            {
                Text = "Agregar Producto",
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

            var txtCodigo = new TextBox();
            EstiloUI.EstilizarEntrada(txtCodigo);
            EstiloUI.EstablecerPlaceholder(txtCodigo, "Ej. A001");
            txtCodigo.Location = new Point(pad, 38);
            txtCodigo.Size = new Size(w, 26);

            var lblNombre = EstiloUI.CrearEtiqueta("Nombre:");
            lblNombre.Location = new Point(pad, 72);
            lblNombre.AutoSize = true;

            var txtNombre = new TextBox();
            EstiloUI.EstilizarEntrada(txtNombre);
            EstiloUI.EstablecerPlaceholder(txtNombre, "Nombre del producto");
            txtNombre.Location = new Point(pad, 92);
            txtNombre.Size = new Size(w, 26);

            var lblPrecio = EstiloUI.CrearEtiqueta("Precio:");
            lblPrecio.Location = new Point(pad, 126);
            lblPrecio.AutoSize = true;

            var txtPrecio = new TextBox();
            EstiloUI.EstilizarEntrada(txtPrecio);
            EstiloUI.EstablecerPlaceholder(txtPrecio, "0.00");
            txtPrecio.Location = new Point(pad, 146);
            txtPrecio.Size = new Size(w, 26);

            var lblStock = EstiloUI.CrearEtiqueta("Stock:");
            lblStock.Location = new Point(pad, 180);
            lblStock.AutoSize = true;

            var txtStock = new TextBox();
            EstiloUI.EstilizarEntrada(txtStock);
            EstiloUI.EstablecerPlaceholder(txtStock, "0");
            txtStock.Location = new Point(pad, 200);
            txtStock.Size = new Size(w, 26);

            var btnGuardar = new Button
            {
                Text = "Guardar",
                Location = new Point(pad, 246),
                Size = new Size(150, 36),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(0x14, 0x28, 0x4B),
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat
            };
            btnGuardar.FlatAppearance.BorderSize = 0;

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new Point(pad + 162, 246),
                Size = new Size(150, 36),
                Cursor = Cursors.Hand,
                ForeColor = EstiloUI.FondoOscuro,
                FlatStyle = FlatStyle.Flat
            };
            btnCancelar.FlatAppearance.BorderSize = 0;

            btnCancelar.Click += (_, _) => frm.Close();

            btnGuardar.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtCodigo.Text))
                {
                    MessageBox.Show("Código y nombre son obligatorios.", "Datos incompletos",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!decimal.TryParse(txtPrecio.Text.Trim(), System.Globalization.NumberStyles.Any, null, out decimal precio) || precio <= 0)
                {
                    MessageBox.Show("El precio debe ser mayor a 0.", "Precio inválido",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                int stock = string.IsNullOrWhiteSpace(txtStock.Text) ? 0 : int.Parse(txtStock.Text.Trim());

                try
                {
                    using var conexion = ConexionDB.ObtenerConexion();
                    using var cmd = conexion.CreateCommand();
                    cmd.CommandText = @"
                        INSERT INTO Productos (Codigo, Nombre, Precio, Stock, Activo)
                        VALUES ($codigo, $nombre, $precio, $stock, $activo);";
                    cmd.Parameters.AddWithValue("$codigo", txtCodigo.Text.Trim());
                    cmd.Parameters.AddWithValue("$nombre", txtNombre.Text.Trim());
                    cmd.Parameters.AddWithValue("$precio", precio);
                    cmd.Parameters.AddWithValue("$stock", stock);
                    cmd.Parameters.AddWithValue("$activo", 1);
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

                frm.Close();
                CargarProductosDisponibles();
                MessageBox.Show("Producto agregado correctamente.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            decimal subtotal = 0;
            foreach (var l in _carrito) subtotal += l.Subtotal;
            decimal agregado = 0;
            if (!string.IsNullOrWhiteSpace(txtAgregado.Text))
                decimal.TryParse(txtAgregado.Text.Replace("$", "").Trim(), NumberStyles.Any, null, out agregado);
            decimal totalFinal = subtotal + agregado;
            lblTotalMonto.Text = totalFinal.ToString("C2", new CultureInfo("es-MX"));
            CalcularVuelto();
        }

        private async void BtnCobrar_Click(object sender, EventArgs e)
        {
            if (_carrito.Count == 0) return;
            decimal subtotal = 0;
            foreach (var l in _carrito) subtotal += l.Subtotal;
            decimal agregado = 0;
            if (!string.IsNullOrWhiteSpace(txtAgregado.Text))
                decimal.TryParse(txtAgregado.Text.Replace("$", "").Trim(), NumberStyles.Any, null, out agregado);
            decimal total = subtotal + agregado;
            if (!decimal.TryParse(txtPagaCon.Text.Trim(), NumberStyles.Any, null, out decimal pagacon) || pagacon < total) return;

            decimal vuelto = pagacon - total;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    using var cmdVenta = conexion.CreateCommand();
                    cmdVenta.Transaction = transaccion;
                    cmdVenta.CommandText = @"
                        INSERT INTO Ventas (Fecha, Total, MontoRecibido, Vuelto)
                        VALUES ($fecha, $total, $monto, $vuelto);
                        SELECT last_insert_rowid();";
                    cmdVenta.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmdVenta.Parameters.AddWithValue("$total", total);
                    cmdVenta.Parameters.AddWithValue("$monto", pagacon);
                    cmdVenta.Parameters.AddWithValue("$vuelto", vuelto);
                    long ventaId = (long)cmdVenta.ExecuteScalar()!;

                    foreach (var linea in _carrito)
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
                        cmdStock.CommandText = "UPDATE Productos SET Stock = Stock - $cantidad WHERE Id = $id;";
                        cmdStock.Parameters.AddWithValue("$cantidad", linea.Cantidad);
                        cmdStock.Parameters.AddWithValue("$id", linea.ProductoId);
                        cmdStock.ExecuteNonQuery();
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
