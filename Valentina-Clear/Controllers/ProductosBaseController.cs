using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Productos;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class ProductosBaseController : Controller
    {
        private readonly IProductosBaseService _service;

        public ProductosBaseController(IProductosBaseService service) => _service = service;

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string nombre, int categoriaId, string returnTab = "base")
        {
            await _service.CrearAsync(nombre, categoriaId);
            return this.VolverAProductos(returnTab, "Producto creado.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string nombre, int categoriaId, string returnTab = "base")
        {
            await _service.EditarAsync(id, nombre, categoriaId);
            return this.VolverAProductos(returnTab, "Producto actualizado.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string returnTab = "base")
        {
            var activo = await _service.AlternarActivoAsync(id);
            return this.VolverAProductos(returnTab, activo ? "Producto activado." : "Producto desactivado.");
        }

    }
}
