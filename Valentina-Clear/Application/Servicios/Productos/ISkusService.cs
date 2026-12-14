namespace Valentina_Clear.Application.Servicios.Productos
{
    /// <summary>
    /// Datos de una presentación (SKU): producto + marca + tamaño.
    /// </summary>
    public record SkuDatos(
        int ProductoBaseId,
        int MarcaId,
        decimal TamanoCantidad,
        string? TamanoUnidad,
        string? CodigoBarra,
        decimal? PrecioVenta);

    public interface ISkusService
    {
        Task CrearAsync(SkuDatos datos);
        Task EditarAsync(int id, SkuDatos datos);

        /// <summary>Devuelve el estado nuevo (true = activa).</summary>
        Task<bool> AlternarActivoAsync(int id);
    }
}
