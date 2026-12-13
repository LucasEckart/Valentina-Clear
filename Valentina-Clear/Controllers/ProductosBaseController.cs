using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Controllers
{
    [Authorize]

    public class ProductosBaseController : Controller
    {
        private readonly AppDbContext _db;

        public ProductosBaseController(AppDbContext db) => _db = db;

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string nombre, int categoriaId, string returnTab = "base")
        {
            nombre = (nombre ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "El nombre del producto base es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var catExiste = await _db.Categorias.AnyAsync(c => c.Id == categoriaId);
            if (!catExiste)
            {
                TempData["Error"] = "La categoría seleccionada no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            // Regla simple: nombre único por categoría
            var patron = Busqueda.Igual(nombre);
            var existe = await _db.ProductosBase.AnyAsync(p =>
                p.CategoriaId == categoriaId && EF.Functions.ILike(EF.Functions.Unaccent(p.Nombre), patron));
            if (existe)
            {
                TempData["Error"] = $"Ya existe un producto base '{nombre}' en esa categoría.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.ProductosBase.Add(new ProductoBase
            {
                Nombre = nombre,
                CategoriaId = categoriaId,
                Activo = true
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = "Producto base creado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string nombre, int categoriaId, string returnTab = "base")
        {
            nombre = (nombre ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "El nombre es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var pb = await _db.ProductosBase.FirstOrDefaultAsync(p => p.Id == id);
            if (pb == null)
            {
                TempData["Error"] = "El producto base no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var catExiste = await _db.Categorias.AnyAsync(c => c.Id == categoriaId);
            if (!catExiste)
            {
                TempData["Error"] = "La categoría seleccionada no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var existeOtro = await _db.ProductosBase.AnyAsync(p =>
                p.Id != id && p.CategoriaId == categoriaId && EF.Functions.ILike(EF.Functions.Unaccent(p.Nombre), Busqueda.Igual(nombre)));

            if (existeOtro)
            {
                TempData["Error"] = $"Ya existe otro producto base '{nombre}' en esa categoría.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            pb.Nombre = nombre;
            pb.CategoriaId = categoriaId;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Producto base actualizado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string returnTab = "base")
        {
            var pb = await _db.ProductosBase.FirstOrDefaultAsync(p => p.Id == id);
            if (pb == null)
            {
                TempData["Error"] = "El producto base no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            pb.Activo = !pb.Activo;
            await _db.SaveChangesAsync();

            TempData["Success"] = pb.Activo ? "Producto base activado." : "Producto base desactivado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string returnTab = "base")
        {
            var pb = await _db.ProductosBase.FirstOrDefaultAsync(p => p.Id == id);
            if (pb == null)
            {
                TempData["Error"] = "El producto base no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            // No borrar si tiene SKUs
            var enUso = await _db.ProductosSku.AnyAsync(s => s.ProductoBaseId == id);
            if (enUso)
            {
                TempData["Error"] = "No se puede eliminar: el producto base tiene SKUs asociados.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.ProductosBase.Remove(pb);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Producto base eliminado.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }
    }
}
