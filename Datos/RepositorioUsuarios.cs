using System;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace CajaRegistradora
{
    /// <summary>
    /// Gestión segura de usuarios y contraseñas en SQLite usando PBKDF2-SHA256 con salt aleatorio.
    /// </summary>
    public static class RepositorioUsuarios
    {
        private const int SaltBytes = 16;
        private const int HashBytes = 32;
        private const int Iteraciones = 100_000;
        public const int LongitudMinimaPassword = 4;

        public static void AsegurarUsuarioInicial(SqliteConnection conexion)
        {
            using var cmdCount = conexion.CreateCommand();
            cmdCount.CommandText = "SELECT COUNT(*) FROM Usuarios;";
            long total = Convert.ToInt64(cmdCount.ExecuteScalar());
            if (total > 0) return;

            var (hash, salt) = GenerarHash("1234");
            using var cmdInsert = conexion.CreateCommand();
            cmdInsert.CommandText = @"
                INSERT INTO Usuarios (NombreUsuario, PasswordHash, Salt, FechaActualizacion)
                VALUES ($usuario, $hash, $salt, $fecha);";
            cmdInsert.Parameters.AddWithValue("$usuario", "admin");
            cmdInsert.Parameters.AddWithValue("$hash", hash);
            cmdInsert.Parameters.AddWithValue("$salt", salt);
            cmdInsert.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            cmdInsert.ExecuteNonQuery();
        }

        public static bool ValidarCredenciales(string nombreUsuario, string password, out string usuarioReal)
        {
            usuarioReal = string.Empty;
            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrEmpty(password))
                return false;

            using var conexion = ConexionDB.ObtenerConexion();
            using var cmd = conexion.CreateCommand();
            cmd.CommandText = @"
                SELECT NombreUsuario, PasswordHash, Salt
                FROM Usuarios
                WHERE LOWER(NombreUsuario) = LOWER($usuario)
                LIMIT 1;";
            cmd.Parameters.AddWithValue("$usuario", nombreUsuario.Trim());

            using var lector = cmd.ExecuteReader();
            if (!lector.Read()) return false;

            string dbUsuario = lector.GetString(0);
            string dbHash = lector.GetString(1);
            string dbSalt = lector.GetString(2);

            if (!VerificarPassword(password, dbHash, dbSalt))
                return false;

            usuarioReal = dbUsuario;
            return true;
        }

        public static bool CambiarPassword(
            string nombreUsuario,
            string passwordActual,
            string passwordNueva,
            out string mensajeError)
        {
            mensajeError = string.Empty;

            if (string.IsNullOrWhiteSpace(nombreUsuario))
            {
                mensajeError = "No hay un usuario activo en la sesión.";
                return false;
            }

            if (string.IsNullOrEmpty(passwordActual))
            {
                mensajeError = "Ingresa tu contraseña actual.";
                return false;
            }

            if (string.IsNullOrEmpty(passwordNueva) || passwordNueva.Length < LongitudMinimaPassword)
            {
                mensajeError = $"La nueva contraseña debe tener al menos {LongitudMinimaPassword} caracteres.";
                return false;
            }

            if (passwordActual == passwordNueva)
            {
                mensajeError = "La nueva contraseña no puede ser igual a la actual.";
                return false;
            }

            using var conexion = ConexionDB.ObtenerConexion();
            long usuarioId;
            string dbHash;
            string dbSalt;

            using (var cmdBuscar = conexion.CreateCommand())
            {
                cmdBuscar.CommandText = @"
                    SELECT Id, PasswordHash, Salt
                    FROM Usuarios
                    WHERE LOWER(NombreUsuario) = LOWER($usuario)
                    LIMIT 1;";
                cmdBuscar.Parameters.AddWithValue("$usuario", nombreUsuario.Trim());

                using var lector = cmdBuscar.ExecuteReader();
                if (!lector.Read())
                {
                    mensajeError = "No se encontró el usuario en la base de datos.";
                    return false;
                }

                usuarioId = lector.GetInt64(0);
                dbHash = lector.GetString(1);
                dbSalt = lector.GetString(2);
            }

            if (!VerificarPassword(passwordActual, dbHash, dbSalt))
            {
                mensajeError = "La contraseña actual es incorrecta.";
                return false;
            }

            var (nuevoHash, nuevoSalt) = GenerarHash(passwordNueva);
            using (var cmdActualizar = conexion.CreateCommand())
            {
                cmdActualizar.CommandText = @"
                    UPDATE Usuarios
                    SET PasswordHash = $hash,
                        Salt = $salt,
                        FechaActualizacion = $fecha
                    WHERE Id = $id;";
                cmdActualizar.Parameters.AddWithValue("$hash", nuevoHash);
                cmdActualizar.Parameters.AddWithValue("$salt", nuevoSalt);
                cmdActualizar.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmdActualizar.Parameters.AddWithValue("$id", usuarioId);
                cmdActualizar.ExecuteNonQuery();
            }

            return true;
        }

        public static string? ObtenerUltimaActualizacion(string nombreUsuario)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario)) return null;

            using var conexion = ConexionDB.ObtenerConexion();
            using var cmd = conexion.CreateCommand();
            cmd.CommandText = @"
                SELECT FechaActualizacion
                FROM Usuarios
                WHERE LOWER(NombreUsuario) = LOWER($usuario)
                LIMIT 1;";
            cmd.Parameters.AddWithValue("$usuario", nombreUsuario.Trim());
            return cmd.ExecuteScalar() as string;
        }

        private static (string Hash, string Salt) GenerarHash(string password)
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltBytes);
            byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                Iteraciones,
                HashAlgorithmName.SHA256,
                HashBytes);
            return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
        }

        private static bool VerificarPassword(string password, string hashBase64, string saltBase64)
        {
            try
            {
                byte[] saltBytes = Convert.FromBase64String(saltBase64);
                byte[] hashEsperado = Convert.FromBase64String(hashBase64);
                byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    saltBytes,
                    Iteraciones,
                    HashAlgorithmName.SHA256,
                    hashEsperado.Length);
                return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
            }
            catch
            {
                return false;
            }
        }
    }
}
