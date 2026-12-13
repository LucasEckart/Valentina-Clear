using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Controllers
{
    [Authorize]

    public class SkusController : Controller
    {
        private readonly AppDbContext _db;
        public SkusController(AppDbContext db) => _db = db;

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int productoBaseId,
            int marcaId,
            decimal tamanoCantidad,
            string tamanoUnidad,
            string? codigoBarra,
            decimal? precioVenta,
            string returnTab = "skus")
        {
            tamanoUnidad = (tamanoUnidad ?? "").Trim();
            codigoBarra = string.IsNullOrWhiteSpace(codigoBarra) ? null : codigoBarra.Trim();

            if (productoBaseId <= 0 || marcaId <= 0)
            {
                TempData["Error"] = "Producto base y marca son obligatorios.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            if (tamanoCantidad <= 0 || string.IsNullOrWhiteSpace(tamanoUnidad))
            {
                TempData["Error"] = "Tamaño (cantidad + unidad) es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var pbExiste = await _db.ProductosBase.AnyAsync(p => p.Id == productoBaseId);
            var marcaExiste = await _db.Marcas.AnyAsync(m => m.Id == marcaId);
            if (!pbExiste || !marcaExiste)
            {
                TempData["Error"] = "Producto base o marca inválidos.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            // Regla MVP: evitar duplicado exacto dentro del mismo producto base
            var existe = await _db.ProductosSku.AnyAsync(s =>
                s.ProductoBaseId == productoBaseId &&
                s.MarcaId == marcaId &&
                s.TamanoCantidad == tamanoCantidad &&
                s.TamanoUnidad == tamanoUnidad);

            if (existe)
            {
                TempData["Error"] = "Ya existe un SKU con esa combinación (producto base + marca + tamaño).";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.ProductosSku.Add(new ProductoSku
            {
                ProductoBaseId = productoBaseId,
                MarcaId = marcaId,
                TamanoCantidad = tamanoCantidad,
                TamanoUnidad = tamanoUnidad,
                CodigoBarra = codigoBarra,
                PrecioVenta = precioVenta,
                Activo = true
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = "SKU creado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            int productoBaseId,
            int marcaId,
            decimal tamanoCantidad,
            string tamanoUnidad,
            string? codigoBarra,
            decimal? precioVenta,
            string returnTab = "skus")
        {
            tamanoUnidad = (tamanoUnidad ?? "").Trim();
            codigoBarra = string.IsNullOrWhiteSpace(codigoBarra) ? null : codigoBarra.Trim();

            var sku = await _db.ProductosSku.FirstOrDefaultAsync(s => s.Id == id);
            if (sku == null)
            {
                TempData["Error"] = "El SKU no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            if (productoBaseId <= 0 || marcaId <= 0)
            {
                TempData["Error"] = "Producto base y marca son obligatorios.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            if (tamanoCantidad <= 0 || string.IsNullOrWhiteSpace(tamanoUnidad))
            {
                TempData["Error"] = "Tamaño (cantidad + unidad) es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var existeOtro = await _db.ProductosSku.AnyAsync(s =>
                s.Id != id &&
                s.ProductoBaseId == productoBaseId &&
                s.MarcaId == marcaId &&
                s.TamanoCantidad == tamanoCantidad &&
                s.TamanoUnidad == tamanoUnidad);

            if (existeOtro)
            {
                TempData["Error"] = "Ya existe otro SKU con esa combinación.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            sku.ProductoBaseId = productoBaseId;
            sku.MarcaId = marcaId;
            sku.TamanoCantidad = tamanoCantidad;
            sku.TamanoUnidad = tamanoUnidad;
            sku.CodigoBarra = codigoBarra;
            sku.PrecioVenta = precioVenta;

            await _db.SaveChangesAsync();

            TempData["Success"] = "SKU actualizado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string returnTab = "skus")
        {
            var sku = await _db.ProductosSku.FirstOrDefaultAsync(s => s.Id == id);
            if (sku == null)
            {
                TempData["Error"] = "El SKU no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            sku.Activo = !sku.Activo;
            await _db.SaveChangesAsync();

            TempData["Success"] = sku.Activo ? "SKU activado." : "SKU desactivado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string returnTab = "skus")
        {
            var sku = await _db.ProductosSku.FirstOrDefaultAsync(s => s.Id == id);
            if (sku == null)
            {
                TempData["Error"] = "El SKU no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            // no eliminar si está en uso por ventas
            var enUso = await _db.VentaItems.AnyAsync(v => v.ProductoSkuId == id);
            if (enUso)
            {
                TempData["Error"] = "No se puede eliminar: el SKU está en uso en ventas.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.ProductosSku.Remove(sku);
            await _db.SaveChangesAsync();

            TempData["Success"] = "SKU eliminado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }
    }
}
