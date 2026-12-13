using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.Models.Entidades
{
    public class Cliente
    {
        public int Id { get; set; }

        // Visible para la cliente (C-000123 / 000123, como decidas)
        [Required, StringLength(20)]
        public string NumeroCliente { get; set; } = null!;

        [Required, StringLength(60)]
        public string Nombre { get; set; } = null!;

        [Required, StringLength(60)]
        public string? Apellido { get; set; } = null!;

        [EmailAddress, StringLength(120)]
        public string? Email { get; set; }

        [Required, StringLength(30)]
        public string? Celular { get; set; } = null!;

        public bool Activo { get; set; } = true;

        public DateTime FechaAlta { get; set; } = DateTime.UtcNow;
        public int LocalAltaId { get; set; }

        [StringLength(250)]
        public string? Notas { get; set; }

        // Nav
        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }
}
