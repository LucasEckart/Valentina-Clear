using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Controllers
{
    [Authorize]
    public class VentasController : Controller
    {
        private readonly IVentasService _service;

        public VentasController(IVentasService service)
        {
            _service = service;
        }

        // Helpers
        private async Task<int> LocalIdActualAsync()
        {
            var localId = await User.GetLocalIdAsync(HttpContext.RequestServices);
            if (localId == null) throw new Exception("No se pudo determinar el LocalId del usuario logueado.");
            return localId.Value;
        }

        private bool IsAdmin()
            => User.IsInRole("Admin");

        /// <summary>
        /// Para NO-admin: siempre devuelve su localId.
        /// Para admin: si filtros.LocalId viene, usa ese. Si no, null = todos los locales.
        /// </summary>
        private async Task<int?> ResolveLocalScopeAsync(VentasFiltrosVM? filtros)
        {
            if (IsAdmin())
                return filtros?.LocalId; // null => todos

            return await LocalIdActualAsync();
        }

        // =========================
        // Index (pantalla principal)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] VentasFiltrosVM? filtros, int page = 1, int pageSize = 8)
        {
            try
            {
                filtros ??= new VentasFiltrosVM();

                // ✅ no-admin fuerza local; admin usa filtros.LocalId (o null => todos)
                var localScope = await ResolveLocalScopeAsync(filtros);

                var vm = await _service.BuildIndexAsync(localScope, filtros, page, pageSize);

                // Si querés que la vista sepa si es admin (para ocultar botón "Nueva venta")
                ViewBag.IsAdmin = IsAdmin();

                return View(vm);
            }
            catch (Exception ex)
            {
                return View("Error", new Models.ErrorViewModel { RequestId = ex.Message });
            }
        }

        // =========================
        // Table (partial AJAX)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Table([FromQuery] VentasFiltrosVM? filtros, int page = 1, int pageSize = 8)
        {
            try
            {
                filtros ??= new VentasFiltrosVM();

                var localScope = await ResolveLocalScopeAsync(filtros);

                var table = await _service.BuildTableAsync(localScope, filtros, page, pageSize);
                return PartialView("_VentasTable", table);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }

        // =========================
        // Modal Nueva Venta (partial)
        // =========================
        [HttpGet]
        public async Task<IActionResult> NuevaVentaModal()
        {
            try
            {
                // ✅ Admin no puede vender
                if (IsAdmin())
                {
                    Response.StatusCode = 403;
                    return Content("El usuario Admin no puede registrar ventas.");
                }

                var localId = await LocalIdActualAsync();
                var vm = await _service.BuildNuevaVentaAsync(localId);
                return PartialView("_NuevaVentaModal", vm);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }

        // =========================
        // Buscar SKUs (autocomplete)
        // =========================
        [HttpGet]
        public async Task<IActionResult> BuscarSkus(string term, int take = 20)
        {
            try
            {
                if (IsAdmin())
                {
                    Response.StatusCode = 403;
                    return Content("El usuario Admin no puede registrar ventas.");
                }

                var localId = await LocalIdActualAsync();
                var items = await _service.BuscarSkusAsync(localId, term, take);
                return Json(items);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }

        // =========================
        // Buscar Clientes (autocomplete)
        // =========================
        [HttpGet]
        public async Task<IActionResult> BuscarClientes(string term, int take = 20)
        {
            try
            {
                if (IsAdmin())
                {
                    Response.StatusCode = 403;
                    return Content("El usuario Admin no puede registrar ventas.");
                }

                var localId = await LocalIdActualAsync();
                var items = await _service.BuscarClientesAsync(localId, term, take);
                return Json(items);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }

        // =========================
        // Confirmar Venta (POST JSON)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirmar([FromBody] ConfirmarVentaVM vm)
        {
            try
            {
                if (IsAdmin())
                {
                    Response.StatusCode = 403;
                    return Content("El usuario Admin no puede registrar ventas.");
                }

                var localId = await LocalIdActualAsync();

                if (!ModelState.IsValid)
                {
                    Response.StatusCode = 400;
                    return Content("Datos inválidos.");
                }

                var ventaId = await _service.ConfirmarAsync(localId, vm);
                return Ok(new { ventaId });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }

        // =========================
        // Detalle (modal partial)
        // =========================
        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            try
            {
                // ✅ admin puede ver cualquier detalle (localScope null)
                int? localScope = IsAdmin() ? null : await LocalIdActualAsync();

                var vm = await _service.GetDetalleAsync(id, localScope);
                if (vm == null) return NotFound();

                return PartialView("_VentaDetalleModal", vm);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }

        // =========================
        // Toggle Estado (POST) - sin confirmación
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEstado(int id)
        {
            try
            {
                // ✅ admin: localScope null para poder togglear cualquier venta
                int? localScope = IsAdmin() ? null : await LocalIdActualAsync();

                await _service.ToggleEstadoAsync(id, localScope);

                // refresca partial (mantiene filtros si los mandás por query después; por ahora como lo tenías)
                return await Table(null, 1);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 400;
                return Content(ex.Message);
            }
        }
    }
}
