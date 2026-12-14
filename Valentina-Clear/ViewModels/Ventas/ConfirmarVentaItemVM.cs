namespace Valentina_Clear.ViewModels.Ventas
{
    public class ConfirmarVentaItemVM
    {
        public int ProductoId { get; set; }
        public decimal Cantidad { get; set; }


        // Ojo: hoy el precio se toma tal cual llega del formulario (F-08 lo compara en el servidor).

        public decimal PrecioUnitario { get; set; }
    }
}
