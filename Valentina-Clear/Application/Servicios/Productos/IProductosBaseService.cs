namespace Valentina_Clear.Application.Servicios.Productos
{
    public interface IProductosBaseService
    {
        Task CrearAsync(string? nombre, int categoriaId);
        Task EditarAsync(int id, string? nombre, int categoriaId);

        /// <summary>Devuelve el estado nuevo (true = activo).</summary>
        Task<bool> AlternarActivoAsync(int id);
    }
}
