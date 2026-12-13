using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentasTableVM
    {
        public VentasFiltrosVM Filtros { get; set; } = new();

        public List<VentaRowVM> Items { get; set; } = new();
        public PagerVM Pager { get; set; } = new();
        public int TotalResultados { get; set; }
    }
}
