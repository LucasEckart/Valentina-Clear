using Valentina_Clear.ViewModels.Historial;

namespace Valentina_Clear.Application.Servicios.Historial
{
    /// <summary>
    /// F-03: lectura del historial para la pantalla de la dueña.
    /// No hay métodos para escribir, modificar ni borrar: el historial lo escribe AppDbContext al guardar.
    /// </summary>
    public interface IHistorialService
    {
        Task<HistorialIndexVM> BuildIndexAsync(HistorialFiltrosVM filtros, int page, int pageSize);
    }
}
