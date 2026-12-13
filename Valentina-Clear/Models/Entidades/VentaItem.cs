using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Valentina_Clear.Models.Entidades
{
    public class VentaItem
    {
        public int Id { get; set; }

        public int VentaId { get; set; }
        public Venta Venta { get; set; } = null!;

        public int ProductoSkuId { get; set; }
        public ProductoSku ProductoSku { get; set; } = null!;

        [Range(0.0001, 999999)]
        public decimal Cantidad { get; set; }

        // Foto del precio al momento de vender
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal PrecioUnitario { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal Subtotal { get; set; }
    }
}
