using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.ViewModels.Usuarios
{
    /// <summary>Los mensajes de validación los ve la dueña: van en español y sin tecnicismos.</summary>
    public class UsuarioFormVM
    {
        /// <summary>Null al crear.</summary>
        public string? Id { get; set; }

        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [StringLength(50, ErrorMessage = "El nombre de usuario puede tener hasta 50 caracteres.")]
        public string UserName { get; set; } = "";

        [StringLength(120, ErrorMessage = "El email puede tener hasta 120 caracteres.")]
        [EmailAddress(ErrorMessage = "El email no es válido.")]
        public string? Email { get; set; }

        /// <summary>Roles.Admin o Roles.Usuario.</summary>
        [Required(ErrorMessage = "Elegí un perfil.")]
        public string Rol { get; set; } = "";

        /// <summary>Al crear es obligatoria. Al editar, vacía = no se cambia.</summary>
        [StringLength(100, ErrorMessage = "La contraseña puede tener hasta 100 caracteres.")]
        public string? Password { get; set; }

        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        public string? PasswordConfirm { get; set; }
    }
}
