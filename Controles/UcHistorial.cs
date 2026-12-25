using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace CajaRegistradora.Controles
{
    /// <summary>Historial de ventas: lista de ventas realizadas con opción de ver el detalle de productos de cada venta.</summary>
    public class UcHistorial : UserControl
    {
        private Panel panelEncabezado = null!;
        private Label lblTitulo = null!;
        private DataGridView dgvVentas = null!;
        private Button btnRefrescar = null!;
        private Button btnVerDetalle = null!;

        public UcHistorial()
        {
            ConstruirInterfaz();

            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvVentas, true, null);

            btnRefrescar.Click += (_, _) => CargarVentas();
            btnVerDetalle.Click += BtnVerDetalle_Click;
            dgvVentas.CellDoubleClick += (_, _) => BtnVerDetalle_Click(null, EventArgs.Empty);

            this.Load += (_, _) => CargarVentas();
        }

        private void ConstruirInterfaz()
        {
            BackColor = Color.FromArgb(0xF1, 0xF5, 0xF9);
            Padding = new Padding(20);
            Size = new Size(980, 600);

            // Panel contenedor blanco con borde suave
            var panelContenedor = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(15)
            };
            Controls.Add(panelContenedor);

            // Panel encabezado (dentro del contenedor)
            panelEncabezado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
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

            btnRefrescar = new Button
            {
                Text = "Refrescar",
                Size = new Size(115, 34),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = EstiloUI.FondoOscuro,
                ForeColor = EstiloUI.Blanco,
                Font = EstiloUI.Etiqueta(),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnRefrescar.FlatAppearance.BorderSize = 0;
            btnRefrescar.Click += (_, _) => CargarVentas();
            panelEncabezado.Controls.Add(btnRefrescar);

            // DataGridView de ventas (dentro del contenedor)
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

            // Definir columnas explícitamente para evitar DataGridViewImageColumn por autogeneración
            var colFecha = new DataGridViewTextBoxColumn
            {
                Name = "Fecha",
                HeaderText = "Fecha y Hora",
                DataPropertyName = "Fecha",
                FillWeight = 20,
                ReadOnly = true,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft }
            };
            var colId = new DataGridViewTextBoxColumn
            {
                Name = "Id",
                HeaderText = "Id",
                DataPropertyName = "Id",
                Visible = false,
                ReadOnly = true
            };
            var colTotal = new DataGridViewTextBoxColumn
            {
                Name = "Total",
                HeaderText = "Total Venta",
                DataPropertyName = "Total",
                FillWeight = 15,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            var colPagaCon = new DataGridViewTextBoxColumn
            {
                Name = "PagaCon",
                HeaderText = "Monto Recibido",
                DataPropertyName = "Paga con",
                FillWeight = 15,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            var colVuelto = new DataGridViewTextBoxColumn
            {
                Name = "Vuelto",
                HeaderText = "Cambio / Vuelto",
                DataPropertyName = "Vuelto",
                FillWeight = 15,
                DefaultCellStyle = { Format = "C2", Alignment = DataGridViewContentAlignment.MiddleRight },
                ReadOnly = true
            };
            dgvVentas.Columns.AddRange(colId, colFecha, colTotal, colPagaCon, colVuelto);

            // Botón inferior (dentro del contenedor)
            var panelPie = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = EstiloUI.Blanco
            };
            panelContenedor.Controls.Add(panelPie);

            btnVerDetalle = new Button
            {
                Text = "Ver Detalle de Venta",
                Size = new Size(190, 38),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0x14, 0x28, 0x4B),
                ForeColor = EstiloUI.Blanco,
                Font = new Font(EstiloUI.FuenteBase, 10f, FontStyle.Bold)
            };
            btnVerDetalle.FlatAppearance.BorderSize = 0;
            panelPie.Controls.Add(btnVerDetalle);

            // Asegurar que el DataGridView quede por encima del panel superior
            dgvVentas.BringToFront();

            // Reposicionar botones después del layout inicial
            this.Load += (_, _) =>
            {
                btnRefrescar.Location = new Point(panelEncabezado.Width - btnRefrescar.Width - 15, 14);
                btnVerDetalle.Location = new Point((panelPie.Width - btnVerDetalle.Width) / 2, 8);
            };
            this.Resize += (_, _) =>
            {
                btnRefrescar.Location = new Point(panelEncabezado.Width - btnRefrescar.Width - 15, 14);
                btnVerDetalle.Location = new Point((panelPie.Width - btnVerDetalle.Width) / 2, 8);
            };
        }

        public void Actualizar() => CargarVentas();

        private void CargarVentas()
        {
            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var comando = conexion.CreateCommand();
                comando.CommandText = @"
                    SELECT Id,
                           strftime('%d/%m/%Y %H:%M', Fecha) AS Fecha,
                           Total          AS Total,
                           MontoRecibido  AS 'Paga con',
                           Vuelto         AS Vuelto
                    FROM Ventas
                    ORDER BY Fecha DESC;";

                var tabla = new DataTable();
                using (var lector = comando.ExecuteReader())
                    tabla.Load(lector);

                dgvVentas.DataSource = tabla;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar el historial: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnVerDetalle_Click(object? sender, EventArgs? e)
        {
            if (dgvVentas.CurrentRow == null || dgvVentas.CurrentRow.Cells["Id"].Value == null) return;

            long ventaId = Convert.ToInt64(dgvVentas.CurrentRow.Cells["Id"].Value);
            string fecha = dgvVentas.CurrentRow.Cells["Fecha"].Value?.ToString() ?? "";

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

            var lblTotal = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 12, 0),
                Font = EstiloUI.Subtitulo(),
                ForeColor = EstiloUI.FondoOscuro
            };
            decimal totalDetalle = 0;
            foreach (DataRow fila in tabla.Rows)
                totalDetalle += Convert.ToDecimal(fila["Subtotal"]);
            lblTotal.Text = $"Total: {totalDetalle.ToString("C2", new CultureInfo("es-MX"))}";

            var btnCerrar = new Button
            {
                Text = "Cerrar",
                DialogResult = DialogResult.OK,
                Location = new Point(frmDetalle.Width - 100, frmDetalle.Height - 60),
                Size = new Size(80, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            EstiloUI.EstilizarBotonSecundario(btnCerrar);

            frmDetalle.Controls.Add(dgv);
            frmDetalle.Controls.Add(lblTotal);
            frmDetalle.Controls.Add(btnCerrar);
            frmDetalle.AcceptButton = btnCerrar;
            frmDetalle.ShowDialog(this);
        }
    }
}
