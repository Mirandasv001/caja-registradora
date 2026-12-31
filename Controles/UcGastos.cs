using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace CajaRegistradora.Controles
{
    /// <summary>
    /// Registro y consulta de gastos operativos del negocio (sin vínculo a inventario).
    /// </summary>
    public class UcGastos : UserControl
    {
        private static readonly string[] CategoriasOperativas =
        {
            "Servicios (Luz / Agua)",
            "Bolsas e Insumos",
            "Hielo / Empaques",
            "Transporte / Pasajes",
            "Retiro Personal",
            "Otros"
        };

        private Panel panelContenedor = null!;
        private Panel panelEncabezado = null!;
        private Label lblTitulo = null!;
        private Label lblDesde = null!;
        private DateTimePicker dtpDesde = null!;
        private Label lblHasta = null!;
        private DateTimePicker dtpHasta = null!;
        private Button btnNuevoGasto = null!;

        private Panel panelKpis = null!;
        private readonly Panel[] _tarjetasKpi = new Panel[3];
        private Label lblKpiHoyValor = null!;
        private Label lblKpiHoySub = null!;
        private Label lblKpiRangoValor = null!;
        private Label lblKpiRangoSub = null!;
        private Label lblKpiNetoValor = null!;
        private Label lblKpiNetoSub = null!;

        private DataGridView dgvGastos = null!;

        private Panel panelPie = null!;
        private Panel linePie = null!;
        private Label lblResumen = null!;
        private Button btnEliminar = null!;

        private bool _cargandoFechas;

        public UcGastos()
        {
            ConstruirInterfaz();

            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvGastos, true, null);

            btnNuevoGasto.Click += (_, _) => AbrirModalNuevoGasto();
            btnEliminar.Click += BtnEliminar_Click;
            dtpDesde.ValueChanged += DtpFecha_ValueChanged;
            dtpHasta.ValueChanged += DtpFecha_ValueChanged;

            this.Load += (_, _) =>
            {
                AjustarDiseno();
                CargarGastos();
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
                Text = "Gastos Operativos",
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

            btnNuevoGasto = new Button
            {
                Text = "+ Registrar Gasto",
                Size = new Size(164, 34),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x1E, 0x40, 0xAF),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.2f, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            btnNuevoGasto.FlatAppearance.BorderSize = 0;
            btnNuevoGasto.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x1D, 0x4E, 0xD8);
            panelEncabezado.Controls.Add(btnNuevoGasto);

            panelKpis = new Panel
            {
                Dock = DockStyle.Top,
                Height = 104,
                BackColor = EstiloUI.Blanco,
                Padding = new Padding(0, 6, 0, 14)
            };
            panelContenedor.Controls.Add(panelKpis);

            _tarjetasKpi[0] = CrearTarjetaKpi("GASTADO HOY", Color.FromArgb(0xDC, 0x26, 0x26), out lblKpiHoyValor, out lblKpiHoySub);
            _tarjetasKpi[1] = CrearTarjetaKpi("GASTOS DEL RANGO", Color.FromArgb(0xEA, 0x58, 0x0C), out lblKpiRangoValor, out lblKpiRangoSub);
            _tarjetasKpi[2] = CrearTarjetaKpi("GANANCIA NETA (RANGO)", Color.FromArgb(0x16, 0xA3, 0x4A), out lblKpiNetoValor, out lblKpiNetoSub);
            foreach (var tarjeta in _tarjetasKpi)
                panelKpis.Controls.Add(tarjeta);

            dgvGastos = new DataGridView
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
            EstiloUI.EstilizarTablaModerna(dgvGastos);
            panelContenedor.Controls.Add(dgvGastos);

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
                FillWeight = 20,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            var colCategoria = new DataGridViewTextBoxColumn
            {
                Name = "Categoria",
                HeaderText = "Categoría",
                DataPropertyName = "Categoria",
                FillWeight = 22,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            var colConcepto = new DataGridViewTextBoxColumn
            {
                Name = "Concepto",
                HeaderText = "Concepto / Descripción",
                DataPropertyName = "Concepto",
                FillWeight = 40,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            var colMonto = new DataGridViewTextBoxColumn
            {
                Name = "Monto",
                HeaderText = "Monto",
                DataPropertyName = "Monto",
                FillWeight = 18,
                ReadOnly = true,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight, Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(0xB9, 0x1C, 0x1C) }
            };
            colMonto.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvGastos.Columns.AddRange(colId, colFecha, colCategoria, colConcepto, colMonto);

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
                Text = "0 gasto(s) registrado(s)",
                Font = new Font(EstiloUI.FuenteBase, 8.8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(0x64, 0x74, 0x8B),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelPie.Controls.Add(lblResumen);

            btnEliminar = new Button { Text = "Eliminar Gasto" };
            EstiloUI.EstilizarBotonContorno(
                btnEliminar,
                colorTexto: Color.FromArgb(0xC6, 0x28, 0x28),
                colorBorde: Color.FromArgb(0xFC, 0xA5, 0xA5),
                colorHover: Color.FromArgb(0xFE, 0xF2, 0xF2));
            panelPie.Controls.Add(btnEliminar);

            panelKpis.BringToFront();
            dgvGastos.BringToFront();
        }

        private void AjustarDiseno()
        {
            if (panelEncabezado == null || panelPie == null) return;

            int wEnc = panelEncabezado.ClientSize.Width;
            lblTitulo.Location = new Point(0, 14);
            btnNuevoGasto.Location = new Point(wEnc - btnNuevoGasto.Width, 12);

            int xFiltro = lblTitulo.Right + 24;
            lblDesde.Location = new Point(xFiltro, 20);
            dtpDesde.Location = new Point(lblDesde.Right + 6, 15);
            lblHasta.Location = new Point(dtpDesde.Right + 16, 20);
            dtpHasta.Location = new Point(lblHasta.Right + 6, 15);

            int limiteDerecho = btnNuevoGasto.Left - 14;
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
            int wEliminar = 138;

            btnEliminar.Size = new Size(wEliminar, btnAlto);
            btnEliminar.Location = new Point(wPie - wEliminar, btnTop);

            lblResumen.Location = new Point(0, btnTop);
            lblResumen.Size = new Size(Math.Max(120, btnEliminar.Left - 16), btnAlto);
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

            CargarGastos();
        }

        public void Actualizar() => CargarGastos();

        private void CargarGastos()
        {
            try
            {
                string desde = dtpDesde.Value.Date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
                string hasta = dtpHasta.Value.Date.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);

                using var conexion = ConexionDB.ObtenerConexion();
                using var cmd = conexion.CreateCommand();
                cmd.CommandText = @"
                    SELECT Id,
                           strftime('%d/%m/%Y %H:%M', Fecha) AS Fecha,
                           Categoria,
                           Concepto,
                           Monto
                    FROM Gastos
                    WHERE Fecha >= $desde AND Fecha <= $hasta
                    ORDER BY Fecha DESC;";
                cmd.Parameters.AddWithValue("$desde", desde);
                cmd.Parameters.AddWithValue("$hasta", hasta);

                var tabla = new DataTable();
                using (var lector = cmd.ExecuteReader())
                    tabla.Load(lector);

                dgvGastos.DataSource = tabla;

                int cantidad = tabla.Rows.Count;
                decimal totalGastosRango = 0m;
                foreach (DataRow fila in tabla.Rows)
                    totalGastosRango += Convert.ToDecimal(fila["Monto"]);

                decimal gastadoHoy = 0m;
                int gastosHoy = 0;
                using (var cmdHoy = conexion.CreateCommand())
                {
                    string hoyInicio = DateTime.Today.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
                    string hoyFin = DateTime.Today.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);
                    cmdHoy.CommandText = "SELECT COUNT(*), IFNULL(SUM(Monto), 0) FROM Gastos WHERE Fecha >= $d AND Fecha <= $h;";
                    cmdHoy.Parameters.AddWithValue("$d", hoyInicio);
                    cmdHoy.Parameters.AddWithValue("$h", hoyFin);
                    using var lectorHoy = cmdHoy.ExecuteReader();
                    if (lectorHoy.Read())
                    {
                        gastosHoy = lectorHoy.GetInt32(0);
                        gastadoHoy = lectorHoy.GetDecimal(1);
                    }
                }

                decimal ventasRango = 0m;
                using (var cmdVentas = conexion.CreateCommand())
                {
                    cmdVentas.CommandText = "SELECT IFNULL(SUM(Total), 0) FROM Ventas WHERE Fecha >= $desde AND Fecha <= $hasta;";
                    cmdVentas.Parameters.AddWithValue("$desde", desde);
                    cmdVentas.Parameters.AddWithValue("$hasta", hasta);
                    object? res = cmdVentas.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        ventasRango = Convert.ToDecimal(res);
                }

                decimal gananciaNeta = ventasRango - totalGastosRango;
                var cultura = new CultureInfo("es-MX");

                lblKpiHoyValor.Text = gastadoHoy.ToString("C2", cultura);
                lblKpiHoySub.Text = $"{gastosHoy:N0} gasto(s) hoy";

                lblKpiRangoValor.Text = totalGastosRango.ToString("C2", cultura);
                lblKpiRangoSub.Text = $"{cantidad:N0} gasto(s) en el rango";

                lblKpiNetoValor.Text = gananciaNeta.ToString("C2", cultura);
                lblKpiNetoValor.ForeColor = gananciaNeta >= 0m ? Color.FromArgb(0x16, 0xA3, 0x4A) : Color.FromArgb(0xDC, 0x26, 0x26);
                lblKpiNetoSub.Text = $"Ventas: {ventasRango.ToString("C2", cultura)} − Gastos: {totalGastosRango.ToString("C2", cultura)}";

                lblResumen.Text = $"{cantidad:N0} gasto(s) en el rango seleccionado";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar los gastos: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirModalNuevoGasto()
        {
            int pad = 24;
            int w = 332;

            using var frm = new Form
            {
                Text = "Registrar Gasto Operativo",
                ClientSize = new Size(380, 290),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = EstiloUI.Blanco
            };

            var lblCat = EstiloUI.CrearEtiqueta("Categoría:");
            lblCat.Location = new Point(pad, 18);
            lblCat.AutoSize = true;

            var cmbCategoria = new ComboBox
            {
                Location = new Point(pad, 40),
                Size = new Size(w, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Regular)
            };
            cmbCategoria.Items.AddRange(CategoriasOperativas);
            cmbCategoria.SelectedIndex = 0;

            var lblConcepto = EstiloUI.CrearEtiqueta("Concepto / Descripción:");
            lblConcepto.Location = new Point(pad, 78);
            lblConcepto.AutoSize = true;

            var txtConcepto = new TextBox { Location = new Point(pad, 100), Size = new Size(w, 28) };
            EstiloUI.EstilizarEntrada(txtConcepto);
            EstiloUI.EstablecerPlaceholder(txtConcepto, "Ej. Pago de recibo de luz, bolsas...");

            var lblMonto = EstiloUI.CrearEtiqueta("Monto ($):");
            lblMonto.Location = new Point(pad, 138);
            lblMonto.AutoSize = true;

            var txtMonto = new TextBox { Location = new Point(pad, 160), Size = new Size(w, 28) };
            EstiloUI.EstilizarEntrada(txtMonto);
            EstiloUI.EstablecerPlaceholder(txtMonto, "0.00");

            var btnGuardar = new Button
            {
                Text = "Guardar gasto",
                Location = new Point(pad, 214),
                Size = new Size(160, 40),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x1E, 0x40, 0xAF),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnGuardar.FlatAppearance.BorderSize = 0;

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new Point(pad + 172, 214),
                Size = new Size(160, 40),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9),
                ForeColor = EstiloUI.FondoOscuro,
                Font = new Font(EstiloUI.FuenteBase, 9.5f, FontStyle.Bold)
            };
            btnCancelar.FlatAppearance.BorderSize = 1;
            btnCancelar.FlatAppearance.BorderColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
            btnCancelar.Click += (_, _) => frm.Close();

            btnGuardar.Click += (_, _) =>
            {
                string categoria = cmbCategoria.SelectedItem?.ToString() ?? "Otros";
                string concepto = txtConcepto.Text.Trim();
                string montoLimpio = txtMonto.Text.Replace("$", "").Trim();

                if (string.IsNullOrWhiteSpace(concepto))
                {
                    MessageBox.Show("Ingresa una descripción o concepto para el gasto.", "Datos incompletos",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtConcepto.Focus();
                    return;
                }

                bool montoValido =
                    decimal.TryParse(montoLimpio, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal monto) ||
                    decimal.TryParse(montoLimpio, NumberStyles.Any, CultureInfo.CurrentCulture, out monto);
                if (!montoValido || monto <= 0m)
                {
                    MessageBox.Show("Ingresa un monto válido mayor a $0.00.", "Monto inválido",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMonto.Focus();
                    return;
                }

                try
                {
                    using var conexion = ConexionDB.ObtenerConexion();
                    using var cmd = conexion.CreateCommand();
                    cmd.CommandText = @"
                        INSERT INTO Gastos (Fecha, Categoria, Concepto, Monto)
                        VALUES ($fecha, $categoria, $concepto, $monto);";
                    cmd.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("$categoria", categoria);
                    cmd.Parameters.AddWithValue("$concepto", concepto);
                    cmd.Parameters.AddWithValue("$monto", monto);
                    cmd.ExecuteNonQuery();

                    frm.Close();
                    CargarGastos();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar el gasto: " + ex.Message, "Caja Registradora",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            frm.Controls.AddRange(new Control[] { lblCat, cmbCategoria, lblConcepto, txtConcepto, lblMonto, txtMonto, btnGuardar, btnCancelar });
            frm.AcceptButton = btnGuardar;
            frm.CancelButton = btnCancelar;
            frm.Shown += (_, _) => txtConcepto.Focus();
            frm.ShowDialog(this);
        }

        private void BtnEliminar_Click(object? sender, EventArgs e)
        {
            var fila = dgvGastos.SelectedRows.Count > 0 ? dgvGastos.SelectedRows[0] : dgvGastos.CurrentRow;
            if (fila == null || fila.Cells["Id"].Value == null)
            {
                MessageBox.Show("Selecciona un gasto de la tabla para eliminarlo.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            long id = Convert.ToInt64(fila.Cells["Id"].Value);
            string concepto = fila.Cells["Concepto"].Value?.ToString() ?? "";
            decimal monto = Convert.ToDecimal(fila.Cells["Monto"].Value);
            string montoTexto = monto.ToString("C2", new CultureInfo("es-MX"));

            var confirmar = MessageBox.Show(
                $"¿Eliminar el gasto \"{concepto}\" por {montoTexto}?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirmar != DialogResult.Yes) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var cmd = conexion.CreateCommand();
                cmd.CommandText = "DELETE FROM Gastos WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
                CargarGastos();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar el gasto: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
