namespace Valentina_Clear.Application.Servicios.Productos
{
    public interface ICategoriasService
    {
        Task CrearAsync(string? nombre, string? descripcion, string? colorHex);
        Task EditarAsync(int id, string? nombre, string? descripcion, string? colorHex);

        /// <summary>Devuelve el estado nuevo (true = activa).</summary>
        Task<bool> AlternarActivaAsync(int id);

        /// <summary>
        /// Busca la categoría por nombre (sin distinguir mayúsculas ni acentos) y, si no existe, la crea.
        /// Lo usa el formulario de producto para crear una categoría sin salir de él (F-10).
        /// </summary>
        Task<int> ObtenerOCrearAsync(string nombre);
    }
}
