namespace Valentina_Clear.Application.Servicios.Productos
{
    public interface ICategoriasService
    {
        Task CrearAsync(string? nombre, string? descripcion, string? colorHex);
        Task EditarAsync(int id, string? nombre, string? descripcion, string? colorHex);

        /// <summary>Devuelve el estado nuevo (true = activa).</summary>
        Task<bool> AlternarActivaAsync(int id);
    }
}
