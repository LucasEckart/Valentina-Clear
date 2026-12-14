using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class ProductosController : Controller
    {
        private const int PageSize = 10;
        private readonly IProductosService _service;

        public ProductosController(IProductosService service) => _service = service;

        [HttpGet]
        public async Task<IActionResult> Index(string? tab, string? q, int? categoriaId, int? marcaId, int page = 1)
        {
            var filtros = new ProductosFiltrosVM { Q = q, CategoriaId = categoriaId, MarcaId = marcaId };
            var vm = await _service.BuildIndexAsync(tab, filtros, page, PageSize);

            ViewData["Title"] = "Productos";
            return View(vm);
        }
    }
}
