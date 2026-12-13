using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Valentina_Clear.Models.Entidades
{
    public class ProductoSku
    {
        public int Id { get; set; }

        public int ProductoBaseId { get; set; }
        public ProductoBase ProductoBase { get; set; } = null!;

        public int MarcaId { get; set; }
        public Marca Marca { get; set; } = null!;

        // Ej: 1, 5, 500
        [Range(0.0001, 999999)]
        public decimal TamanoCantidad { get; set; }

        // Ej: L / ml / kg / g / unid
        [Required, StringLength(10)]
        public string TamanoUnidad { get; set; } = null!;

        [StringLength(40)]
        public string? CodigoBarra { get; set; }

        // Si el precio es global
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal? PrecioVenta { get; set; }

        public bool Activo { get; set; } = true;

        // Nav
        public ICollection<VentaItem> VentaItems { get; set; } = new List<VentaItem>();
    }
}
