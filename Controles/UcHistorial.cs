using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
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
        private Button btnExportarExcel = null!;
        private Button btnLimpiarHistorial = null!;
        private DataGridView dgvVentas = null!;

        private Panel panelPie = null!;
        private Panel linePie = null!;
        private Label lblResumenRapido = null!;
        private Button btnVerTotal = null!;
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

            btnExportarExcel.Click += BtnExportarExcel_Click;
            btnLimpiarHistorial.Click += BtnLimpiarHistorial_Click;
            btnVerTotal.Click += BtnVerTotal_Click;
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

            btnLimpiarHistorial = new Button
            {
                Text = "Limpiar Historial",
                Size = new Size(150, 34),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0xC6, 0x28, 0x28),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.2f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnLimpiarHistorial.FlatAppearance.BorderSize = 0;
            btnLimpiarHistorial.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xB9, 0x1C, 0x1C);
            panelEncabezado.Controls.Add(btnLimpiarHistorial);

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
                BackgroundColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                MultiSelect = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ScrollBars = ScrollBars.Vertical,
                ColumnHeadersVisible = true,
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 36 },
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(0xE2, 0xE8, 0xF0),
                AlternatingRowsDefaultCellStyle = { BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC) },
                DefaultCellStyle = { SelectionBackColor = Color.FromArgb(0xDB, 0xEA, 0xFE), SelectionForeColor = Color.FromArgb(0x0F, 0x17, 0x2A) },
                ColumnHeadersDefaultCellStyle = { BackColor = Color.FromArgb(0x1E, 0x29, 0x3B), ForeColor = EstiloUI.Blanco, Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold), Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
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
                FillWeight = 22,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            var colTotal = new DataGridViewTextBoxColumn
            {
                Name = "Total",
                HeaderText = "Total Venta",
                DataPropertyName = "Total",
                FillWeight = 16,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            var colPagaCon = new DataGridViewTextBoxColumn
            {
                Name = "PagaCon",
                HeaderText = "Monto Recibido",
                DataPropertyName = "Paga con",
                FillWeight = 16,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            var colVuelto = new DataGridViewTextBoxColumn
            {
                Name = "Vuelto",
                HeaderText = "Cambio / Vuelto",
                DataPropertyName = "Vuelto",
                FillWeight = 16,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            dgvVentas.Columns.AddRange(colId, colFecha, colTotal, colPagaCon, colVuelto);

            // ══════════════════════════════════════════════════════════════
            // Pie de acciones: Ver Total | Ver Detalle | Eliminar Venta
            // ══════════════════════════════════════════════════════════════
            panelPie = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 86,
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
                Text = "0 venta(s) encontrada(s)  •  Selecciona una fila para ver detalle o eliminar",
                Font = new Font(EstiloUI.FuenteBase, 8.8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelPie.Controls.Add(lblResumenRapido);

            btnVerTotal = new Button
            {
                Text = "Ver Total de Ventas",
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnVerTotal.FlatAppearance.BorderSize = 0;
            btnVerTotal.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x15, 0x80, 0x3D);
            panelPie.Controls.Add(btnVerTotal);

            btnVerDetalle = new Button
            {
                Text = "Ver Detalle de Venta",
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnVerDetalle.FlatAppearance.BorderSize = 0;
            btnVerDetalle.FlatAppearance.MouseOverBackColor = EstiloUI.HoverOscuro;
            panelPie.Controls.Add(btnVerDetalle);

            btnEliminarVenta = new Button
            {
                Text = "Eliminar Venta",
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0xC6, 0x28, 0x28),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnEliminarVenta.FlatAppearance.BorderSize = 0;
            btnEliminarVenta.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xB9, 0x1C, 0x1C);
            panelPie.Controls.Add(btnEliminarVenta);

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

            int xFiltro = lblTitulo.Right + 24;
            lblDesde.Location = new Point(xFiltro, 20);
            dtpDesde.Location = new Point(lblDesde.Right + 6, 15);

            lblHasta.Location = new Point(dtpDesde.Right + 14, 20);
            dtpHasta.Location = new Point(lblHasta.Right + 6, 15);

            // Si el ancho es reducido, ajustar para no encimar con Exportar a Excel
            int limiteDerecho = btnExportarExcel.Left - 14;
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

            // Pie: línea divisoria + texto guía + 3 botones uniformes a todo lo ancho
            int wPie = panelPie.ClientSize.Width;
            linePie.Location = new Point(0, 6);
            linePie.Size = new Size(wPie, 1);

            lblResumenRapido.Location = new Point(0, 14);
            lblResumenRapido.Size = new Size(wPie, 20);

            int btnTop = 40;
            int btnAlto = 44;
            int gap = 14;
            int anchoBtn = (wPie - (gap * 2)) / 3;
            int anchoUltimo = wPie - (anchoBtn * 2) - (gap * 2);

            btnVerTotal.Location = new Point(0, btnTop);
            btnVerTotal.Size = new Size(anchoBtn, btnAlto);

            btnVerDetalle.Location = new Point(btnVerTotal.Right + gap, btnTop);
            btnVerDetalle.Size = new Size(anchoBtn, btnAlto);

            btnEliminarVenta.Location = new Point(btnVerDetalle.Right + gap, btnTop);
            btnEliminarVenta.Size = new Size(anchoUltimo, btnAlto);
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
                lblResumenRapido.Text = $"{cantidad:N0} venta(s) en el rango seleccionado  •  Selecciona una fila para ver detalle o eliminar";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar el historial: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

        private void BtnVerTotal_Click(object? sender, EventArgs e)
        {
            int cantidad = 0;
            decimal totalVendido = 0m;

            if (dgvVentas.DataSource is DataTable tabla)
            {
                cantidad = tabla.Rows.Count;
                foreach (DataRow fila in tabla.Rows)
                    totalVendido += Convert.ToDecimal(fila["Total"]);
            }

            var cultura = new CultureInfo("es-MX");

            using var frmTotal = new Form
            {
                Text = "Total de Ventas",
                ClientSize = new Size(390, 224),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = EstiloUI.Blanco
            };

            var panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 66,
                BackColor = EstiloUI.FondoOscuro,
                Padding = new Padding(20, 12, 20, 12)
            };
            frmTotal.Controls.Add(panelTop);

            var lblCabecera = new Label
            {
                Text = "RESUMEN DE VENTAS",
                Location = new Point(20, 12),
                AutoSize = true,
                Font = new Font(EstiloUI.FuenteBase, 11.5f, FontStyle.Bold),
                ForeColor = EstiloUI.Blanco
            };
            panelTop.Controls.Add(lblCabecera);

            var lblRango = new Label
            {
                Text = $"Período: {dtpDesde.Value:dd/MM/yyyy}  al  {dtpHasta.Value:dd/MM/yyyy}",
                Location = new Point(20, 38),
                AutoSize = true,
                Font = new Font(EstiloUI.FuenteBase, 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0xCB, 0xD5, 0xE1)
            };
            panelTop.Controls.Add(lblRango);

            var lblTotalEtiq = new Label
            {
                Text = "Total de Ventas:",
                Location = new Point(24, 84),
                Size = new Size(170, 30),
                Font = new Font(EstiloUI.FuenteBase, 12f, FontStyle.Bold),
                ForeColor = EstiloUI.FondoOscuro,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var lblTotalVal = new Label
            {
                Text = totalVendido.ToString("C2", cultura),
                Location = new Point(196, 84),
                Size = new Size(170, 30),
                Font = new Font(EstiloUI.FuenteBase, 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                TextAlign = ContentAlignment.MiddleRight
            };
            frmTotal.Controls.Add(lblTotalEtiq);
            frmTotal.Controls.Add(lblTotalVal);

            var linea = new Panel
            {
                Location = new Point(24, 122),
                Size = new Size(342, 1),
                BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0)
            };
            frmTotal.Controls.Add(linea);

            var lblCantEtiq = new Label
            {
                Text = "Cantidad de ventas:",
                Location = new Point(24, 134),
                Size = new Size(180, 26),
                Font = new Font(EstiloUI.FuenteBase, 10.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x47, 0x55, 0x69),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var lblCantVal = new Label
            {
                Text = cantidad.ToString("N0"),
                Location = new Point(206, 134),
                Size = new Size(160, 26),
                Font = new Font(EstiloUI.FuenteBase, 11.5f, FontStyle.Bold),
                ForeColor = EstiloUI.TextoOscuro,
                TextAlign = ContentAlignment.MiddleRight
            };
            frmTotal.Controls.Add(lblCantEtiq);
            frmTotal.Controls.Add(lblCantVal);

            var btnCerrar = new Button
            {
                Text = "Cerrar",
                DialogResult = DialogResult.OK,
                Location = new Point(266, 176),
                Size = new Size(100, 32),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnCerrar.FlatAppearance.BorderSize = 0;
            frmTotal.Controls.Add(btnCerrar);

            frmTotal.AcceptButton = btnCerrar;
            frmTotal.CancelButton = btnCerrar;
            frmTotal.ShowDialog(this);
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
                if (txtPass.Text != "1234")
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

            long ventaId = Convert.ToInt64(fila.Cells["Id"].Value);
            string fecha = fila.Cells["Fecha"].Value?.ToString() ?? "";

            using var conexion = ConexionDB.ObtenerConexion();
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

            var tabla = new DataTable();
            using (var lector = comando.ExecuteReader())
                tabla.Load(lector);

            var frmDetalle = new Form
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
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                RowHeadersVisible = false,
                DataSource = tabla
            };
            if (dgv.Columns.Contains("P. Unitario"))
                dgv.Columns["P. Unitario"]!.DefaultCellStyle.Format = "C2";
            if (dgv.Columns.Contains("Subtotal"))
                dgv.Columns["Subtotal"]!.DefaultCellStyle.Format = "C2";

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
                ForeColor = EstiloUI.FondoOscuro
            };
            decimal totalDetalle = 0;
            foreach (DataRow filaDet in tabla.Rows)
                totalDetalle += Convert.ToDecimal(filaDet["Subtotal"]);
            lblTotal.Text = $"Total de la venta: {totalDetalle.ToString("C2", new CultureInfo("es-MX"))}";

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
    }
}
