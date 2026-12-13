using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.ViewModels.Clientes
{
    public class ClienteFormVM
    {
        public int? Id { get; set; }

        [Required, StringLength(80)]
        public string Nombre { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Apellido { get; set; } = string.Empty;

        [StringLength(120)]
        public string? Email { get; set; }

        [StringLength(40)]
        public string Celular { get; set; } = "";
        public string NumeroCliente { get; set; } = "";

        public bool Activo { get; set; } = true;
    }
}
