using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Valentina_Clear.Models.Entidades
{
    public class VentaItem
    {
        public int Id { get; set; }

        public int VentaId { get; set; }
        public Venta Venta { get; set; } = null!;

        public int ProductoId { get; set; }
        public Producto Producto { get; set; } = null!;

        [Range(0.0001, 999999)]
        public decimal Cantidad { get; set; }

        // Foto del precio al momento de vender
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal PrecioUnitario { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal Subtotal { get; set; }

        /// <summary>
        /// F-08: lo que valía el producto al vender (su precio en ese momento). Null = no tenía precio.
        /// Si difiere de PrecioUnitario (lo cobrado), la diferencia queda en el historial.
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? PrecioProducto { get; set; }

        /// <summary>F-05: costo del producto al vender, congelado. Null = "sin costo" (no suma ganancia).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? CostoUnitario { get; set; }

        /// <summary>Se cobró un precio distinto del que tenía el producto.</summary>
        [NotMapped]
        public bool PrecioCambiado => PrecioProducto != PrecioUnitario;
    }
}
