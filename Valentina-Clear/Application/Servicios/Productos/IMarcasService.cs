namespace Valentina_Clear.Application.Servicios.Productos
{
    public interface IMarcasService
    {
        Task CrearAsync(string? nombre);
        Task EditarAsync(int id, string? nombre);

        /// <summary>Devuelve el estado nuevo (true = activa).</summary>
        Task<bool> AlternarActivoAsync(int id);
    }
}
