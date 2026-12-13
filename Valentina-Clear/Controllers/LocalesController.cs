using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Locales;
using Valentina_Clear.ViewModels.Locales;

namespace Valentina_Clear.Controllers
{
    [Authorize(Roles = "Admin")]

    public class LocalesController : Controller
    {
        private readonly ILocalesService _service;

        public LocalesController(ILocalesService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, int page = 1)
        {
            const int pageSize = 10;
            var vm = await _service.BuildIndexAsync(q, page, pageSize);
            ViewData["Title"] = "Locales";
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Table(string? q, int page = 1)
        {
            const int pageSize = 10;
            var table = await _service.BuildTableAsync(q, page, pageSize);
            return PartialView("_LocalesTable", table);
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LocalFormVM form, string? q, int page = 1)
        {
            await _service.CreateAsync(form);
            return await Table(q, page);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LocalFormVM form, string? q, int page = 1)
        {
            await _service.UpdateAsync(form);
            return await Table(q, page);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string? q, int page = 1)
        {
            await _service.ToggleActivoAsync(id);
            return await Table(q, page);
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
