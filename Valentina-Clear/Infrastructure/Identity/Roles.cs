namespace Valentina_Clear.Infrastructure.Identity
{
    /// <summary>
    /// Perfiles del sistema (F-01).
    /// Admin = la dueña: además de todo lo del negocio, administra usuarios y ve el historial.
    /// Usuario = la cuenta del local que usa la empleada.
    /// </summary>
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Usuario = "Usuario";

        public static readonly string[] Todos = { Admin, Usuario };

        /// <summary>Nombre para mostrar en pantalla.</summary>
        public static string Mostrar(string? rol) => rol switch
        {
            Admin => "Dueña",
            Usuario => "Local",
            _ => "Sin perfil"
        };
    }
}
