namespace Valentina_Clear.ViewModels.Usuarios
{
    public class UsuarioRowVM
    {
        public string Id { get; set; } = "";
        public string UserName { get; set; } = "";
        public string? Email { get; set; }
        public string Rol { get; set; } = "";
        public bool Activo { get; set; }
        public DateTime? UltimoAcceso { get; set; }

        /// <summary>Es la persona que está mirando la pantalla.</summary>
        public bool EsYo { get; set; }
    }
}
