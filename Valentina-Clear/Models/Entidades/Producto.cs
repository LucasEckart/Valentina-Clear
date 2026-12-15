using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Valentina_Clear.Models.Entidades
{
    /// <summary>
    /// F-10: un producto es lo que se vende ("Lavandina Ayudín 1 L").
    /// Categoría obligatoria; marca y tamaño opcionales.
    /// </summary>
    public class Producto
    {
        public int Id { get; set; }

        [Required, StringLength(160)]
        public string Nombre { get; set; } = null!;

        public int CategoriaId { get; set; }
        public Categoria Categoria { get; set; } = null!;

        public int? MarcaId { get; set; }
        public Marca? Marca { get; set; }

        // Ej: 1, 5, 500 (opcional, junto con la unidad)
        [Range(0.0001, 999999)]
        public decimal? TamanoCantidad { get; set; }

        // Ej: L / ml / kg / g / Unidad
        [StringLength(10)]
        public string? TamanoUnidad { get; set; }

        // Único cuando está cargado
        [StringLength(40)]
        public string? CodigoBarra { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal? PrecioVenta { get; set; }

        /// <summary>
        /// F-04: cuánto le sale, cargado a mano. Null = "sin costo" (no se sabe), que no es lo mismo que $0.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal? Costo { get; set; }

        public bool Activo { get; set; } = true;

        /// <summary>
        /// F-07: por debajo de esto (o igual), el producto aparece en "Para reponer". Opcional:
        /// sin mínimo, nunca aparece. El stock en sí no es un campo: es la suma de los movimientos (F-06).
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999)]
        public decimal? StockMinimo { get; set; }

        public ICollection<VentaItem> VentaItems { get; set; } = new List<VentaItem>();

        public ICollection<MovimientoStock> MovimientosStock { get; set; } = new List<MovimientoStock>();
    }
}
