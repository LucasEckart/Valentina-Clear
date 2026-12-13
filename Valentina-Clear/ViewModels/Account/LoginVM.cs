using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.ViewModels.Account
{
    public class LoginVM
    {
        [Required]
        [Display(Name = "Usuario o Email")]
        public string UserNameOrEmail { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
