using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.Models.Entidades
{
    public class Categoria
    {
        public int Id { get; set; }

        [Required, StringLength(60)]
        public string Nombre { get; set; } = null!;

        public bool Activa { get; set; } = true;

        [StringLength(160)]
        public string? Descripcion { get; set; }

        // Para badges en UI (ej "#6f42c1")
        [StringLength(12)]
        public string? ColorHex { get; set; }

        // Nav
        public ICollection<ProductoBase> ProductosBase { get; set; } = new List<ProductoBase>();
    }
}
