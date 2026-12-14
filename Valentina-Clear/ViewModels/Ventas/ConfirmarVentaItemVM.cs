namespace Valentina_Clear.ViewModels.Ventas
{
    public class ConfirmarVentaItemVM
    {
        public int ProductoId { get; set; }
        public decimal Cantidad { get; set; }


        // Lo cobrado. El servidor lo compara con el precio del producto y, si difiere, queda en el historial (F-08).

        public decimal PrecioUnitario { get; set; }
    }
}
