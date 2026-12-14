using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Productos
{
    /// <summary>
    /// Datos del formulario de producto (F-10). Categoría y marca llegan por nombre:
    /// si no existen, se crean en el momento.
    /// Costo (F-04): null = "sin costo". No tiene valor por defecto a propósito: editar sin pasarlo lo borraría.
    /// </summary>
    public record ProductoDatos(
        string? Nombre,
        string? Categoria,
        string? Marca,
        decimal? TamanoCantidad,
        string? TamanoUnidad,
        string? CodigoBarra,
        decimal? PrecioVenta,
        decimal? Costo);

    public interface IProductosService
    {
        /// <summary>Pantalla de Productos (pestañas, filtros, contadores).</summary>
        Task<ProductosIndexVM> BuildIndexAsync(string? tab, ProductosFiltrosVM filtros, int page, int pageSize);

        Task<int> CrearAsync(ProductoDatos datos);
        Task EditarAsync(int id, ProductoDatos datos);

        /// <summary>F-08 / F-04: cambio rápido de precio y costo desde la lista, sin el formulario completo.</summary>
        Task CambiarPrecioAsync(int id, decimal? precioVenta, decimal? costo);

        /// <summary>Devuelve el estado nuevo (true = activo).</summary>
        Task<bool> AlternarActivoAsync(int id);

        /// <summary>
        /// Nombre del producto que ya se llama igual (sin distinguir mayúsculas ni acentos), o null.
        /// Un nombre repetido se avisa, no se bloquea (D-27).
        /// </summary>
        Task<string?> NombreRepetidoAsync(string? nombre, int? excluirId);
    }
}
