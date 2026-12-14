using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Controllers
{
    /// <summary>
    /// Ventas. La dueña (Admin) y la cuenta del local venden igual (F-01).
    /// Todo se hace sobre el local actual (hoy, el único).
    /// </summary>
    [Authorize]
    public class VentasController : Controller
    {
        private const int PageSize = 8;

        private readonly IVentasService _service;
        private readonly ILocalActual _localActual;
        private readonly UserManager<ApplicationUser> _users;

        public VentasController(IVentasService service, ILocalActual localActual, UserManager<ApplicationUser> users)
        {
            _service = service;
            _localActual = localActual;
            _users = users;
        }

        private Task<int> LocalIdAsync() => _localActual.GetLocalIdAsync(User);

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] VentasFiltrosVM? filtros, int page = 1)
        {
            var vm = await _service.BuildIndexAsync(await LocalIdAsync(), filtros ?? new VentasFiltrosVM(), page, PageSize);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Table([FromQuery] VentasFiltrosVM? filtros, int page = 1)
        {
            var table = await _service.BuildTableAsync(await LocalIdAsync(), filtros ?? new VentasFiltrosVM(), page, PageSize);
            return PartialView("_VentasTable", table);
        }

        /// <summary>Los números de arriba, para el período filtrado (se recargan junto con la tabla).</summary>
        [HttpGet]
        public async Task<IActionResult> Kpis([FromQuery] VentasFiltrosVM? filtros)
            => PartialView("_VentasKpis", await _service.BuildKpisAsync(await LocalIdAsync(), filtros ?? new VentasFiltrosVM()));

        [HttpGet]
        public async Task<IActionResult> NuevaVentaModal()
            => PartialView("_NuevaVentaModal", await _service.BuildNuevaVentaAsync(await LocalIdAsync()));

        [HttpGet]
        public async Task<IActionResult> BuscarProductos(string term, int take = 20)
            => Json(await _service.BuscarProductosAsync(await LocalIdAsync(), term, take));

        [HttpGet]
        public async Task<IActionResult> BuscarClientes(string term, int take = 20)
            => Json(await _service.BuscarClientesAsync(await LocalIdAsync(), term, take));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirmar([FromBody] ConfirmarVentaVM vm)
        {
            if (!ModelState.IsValid)
                throw new ReglaNegocioException("Los datos de la venta no son válidos.");

            // F-02: el usuario sale de la sesión, nunca del formulario.
            var usuarioId = _users.GetUserId(User)!;
            var ventaId = await _service.ConfirmarAsync(await LocalIdAsync(), usuarioId, vm);
            return Ok(new { ventaId });
        }

        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            var vm = await _service.GetDetalleAsync(id, await LocalIdAsync());
            return vm == null ? NotFound() : PartialView("_VentaDetalleModal", vm);
        }

        /// <summary>Anular / volver a confirmar una venta (sin borrarla).</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEstado(int id)
        {
            await _service.ToggleEstadoAsync(id, await LocalIdAsync());
            return await Table(null, 1);
        }
    }
}
