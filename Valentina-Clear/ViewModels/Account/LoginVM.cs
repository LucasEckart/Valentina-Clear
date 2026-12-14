using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.ViewModels.Account
{
    public class LoginVM
    {
        [Required(ErrorMessage = "Escribí tu usuario o email.")]
        [Display(Name = "Usuario o Email")]
        public string UserNameOrEmail { get; set; } = "";

        [Required(ErrorMessage = "Escribí tu contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
