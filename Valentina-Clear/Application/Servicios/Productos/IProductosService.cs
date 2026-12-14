using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Productos
{
    /// <summary>Lecturas de la pantalla de Productos (pestañas, filtros, contadores).</summary>
    public interface IProductosService
    {
        Task<ProductosIndexVM> BuildIndexAsync(string? tab, ProductosFiltrosVM filtros, int page, int pageSize);
    }
}
