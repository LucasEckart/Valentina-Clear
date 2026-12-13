using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Application.Servicios.Ventas
{
    public interface IVentasService
    {
        // ====== LISTADO / INDEX ======
        Task<VentasIndexVM> BuildIndexAsync(int? localId, VentasFiltrosVM filtros, int page, int pageSize);

        Task<VentasTableVM> BuildTableAsync(int? localId, VentasFiltrosVM filtros, int page, int pageSize);

        Task<VentasKPIVM> BuildKpisHoyAsync(int? localId);

        // ====== MODAL NUEVA VENTA ======
        Task<NuevaVentaVM> BuildNuevaVentaAsync(int localId);

        Task<List<ProductoSkuPickVM>> BuscarSkusAsync(int localId, string term, int take = 20);
        Task<List<ClientePickVM>> BuscarClientesAsync(int localId, string term, int take = 20);

        Task<int> ConfirmarAsync(int localId, ConfirmarVentaVM form);

        // ====== ACCIONES ======
        Task ToggleEstadoAsync(int ventaId, int? localId);
        Task AnularAsync(int ventaId, int localId);

        Task<VentaDetalleVM?> GetDetalleAsync(int ventaId, int? localId);
    }
}
