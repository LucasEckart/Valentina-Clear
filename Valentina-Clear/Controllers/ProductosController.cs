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
        public async Task<IActionResult> Index(string? tab, string? q, int? categoriaId, int? marcaId, bool sinCosto = false, int page = 1)
        {
            var filtros = new ProductosFiltrosVM { Q = q, CategoriaId = categoriaId, MarcaId = marcaId, SinCosto = sinCosto };
            var vm = await _service.BuildIndexAsync(tab, filtros, page, PageSize);

            ViewData["Title"] = "Productos";
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string? nombre, string? categoria, string? marca, decimal? tamanoCantidad, string? tamanoUnidad,
            string? codigoBarra, decimal? precioVenta, decimal? costo)
        {
            await _service.CrearAsync(new ProductoDatos(nombre, categoria, marca, tamanoCantidad, tamanoUnidad, codigoBarra, precioVenta, costo));
            return this.VolverAProductos("productos", "Producto creado.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, string? nombre, string? categoria, string? marca, decimal? tamanoCantidad, string? tamanoUnidad,
            string? codigoBarra, decimal? precioVenta, decimal? costo)
        {
            await _service.EditarAsync(id, new ProductoDatos(nombre, categoria, marca, tamanoCantidad, tamanoUnidad, codigoBarra, precioVenta, costo));
            return this.VolverAProductos("productos", "Producto actualizado.");
        }

        /// <summary>F-08: cambio rápido de precio (y costo) desde la lista. Vuelve a la misma lista, con sus filtros.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarPrecio(int id, decimal? precioVenta, decimal? costo, string? returnUrl)
        {
            await _service.CambiarPrecioAsync(id, precioVenta, costo);

            TempData["Success"] = "Precio actualizado.";
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction("Index", new { tab = "productos" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id)
        {
            var activo = await _service.AlternarActivoAsync(id);
            return this.VolverAProductos("productos", activo ? "Producto activado." : "Producto desactivado.");
        }

        /// <summary>Aviso de nombre repetido, antes de guardar (F-10). No bloquea.</summary>
        [HttpGet]
        public async Task<IActionResult> NombreRepetido(string? nombre, int? id)
            => Json(new { repetido = await _service.NombreRepetidoAsync(nombre, id) });
    }
}
