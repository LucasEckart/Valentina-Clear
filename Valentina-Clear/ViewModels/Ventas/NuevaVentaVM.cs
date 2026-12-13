using Microsoft.AspNetCore.Mvc.Rendering;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class NuevaVentaVM
    {
        public List<SelectListItem> TiposVenta { get; set; } = new();
        public List<SelectListItem> MediosPago { get; set; } = new();

        public VentaDraftVM Draft { get; set; } = new();
    }
}
