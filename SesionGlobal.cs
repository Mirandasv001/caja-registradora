namespace CajaRegistradora
{
    /// <summary>
    /// Información de la sesión del usuario autenticado, accesible globalmente.
    /// Un único usuario por defecto: sin distinción de roles ni permisos.
    /// </summary>
    public static class SesionGlobal
    {
        public static string NombreUsuario { get; set; } = string.Empty;
        public static bool HaySesionActiva => !string.IsNullOrEmpty(NombreUsuario);

        public static void CerrarSesion()
        {
            NombreUsuario = string.Empty;
        }
    }
}
