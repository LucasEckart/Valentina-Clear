using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Clientes;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Clientes;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class ClientesController : Controller
    {
        private const int PageSize = 10;
        private readonly IClientesService _service;
        private readonly ILocalActual _localActual;

        public ClientesController(IClientesService service, ILocalActual localActual)
        {
            _service = service;
            _localActual = localActual;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, int page = 1)
        {
            var vm = await _service.BuildIndexAsync(new ClientesFiltrosVM { Q = q }, page, PageSize);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Table(string? q, int page = 1)
        {
            var table = await _service.BuildTableAsync(new ClientesFiltrosVM { Q = q }, page, PageSize);
            return PartialView("_ClientesTable", table);
        }

        [HttpGet]
        public async Task<IActionResult> GenerateNumero()
        {
            var localId = await _localActual.GetLocalIdAsync(User);
            return Json(new { numero = await _service.GenerateNumeroClienteAsync(localId) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClienteFormVM form)
        {
            ExigirFormularioValido();
            await _service.CreateAsync(form, await _localActual.GetLocalIdAsync(User));
            return await Table(null, 1);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ClienteFormVM form, string? q, int page = 1)
        {
            ExigirFormularioValido();
            await _service.UpdateAsync(form);
            return await Table(q, page);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string? q, int page = 1)
        {
            await _service.ToggleActivoAsync(id);
            return await Table(q, page);
        }

        private void ExigirFormularioValido()
        {
            if (!ModelState.IsValid)
                throw new ReglaNegocioException("Revisá los datos del cliente: nombre y apellido son obligatorios.");
        }
    }
}
