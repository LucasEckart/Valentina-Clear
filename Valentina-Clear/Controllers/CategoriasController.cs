using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Controllers
{
    [Authorize]

    public class CategoriasController : Controller
    {
        private readonly AppDbContext _db;

        public CategoriasController(AppDbContext db)
        {
            _db = db;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string nombre, string? descripcion, string? colorHex, string returnTab = "categorias")
        {
            nombre = (nombre ?? "").Trim();
            descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
            colorHex = string.IsNullOrWhiteSpace(colorHex) ? null : colorHex.Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "El nombre de la categoría es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var patron = Busqueda.Igual(nombre);
            var existe = await _db.Categorias.AnyAsync(c => EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), patron));
            if (existe)
            {
                TempData["Error"] = $"Ya existe una categoría llamada '{nombre}'.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.Categorias.Add(new Categoria
            {
                Nombre = nombre,
                Descripcion = descripcion,
                ColorHex = colorHex,
                Activa = true
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = "Categoría creada correctamente.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string nombre, string? descripcion, string? colorHex, string returnTab = "categorias")
        {
            nombre = (nombre ?? "").Trim();
            descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
            colorHex = string.IsNullOrWhiteSpace(colorHex) ? null : colorHex.Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "El nombre es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var cat = await _db.Categorias.FirstOrDefaultAsync(c => c.Id == id);
            if (cat == null)
            {
                TempData["Error"] = "La categoría no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var patron = Busqueda.Igual(nombre);
            var existeOtro = await _db.Categorias.AnyAsync(c => c.Id != id && EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), patron));
            if (existeOtro)
            {
                TempData["Error"] = $"Ya existe otra categoría llamada '{nombre}'.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            cat.Nombre = nombre;
            cat.Descripcion = descripcion;
            cat.ColorHex = colorHex;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Categoría actualizada.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string returnTab = "categorias")
        {
            var cat = await _db.Categorias.FirstOrDefaultAsync(c => c.Id == id);
            if (cat == null)
            {
                TempData["Error"] = "La categoría no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            // Evitar borrar si está en uso (ProductoBase -> CategoriaId)
            var enUso = await _db.ProductosBase.AnyAsync(p => p.CategoriaId == id);
            if (enUso)
            {
                TempData["Error"] = "No se puede eliminar: la categoría está asociada a productos.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.Categorias.Remove(cat);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Categoría eliminada.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActiva(int id, string returnTab = "categorias")
        {
            var cat = await _db.Categorias.FirstOrDefaultAsync(c => c.Id == id);
            if (cat == null)
            {
                TempData["Error"] = "La categoría no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            cat.Activa = !cat.Activa;
            await _db.SaveChangesAsync();

            TempData["Success"] = cat.Activa ? "Categoría activada." : "Categoría desactivada.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

    }
}
