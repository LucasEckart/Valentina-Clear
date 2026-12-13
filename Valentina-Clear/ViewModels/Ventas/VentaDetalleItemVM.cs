namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentaDetalleItemVM
    {
        public int ProductoSkuId { get; set; }
        public string ProductoDisplay { get; set; } = null!;
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}
