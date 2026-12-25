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

            using (var cmd = conexion.CreateCommand())
            {
                cmd.CommandText = sqlProductos + sqlVentas + sqlDetalleVentas;
                cmd.ExecuteNonQuery();
            }

            using var indiceProd = conexion.CreateCommand();
            indiceProd.CommandText = "CREATE INDEX IF NOT EXISTS IX_Productos_Codigo ON Productos(Codigo);";
            indiceProd.ExecuteNonQuery();

            using var indiceActivo = conexion.CreateCommand();
            indiceActivo.CommandText = "CREATE INDEX IF NOT EXISTS IX_Productos_Activo ON Productos(Activo);";
            indiceActivo.ExecuteNonQuery();

            using var indiceVentaFecha = conexion.CreateCommand();
            indiceVentaFecha.CommandText = "CREATE INDEX IF NOT EXISTS IX_Ventas_Fecha ON Ventas(Fecha);";
            indiceVentaFecha.ExecuteNonQuery();
        }
    }
}
