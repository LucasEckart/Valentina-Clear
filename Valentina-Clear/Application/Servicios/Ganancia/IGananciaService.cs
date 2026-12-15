using Valentina_Clear.ViewModels.Ganancia;

namespace Valentina_Clear.Application.Servicios.Ganancia
{
    /// <summary>F-05: ganancia por producto en un período. Solo lectura.</summary>
    public interface IGananciaService
    {
        Task<GananciaVM> PorProductoAsync(int localId, PeriodoGanancia periodo, DateTime? desde, DateTime? hasta,
            OrdenGanancia orden = OrdenGanancia.Ganancia);
    }
}
