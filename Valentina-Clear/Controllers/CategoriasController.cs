using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Productos;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class CategoriasController : Controller
    {
        private readonly ICategoriasService _service;

        public CategoriasController(ICategoriasService service) => _service = service;

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string nombre, string? descripcion, string? colorHex, string returnTab = "categorias")
        {
            await _service.CrearAsync(nombre, descripcion, colorHex);
            return this.VolverAProductos(returnTab, "Categoría creada.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string nombre, string? descripcion, string? colorHex, string returnTab = "categorias")
        {
            await _service.EditarAsync(id, nombre, descripcion, colorHex);
            return this.VolverAProductos(returnTab, "Categoría actualizada.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActiva(int id, string returnTab = "categorias")
        {
            var activa = await _service.AlternarActivaAsync(id);
            return this.VolverAProductos(returnTab, activa ? "Categoría activada." : "Categoría desactivada.");
        }
    }
}
