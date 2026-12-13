using System;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentasFiltrosVM
    {
        public int? LocalId { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }

        public string? Q { get; set; }

        public Models.Enums.EstadoVenta? Estado { get; set; }
    }
}
