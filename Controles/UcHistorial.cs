using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace CajaRegistradora.Controles
{
    /// <summary>Historial de ventas: filtro por rango de fechas (Desde - Hasta), resumen total, detalle y eliminación de ventas.</summary>
    public class UcHistorial : UserControl
    {
        private Panel panelContenedor = null!;
        private Panel panelEncabezado = null!;
        private Label lblTitulo = null!;
        private Label lblDesde = null!;
        private DateTimePicker dtpDesde = null!;
        private Label lblHasta = null!;
        private DateTimePicker dtpHasta = null!;
        private Button btnTopProductos = null!;
        private Button btnExportarExcel = null!;
        private Button btnLimpiarHistorial = null!;
        private DataGridView dgvVentas = null!;

        private Panel panelKpis = null!;
        private readonly Panel[] _tarjetasKpi = new Panel[4];
        private Label lblKpiHoyValor = null!;
        private Label lblKpiHoySub = null!;
        private Label lblKpiRangoValor = null!;
        private Label lblKpiRangoSub = null!;
        private Label lblKpiTicketValor = null!;
        private Label lblKpiTicketSub = null!;
        private Label lblKpiEfectivoValor = null!;
        private Label lblKpiEfectivoSub = null!;

        private Panel panelPie = null!;
        private Panel linePie = null!;
        private Label lblResumenRapido = null!;
        private Button btnVerDetalle = null!;
        private Button btnEliminarVenta = null!;

        private bool _cargandoFechas;

        public UcHistorial()
        {
            ConstruirInterfaz();

            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvVentas, true, null);

            btnTopProductos.Click += BtnTopProductos_Click;
            btnExportarExcel.Click += BtnExportarExcel_Click;
            btnLimpiarHistorial.Click += BtnLimpiarHistorial_Click;
            btnVerDetalle.Click += BtnVerDetalle_Click;
            btnEliminarVenta.Click += BtnEliminarVenta_Click;
            dgvVentas.CellDoubleClick += (_, _) => BtnVerDetalle_Click(null, EventArgs.Empty);

            dtpDesde.ValueChanged += DtpFecha_ValueChanged;
            dtpHasta.ValueChanged += DtpFecha_ValueChanged;

            this.Load += (_, _) =>
            {
                AjustarDiseno();
                CargarVentas();
            };
            this.Resize += (_, _) => AjustarDiseno();
        }

        private void ConstruirInterfaz()
        {
            BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9);
            Padding = new Padding(20);
            Size = new Size(980, 600);

            // Panel contenedor blanco con borde suave
            panelContenedor = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(15)
            };
            Controls.Add(panelContenedor);

            // ══════════════════════════════════════════════════════════════
            // Encabezado: Título + Filtro Desde / Hasta + Refrescar
            // ══════════════════════════════════════════════════════════════
            panelEncabezado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = EstiloUI.Blanco,
                Padding = new Padding(0)
            };
            panelContenedor.Controls.Add(panelEncabezado);

            lblTitulo = new Label
            {
                Text = "Historial de Ventas",
                Font = EstiloUI.TituloSeccion(),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = true,
                Location = new Point(0, 14)
            };
            panelEncabezado.Controls.Add(lblTitulo);

            _cargandoFechas = true;
            DateTime hoy = DateTime.Today;
            DateTime inicioMes = new DateTime(hoy.Year, hoy.Month, 1);

            lblDesde = new Label
            {
                Text = "Desde:",
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x33, 0x41, 0x55),
                AutoSize = true
            };
            panelEncabezado.Controls.Add(lblDesde);

            dtpDesde = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                Size = new Size(125, 28),
                Value = inicioMes
            };
            panelEncabezado.Controls.Add(dtpDesde);

            lblHasta = new Label
            {
                Text = "Hasta:",
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x33, 0x41, 0x55),
                AutoSize = true
            };
            panelEncabezado.Controls.Add(lblHasta);

            dtpHasta = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular),
                Size = new Size(125, 28),
                Value = hoy
            };
            panelEncabezado.Controls.Add(dtpHasta);
            _cargandoFechas = false;

            btnTopProductos = new Button
            {
                Text = "Top 3 Productos",
                Size = new Size(142, 34),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x1E, 0x40, 0xAF),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.2f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnTopProductos.FlatAppearance.BorderSize = 0;
            btnTopProductos.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x1D, 0x4E, 0xD8);
            panelEncabezado.Controls.Add(btnTopProductos);

            btnExportarExcel = new Button
            {
                Text = "Exportar a Excel",
                Size = new Size(148, 34),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.2f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnExportarExcel.FlatAppearance.BorderSize = 0;
            btnExportarExcel.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x15, 0x80, 0x3D);
            panelEncabezado.Controls.Add(btnExportarExcel);

            btnLimpiarHistorial = new Button { Text = "Limpiar Historial", Size = new Size(146, 34) };
            EstiloUI.EstilizarBotonContorno(
                btnLimpiarHistorial,
                colorTexto: Color.FromArgb(0xC6, 0x28, 0x28),
                colorBorde: Color.FromArgb(0xFC, 0xA5, 0xA5),
                colorHover: Color.FromArgb(0xFE, 0xF2, 0xF2));
            btnLimpiarHistorial.Height = 34;
            panelEncabezado.Controls.Add(btnLimpiarHistorial);

            // ══════════════════════════════════════════════════════════════
            // Tarjetas KPI (Vendido Hoy | Ventas del Rango | Ticket Promedio | Efectivo en Caja)
            // ══════════════════════════════════════════════════════════════
            panelKpis = new Panel
            {
                Dock = DockStyle.Top,
                Height = 104,
                BackColor = EstiloUI.Blanco,
                Padding = new Padding(0, 6, 0, 14)
            };
            panelContenedor.Controls.Add(panelKpis);

            _tarjetasKpi[0] = CrearTarjetaKpi("VENDIDO HOY", Color.FromArgb(0x16, 0xA3, 0x4A), out lblKpiHoyValor, out lblKpiHoySub);
            _tarjetasKpi[1] = CrearTarjetaKpi("VENTAS DEL RANGO", Color.FromArgb(0x1E, 0x29, 0x3B), out lblKpiRangoValor, out lblKpiRangoSub);
            _tarjetasKpi[2] = CrearTarjetaKpi("PROMEDIO DE VENTA", Color.FromArgb(0x25, 0x63, 0xEB), out lblKpiTicketValor, out lblKpiTicketSub);
            _tarjetasKpi[3] = CrearTarjetaKpi("EFECTIVO DEL RANGO", Color.FromArgb(0x0F, 0x76, 0x6E), out lblKpiEfectivoValor, out lblKpiEfectivoSub);
            foreach (var tarjeta in _tarjetasKpi)
                panelKpis.Controls.Add(tarjeta);

            // ══════════════════════════════════════════════════════════════
            // Tabla de Ventas
            // ══════════════════════════════════════════════════════════════
            dgvVentas = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                ColumnHeadersVisible = true
            };
            EstiloUI.EstilizarTablaModerna(dgvVentas);
            panelContenedor.Controls.Add(dgvVentas);

            var colId = new DataGridViewTextBoxColumn
            {
                Name = "Id",
                HeaderText = "Id",
                DataPropertyName = "Id",
                Visible = false,
                ReadOnly = true
            };
            var colFecha = new DataGridViewTextBoxColumn
            {
                Name = "Fecha",
                HeaderText = "Fecha y Hora",
                DataPropertyName = "Fecha",
                FillWeight = 28,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            colFecha.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            var colTotal = new DataGridViewTextBoxColumn
            {
                Name = "Total",
                HeaderText = "Total Venta",
                DataPropertyName = "Total",
                FillWeight = 24,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight, Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold) },
                ReadOnly = true
            };
            colTotal.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            var colPagaCon = new DataGridViewTextBoxColumn
            {
                Name = "PagaCon",
                HeaderText = "Monto Recibido",
                DataPropertyName = "Paga con",
                FillWeight = 24,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            colPagaCon.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            var colVuelto = new DataGridViewTextBoxColumn
            {
                Name = "Vuelto",
                HeaderText = "Cambio / Vuelto",
                DataPropertyName = "Vuelto",
                FillWeight = 24,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            colVuelto.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvVentas.Columns.AddRange(colId, colFecha, colTotal, colPagaCon, colVuelto);

            // ══════════════════════════════════════════════════════════════
            // Pie de acciones: Resumen a la izquierda | Ver Detalle | Eliminar Venta a la derecha
            // ══════════════════════════════════════════════════════════════
            panelPie = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = EstiloUI.Blanco
            };
            panelContenedor.Controls.Add(panelPie);

            linePie = new Panel
            {
                BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0)
            };
            panelPie.Controls.Add(linePie);

            lblResumenRapido = new Label
            {
                Text = "0 venta(s) encontrada(s)  •  Doble clic en una fila para ver detalle",
                Font = new Font(EstiloUI.FuenteBase, 8.8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelPie.Controls.Add(lblResumenRapido);

            btnVerDetalle = new Button { Text = "Ver Detalle" };
            EstiloUI.EstilizarBotonContorno(btnVerDetalle);
            panelPie.Controls.Add(btnVerDetalle);

            btnEliminarVenta = new Button { Text = "Eliminar Venta" };
            EstiloUI.EstilizarBotonContorno(
                btnEliminarVenta,
                colorTexto: Color.FromArgb(0xC6, 0x28, 0x28),
                colorBorde: Color.FromArgb(0xFC, 0xA5, 0xA5),
                colorHover: Color.FromArgb(0xFE, 0xF2, 0xF2));
            panelPie.Controls.Add(btnEliminarVenta);

            panelKpis.BringToFront();
            dgvVentas.BringToFront();
        }

        private void AjustarDiseno()
        {
            if (panelEncabezado == null || panelPie == null) return;

            // Encabezado: Título a la izquierda, filtros Desde/Hasta alineados al centro-izquierda, Refrescar a la derecha
            int wEnc = panelEncabezado.ClientSize.Width;
            lblTitulo.Location = new Point(0, 14);

            btnLimpiarHistorial.Location = new Point(wEnc - btnLimpiarHistorial.Width, 12);
            btnExportarExcel.Location = new Point(btnLimpiarHistorial.Left - btnExportarExcel.Width - 10, 12);
            btnTopProductos.Location = new Point(btnExportarExcel.Left - btnTopProductos.Width - 10, 12);

            int xFiltro = lblTitulo.Right + 24;
            lblDesde.Location = new Point(xFiltro, 20);
            dtpDesde.Location = new Point(lblDesde.Right + 6, 15);

            lblHasta.Location = new Point(dtpDesde.Right + 14, 20);
            dtpHasta.Location = new Point(lblHasta.Right + 6, 15);

            // Si el ancho es reducido, ajustar para no encimar con los botones de acción
            int limiteDerecho = btnTopProductos.Left - 14;
            if (dtpHasta.Right > limiteDerecho)
            {
                int exceso = dtpHasta.Right - limiteDerecho;
                dtpDesde.Width = Math.Max(100, dtpDesde.Width - exceso / 2);
                dtpHasta.Width = Math.Max(100, dtpHasta.Width - (exceso - exceso / 2));
                lblHasta.Location = new Point(dtpDesde.Right + 10, 20);
                dtpHasta.Location = new Point(lblHasta.Right + 6, 15);
            }
            else
            {
                dtpDesde.Width = 125;
                dtpHasta.Width = 125;
                lblHasta.Location = new Point(dtpDesde.Right + 16, 20);
                dtpHasta.Location = new Point(lblHasta.Right + 6, 15);
            }

            // Tarjetas KPI: 4 tarjetas distribuidas proporcionalmente
            if (panelKpis != null)
            {
                int wKpi = panelKpis.ClientSize.Width;
                int kpiGap = 12;
                int kpiAlto = 84;
                int kpiAncho = (wKpi - (kpiGap * 3)) / 4;
                int xKpi = 0;
                for (int i = 0; i < _tarjetasKpi.Length; i++)
                {
                    int anchoActual = (i == _tarjetasKpi.Length - 1) ? (wKpi - xKpi) : kpiAncho;
                    _tarjetasKpi[i].Location = new Point(xKpi, 4);
                    _tarjetasKpi[i].Size = new Size(Math.Max(140, anchoActual), kpiAlto);
                    xKpi += anchoActual + kpiGap;
                }
            }

            // Pie: línea divisoria + texto guía a la izquierda + botones compactos a la derecha
            int wPie = panelPie.ClientSize.Width;
            linePie.Location = new Point(0, 4);
            linePie.Size = new Size(wPie, 1);

            int btnTop = 16;
            int btnAlto = 36;
            int gap = 10;
            int wEliminar = 138;
            int wDetalle = 126;

            btnEliminarVenta.Size = new Size(wEliminar, btnAlto);
            btnEliminarVenta.Location = new Point(wPie - wEliminar, btnTop);

            btnVerDetalle.Size = new Size(wDetalle, btnAlto);
            btnVerDetalle.Location = new Point(btnEliminarVenta.Left - gap - wDetalle, btnTop);

            lblResumenRapido.Location = new Point(0, btnTop);
            lblResumenRapido.Size = new Size(Math.Max(120, btnVerDetalle.Left - 16), btnAlto);
        }

        private static Panel CrearTarjetaKpi(string titulo, Color colorAcento, out Label lblValor, out Label lblSubtitulo)
        {
            var card = new Panel
            {
                BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC),
                Padding = new Padding(14, 10, 12, 10)
            };
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(0xE2, 0xE8, 0xF0), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using var brush = new SolidBrush(colorAcento);
                e.Graphics.FillRectangle(brush, 0, 0, 4, card.Height);
            };

            var lblTit = new Label
            {
                Text = titulo,
                Dock = DockStyle.Top,
                Height = 16,
                Font = new Font(EstiloUI.FuenteBase, 7.8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                TextAlign = ContentAlignment.MiddleLeft
            };

            lblValor = new Label
            {
                Text = "$0.00",
                Dock = DockStyle.Fill,
                Font = new Font(EstiloUI.FuenteBase, 15.5f, FontStyle.Bold),
                ForeColor = colorAcento,
                TextAlign = ContentAlignment.MiddleLeft
            };

            lblSubtitulo = new Label
            {
                Text = "0 venta(s)",
                Dock = DockStyle.Bottom,
                Height = 16,
                Font = new Font(EstiloUI.FuenteBase, 8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                TextAlign = ContentAlignment.MiddleLeft
            };

            card.Controls.Add(lblValor);
            card.Controls.Add(lblTit);
            card.Controls.Add(lblSubtitulo);
            return card;
        }

        private void DtpFecha_ValueChanged(object? sender, EventArgs e)
        {
            if (_cargandoFechas) return;

            if (dtpDesde.Value.Date > dtpHasta.Value.Date)
            {
                _cargandoFechas = true;
                if (ReferenceEquals(sender, dtpDesde))
                    dtpHasta.Value = dtpDesde.Value.Date;
                else
                    dtpDesde.Value = dtpHasta.Value.Date;
                _cargandoFechas = false;
            }

            CargarVentas();
        }

        public void Actualizar() => CargarVentas();

        private void CargarVentas()
        {
            try
            {
                string desde = dtpDesde.Value.Date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
                string hasta = dtpHasta.Value.Date.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);

                using var conexion = ConexionDB.ObtenerConexion();
                using var comando = conexion.CreateCommand();
                comando.CommandText = @"
                    SELECT Id,
                           strftime('%d/%m/%Y %H:%M', Fecha) AS Fecha,
                           Total          AS Total,
                           MontoRecibido  AS 'Paga con',
                           Vuelto         AS Vuelto
                    FROM Ventas
                    WHERE Fecha >= $desde AND Fecha <= $hasta
                    ORDER BY Fecha DESC;";
                comando.Parameters.AddWithValue("$desde", desde);
                comando.Parameters.AddWithValue("$hasta", hasta);

                var tabla = new DataTable();
                using (var lector = comando.ExecuteReader())
                    tabla.Load(lector);

                dgvVentas.DataSource = tabla;

                int cantidad = tabla.Rows.Count;
                decimal totalRango = 0m;
                decimal recibidoRango = 0m;
                decimal vueltoRango = 0m;
                foreach (DataRow fila in tabla.Rows)
                {
                    totalRango += Convert.ToDecimal(fila["Total"]);
                    recibidoRango += Convert.ToDecimal(fila["Paga con"]);
                    vueltoRango += Convert.ToDecimal(fila["Vuelto"]);
                }
                decimal ticketPromedio = cantidad > 0 ? totalRango / cantidad : 0m;
                decimal efectivoNeto = Math.Max(0m, recibidoRango - vueltoRango);

                // Gastos operativos en el mismo rango de fechas
                decimal gastosRango = 0m;
                using (var cmdGastos = conexion.CreateCommand())
                {
                    cmdGastos.CommandText = "SELECT IFNULL(SUM(Monto), 0) FROM Gastos WHERE Fecha >= $desde AND Fecha <= $hasta;";
                    cmdGastos.Parameters.AddWithValue("$desde", desde);
                    cmdGastos.Parameters.AddWithValue("$hasta", hasta);
                    object? resGastos = cmdGastos.ExecuteScalar();
                    if (resGastos != null && resGastos != DBNull.Value)
                        gastosRango = Convert.ToDecimal(resGastos);
                }
                decimal efectivoEnCaja = efectivoNeto - gastosRango;

                // Vendido hoy (independiente del rango filtrado)
                decimal vendidoHoy = 0m;
                int ventasHoy = 0;
                using (var cmdHoy = conexion.CreateCommand())
                {
                    string hoyInicio = DateTime.Today.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
                    string hoyFin = DateTime.Today.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);
                    cmdHoy.CommandText = "SELECT COUNT(*), IFNULL(SUM(Total), 0) FROM Ventas WHERE Fecha >= $d AND Fecha <= $h;";
                    cmdHoy.Parameters.AddWithValue("$d", hoyInicio);
                    cmdHoy.Parameters.AddWithValue("$h", hoyFin);
                    using var lectorHoy = cmdHoy.ExecuteReader();
                    if (lectorHoy.Read())
                    {
                        ventasHoy = lectorHoy.GetInt32(0);
                        vendidoHoy = lectorHoy.GetDecimal(1);
                    }
                }

                var cultura = new CultureInfo("es-MX");
                lblKpiHoyValor.Text = vendidoHoy.ToString("C2", cultura);
                lblKpiHoySub.Text = $"{ventasHoy:N0} venta(s) hoy";

                lblKpiRangoValor.Text = totalRango.ToString("C2", cultura);
                lblKpiRangoSub.Text = $"{cantidad:N0} venta(s) en el rango";

                lblKpiTicketValor.Text = ticketPromedio.ToString("C2", cultura);
                lblKpiTicketSub.Text = cantidad > 0 ? "Promedio por venta" : "Sin ventas en rango";

                lblKpiEfectivoValor.Text = efectivoEnCaja.ToString("C2", cultura);
                lblKpiEfectivoValor.ForeColor = efectivoEnCaja >= 0m ? Color.FromArgb(0x0F, 0x76, 0x6E) : Color.FromArgb(0xDC, 0x26, 0x26);
                lblKpiEfectivoSub.Text = $"Ventas: {efectivoNeto.ToString("C2", cultura)}  •  Gastos: -{gastosRango.ToString("C2", cultura)}";

                lblResumenRapido.Text = $"{cantidad:N0} venta(s) en el rango  •  Doble clic en una fila para ver detalle";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar el historial: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed record ProductoTop(string Nombre, int Unidades, decimal TotalDinero, int StockActual);

        private sealed class PanelGraficaBarras : Panel
        {
            public PanelGraficaBarras()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }
        }

        private void BtnTopProductos_Click(object? sender, EventArgs e)
        {
            try
            {
                string desde = dtpDesde.Value.Date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
                string hasta = dtpHasta.Value.Date.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);

                var top = new List<ProductoTop>();
                using (var conexion = ConexionDB.ObtenerConexion())
                using (var cmd = conexion.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT p.Nombre,
                               SUM(dv.Cantidad) AS TotalUnidades,
                               SUM(dv.Subtotal) AS TotalDinero,
                               CASE WHEN p.Stock < 0 THEN 0 ELSE p.Stock END AS StockActual
                        FROM Ventas v
                        JOIN DetalleVentas dv ON dv.VentaId = v.Id
                        JOIN Productos p ON p.Id = dv.ProductoId
                        WHERE v.Fecha >= $desde AND v.Fecha <= $hasta
                        GROUP BY p.Id, p.Nombre, p.Stock
                        ORDER BY TotalUnidades DESC, TotalDinero DESC
                        LIMIT 3;";
                    cmd.Parameters.AddWithValue("$desde", desde);
                    cmd.Parameters.AddWithValue("$hasta", hasta);

                    using var lector = cmd.ExecuteReader();
                    while (lector.Read())
                    {
                        top.Add(new ProductoTop(
                            Nombre: lector.IsDBNull(0) ? "Sin nombre" : lector.GetString(0),
                            Unidades: lector.GetInt32(1),
                            TotalDinero: lector.GetDecimal(2),
                            StockActual: lector.GetInt32(3)));
                    }
                }

                if (top.Count == 0)
                {
                    MessageBox.Show("No hay productos vendidos en el rango de fechas seleccionado.", "Top 3 Productos",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                MostrarVentanaTopProductos(top);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al generar la gráfica: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MostrarVentanaTopProductos(List<ProductoTop> top)
        {
            var cultura = new CultureInfo("es-MX");
            string periodo = $"{dtpDesde.Value:dd/MM/yyyy} al {dtpHasta.Value:dd/MM/yyyy}";

            using var frm = new Form
            {
                Text = "Top 3 Productos Más Vendidos",
                ClientSize = new Size(680, 480),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = EstiloUI.Blanco
            };

            var panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = EstiloUI.Blanco,
                Padding = new Padding(24, 14, 24, 8)
            };
            var lblTit = new Label
            {
                Text = "Top 3 Productos Más Vendidos",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font(EstiloUI.FuenteBase, 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x0F, 0x17, 0x2A)
            };
            var lblSub = new Label
            {
                Text = $"Período analizado: {periodo}",
                Dock = DockStyle.Bottom,
                Height = 20,
                Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B)
            };
            panelTop.Controls.Add(lblTit);
            panelTop.Controls.Add(lblSub);

            Color[] coloresBarras =
            {
                Color.FromArgb(0x1E, 0x40, 0xAF),
                Color.FromArgb(0x0E, 0xA5, 0xE9),
                Color.FromArgb(0xF9, 0x73, 0x16)
            };

            var panelGrafica = new PanelGraficaBarras
            {
                Dock = DockStyle.Fill,
                BackColor = EstiloUI.Blanco
            };

            panelGrafica.Paint += (_, pe) =>
            {
                var g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                int padIzq = 48;
                int padDer = 48;
                int padArriba = 66;
                int padAbajo = 104;

                int anchoGraf = panelGrafica.ClientSize.Width - padIzq - padDer;
                int altoGraf = panelGrafica.ClientSize.Height - padArriba - padAbajo;
                if (anchoGraf <= 60 || altoGraf <= 60) return;

                int baseY = padArriba + altoGraf;

                // Líneas horizontales guía
                using (var penGuia = new Pen(Color.FromArgb(0xE2, 0xE8, 0xF0), 1f) { DashStyle = DashStyle.Dash })
                {
                    for (int paso = 1; paso <= 4; paso++)
                    {
                        int yLinea = baseY - (altoGraf * paso / 4);
                        g.DrawLine(penGuia, padIzq, yLinea, padIzq + anchoGraf, yLinea);
                    }
                }

                // Línea base
                using (var penBase = new Pen(Color.FromArgb(0x94, 0xA3, 0xB8), 1.5f))
                    g.DrawLine(penBase, padIzq, baseY, padIzq + anchoGraf, baseY);

                int maxUnidades = 1;
                foreach (var item in top)
                    if (item.Unidades > maxUnidades) maxUnidades = item.Unidades;

                int cantidad = top.Count;
                int anchoSlot = anchoGraf / cantidad;
                int anchoBarra = Math.Min(110, Math.Max(64, (int)(anchoSlot * 0.52)));

                using var fontCantidad = new Font(EstiloUI.FuenteBase, 13f, FontStyle.Bold);
                using var fontDinero = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Bold);
                using var fontNombre = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Bold);
                using var fontRank = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Bold);
                using var fontStock = new Font(EstiloUI.FuenteBase, 8f, FontStyle.Bold);
                using var brushOscuro = new SolidBrush(Color.FromArgb(0x0F, 0x17, 0x2A));
                using var brushGris = new SolidBrush(Color.FromArgb(0x47, 0x55, 0x69));
                using var brushAlerta = new SolidBrush(Color.FromArgb(0xC2, 0x41, 0x0C));
                using var brushAgotado = new SolidBrush(Color.FromArgb(0xB9, 0x1C, 0x1C));
                using var sfCentro = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };

                for (int i = 0; i < cantidad; i++)
                {
                    var item = top[i];
                    Color color = coloresBarras[i % coloresBarras.Length];
                    int centroX = padIzq + (i * anchoSlot) + (anchoSlot / 2);
                    int xBarra = centroX - (anchoBarra / 2);
                    int altoBarra = Math.Max(22, (int)Math.Round((double)item.Unidades / maxUnidades * (altoGraf - 10)));
                    int yBarra = baseY - altoBarra;

                    // Barra con esquinas superiores redondeadas
                    var rectBarra = new Rectangle(xBarra, yBarra, anchoBarra, altoBarra);
                    using (var ruta = CrearRutaBarraSuperiorRedondeada(rectBarra, 8))
                    using (var brushBarra = new SolidBrush(color))
                        g.FillPath(brushBarra, ruta);

                    // Cantidad arriba de la barra
                    string txtUds = $"{item.Unidades:N0} uds";
                    var rectUds = new RectangleF(centroX - anchoSlot / 2f, yBarra - 50, anchoSlot, 26);
                    g.DrawString(txtUds, fontCantidad, brushOscuro, rectUds, sfCentro);

                    // Dinero generado debajo de la cantidad
                    string txtDinero = item.TotalDinero.ToString("C2", cultura);
                    var rectDinero = new RectangleF(centroX - anchoSlot / 2f, yBarra - 23, anchoSlot, 20);
                    g.DrawString(txtDinero, fontDinero, brushGris, rectDinero, sfCentro);

                    // Posición (#1, #2, #3)
                    var rectRank = new RectangleF(centroX - anchoSlot / 2f, baseY + 8, anchoSlot, 18);
                    using (var brushColor = new SolidBrush(color))
                        g.DrawString($"#{i + 1}", fontRank, brushColor, rectRank, sfCentro);

                    // Nombre del producto (hasta 2 líneas)
                    var rectNombre = new RectangleF(centroX - (anchoSlot - 16) / 2f, baseY + 28, anchoSlot - 16, 38);
                    g.DrawString(item.Nombre, fontNombre, brushOscuro, rectNombre, sfCentro);

                    // Alerta si el stock actual es bajo o agotado
                    if (item.StockActual <= 0)
                    {
                        var rectStock = new RectangleF(centroX - anchoSlot / 2f, baseY + 68, anchoSlot, 18);
                        g.DrawString("Agotado", fontStock, brushAgotado, rectStock, sfCentro);
                    }
                    else if (item.StockActual <= 5)
                    {
                        var rectStock = new RectangleF(centroX - anchoSlot / 2f, baseY + 68, anchoSlot, 18);
                        g.DrawString($"Stock bajo: {item.StockActual}", fontStock, brushAlerta, rectStock, sfCentro);
                    }
                }
            };

            var panelPieModal = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC),
                Padding = new Padding(24, 10, 24, 10)
            };
            panelPieModal.Paint += (_, pe) =>
            {
                using var pen = new Pen(Color.FromArgb(0xE2, 0xE8, 0xF0), 1f);
                pe.Graphics.DrawLine(pen, 0, 0, panelPieModal.Width, 0);
            };

            int totalUdsTop = 0;
            int conStockBajo = 0;
            foreach (var item in top)
            {
                totalUdsTop += item.Unidades;
                if (item.StockActual <= 5) conStockBajo++;
            }

            var lblResumenModal = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Regular),
                ForeColor = conStockBajo > 0 ? Color.FromArgb(0xC2, 0x41, 0x0C) : Color.FromArgb(0x47, 0x55, 0x69),
                Text = conStockBajo > 0
                    ? $"Atención: {conStockBajo} {(conStockBajo == 1 ? "producto" : "productos")} del Top 3 con stock bajo o agotado."
                    : $"Total entre los {top.Count} más vendidos: {totalUdsTop:N0} {(totalUdsTop == 1 ? "unidad" : "unidades")}."
            };

            var btnCerrar = new Button
            {
                Text = "Cerrar",
                DialogResult = DialogResult.OK,
                Dock = DockStyle.Right,
                Width = 104,
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnCerrar.FlatAppearance.BorderSize = 0;

            panelPieModal.Controls.Add(lblResumenModal);
            panelPieModal.Controls.Add(btnCerrar);

            frm.Controls.Add(panelGrafica);
            frm.Controls.Add(panelTop);
            frm.Controls.Add(panelPieModal);
            frm.AcceptButton = btnCerrar;
            frm.CancelButton = btnCerrar;
            frm.ShowDialog(this);
        }

        private static GraphicsPath CrearRutaBarraSuperiorRedondeada(Rectangle rect, int radio)
        {
            int r = Math.Min(radio, Math.Min(rect.Width / 2, rect.Height / 2));
            int d = r * 2;
            var ruta = new GraphicsPath();
            if (r <= 0)
            {
                ruta.AddRectangle(rect);
                return ruta;
            }
            ruta.AddArc(rect.X, rect.Y, d, d, 180, 90);
            ruta.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            ruta.AddLine(rect.Right, rect.Y + r, rect.Right, rect.Bottom);
            ruta.AddLine(rect.Right, rect.Bottom, rect.X, rect.Bottom);
            ruta.AddLine(rect.X, rect.Bottom, rect.X, rect.Y + r);
            ruta.CloseFigure();
            return ruta;
        }

        private void BtnExportarExcel_Click(object? sender, EventArgs e)
        {
            if (dgvVentas.DataSource is not DataTable tablaVentas || tablaVentas.Rows.Count == 0)
            {
                MessageBox.Show("No hay ventas en el rango de fechas seleccionado para exportar.", "Exportar a Excel",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialogo = new SaveFileDialog
            {
                Title = "Exportar ventas a Excel",
                Filter = "Libro de Excel (*.xlsx)|*.xlsx",
                FileName = $"Ventas_{dtpDesde.Value:yyyyMMdd}_al_{dtpHasta.Value:yyyyMMdd}.xlsx",
                DefaultExt = "xlsx"
            };

            if (dialogo.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                string desde = dtpDesde.Value.Date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
                string hasta = dtpHasta.Value.Date.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);

                decimal totalVendido = 0m;
                int cantidadVentas = tablaVentas.Rows.Count;
                foreach (DataRow fila in tablaVentas.Rows)
                    totalVendido += Convert.ToDecimal(fila["Total"]);

                var filasExport = new List<ExportadorExcel.FilaVentaExport>();

                using var conexion = ConexionDB.ObtenerConexion();
                using var comando = conexion.CreateCommand();
                comando.CommandText = @"
                    SELECT v.Id,
                           strftime('%d/%m/%Y %H:%M', v.Fecha) AS Fecha,
                           p.Codigo,
                           p.Nombre,
                           dv.Cantidad,
                           dv.PrecioUnitario,
                           dv.Subtotal
                    FROM Ventas v
                    JOIN DetalleVentas dv ON dv.VentaId = v.Id
                    JOIN Productos p ON p.Id = dv.ProductoId
                    WHERE v.Fecha >= $desde AND v.Fecha <= $hasta
                    ORDER BY v.Fecha DESC, v.Id DESC, p.Nombre;";
                comando.Parameters.AddWithValue("$desde", desde);
                comando.Parameters.AddWithValue("$hasta", hasta);

                using (var lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        filasExport.Add(new ExportadorExcel.FilaVentaExport(
                            VentaId: lector.GetInt64(0),
                            Fecha: lector.IsDBNull(1) ? "" : lector.GetString(1),
                            Codigo: lector.IsDBNull(2) ? "" : lector.GetString(2),
                            Producto: lector.IsDBNull(3) ? "" : lector.GetString(3),
                            Cantidad: lector.GetInt32(4),
                            PrecioUnitario: lector.GetDecimal(5),
                            Subtotal: lector.GetDecimal(6)));
                    }
                }

                using (var cmdAgrExport = conexion.CreateCommand())
                {
                    cmdAgrExport.CommandText = @"
                        SELECT Id, strftime('%d/%m/%Y %H:%M', Fecha) AS Fecha, Agregado
                        FROM Ventas
                        WHERE Fecha >= $desde AND Fecha <= $hasta AND IFNULL(Agregado, 0) > 0
                        ORDER BY Fecha DESC, Id DESC;";
                    cmdAgrExport.Parameters.AddWithValue("$desde", desde);
                    cmdAgrExport.Parameters.AddWithValue("$hasta", hasta);
                    using var lectorAgr = cmdAgrExport.ExecuteReader();
                    while (lectorAgr.Read())
                    {
                        decimal montoAgr = lectorAgr.GetDecimal(2);
                        filasExport.Add(new ExportadorExcel.FilaVentaExport(
                            VentaId: lectorAgr.GetInt64(0),
                            Fecha: lectorAgr.IsDBNull(1) ? "" : lectorAgr.GetString(1),
                            Codigo: "—",
                            Producto: "Envase / Agregado",
                            Cantidad: 1,
                            PrecioUnitario: montoAgr,
                            Subtotal: montoAgr));
                    }
                }

                string periodo = $"{dtpDesde.Value:dd/MM/yyyy} al {dtpHasta.Value:dd/MM/yyyy}";
                ExportadorExcel.ExportarVentas(dialogo.FileName, periodo, cantidadVentas, totalVendido, filasExport);

                MessageBox.Show(
                    $"Se exportaron {cantidadVentas:N0} venta(s) ({filasExport.Count:N0} producto(s) vendido(s)).\n\nArchivo guardado en:\n{dialogo.FileName}",
                    "Exportación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al exportar las ventas a Excel: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }



        private void BtnLimpiarHistorial_Click(object? sender, EventArgs e)
        {
            using var frmPass = new Form
            {
                Text = "Confirmar limpieza de historial",
                ClientSize = new Size(400, 236),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = EstiloUI.Blanco
            };

            var lblTituloModal = new Label
            {
                Text = "Eliminar todo el historial de ventas",
                Location = new Point(24, 18),
                Size = new Size(352, 24),
                Font = new Font(EstiloUI.FuenteBase, 11.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0xC6, 0x28, 0x28)
            };
            frmPass.Controls.Add(lblTituloModal);

            var lblAviso = new Label
            {
                Text = "Esta acción borrará todas las ventas registradas y dejará el total en $0.00 (no modifica el stock). Ingresa la contraseña para confirmar:",
                Location = new Point(24, 46),
                Size = new Size(352, 46),
                Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x47, 0x55, 0x69)
            };
            frmPass.Controls.Add(lblAviso);

            var txtPass = new TextBox
            {
                Location = new Point(24, 102),
                Size = new Size(352, 28),
                UseSystemPasswordChar = true
            };
            EstiloUI.EstilizarEntrada(txtPass);
            EstiloUI.EstablecerPlaceholder(txtPass, "Ingresa tu contraseña...");
            frmPass.Controls.Add(txtPass);

            var lblErrorPass = new Label
            {
                Text = "",
                Location = new Point(24, 136),
                Size = new Size(352, 20),
                Font = new Font(EstiloUI.FuenteBase, 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0xC6, 0x28, 0x28),
                Visible = false
            };
            frmPass.Controls.Add(lblErrorPass);

            txtPass.TextChanged += (_, _) => lblErrorPass.Visible = false;

            var btnConfirmar = new Button
            {
                Text = "Confirmar y Borrar",
                Location = new Point(24, 174),
                Size = new Size(170, 38),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0xC6, 0x28, 0x28),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnConfirmar.FlatAppearance.BorderSize = 0;

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Location = new Point(206, 174),
                Size = new Size(170, 38),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9),
                ForeColor = EstiloUI.FondoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnCancelar.FlatAppearance.BorderSize = 1;
            btnCancelar.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);

            bool autorizado = false;
            btnConfirmar.Click += (_, _) =>
            {
                string usuarioActivo = string.IsNullOrEmpty(SesionGlobal.NombreUsuario) ? "admin" : SesionGlobal.NombreUsuario;
                if (!RepositorioUsuarios.ValidarCredenciales(usuarioActivo, txtPass.Text, out _))
                {
                    lblErrorPass.Text = "Contraseña incorrecta. Operación cancelada.";
                    lblErrorPass.Visible = true;
                    txtPass.Clear();
                    txtPass.Focus();
                    return;
                }
                autorizado = true;
                frmPass.DialogResult = DialogResult.OK;
                frmPass.Close();
            };

            frmPass.Controls.Add(btnConfirmar);
            frmPass.Controls.Add(btnCancelar);
            frmPass.AcceptButton = btnConfirmar;
            frmPass.CancelButton = btnCancelar;
            frmPass.Shown += (_, _) => txtPass.Focus();

            if (frmPass.ShowDialog(this) != DialogResult.OK || !autorizado) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    using (var cmdFiados = conexion.CreateCommand())
                    {
                        cmdFiados.Transaction = transaccion;
                        cmdFiados.CommandText = "UPDATE Fiados SET VentaId = NULL WHERE VentaId IS NOT NULL;";
                        cmdFiados.ExecuteNonQuery();
                    }

                    using (var cmdDetalle = conexion.CreateCommand())
                    {
                        cmdDetalle.Transaction = transaccion;
                        cmdDetalle.CommandText = "DELETE FROM DetalleVentas;";
                        cmdDetalle.ExecuteNonQuery();
                    }

                    using (var cmdVentas = conexion.CreateCommand())
                    {
                        cmdVentas.Transaction = transaccion;
                        cmdVentas.CommandText = "DELETE FROM Ventas;";
                        cmdVentas.ExecuteNonQuery();
                    }

                    transaccion.Commit();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }

                CargarVentas();
                MessageBox.Show("El historial de ventas ha sido eliminado correctamente.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al limpiar el historial: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataGridViewRow? ObtenerFilaSeleccionada()
        {
            if (dgvVentas.SelectedRows.Count > 0)
                return dgvVentas.SelectedRows[0];
            return dgvVentas.CurrentRow;
        }

        private void BtnEliminarVenta_Click(object? sender, EventArgs e)
        {
            var fila = ObtenerFilaSeleccionada();
            if (fila == null || fila.Cells["Id"].Value == null)
            {
                MessageBox.Show("Debes seleccionar una fila de la tabla para eliminar una venta.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            long ventaId = Convert.ToInt64(fila.Cells["Id"].Value);
            string fecha = fila.Cells["Fecha"].Value?.ToString() ?? "";
            decimal total = Convert.ToDecimal(fila.Cells["Total"].Value);
            string totalTexto = total.ToString("C2", new CultureInfo("es-MX"));

            var confirmar = MessageBox.Show(
                $"¿Estás seguro que deseas eliminar la venta del {fecha} por {totalTexto}?\n\nSe devolverá el stock de los productos vendidos.",
                "Confirmar eliminación de venta",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirmar != DialogResult.Yes) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    // Restaurar el stock de los productos de esta venta
                    using (var cmdLeer = conexion.CreateCommand())
                    {
                        cmdLeer.Transaction = transaccion;
                        cmdLeer.CommandText = "SELECT ProductoId, Cantidad FROM DetalleVentas WHERE VentaId = $ventaId;";
                        cmdLeer.Parameters.AddWithValue("$ventaId", ventaId);

                        var items = new System.Collections.Generic.List<(int ProductoId, int Cantidad)>();
                        using (var lector = cmdLeer.ExecuteReader())
                        {
                            while (lector.Read())
                                items.Add((lector.GetInt32(0), lector.GetInt32(1)));
                        }

                        foreach (var item in items)
                        {
                            using var cmdStock = conexion.CreateCommand();
                            cmdStock.Transaction = transaccion;
                            cmdStock.CommandText = "UPDATE Productos SET Stock = Stock + $cantidad WHERE Id = $id;";
                            cmdStock.Parameters.AddWithValue("$cantidad", item.Cantidad);
                            cmdStock.Parameters.AddWithValue("$id", item.ProductoId);
                            cmdStock.ExecuteNonQuery();
                        }
                    }

                    using (var cmdFiados = conexion.CreateCommand())
                    {
                        cmdFiados.Transaction = transaccion;
                        cmdFiados.CommandText = "UPDATE Fiados SET VentaId = NULL WHERE VentaId = $ventaId;";
                        cmdFiados.Parameters.AddWithValue("$ventaId", ventaId);
                        cmdFiados.ExecuteNonQuery();
                    }

                    using (var cmdDetalle = conexion.CreateCommand())
                    {
                        cmdDetalle.Transaction = transaccion;
                        cmdDetalle.CommandText = "DELETE FROM DetalleVentas WHERE VentaId = $ventaId;";
                        cmdDetalle.Parameters.AddWithValue("$ventaId", ventaId);
                        cmdDetalle.ExecuteNonQuery();
                    }

                    using (var cmdVenta = conexion.CreateCommand())
                    {
                        cmdVenta.Transaction = transaccion;
                        cmdVenta.CommandText = "DELETE FROM Ventas WHERE Id = $ventaId;";
                        cmdVenta.Parameters.AddWithValue("$ventaId", ventaId);
                        cmdVenta.ExecuteNonQuery();
                    }

                    transaccion.Commit();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }

                CargarVentas();
                MessageBox.Show("Venta eliminada correctamente.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar la venta: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnVerDetalle_Click(object? sender, EventArgs? e)
        {
            var fila = ObtenerFilaSeleccionada();
            if (fila == null || fila.Cells["Id"].Value == null)
            {
                MessageBox.Show("Selecciona una venta de la tabla para ver su detalle.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                long ventaId = Convert.ToInt64(fila.Cells["Id"].Value);
                string fecha = fila.Cells["Fecha"].Value?.ToString() ?? "";
                decimal totalVenta = Convert.ToDecimal(fila.Cells["Total"].Value);
                decimal agregado = 0m;

                var tabla = new DataTable();
                using (var conexion = ConexionDB.ObtenerConexion())
                {
                    using (var cmdAgr = conexion.CreateCommand())
                    {
                        cmdAgr.CommandText = "SELECT IFNULL(Agregado, 0) FROM Ventas WHERE Id = $ventaId;";
                        cmdAgr.Parameters.AddWithValue("$ventaId", ventaId);
                        object? resAgr = cmdAgr.ExecuteScalar();
                        if (resAgr != null && resAgr != DBNull.Value)
                            agregado = Convert.ToDecimal(resAgr);
                    }

                    using var comando = conexion.CreateCommand();
                    comando.CommandText = @"
                        SELECT p.Codigo   AS Código,
                               p.Nombre   AS Producto,
                               dv.Cantidad AS Cantidad,
                               dv.PrecioUnitario AS 'P. Unitario',
                               dv.Subtotal AS Subtotal
                        FROM DetalleVentas dv
                        JOIN Productos p ON p.Id = dv.ProductoId
                        WHERE dv.VentaId = $ventaId
                        ORDER BY p.Nombre;";
                    comando.Parameters.AddWithValue("$ventaId", ventaId);

                    using var lector = comando.ExecuteReader();
                    tabla.Load(lector);
                }

                if (agregado > 0m)
                {
                    var filaAgr = tabla.NewRow();
                    filaAgr["Código"] = "—";
                    filaAgr["Producto"] = "Envase / Agregado";
                    filaAgr["Cantidad"] = 1;
                    filaAgr["P. Unitario"] = agregado;
                    filaAgr["Subtotal"] = agregado;
                    tabla.Rows.Add(filaAgr);
                }

                using var frmDetalle = new Form
                {
                    Text = $"Detalle de Venta — {fecha}",
                    Size = new Size(600, 420),
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false,
                    BackColor = EstiloUI.FondoClaro
                };

                var dgv = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AllowUserToResizeRows = false,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    ReadOnly = true,
                    DataSource = tabla
                };
                EstiloUI.EstilizarTablaModerna(dgv);
                if (dgv.Columns.Contains("Cantidad"))
                {
                    dgv.Columns["Cantidad"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    dgv.Columns["Cantidad"]!.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
                if (dgv.Columns.Contains("P. Unitario"))
                {
                    dgv.Columns["P. Unitario"]!.DefaultCellStyle.Format = "C2";
                    dgv.Columns["P. Unitario"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    dgv.Columns["P. Unitario"]!.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                if (dgv.Columns.Contains("Subtotal"))
                {
                    dgv.Columns["Subtotal"]!.DefaultCellStyle.Format = "C2";
                    dgv.Columns["Subtotal"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    dgv.Columns["Subtotal"]!.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                var panelPieDetalle = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 52,
                    BackColor = EstiloUI.Blanco,
                    Padding = new Padding(12, 8, 12, 8)
                };

                var lblTotal = new Label
                {
                    Dock = DockStyle.Left,
                    Width = 360,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = EstiloUI.Subtitulo(),
                    ForeColor = EstiloUI.FondoOscuro,
                    Text = $"Total de la venta: {totalVenta.ToString("C2", new CultureInfo("es-MX"))}"
                };

                var btnCerrar = new Button
                {
                    Text = "Cerrar",
                    DialogResult = DialogResult.OK,
                    Dock = DockStyle.Right,
                    Width = 96,
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = EstiloUI.FondoOscuro,
                    ForeColor = EstiloUI.Blanco,
                    Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
                };
                btnCerrar.FlatAppearance.BorderSize = 0;

                panelPieDetalle.Controls.Add(lblTotal);
                panelPieDetalle.Controls.Add(btnCerrar);

                frmDetalle.Controls.Add(dgv);
                frmDetalle.Controls.Add(panelPieDetalle);
                frmDetalle.AcceptButton = btnCerrar;
                frmDetalle.CancelButton = btnCerrar;
                frmDetalle.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar el detalle de la venta: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
