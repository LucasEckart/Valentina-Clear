using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Stock;

namespace Valentina_Clear.Controllers
{
    /// <summary>
    /// F-06 y F-07: stock de cada producto (ingresos, conteos, mínimo y movimientos) y la lista "Para reponer".
    /// Para las dos cuentas (D-05).
    /// </summary>
    [Authorize]
    public class StockController : Controller
    {
        private const int PageSize = 15;
        private readonly IStockService _service;

        public StockController(IStockService service) => _service = service;

        [HttpGet]
        public async Task<IActionResult> Producto(int id, int page = 1)
        {
            var vm = await _service.BuildProductoAsync(id, page, PageSize);
            ViewData["Title"] = "Stock";
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ParaReponer(int page = 1)
        {
            ViewData["Title"] = "Para reponer";
            return View(await _service.BuildParaReponerAsync(page, PageSize));
        }

        /// <summary>F-07: cuántos hay para reponer, para el número del menú y el aviso de Ventas (site.js).</summary>
        [HttpGet]
        public async Task<IActionResult> CantidadParaReponer()
            => Content((await _service.CantidadParaReponerAsync()).ToString());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Ingresar(int id, decimal? cantidad, string? nota, string? returnUrl)
        {
            if (cantidad == null) throw new ReglaNegocioException("Escribí cuánto ingresó.");
            await _service.IngresarAsync(id, cantidad.Value, nota);
            return Volver(id, returnUrl, "Ingreso cargado.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Ajustar(int id, decimal? hay, string? motivo, string? returnUrl)
        {
            // Vacío no es "no hay nada": es que falta el dato.
            if (hay == null) throw new ReglaNegocioException("Escribí cuánto hay. Si no queda nada, poné 0.");
            await _service.AjustarAsync(id, hay.Value, motivo);
            return Volver(id, returnUrl, "Stock actualizado.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Minimo(int id, decimal? minimo, string? returnUrl)
        {
            await _service.CambiarMinimoAsync(id, minimo);
            return Volver(id, returnUrl, minimo.HasValue ? "Mínimo guardado." : "Se quitó el mínimo.");
        }

        private IActionResult Volver(int id, string? returnUrl, string mensaje)
        {
            TempData["Success"] = mensaje;
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Producto), new { id });
        }
    }
}
