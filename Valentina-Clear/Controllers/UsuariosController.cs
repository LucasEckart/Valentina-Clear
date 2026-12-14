using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Usuarios;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Usuarios;

namespace Valentina_Clear.Controllers
{
    /// <summary>F-01: administración de usuarios. Solo para la dueña (Admin).</summary>
    [Authorize(Roles = Roles.Admin)]
    public class UsuariosController : Controller
    {
        private readonly IUsuariosService _service;
        private readonly UserManager<ApplicationUser> _users;

        public UsuariosController(IUsuariosService service, UserManager<ApplicationUser> users)
        {
            _service = service;
            _users = users;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Usuarios";
            return View(await _service.ListarAsync(_users.GetUserId(User)));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UsuarioFormVM form)
        {
            ExigirFormularioValido();
            await _service.CrearAsync(form);
            return await Tabla();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UsuarioFormVM form)
        {
            ExigirFormularioValido();
            await _service.EditarAsync(form);
            return await Tabla();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(string id)
        {
            await _service.AlternarActivoAsync(id);
            return await Tabla();
        }

        private async Task<IActionResult> Tabla()
            => PartialView("_UsuariosTable", await _service.ListarAsync(_users.GetUserId(User)));

        private void ExigirFormularioValido()
        {
            if (ModelState.IsValid) return;

            var primerError = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            throw new ReglaNegocioException(string.IsNullOrWhiteSpace(primerError) ? "Revisá los datos del formulario." : primerError);
        }
    }
}
