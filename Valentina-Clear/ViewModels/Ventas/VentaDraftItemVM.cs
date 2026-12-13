namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentaDraftItemVM
    {
        public int ProductoSkuId { get; set; }

        /// <summary>
        /// Texto para mostrar en la tabla (ej: "Lavandina Ayudín 1L - Marca X - Cod 12345")
        /// </summary>
        public string ProductoDisplay { get; set; } = null!;

        public decimal Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}
