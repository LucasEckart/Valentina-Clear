using System.ComponentModel.DataAnnotations;
using Valentina_Clear.Infrastructure.Identity;

namespace Valentina_Clear.Models.Entidades
{
    public class Local
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Nombre { get; set; } = null!;

        [StringLength(200)]
        public string? Direccion { get; set; }

        public bool Activo { get; set; } = true;

        // Nav
        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }
}
