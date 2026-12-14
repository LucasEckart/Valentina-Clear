using Valentina_Clear.Application.Servicios.Ganancia;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentaDetalleItemVM
    {
        public int ProductoId { get; set; }
        public string ProductoDisplay { get; set; } = null!;
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }

        /// <summary>F-08: lo que valía el producto al vender (null: no tenía precio, o venta anterior a la fase 3).</summary>
        public decimal? PrecioProducto { get; set; }

        /// <summary>F-05: costo congelado al vender (null: sin costo).</summary>
        public decimal? CostoUnitario { get; set; }

        /// <summary>Se cobró distinto de lo que valía el producto.</summary>
        public bool PrecioCambiado => PrecioProducto.HasValue && PrecioProducto != PrecioUnitario;

        /// <summary>Null = sin costo.</summary>
        public decimal? Ganancia => Ganancias.DeItem(PrecioUnitario, CostoUnitario, Cantidad);
    }
}
