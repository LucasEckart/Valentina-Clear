namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentaDraftVM
    {
        public int TipoVentaId { get; set; }
        public int MedioPagoId { get; set; }

        public List<VentaDraftItemVM> Items { get; set; } = new();

        public decimal Total { get; set; }

        // Cliente opcional
        public ClientePickVM? Cliente { get; set; }

        public string? Observacion { get; set; }
    }
}
