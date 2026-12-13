using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.ViewModels.Locales
{
    public class LocalFormVM
    {
        public int? Id { get; set; }

        [Required, StringLength(100)]
        public string Nombre { get; set; } = "";

        [StringLength(200)]
        public string? Direccion { get; set; }

        // Identity
        [Required, StringLength(50)]
        public string UserName { get; set; } = "";

        [StringLength(120), EmailAddress]
        public string? Email { get; set; }

        // Create: requerido. Edit: opcional (si viene vacío, no cambia)
        [StringLength(100)]
        public string? Password { get; set; }

        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        public string? PasswordConfirm { get; set; }
    }
}
