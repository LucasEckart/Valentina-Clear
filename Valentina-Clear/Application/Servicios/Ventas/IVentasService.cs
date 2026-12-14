using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Application.Servicios.Ventas
{
    public interface IVentasService
    {
        // ====== LISTADO / INDEX ======
        Task<VentasIndexVM> BuildIndexAsync(int localId, VentasFiltrosVM filtros, int page, int pageSize);

        Task<VentasTableVM> BuildTableAsync(int localId, VentasFiltrosVM filtros, int page, int pageSize);

        /// <summary>KPIs del período filtrado (sin fechas: hoy).</summary>
        Task<VentasKPIVM> BuildKpisAsync(int localId, VentasFiltrosVM filtros);

        // ====== MODAL NUEVA VENTA ======
        Task<NuevaVentaVM> BuildNuevaVentaAsync(int localId);

        Task<List<ProductoPickVM>> BuscarProductosAsync(int localId, string term, int take = 20);
        Task<List<ClientePickVM>> BuscarClientesAsync(int localId, string term, int take = 20);

        Task<int> ConfirmarAsync(int localId, string usuarioId, ConfirmarVentaVM form);

        // ====== ACCIONES ======
        Task ToggleEstadoAsync(int ventaId, int localId);

        Task<VentaDetalleVM?> GetDetalleAsync(int ventaId, int localId);
    }
}
