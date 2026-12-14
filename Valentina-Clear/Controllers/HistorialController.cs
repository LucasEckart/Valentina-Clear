using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Historial;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Historial;

namespace Valentina_Clear.Controllers
{
    /// <summary>F-03: historial de todo lo que se hace. Solo para la dueña (Admin). Solo lectura.</summary>
    [Authorize(Roles = Roles.Admin)]
    public class HistorialController : Controller
    {
        private const int PageSize = 30;
        private readonly IHistorialService _service;

        public HistorialController(IHistorialService service) => _service = service;

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] HistorialFiltrosVM? filtros, int page = 1)
        {
            ViewData["Title"] = "Historial";
            return View(await _service.BuildIndexAsync(filtros ?? new HistorialFiltrosVM(), page, PageSize));
        }
    }
}
