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
    }
}
