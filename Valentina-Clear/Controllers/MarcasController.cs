using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Productos;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class MarcasController : Controller
    {
        private readonly IMarcasService _service;

        public MarcasController(IMarcasService service) => _service = service;

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string nombre, string returnTab = "marcas")
        {
            await _service.CrearAsync(nombre);
            return this.VolverAProductos(returnTab, "Marca creada.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string nombre, string returnTab = "marcas")
        {
            await _service.EditarAsync(id, nombre);
            return this.VolverAProductos(returnTab, "Marca actualizada.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string returnTab = "marcas")
        {
            var activa = await _service.AlternarActivoAsync(id);
            return this.VolverAProductos(returnTab, activa ? "Marca activada." : "Marca desactivada.");
        }

    }
}
