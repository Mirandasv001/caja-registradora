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
    /// Control de fiadores / cuentas por cobrar.
    /// Al marcar un fiado como pagado, se registra automáticamente en Ventas
    /// para sumarlo al total general y al historial.
    /// </summary>
    public class UcFiados : UserControl
    {
        private Panel panelContenedor = null!;
        private Panel panelEncabezado = null!;
        private Label lblTitulo = null!;
        private TextBox txtBuscar = null!;
        private ComboBox cmbFiltro = null!;

        private Panel panelKpis = null!;
        private readonly Panel[] _tarjetasKpi = new Panel[3];
        private Label lblKpiPendienteValor = null!;
        private Label lblKpiPendienteSub = null!;
        private Label lblKpiClientesValor = null!;
        private Label lblKpiClientesSub = null!;
        private Label lblKpiCobradoValor = null!;
        private Label lblKpiCobradoSub = null!;

        private DataGridView dgvFiados = null!;

        private Panel panelPie = null!;
        private Panel linePie = null!;
        private Label lblResumen = null!;
        private Button btnMarcarPagado = null!;
        private Button btnVerDetalle = null!;
        private Button btnEliminar = null!;

        public UcFiados()
        {
            ConstruirInterfaz();

            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvFiados, true, null);

            txtBuscar.TextChanged += (_, _) => CargarFiados();
            cmbFiltro.SelectedIndexChanged += (_, _) => CargarFiados();
            btnMarcarPagado.Click += BtnMarcarPagado_Click;
            btnVerDetalle.Click += BtnVerDetalle_Click;
            btnEliminar.Click += BtnEliminar_Click;
            dgvFiados.CellDoubleClick += (_, _) => BtnVerDetalle_Click(null, EventArgs.Empty);
            dgvFiados.CellFormatting += DgvFiados_CellFormatting;

            this.Load += (_, _) =>
            {
                AjustarDiseno();
                CargarFiados();
            };
            this.Resize += (_, _) => AjustarDiseno();
        }

        private void ConstruirInterfaz()
        {
            BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9);
            Padding = new Padding(20);
            Size = new Size(980, 600);

            panelContenedor = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(15)
            };
            Controls.Add(panelContenedor);

            panelEncabezado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = EstiloUI.Blanco
            };
            panelContenedor.Controls.Add(panelEncabezado);

            lblTitulo = new Label
            {
                Text = "Fiadores / Por Cobrar",
                Font = EstiloUI.TituloSeccion(),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = true,
                Location = new Point(0, 14)
            };
            panelEncabezado.Controls.Add(lblTitulo);

            txtBuscar = new TextBox { Size = new Size(240, 28) };
            EstiloUI.EstilizarEntrada(txtBuscar);
            EstiloUI.EstablecerPlaceholder(txtBuscar, "Buscar por nombre de cliente...");
            panelEncabezado.Controls.Add(txtBuscar);

            cmbFiltro = new ComboBox
            {
                Size = new Size(155, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Regular)
            };
            cmbFiltro.Items.AddRange(new object[] { "Pendientes", "Pagados", "Todos" });
            cmbFiltro.SelectedIndex = 0;
            panelEncabezado.Controls.Add(cmbFiltro);

            panelKpis = new Panel
            {
                Dock = DockStyle.Top,
                Height = 104,
                BackColor = EstiloUI.Blanco,
                Padding = new Padding(0, 6, 0, 14)
            };
            panelContenedor.Controls.Add(panelKpis);

            _tarjetasKpi[0] = CrearTarjetaKpi("TOTAL POR COBRAR", Color.FromArgb(0xD9, 0x77, 0x06), out lblKpiPendienteValor, out lblKpiPendienteSub);
            _tarjetasKpi[1] = CrearTarjetaKpi("FIADOS PENDIENTES", Color.FromArgb(0x1E, 0x40, 0xAF), out lblKpiClientesValor, out lblKpiClientesSub);
            _tarjetasKpi[2] = CrearTarjetaKpi("TOTAL COBRADO", Color.FromArgb(0x16, 0xA3, 0x4A), out lblKpiCobradoValor, out lblKpiCobradoSub);
            foreach (var tarjeta in _tarjetasKpi)
                panelKpis.Controls.Add(tarjeta);

            dgvFiados = new DataGridView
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
            EstiloUI.EstilizarTablaModerna(dgvFiados);
            panelContenedor.Controls.Add(dgvFiados);

            var colId = new DataGridViewTextBoxColumn { Name = "Id", DataPropertyName = "Id", Visible = false, ReadOnly = true };
            var colPagado = new DataGridViewTextBoxColumn { Name = "Pagado", DataPropertyName = "Pagado", Visible = false, ReadOnly = true };
            var colCliente = new DataGridViewTextBoxColumn
            {
                Name = "Cliente",
                HeaderText = "Cliente / Fiador",
                DataPropertyName = "Cliente",
                FillWeight = 22,
                ReadOnly = true,
                DefaultCellStyle = { Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold) }
            };
            var colFecha = new DataGridViewTextBoxColumn
            {
                Name = "Fecha",
                HeaderText = "Fecha Fiado",
                DataPropertyName = "Fecha",
                FillWeight = 16,
                ReadOnly = true
            };
            var colDetalle = new DataGridViewTextBoxColumn
            {
                Name = "Detalle",
                HeaderText = "Productos / Detalle",
                DataPropertyName = "Detalle",
                FillWeight = 32,
                ReadOnly = true
            };
            var colTotal = new DataGridViewTextBoxColumn
            {
                Name = "Total",
                HeaderText = "Total",
                DataPropertyName = "Total",
                FillWeight = 14,
                ReadOnly = true,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight, Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold) }
            };
            colTotal.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            var colEstado = new DataGridViewTextBoxColumn
            {
                Name = "Estado",
                HeaderText = "Estado",
                DataPropertyName = "Estado",
                FillWeight = 16,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };
            colEstado.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgvFiados.Columns.AddRange(colId, colPagado, colCliente, colFecha, colDetalle, colTotal, colEstado);

            panelPie = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = EstiloUI.Blanco
            };
            panelContenedor.Controls.Add(panelPie);

            linePie = new Panel { BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0) };
            panelPie.Controls.Add(linePie);

            lblResumen = new Label
            {
                Text = "0 registro(s)  •  Doble clic en una fila para ver detalle",
                Font = new Font(EstiloUI.FuenteBase, 8.8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelPie.Controls.Add(lblResumen);

            btnMarcarPagado = new Button
            {
                Text = "Marcar como Pagado",
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x16, 0xA3, 0x4A),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.2f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnMarcarPagado.FlatAppearance.BorderSize = 0;
            btnMarcarPagado.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x15, 0x80, 0x3D);
            panelPie.Controls.Add(btnMarcarPagado);

            btnVerDetalle = new Button { Text = "Ver Detalle" };
            EstiloUI.EstilizarBotonContorno(btnVerDetalle);
            panelPie.Controls.Add(btnVerDetalle);

            btnEliminar = new Button { Text = "Eliminar" };
            EstiloUI.EstilizarBotonContorno(
                btnEliminar,
                colorTexto: Color.FromArgb(0xC6, 0x28, 0x28),
                colorBorde: Color.FromArgb(0xFC, 0xA5, 0xA5),
                colorHover: Color.FromArgb(0xFE, 0xF2, 0xF2));
            panelPie.Controls.Add(btnEliminar);

            panelKpis.BringToFront();
            dgvFiados.BringToFront();
        }

        private void AjustarDiseno()
        {
            if (panelEncabezado == null || panelPie == null) return;

            int wEnc = panelEncabezado.ClientSize.Width;
            lblTitulo.Location = new Point(0, 14);

            cmbFiltro.Location = new Point(wEnc - cmbFiltro.Width, 16);
            txtBuscar.Location = new Point(cmbFiltro.Left - txtBuscar.Width - 10, 16);

            if (panelKpis != null)
            {
                int wKpi = panelKpis.ClientSize.Width;
                int kpiGap = 12;
                int kpiAlto = 84;
                int kpiAncho = (wKpi - (kpiGap * 2)) / 3;
                int xKpi = 0;
                for (int i = 0; i < _tarjetasKpi.Length; i++)
                {
                    int anchoActual = (i == _tarjetasKpi.Length - 1) ? (wKpi - xKpi) : kpiAncho;
                    _tarjetasKpi[i].Location = new Point(xKpi, 4);
                    _tarjetasKpi[i].Size = new Size(Math.Max(160, anchoActual), kpiAlto);
                    xKpi += anchoActual + kpiGap;
                }
            }

            int wPie = panelPie.ClientSize.Width;
            linePie.Location = new Point(0, 4);
            linePie.Size = new Size(wPie, 1);

            int btnTop = 16;
            int btnAlto = 36;
            int gap = 10;
            int wEliminar = 110;
            int wDetalle = 120;
            int wPagado = 176;

            btnEliminar.Size = new Size(wEliminar, btnAlto);
            btnEliminar.Location = new Point(wPie - wEliminar, btnTop);

            btnVerDetalle.Size = new Size(wDetalle, btnAlto);
            btnVerDetalle.Location = new Point(btnEliminar.Left - gap - wDetalle, btnTop);

            btnMarcarPagado.Size = new Size(wPagado, btnAlto);
            btnMarcarPagado.Location = new Point(btnVerDetalle.Left - gap - wPagado, btnTop);

            lblResumen.Location = new Point(0, btnTop);
            lblResumen.Size = new Size(Math.Max(100, btnMarcarPagado.Left - 16), btnAlto);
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
                Text = "0 registro(s)",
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

        public void Actualizar() => CargarFiados();

        private void CargarFiados()
        {
            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var cmd = conexion.CreateCommand();

                string filtroEstado = cmbFiltro.SelectedItem?.ToString() ?? "Pendientes";
                string busqueda = txtBuscar.Text.Trim();

                string sql = @"
                    SELECT Id,
                           Pagado,
                           Cliente,
                           strftime('%d/%m/%Y %H:%M', Fecha) AS Fecha,
                           Detalle,
                           Total,
                           CASE
                               WHEN Pagado = 1 THEN 'Pagado (' || IFNULL(strftime('%d/%m %H:%M', FechaPago), '') || ')'
                               ELSE 'Pendiente'
                           END AS Estado
                    FROM Fiados
                    WHERE 1 = 1";

                if (filtroEstado == "Pendientes")
                    sql += " AND Pagado = 0";
                else if (filtroEstado == "Pagados")
                    sql += " AND Pagado = 1";

                if (busqueda.Length > 0)
                {
                    sql += " AND (Cliente LIKE $busqueda OR Detalle LIKE $busqueda)";
                    cmd.Parameters.AddWithValue("$busqueda", "%" + busqueda + "%");
                }

                sql += " ORDER BY Pagado ASC, Fecha DESC;";
                cmd.CommandText = sql;

                var tabla = new DataTable();
                using (var lector = cmd.ExecuteReader())
                    tabla.Load(lector);

                dgvFiados.DataSource = tabla;

                // KPIs globales
                decimal totalPorCobrar = 0m;
                int cantPendientes = 0;
                decimal totalCobrado = 0m;
                int cantCobrados = 0;

                using (var cmdKpi = conexion.CreateCommand())
                {
                    cmdKpi.CommandText = @"
                        SELECT
                            IFNULL(SUM(CASE WHEN Pagado = 0 THEN Total ELSE 0 END), 0),
                            IFNULL(SUM(CASE WHEN Pagado = 0 THEN 1 ELSE 0 END), 0),
                            IFNULL(SUM(CASE WHEN Pagado = 1 THEN Total ELSE 0 END), 0),
                            IFNULL(SUM(CASE WHEN Pagado = 1 THEN 1 ELSE 0 END), 0)
                        FROM Fiados;";
                    using var lectorKpi = cmdKpi.ExecuteReader();
                    if (lectorKpi.Read())
                    {
                        totalPorCobrar = lectorKpi.GetDecimal(0);
                        cantPendientes = lectorKpi.GetInt32(1);
                        totalCobrado = lectorKpi.GetDecimal(2);
                        cantCobrados = lectorKpi.GetInt32(3);
                    }
                }

                var cultura = new CultureInfo("es-MX");
                lblKpiPendienteValor.Text = totalPorCobrar.ToString("C2", cultura);
                lblKpiPendienteSub.Text = $"{cantPendientes:N0} cuenta(s) pendiente(s)";

                lblKpiClientesValor.Text = cantPendientes.ToString("N0");
                lblKpiClientesSub.Text = "Por liquidar en caja";

                lblKpiCobradoValor.Text = totalCobrado.ToString("C2", cultura);
                lblKpiCobradoSub.Text = $"{cantCobrados:N0} fiado(s) pagado(s)";

                lblResumen.Text = $"{tabla.Rows.Count:N0} registro(s) mostrado(s)  •  Doble clic en una fila para ver detalle";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar los fiados: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvFiados_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvFiados.Rows.Count) return;
            if (dgvFiados.Columns[e.ColumnIndex].Name != "Estado") return;

            var valPagado = dgvFiados.Rows[e.RowIndex].Cells["Pagado"]?.Value;
            bool pagado = valPagado != null && valPagado != DBNull.Value && Convert.ToInt32(valPagado) == 1;

            if (pagado)
            {
                e.CellStyle!.BackColor = Color.FromArgb(0xDC, 0xFC, 0xE7);
                e.CellStyle.ForeColor = Color.FromArgb(0x15, 0x80, 0x3D);
                e.CellStyle.SelectionBackColor = Color.FromArgb(0xBB, 0xF7, 0xD0);
                e.CellStyle.SelectionForeColor = Color.FromArgb(0x16, 0x65, 0x34);
            }
            else
            {
                e.CellStyle!.BackColor = Color.FromArgb(0xFE, 0xF3, 0xC7);
                e.CellStyle.ForeColor = Color.FromArgb(0xB4, 0x53, 0x09);
                e.CellStyle.SelectionBackColor = Color.FromArgb(0xFD, 0xE6, 0x8A);
                e.CellStyle.SelectionForeColor = Color.FromArgb(0x92, 0x40, 0x0E);
            }
        }

        private DataGridViewRow? ObtenerFilaSeleccionada()
        {
            if (dgvFiados.SelectedRows.Count > 0)
                return dgvFiados.SelectedRows[0];
            return dgvFiados.CurrentRow;
        }

        private void BtnMarcarPagado_Click(object? sender, EventArgs e)
        {
            var fila = ObtenerFilaSeleccionada();
            if (fila == null || fila.Cells["Id"].Value == null)
            {
                MessageBox.Show("Selecciona un fiado pendiente para marcarlo como pagado.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool yaPagado = Convert.ToInt32(fila.Cells["Pagado"].Value) == 1;
            if (yaPagado)
            {
                MessageBox.Show("Este fiado ya fue marcado como pagado anteriormente.", "Fiado pagado",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            long fiadoId = Convert.ToInt64(fila.Cells["Id"].Value);
            string cliente = fila.Cells["Cliente"].Value?.ToString() ?? "";
            decimal total = Convert.ToDecimal(fila.Cells["Total"].Value);
            string totalTexto = total.ToString("C2", new CultureInfo("es-MX"));

            var confirmar = MessageBox.Show(
                $"¿Confirmar que {cliente} pagó {totalTexto}?\n\nEste monto se sumará automáticamente a las ventas y al total general de hoy.",
                "Confirmar pago de fiado",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirmar != DialogResult.Yes) return;

            try
            {
                string ahora = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    decimal agregadoFiado = 0m;
                    using (var cmdAgr = conexion.CreateCommand())
                    {
                        cmdAgr.Transaction = transaccion;
                        cmdAgr.CommandText = "SELECT IFNULL(Agregado, 0) FROM Fiados WHERE Id = $fiadoId;";
                        cmdAgr.Parameters.AddWithValue("$fiadoId", fiadoId);
                        object? resAgr = cmdAgr.ExecuteScalar();
                        if (resAgr != null && resAgr != DBNull.Value)
                            agregadoFiado = Convert.ToDecimal(resAgr);
                    }

                    // 1. Registrar la venta en el historial general
                    long ventaId;
                    using (var cmdVenta = conexion.CreateCommand())
                    {
                        cmdVenta.Transaction = transaccion;
                        cmdVenta.CommandText = @"
                            INSERT INTO Ventas (Fecha, Total, MontoRecibido, Vuelto, Agregado)
                            VALUES ($fecha, $total, $monto, 0, $agregado);
                            SELECT last_insert_rowid();";
                        cmdVenta.Parameters.AddWithValue("$fecha", ahora);
                        cmdVenta.Parameters.AddWithValue("$total", total);
                        cmdVenta.Parameters.AddWithValue("$monto", total);
                        cmdVenta.Parameters.AddWithValue("$agregado", agregadoFiado);
                        ventaId = (long)cmdVenta.ExecuteScalar()!;
                    }

                    // 2. Copiar el detalle de productos fiados a DetalleVentas
                    using (var cmdCopiar = conexion.CreateCommand())
                    {
                        cmdCopiar.Transaction = transaccion;
                        cmdCopiar.CommandText = @"
                            INSERT INTO DetalleVentas (VentaId, ProductoId, Cantidad, PrecioUnitario, Subtotal)
                            SELECT $ventaId, ProductoId, Cantidad, PrecioUnitario, Subtotal
                            FROM DetalleFiados
                            WHERE FiadoId = $fiadoId;";
                        cmdCopiar.Parameters.AddWithValue("$ventaId", ventaId);
                        cmdCopiar.Parameters.AddWithValue("$fiadoId", fiadoId);
                        cmdCopiar.ExecuteNonQuery();
                    }

                    // 3. Marcar el fiado como pagado y enlazarlo con la venta creada
                    using (var cmdUpd = conexion.CreateCommand())
                    {
                        cmdUpd.Transaction = transaccion;
                        cmdUpd.CommandText = @"
                            UPDATE Fiados
                            SET Pagado = 1, FechaPago = $fechaPago, VentaId = $ventaId
                            WHERE Id = $fiadoId AND Pagado = 0;";
                        cmdUpd.Parameters.AddWithValue("$fechaPago", ahora);
                        cmdUpd.Parameters.AddWithValue("$ventaId", ventaId);
                        cmdUpd.Parameters.AddWithValue("$fiadoId", fiadoId);
                        if (cmdUpd.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("El fiado ya había sido marcado como pagado.");
                    }

                    transaccion.Commit();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }

                CargarFiados();
                if (FindForm() is FormPrincipal principal)
                    principal.NotificarVentaRegistrada();

                MessageBox.Show(
                    $"Pago de {cliente} ({totalTexto}) registrado correctamente y sumado al total general.",
                    "Fiado cobrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar el pago del fiado: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnVerDetalle_Click(object? sender, EventArgs? e)
        {
            var fila = ObtenerFilaSeleccionada();
            if (fila == null || fila.Cells["Id"].Value == null)
            {
                MessageBox.Show("Selecciona un registro para ver su detalle.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                long fiadoId = Convert.ToInt64(fila.Cells["Id"].Value);
                string cliente = fila.Cells["Cliente"].Value?.ToString() ?? "";
                string fecha = fila.Cells["Fecha"].Value?.ToString() ?? "";
                decimal totalFiado = Convert.ToDecimal(fila.Cells["Total"].Value);
                decimal agregado = 0m;

                var tabla = new DataTable();
                using (var conexion = ConexionDB.ObtenerConexion())
                {
                    using (var cmdAgr = conexion.CreateCommand())
                    {
                        cmdAgr.CommandText = "SELECT IFNULL(Agregado, 0) FROM Fiados WHERE Id = $fiadoId;";
                        cmdAgr.Parameters.AddWithValue("$fiadoId", fiadoId);
                        object? resAgr = cmdAgr.ExecuteScalar();
                        if (resAgr != null && resAgr != DBNull.Value)
                            agregado = Convert.ToDecimal(resAgr);
                    }

                    using var cmd = conexion.CreateCommand();
                    cmd.CommandText = @"
                        SELECT p.Codigo        AS Código,
                               p.Nombre        AS Producto,
                               df.Cantidad     AS Cantidad,
                               df.PrecioUnitario AS 'P. Unitario',
                               df.Subtotal     AS Subtotal
                        FROM DetalleFiados df
                        JOIN Productos p ON p.Id = df.ProductoId
                        WHERE df.FiadoId = $fiadoId
                        ORDER BY p.Nombre;";
                    cmd.Parameters.AddWithValue("$fiadoId", fiadoId);

                    using var lector = cmd.ExecuteReader();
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
                Text = $"Detalle de Fiado — {cliente} ({fecha})",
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

            var panelPieDet = new Panel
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
                Text = $"Total fiado: {totalFiado.ToString("C2", new CultureInfo("es-MX"))}"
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

            panelPieDet.Controls.Add(lblTotal);
            panelPieDet.Controls.Add(btnCerrar);

            frmDetalle.Controls.Add(dgv);
            frmDetalle.Controls.Add(panelPieDet);
                frmDetalle.AcceptButton = btnCerrar;
                frmDetalle.CancelButton = btnCerrar;
                frmDetalle.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar el detalle del fiado: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnEliminar_Click(object? sender, EventArgs e)
        {
            var fila = ObtenerFilaSeleccionada();
            if (fila == null || fila.Cells["Id"].Value == null)
            {
                MessageBox.Show("Selecciona un registro para eliminarlo.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            long fiadoId = Convert.ToInt64(fila.Cells["Id"].Value);
            string cliente = fila.Cells["Cliente"].Value?.ToString() ?? "";
            bool pagado = Convert.ToInt32(fila.Cells["Pagado"].Value) == 1;
            decimal total = Convert.ToDecimal(fila.Cells["Total"].Value);
            string totalTexto = total.ToString("C2", new CultureInfo("es-MX"));

            string mensaje = pagado
                ? $"¿Eliminar el registro del fiado ya pagado de {cliente} ({totalTexto})?\n\nEsto solo limpia este registro de la lista de fiadores (no borra la venta del historial)."
                : $"¿Eliminar el fiado pendiente de {cliente} por {totalTexto}?\n\nSe devolverá el stock de los productos al inventario.";

            var confirmar = MessageBox.Show(mensaje, "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirmar != DialogResult.Yes) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var transaccion = conexion.BeginTransaction();

                try
                {
                    if (!pagado)
                    {
                        var items = new List<(int ProductoId, int Cantidad)>();
                        using (var cmdLeer = conexion.CreateCommand())
                        {
                            cmdLeer.Transaction = transaccion;
                            cmdLeer.CommandText = "SELECT ProductoId, Cantidad FROM DetalleFiados WHERE FiadoId = $id;";
                            cmdLeer.Parameters.AddWithValue("$id", fiadoId);
                            using var lector = cmdLeer.ExecuteReader();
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

                    using (var cmdDet = conexion.CreateCommand())
                    {
                        cmdDet.Transaction = transaccion;
                        cmdDet.CommandText = "DELETE FROM DetalleFiados WHERE FiadoId = $id;";
                        cmdDet.Parameters.AddWithValue("$id", fiadoId);
                        cmdDet.ExecuteNonQuery();
                    }

                    using (var cmdFiado = conexion.CreateCommand())
                    {
                        cmdFiado.Transaction = transaccion;
                        cmdFiado.CommandText = "DELETE FROM Fiados WHERE Id = $id;";
                        cmdFiado.Parameters.AddWithValue("$id", fiadoId);
                        cmdFiado.ExecuteNonQuery();
                    }

                    transaccion.Commit();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }

                CargarFiados();
                MessageBox.Show("Registro eliminado correctamente.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar el fiado: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
