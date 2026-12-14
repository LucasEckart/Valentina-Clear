using Microsoft.AspNetCore.Mvc.Rendering;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels.Historial
{
    public class HistorialIndexVM
    {
        public HistorialFiltrosVM Filtros { get; set; } = new();
        public List<SelectListItem> Cuentas { get; set; } = new();
        public List<SelectListItem> Grupos { get; set; } = new();
        public List<SelectListItem> Acciones { get; set; } = new();
        public List<HistorialRowVM> Items { get; set; } = new();
        public PagerVM Pager { get; set; } = new();
    }
}
