using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Productos;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class SkusController : Controller
    {
        private readonly ISkusService _service;

        public SkusController(ISkusService service) => _service = service;

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int productoBaseId, int marcaId, decimal tamanoCantidad, string tamanoUnidad,
            string? codigoBarra, decimal? precioVenta, string returnTab = "skus")
        {
            await _service.CrearAsync(new SkuDatos(productoBaseId, marcaId, tamanoCantidad, tamanoUnidad, codigoBarra, precioVenta));
            return this.VolverAProductos(returnTab, "Presentación creada.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, int productoBaseId, int marcaId, decimal tamanoCantidad, string tamanoUnidad,
            string? codigoBarra, decimal? precioVenta, string returnTab = "skus")
        {
            await _service.EditarAsync(id, new SkuDatos(productoBaseId, marcaId, tamanoCantidad, tamanoUnidad, codigoBarra, precioVenta));
            return this.VolverAProductos(returnTab, "Presentación actualizada.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string returnTab = "skus")
        {
            var activa = await _service.AlternarActivoAsync(id);
            return this.VolverAProductos(returnTab, activa ? "Presentación activada." : "Presentación desactivada.");
        }

    }
}
