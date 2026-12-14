using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.Models.Entidades
{
    public class Marca
    {
        public int Id { get; set; }

        [Required, StringLength(60)]
        public string Nombre { get; set; } = null!;

        public bool Activo { get; set; } = true;

        // Nav
        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
        [StringLength(12)]
        public string? ColorHex { get; set; } // opcional, para UI

    }
}
