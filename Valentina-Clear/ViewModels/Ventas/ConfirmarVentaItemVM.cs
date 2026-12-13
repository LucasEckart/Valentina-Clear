namespace Valentina_Clear.ViewModels.Ventas
{
    public class ConfirmarVentaItemVM
    {
        public int ProductoSkuId { get; set; }
        public decimal Cantidad { get; set; }


        /// Si el precio es fijo desde SKU, igual lo mandamos para mostrar/confirmar en UI,
        /// pero el backend puede recalcular/validar para no confiar en el cliente.

        public decimal PrecioUnitario { get; set; }
    }
}
