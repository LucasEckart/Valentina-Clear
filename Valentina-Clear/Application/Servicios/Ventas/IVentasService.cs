using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Application.Servicios.Ventas
{
    /// <summary>La venta confirmada y lo que quedó con stock negativo ("Lavandina Ayudín 1 L (queda -1)").</summary>
    public record VentaConfirmada(int Id, List<string> StockNegativo);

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

        /// <summary>
        /// Confirma la venta y descuenta el stock en la misma transacción (F-06). Si algún producto queda con
        /// stock negativo, la venta se confirma igual (D-62) y se informa en <see cref="VentaConfirmada.StockNegativo"/>.
        /// </summary>
        Task<VentaConfirmada> ConfirmarAsync(int localId, string usuarioId, ConfirmarVentaVM form);

        // ====== ACCIONES ======
        /// <summary>
        /// Anula (devuelve el stock) o vuelve a confirmar (lo descuenta otra vez). Devuelve los productos que
        /// quedaron con stock negativo al volver a confirmar (vacío si no hay o si se anuló).
        /// Con <paramref name="anular"/>, si la venta ya está así no hace nada (un segundo toque no devuelve
        /// el stock dos veces); sin él, alterna.
        /// </summary>
        Task<List<string>> ToggleEstadoAsync(int ventaId, int localId, bool? anular = null);

        Task<VentaDetalleVM?> GetDetalleAsync(int ventaId, int localId);
    }
}
