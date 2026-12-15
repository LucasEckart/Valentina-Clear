using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Ganancia;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Ganancia;

namespace Valentina_Clear.Controllers
{
    /// <summary>F-05: ganancia por producto en un período. Para las dos cuentas (D-05). Solo lectura.</summary>
    [Authorize]
    public class GananciaController : Controller
    {
        private readonly IGananciaService _service;
        private readonly ILocalActual _localActual;

        public GananciaController(IGananciaService service, ILocalActual localActual)
        {
            _service = service;
            _localActual = localActual;
        }

        [HttpGet]
        public async Task<IActionResult> Index(PeriodoGanancia periodo = PeriodoGanancia.Mes, DateTime? desde = null, DateTime? hasta = null,
            OrdenGanancia orden = OrdenGanancia.Ganancia)
        {
            ViewData["Title"] = "Ganancia";
            var localId = await _localActual.GetLocalIdAsync(User);
            return View(await _service.PorProductoAsync(localId, periodo, desde, hasta, orden));
        }
    }
}
