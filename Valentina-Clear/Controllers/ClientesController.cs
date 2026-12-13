using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Services.Clientes;
using Valentina_Clear.ViewModels.Clientes;
using Valentina_Clear.Infrastructure.Identity;
namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class ClientesController : Controller
    {
        private readonly IClientesService _service;

        public ClientesController(IClientesService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, int page = 1)
        {
            const int pageSize = 10;
            var filtros = new ClientesFiltrosVM { Q = q };
            var vm = await _service.BuildIndexAsync(filtros, page, pageSize);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Table(string? q, int page = 1)
        {
            const int pageSize = 10;
            var filtros = new ClientesFiltrosVM { Q = q };
            var table = await _service.BuildTableAsync(filtros, page, pageSize);
            return PartialView("_ClientesTable", table);
        }

        // ✅ Botón Generar código
        [HttpGet]
        public async Task<IActionResult> GenerateNumero()
        {
            var localId = await User.GetLocalIdAsync(HttpContext.RequestServices);
            if (localId == null) return Unauthorized("El usuario no tiene Local asignado.");

            var num = await _service.GenerateNumeroClienteAsync(localId.Value);
            return Json(new { numero = num });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClienteFormVM form)
        {
            if (!ModelState.IsValid) return BadRequest("Datos inválidos");

            var localId = await User.GetLocalIdAsync(HttpContext.RequestServices);
            if (localId == null) return Unauthorized("El usuario no tiene Local asignado.");

            try
            {
                await _service.CreateAsync(form, localId.Value);
                return await Table(null, 1);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ClienteFormVM form, string? q, int page = 1)
        {
            if (!ModelState.IsValid)
                return BadRequest("Datos inválidos");

            await _service.UpdateAsync(form);
            return await Table(q, page);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string? q, int page = 1)
        {
            try
            {
                await _service.ToggleActivoAsync(id);
                return await Table(q, page);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? q, int page = 1)
        {
            try
            {
                await _service.DeleteAsync(id);
                return await Table(q, page);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }



    }
}
