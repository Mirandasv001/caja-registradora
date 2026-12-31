using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace CajaRegistradora.Controles
{
    /// <summary>
    /// Gestión de productos (catálogo): CRUD completo con búsqueda en tiempo real,
    /// validaciones y activación/desactivación lógica.
    /// </summary>
    public class UcProductos : UserControl
    {
        private const string ColOculta = "_Oculta";
        private DataTable _datosProductos = new();
        private DataView _vistaFiltrada;

        private Panel panelEncabezado = null!;
        private Label lblTitulo = null!;
        private Panel panelBusqueda = null!;
        private TextBox txtBuscar = null!;
        private Label lblContador = null!;
        private DataGridView dgvProductos = null!;
        private Panel panelFormulario = null!;
        private TextBox txtCodigo = null!;
        private TextBox txtNombre = null!;
        private TextBox txtPrecio = null!;
        private TextBox txtStock = null!;
        private CheckBox chkActivo = null!;
        private Button btnGuardar = null!;
        private Button btnNuevo = null!;
        private Button btnEliminar = null!;
        private Button btnCancelar = null!;

        private int idSeleccionado = 0;
        private bool modoEdicion = false;

        public UcProductos()
        {
            ConstruirInterfaz();

            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(dgvProductos, true, null);

            _vistaFiltrada = new DataView(_datosProductos);

            txtBuscar.TextChanged += (_, _) => AplicarFiltro(txtBuscar.Text.Trim());
            dgvProductos.CellClick += DgvProductos_CellClick;
            btnGuardar.Click += BtnGuardar_Click;
            btnNuevo.Click += BtnNuevo_Click;
            btnEliminar.Click += BtnEliminar_Click;
            btnCancelar.Click += (_, _) => LimpiarCampos();

            this.Load += (_, _) => CargarProductos();
        }

        private void ConstruirInterfaz()
        {
            BackColor = EstiloUI.FondoPergamino;
            Size = new Size(980, 600);

            panelEncabezado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = EstiloUI.Blanco,
                Padding = new Padding(16, 10, 16, 10)
            };
            lblTitulo = new Label
            {
                Text = "Catálogo de Productos",
                Font = EstiloUI.TituloSeccion(),
                ForeColor = EstiloUI.TextoOscuro,
                AutoSize = true,
                Location = new Point(16, 14)
            };
            panelEncabezado.Controls.Add(lblTitulo);
            Controls.Add(panelEncabezado);

            panelBusqueda = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(16, 8, 16, 8)
            };
            var lblBuscar = EstiloUI.CrearEtiqueta("Buscar producto:");
            lblBuscar.Location = new Point(0, 14);
            lblBuscar.AutoSize = true;
            panelBusqueda.Controls.Add(lblBuscar);

            txtBuscar = new TextBox
            {
                Location = new Point(150, 10),
                Size = new Size(340, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            EstiloUI.EstilizarEntrada(txtBuscar);
            EstiloUI.EstablecerPlaceholder(txtBuscar, "Código o nombre del producto...");
            panelBusqueda.Controls.Add(txtBuscar);

            lblContador = new Label
            {
                Text = "0 producto(s)",
                Font = EstiloUI.Etiqueta(),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(510, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            panelBusqueda.Controls.Add(lblContador);
            Controls.Add(panelBusqueda);

            dgvProductos = new DataGridView
            {
                Dock = DockStyle.Fill,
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
                RowHeadersWidth = 51,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            Controls.Add(dgvProductos);

            panelFormulario = new Panel
            {
                Location = new Point(640, 124),
                Size = new Size(320, 460),
                BackColor = EstiloUI.Blanco,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            Controls.Add(panelFormulario);
            panelFormulario.BringToFront();

            int y = 16;
            void AgregarCampo(Label lbl, Control ctrl, int altoCtrl = 27, int esp = 10)
            {
                lbl.Location = new Point(12, y);
                lbl.AutoSize = true;
                panelFormulario.Controls.Add(lbl);
                ctrl.Location = new Point(12, y + 20);
                ctrl.Size = new Size(panelFormulario.Width - 24, altoCtrl);
                panelFormulario.Controls.Add(ctrl);
                y += 20 + altoCtrl + esp;
            }

            var lblTituloForm = new Label
            {
                Text = "Producto",
                Font = EstiloUI.Subtitulo(),
                ForeColor = EstiloUI.FondoOscuro,
                Location = new Point(12, 12),
                AutoSize = true
            };
            panelFormulario.Controls.Add(lblTituloForm);
            y = 48;

            var lblCodigo = EstiloUI.CrearEtiqueta("Código (SKU):");
            txtCodigo = new TextBox();
            EstiloUI.EstilizarEntrada(txtCodigo);
            EstiloUI.EstablecerPlaceholder(txtCodigo, "Ej. A001");
            AgregarCampo(lblCodigo, txtCodigo);

            var lblNombre = EstiloUI.CrearEtiqueta("Nombre:");
            txtNombre = new TextBox();
            EstiloUI.EstilizarEntrada(txtNombre);
            EstiloUI.EstablecerPlaceholder(txtNombre, "Nombre del producto");
            AgregarCampo(lblNombre, txtNombre);

            var lblPrecio = EstiloUI.CrearEtiqueta("Precio:");
            txtPrecio = new TextBox();
            EstiloUI.EstilizarEntrada(txtPrecio);
            EstiloUI.EstablecerPlaceholder(txtPrecio, "0.00");
            AgregarCampo(lblPrecio, txtPrecio);

            var lblStock = EstiloUI.CrearEtiqueta("Stock:");
            txtStock = new TextBox();
            EstiloUI.EstilizarEntrada(txtStock);
            EstiloUI.EstablecerPlaceholder(txtStock, "0");
            AgregarCampo(lblStock, txtStock);

            chkActivo = new CheckBox
            {
                Text = "Activo",
                Checked = true,
                Location = new Point(12, y),
                AutoSize = true,
                Font = EstiloUI.Etiqueta(),
                ForeColor = EstiloUI.TextoOscuro
            };
            panelFormulario.Controls.Add(chkActivo);
            y += 34;

            btnGuardar = new Button { Text = "Guardar", Location = new Point(12, y), Size = new Size(100, 36) };
            EstiloUI.EstilizarBotonPrimario(btnGuardar);
            panelFormulario.Controls.Add(btnGuardar);

            btnNuevo = new Button { Text = "Nuevo", Location = new Point(122, y), Size = new Size(90, 36) };
            EstiloUI.EstilizarBotonSecundario(btnNuevo);
            panelFormulario.Controls.Add(btnNuevo);

            btnEliminar = new Button { Text = "Desactivar", Location = new Point(218, y), Size = new Size(90, 36), BackColor = Color.IndianRed, ForeColor = EstiloUI.Blanco };
            btnEliminar.FlatStyle = FlatStyle.Flat;
            btnEliminar.FlatAppearance.BorderSize = 0;
            btnEliminar.Cursor = Cursors.Hand;
            panelFormulario.Controls.Add(btnEliminar);
            y += 46;

            btnCancelar = new Button { Text = "Cancelar", Location = new Point(12, y), Size = new Size(300, 32) };
            EstiloUI.EstilizarBotonSecundario(btnCancelar);
            panelFormulario.Controls.Add(btnCancelar);

            var btnAgregar = new Button
            {
                Text = "+ Agregar Producto",
                Location = new Point(panelBusqueda.Width - 150, 12),
                Size = new Size(140, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand,
                BackColor = EstiloUI.Acento,
                ForeColor = EstiloUI.Blanco,
                FlatStyle = FlatStyle.Flat,
                Font = EstiloUI.BotonPrincipal()
            };
            btnAgregar.FlatAppearance.BorderSize = 0;
            btnAgregar.Click += (_, _) => AbrirFormularioProducto();
            panelBusqueda.Controls.Add(btnAgregar);
        }

        public void Actualizar() => CargarProductos();

        private void CargarProductos()
        {
            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var comando = conexion.CreateCommand();
                comando.CommandText = @"
                    SELECT Id,
                           Codigo   AS Código,
                           Nombre   AS Producto,
                           Precio   AS Precio,
                           Stock    AS Stock,
                           CASE WHEN Activo = 1 THEN 'Activo' ELSE 'Inactivo' END AS Estado
                    FROM Productos
                    ORDER BY Nombre;";

                var tabla = new DataTable();
                using (var lector = comando.ExecuteReader())
                    tabla.Load(lector);

                tabla.Columns.Add(ColOculta, typeof(string));
                foreach (DataRow fila in tabla.Rows)
                {
                    string codigo = fila["Código"]?.ToString() ?? "";
                    string nombre = fila["Producto"]?.ToString() ?? "";
                    fila[ColOculta] = EstiloUI.RemoverTildes(codigo + " " + nombre).ToLowerInvariant();
                }

                _datosProductos = tabla;
                _vistaFiltrada = new DataView(_datosProductos);
                dgvProductos.DataSource = _vistaFiltrada;
                if (dgvProductos.Columns.Contains(ColOculta))
                    dgvProductos.Columns[ColOculta]!.Visible = false;
                if (dgvProductos.Columns.Contains("Id"))
                    dgvProductos.Columns["Id"]!.Visible = false;

                AjustarColumnas();
                lblContador.Text = $"{_vistaFiltrada.Count:N0} producto(s)";

                if (txtBuscar.Text.Length > 0)
                    AplicarFiltro(txtBuscar.Text.Trim());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar productos: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AjustarColumnas()
        {
            if (dgvProductos.Columns["Producto"] != null)
                dgvProductos.Columns["Producto"]!.FillWeight = 40;
            if (dgvProductos.Columns["Precio"] != null)
                dgvProductos.Columns["Precio"]!.DefaultCellStyle.Format = "C2";
            if (dgvProductos.Columns["Estado"] != null)
                dgvProductos.Columns["Estado"]!.FillWeight = 15;
        }

        private void AplicarFiltro(string texto)
        {
            if (texto.Length == 0)
            {
                _vistaFiltrada.RowFilter = string.Empty;
            }
            else
            {
                string termino = EstiloUI.RemoverTildes(texto).ToLowerInvariant()
                    .Replace("[", "[[]").Replace("*", "[*]").Replace("'", "''");
                _vistaFiltrada.RowFilter = $"[{ColOculta}] LIKE '%{termino}%'";
            }
            lblContador.Text = $"{_vistaFiltrada.Count:N0} producto(s)";
        }

        private void DgvProductos_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var fila = dgvProductos.Rows[e.RowIndex];
            idSeleccionado = Convert.ToInt32(fila.Cells["Id"].Value);
            txtCodigo.Text = fila.Cells["Código"].Value?.ToString() ?? "";
            txtNombre.Text = fila.Cells["Producto"].Value?.ToString() ?? "";
            txtPrecio.Text = fila.Cells["Precio"].Value?.ToString() ?? "";
            txtStock.Text = fila.Cells["Stock"].Value?.ToString() ?? "";
            chkActivo.Checked = string.Equals(fila.Cells["Estado"].Value?.ToString(), "Activo", StringComparison.OrdinalIgnoreCase);
            modoEdicion = true;
            AbrirFormularioProducto();
        }

        private void AbrirFormularioProducto()
        {
            panelFormulario.Visible = true;
            panelFormulario.BringToFront();
            if (modoEdicion && idSeleccionado > 0)
                txtNombre.Focus();
            else
                txtCodigo.Focus();
        }

        private void BtnNuevo_Click(object sender, EventArgs e)
        {
            idSeleccionado = 0;
            modoEdicion = false;
            LimpiarCampos();
            panelFormulario.Visible = true;
            panelFormulario.BringToFront();
            txtCodigo.Focus();
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!ValidarFormulario()) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                string codigo = txtCodigo.Text.Trim();
                string nombre = txtNombre.Text.Trim();
                // El precio ya fue validado en ValidarFormulario() con esta misma función.
                Moneda.IntentarParsearMonto(txtPrecio.Text, out decimal precio);
                int stock = string.IsNullOrWhiteSpace(txtStock.Text) ? 0 : int.Parse(txtStock.Text.Trim());
                int activo = chkActivo.Checked ? 1 : 0;

                if (modoEdicion && idSeleccionado > 0)
                {
                    using var cmd = conexion.CreateCommand();
                    cmd.CommandText = @"
                        UPDATE Productos SET Codigo=$codigo, Nombre=$nombre, Precio=$precio,
                                             Stock=$stock, Activo=$activo WHERE Id=$id;";
                    cmd.Parameters.AddWithValue("$codigo", codigo);
                    cmd.Parameters.AddWithValue("$nombre", nombre);
                    cmd.Parameters.AddWithValue("$precio", precio);
                    cmd.Parameters.AddWithValue("$stock", stock);
                    cmd.Parameters.AddWithValue("$activo", activo);
                    cmd.Parameters.AddWithValue("$id", idSeleccionado);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Producto actualizado correctamente.", "Caja Registradora",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    using var cmd = conexion.CreateCommand();
                    cmd.CommandText = @"
                        INSERT INTO Productos (Codigo, Nombre, Precio, Stock, Activo)
                        VALUES ($codigo, $nombre, $precio, $stock, $activo);";
                    cmd.Parameters.AddWithValue("$codigo", codigo);
                    cmd.Parameters.AddWithValue("$nombre", nombre);
                    cmd.Parameters.AddWithValue("$precio", precio);
                    cmd.Parameters.AddWithValue("$stock", stock);
                    cmd.Parameters.AddWithValue("$activo", activo);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Producto registrado correctamente.", "Caja Registradora",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LimpiarCampos();
                CargarProductos();
                panelFormulario.Visible = false;
            }
            catch (SqliteException ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Ya existe un producto con ese código. Use otro código.", "Código duplicado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCodigo.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar el producto: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnEliminar_Click(object sender, EventArgs e)
        {
            if (idSeleccionado <= 0)
            {
                MessageBox.Show("Seleccione un producto de la tabla.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var resultado = MessageBox.Show(
                "¿Desactivar este producto? No se eliminará físicamente, solo se ocultará del catálogo.",
                "Desactivar producto", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (resultado != DialogResult.Yes) return;

            try
            {
                using var conexion = ConexionDB.ObtenerConexion();
                using var cmd = conexion.CreateCommand();
                cmd.CommandText = "UPDATE Productos SET Activo=0 WHERE Id=$id;";
                cmd.Parameters.AddWithValue("$id", idSeleccionado);
                cmd.ExecuteNonQuery();
                MessageBox.Show("Producto desactivado correctamente.", "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LimpiarCampos();
                CargarProductos();
                panelFormulario.Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al desactivar el producto: " + ex.Message, "Caja Registradora",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidarFormulario()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
                return Notificar("El nombre es obligatorio.", txtNombre);
            if (string.IsNullOrWhiteSpace(txtCodigo.Text))
                return Notificar("El código es obligatorio.", txtCodigo);
            if (!Moneda.IntentarParsearMonto(txtPrecio.Text, out decimal precio) || precio <= 0)
                return Notificar("El precio debe ser mayor a 0.", txtPrecio);
            if (!string.IsNullOrWhiteSpace(txtStock.Text) && !int.TryParse(txtStock.Text.Trim(), out _))
                return Notificar("El stock debe ser un número entero.", txtStock);
            return true;
        }

        private static bool Notificar(string mensaje, Control control)
        {
            MessageBox.Show(mensaje, "Datos incompletos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            control.Focus();
            return false;
        }

        private void LimpiarCampos()
        {
            idSeleccionado = 0;
            modoEdicion = false;
            txtCodigo.Clear();
            txtNombre.Clear();
            txtPrecio.Clear();
            txtStock.Clear();
            chkActivo.Checked = true;
            dgvProductos.ClearSelection();
            txtCodigo.Focus();
        }
    }
}
