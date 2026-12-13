using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.ViewModels.Clientes
{
    public class ClienteCreateVM
    {
        [Required, StringLength(20)]
        public string NumeroCliente { get; set; } = "";

        [Required, StringLength(60)]
        public string Nombre { get; set; } = "";

        [Required, StringLength(60)]
        public string Apellido { get; set; } = "";

        [Required, StringLength(30)]
        public string Celular { get; set; } = "";

        [EmailAddress, StringLength(120)]
        public string? Email { get; set; }

        [StringLength(250)]
        public string? Notas { get; set; }

        public int LocalAltaId { get; set; } // lo seteás vos (admin elige / local logueado)
    }
    public class ClienteEditVM : ClienteCreateVM
    {
        public int Id { get; set; }
        public bool Activo { get; set; }
    }
}
