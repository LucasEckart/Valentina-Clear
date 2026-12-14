using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentaRowVM
    {
        public int Id { get; set; }

        public DateTime FechaHora { get; set; }
        public string Numero { get; set; } = null!;

        public int ItemsCount { get; set; }
        public decimal Total { get; set; }

        public string? Observacion { get; set; }

        public EstadoVenta EstadoVenta { get; set; }

        // Por si lo querés mostrar en el detalle/tabla.
        public string TipoVenta { get; set; } = "";
        public string MedioPago { get; set; } = "";

        // Cliente (opcional)
        public string? ClienteDisplay { get; set; }
        public string? NumeroCliente { get; set; }

        // F-02: cuenta que hizo la venta
        public string Vendio { get; set; } = "";
    }
}
