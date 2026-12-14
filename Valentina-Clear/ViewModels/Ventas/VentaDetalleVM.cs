using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentaDetalleVM
    {
        public int Id { get; set; }
        public string Numero { get; set; } = null!;
        public DateTime FechaHora { get; set; }

        public string TipoVenta { get; set; } = "";
        public string MedioPago { get; set; } = "";

        public string? ClienteDisplay { get; set; }
        public string? NumeroCliente { get; set; }

        // F-02: cuenta que hizo la venta
        public string Vendio { get; set; } = "";

        public EstadoVenta EstadoVenta { get; set; }

        public decimal Total { get; set; }
        public string? Observacion { get; set; }

        public List<VentaDetalleItemVM> Items { get; set; } = new();
    }

}
