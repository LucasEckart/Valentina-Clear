namespace Valentina_Clear.Application.Servicios.Productos
{
    public interface IMarcasService
    {
        Task CrearAsync(string? nombre);
        Task EditarAsync(int id, string? nombre);

        /// <summary>Devuelve el estado nuevo (true = activa).</summary>
        Task<bool> AlternarActivoAsync(int id);

        /// <summary>
        /// Busca la marca por nombre (sin distinguir mayúsculas ni acentos) y, si no existe, la crea.
        /// Lo usa el formulario de producto para crear una marca sin salir de él (F-10).
        /// </summary>
        Task<int> ObtenerOCrearAsync(string nombre);
    }
}
