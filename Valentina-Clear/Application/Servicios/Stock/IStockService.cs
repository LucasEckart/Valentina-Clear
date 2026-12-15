using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.ViewModels.Stock;

namespace Valentina_Clear.Application.Servicios.Stock
{
    /// <summary>
    /// F-06 y F-07: stock por movimientos y reposición.
    /// El stock de un producto es la suma de sus movimientos; nunca se edita como un número (D-11).
    /// Un producto sin ningún ingreso ni conteo está "sin contar": no avisa negativos ni aparece para reponer.
    /// </summary>
    public interface IStockService
    {
        /// <summary>Ingreso de mercadería: suma. Nota opcional.</summary>
        Task IngresarAsync(int productoId, decimal cantidad, string? nota);

        /// <summary>Conteo ("Contar"): se carga lo que hay de verdad y se registra la diferencia. Motivo obligatorio.</summary>
        Task AjustarAsync(int productoId, decimal hay, string? motivo);

        /// <summary>F-07: stock mínimo. Null = sin mínimo (nunca aparece para reponer).</summary>
        Task CambiarMinimoAsync(int productoId, decimal? minimo);

        Task<StockProductoVM> BuildProductoAsync(int productoId, int page, int pageSize);

        Task<ParaReponerVM> BuildParaReponerAsync(int page = 1, int pageSize = 15);

        /// <summary>Cuántos productos hay para reponer (menú y aviso en Ventas).</summary>
        Task<int> CantidadParaReponerAsync();

        /// <summary>
        /// Lo usa VentasService, dentro de su transacción y antes de guardar: agrega los movimientos de la venta
        /// (venta y nueva confirmación descuentan, anulación devuelve). Nunca frena la venta (D-62): devuelve los
        /// productos que quedan con stock negativo ("Lavandina Ayudín 1 L (queda -1)") y los anota en la venta
        /// para el historial.
        /// </summary>
        Task<List<string>> MoverPorVentaAsync(Venta venta, TipoMovimientoStock tipo);
    }
}
