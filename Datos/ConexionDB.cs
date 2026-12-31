using Microsoft.Data.Sqlite;

namespace CajaRegistradora
{
    /// <summary>
    /// Capa de acceso a datos (SQLite). Crea la base 'ventas.db' en %APPDATA%\CajaRegistradora
    /// y las tablas del sistema (Productos, Ventas, DetalleVentas) al arrancar.
    /// </summary>
    public static class ConexionDB
    {
        public static string RutaBaseDatos { get; }
        public static string CadenaConexion { get; }

        static ConexionDB()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string carpeta = Path.Combine(appData, "CajaRegistradora");
            Directory.CreateDirectory(carpeta);
            RutaBaseDatos = Path.Combine(carpeta, "ventas.db");

            CadenaConexion = new SqliteConnectionStringBuilder
            {
                DataSource = RutaBaseDatos,
                Mode = SqliteOpenMode.ReadWriteCreate
            }.ToString();
        }

        public static SqliteConnection ObtenerConexion()
        {
            var conexion = new SqliteConnection(CadenaConexion);
            conexion.Open();
            return conexion;
        }

        public static void Inicializar()
        {
            using var conexion = ObtenerConexion();
            CrearTablas(conexion);
        }

        private static void CrearTablas(SqliteConnection conexion)
        {
            const string sqlProductos = @"
                CREATE TABLE IF NOT EXISTS Productos (
                    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    Codigo      TEXT NOT NULL UNIQUE,
                    Nombre      TEXT NOT NULL,
                    Precio      REAL NOT NULL CHECK(Precio > 0),
                    Stock       INTEGER NOT NULL DEFAULT 0,
                    Activo      INTEGER NOT NULL DEFAULT 1
                );";

            const string sqlVentas = @"
                CREATE TABLE IF NOT EXISTS Ventas (
                    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                    Fecha          TEXT NOT NULL,
                    Total          REAL NOT NULL,
                    MontoRecibido  REAL NOT NULL,
                    Vuelto         REAL NOT NULL
                );";

            const string sqlDetalleVentas = @"
                CREATE TABLE IF NOT EXISTS DetalleVentas (
                    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                    VentaId        INTEGER NOT NULL,
                    ProductoId     INTEGER NOT NULL,
                    Cantidad       INTEGER NOT NULL,
                    PrecioUnitario REAL NOT NULL,
                    Subtotal       REAL NOT NULL,
                    FOREIGN KEY (VentaId)   REFERENCES Ventas(Id),
                    FOREIGN KEY (ProductoId) REFERENCES Productos(Id)
                );";

            const string sqlUsuarios = @"
                CREATE TABLE IF NOT EXISTS Usuarios (
                    Id                 INTEGER PRIMARY KEY AUTOINCREMENT,
                    NombreUsuario      TEXT NOT NULL UNIQUE,
                    PasswordHash       TEXT NOT NULL,
                    Salt               TEXT NOT NULL,
                    FechaActualizacion TEXT NOT NULL
                );";

            const string sqlGastos = @"
                CREATE TABLE IF NOT EXISTS Gastos (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    Fecha     TEXT NOT NULL,
                    Categoria TEXT NOT NULL,
                    Concepto  TEXT NOT NULL,
                    Monto     REAL NOT NULL CHECK(Monto > 0)
                );";

            const string sqlFiados = @"
                CREATE TABLE IF NOT EXISTS Fiados (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    Cliente   TEXT NOT NULL,
                    Fecha     TEXT NOT NULL,
                    Total     REAL NOT NULL CHECK(Total > 0),
                    Detalle   TEXT NOT NULL DEFAULT '',
                    Pagado    INTEGER NOT NULL DEFAULT 0,
                    FechaPago TEXT NULL,
                    VentaId   INTEGER NULL
                );";

            const string sqlDetalleFiados = @"
                CREATE TABLE IF NOT EXISTS DetalleFiados (
                    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                    FiadoId        INTEGER NOT NULL,
                    ProductoId     INTEGER NOT NULL,
                    Cantidad       INTEGER NOT NULL,
                    PrecioUnitario REAL NOT NULL,
                    Subtotal       REAL NOT NULL,
                    FOREIGN KEY (FiadoId)    REFERENCES Fiados(Id),
                    FOREIGN KEY (ProductoId) REFERENCES Productos(Id)
                );";

            using (var cmd = conexion.CreateCommand())
            {
                cmd.CommandText = sqlProductos + sqlVentas + sqlDetalleVentas + sqlUsuarios + sqlGastos + sqlFiados + sqlDetalleFiados;
                cmd.ExecuteNonQuery();
            }

            RepositorioUsuarios.AsegurarUsuarioInicial(conexion);

            using var indiceProd = conexion.CreateCommand();
            indiceProd.CommandText = "CREATE INDEX IF NOT EXISTS IX_Productos_Codigo ON Productos(Codigo);";
            indiceProd.ExecuteNonQuery();

            using var indiceActivo = conexion.CreateCommand();
            indiceActivo.CommandText = "CREATE INDEX IF NOT EXISTS IX_Productos_Activo ON Productos(Activo);";
            indiceActivo.ExecuteNonQuery();

            using var indiceVentaFecha = conexion.CreateCommand();
            indiceVentaFecha.CommandText = "CREATE INDEX IF NOT EXISTS IX_Ventas_Fecha ON Ventas(Fecha);";
            indiceVentaFecha.ExecuteNonQuery();

            using var indiceGastoFecha = conexion.CreateCommand();
            indiceGastoFecha.CommandText = "CREATE INDEX IF NOT EXISTS IX_Gastos_Fecha ON Gastos(Fecha);";
            indiceGastoFecha.ExecuteNonQuery();

            using var indiceFiadoPagado = conexion.CreateCommand();
            indiceFiadoPagado.CommandText = "CREATE INDEX IF NOT EXISTS IX_Fiados_Pagado ON Fiados(Pagado);";
            indiceFiadoPagado.ExecuteNonQuery();

            // Liberar códigos de productos eliminados (Activo = 0) sin romper el historial de ventas ni fiados
            using var cmdPurga = conexion.CreateCommand();
            cmdPurga.CommandText = @"
                DELETE FROM Productos
                WHERE Activo = 0
                  AND Id NOT IN (SELECT DISTINCT ProductoId FROM DetalleVentas)
                  AND Id NOT IN (SELECT DISTINCT ProductoId FROM DetalleFiados);
                UPDATE Productos
                SET Codigo = Codigo || '__del_' || Id
                WHERE Activo = 0
                  AND Codigo NOT LIKE '%__del_%';";
            cmdPurga.ExecuteNonQuery();

            // Insertar catálogo base adicional si aún no existe
            using var cmdSeed = conexion.CreateCommand();
            cmdSeed.CommandText = @"
                INSERT OR IGNORE INTO Productos (Codigo, Nombre, Precio, Stock, Activo) VALUES
                    ('0002', 'Powerade 600 ml', 1.25, 15, 1),
                    ('0009', 'Raptor Energy 500 ml', 1.25, 18, 1),
                    ('0011', 'Agua Cristal 600 ml', 0.60, 30, 1),
                    ('0012', 'Jugo del Valle 413 ml', 0.85, 20, 1),
                    ('0013', 'Kolashampan 500 ml', 0.75, 24, 1),
                    ('0014', 'Pepsi 1.5 L', 1.40, 15, 1),
                    ('0015', 'Doritos Nacho', 0.65, 25, 1),
                    ('0016', 'Tortrix Limón', 0.25, 40, 1),
                    ('0017', 'Galletas Oreo (paquete)', 0.60, 20, 1),
                    ('0018', 'Pan Dulce (pieza)', 0.25, 30, 1);";
            cmdSeed.ExecuteNonQuery();
        }
    }
}
