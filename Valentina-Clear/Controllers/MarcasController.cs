using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Controllers
{
    [Authorize]

    public class MarcasController : Controller
    {
        private readonly AppDbContext _db;

        public MarcasController(AppDbContext db) => _db = db;

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string nombre, string returnTab = "marcas")
        {
            nombre = (nombre ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "El nombre de la marca es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var patron = Busqueda.Igual(nombre);
            var existe = await _db.Marcas.AnyAsync(m => EF.Functions.ILike(EF.Functions.Unaccent(m.Nombre), patron));
            if (existe)
            {
                TempData["Error"] = $"Ya existe una marca llamada '{nombre}'.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.Marcas.Add(new Marca
            {
                Nombre = nombre,
                Activo = true
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = "Marca creada correctamente.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string nombre, string returnTab = "marcas")
        {
            nombre = (nombre ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                TempData["Error"] = "El nombre es obligatorio.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var marca = await _db.Marcas.FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null)
            {
                TempData["Error"] = "La marca no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            var patron = Busqueda.Igual(nombre);
            var existeOtra = await _db.Marcas.AnyAsync(m => m.Id != id && EF.Functions.ILike(EF.Functions.Unaccent(m.Nombre), patron));
            if (existeOtra)
            {
                TempData["Error"] = $"Ya existe otra marca llamada '{nombre}'.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            marca.Nombre = nombre;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Marca actualizada.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActivo(int id, string returnTab = "marcas")
        {
            var marca = await _db.Marcas.FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null)
            {
                TempData["Error"] = "La marca no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            marca.Activo = !marca.Activo;
            await _db.SaveChangesAsync();

            TempData["Success"] = marca.Activo ? "Marca activada." : "Marca desactivada.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string returnTab = "marcas")
        {
            var marca = await _db.Marcas.FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null)
            {
                TempData["Error"] = "La marca no existe.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            // No se puede eliminar si está en uso (SKU -> MarcaId)
            var enUso = await _db.ProductosSku.AnyAsync(s => s.MarcaId == id);
            if (enUso)
            {
                TempData["Error"] = "No se puede eliminar: la marca está asociada a SKUs.";
                return RedirectToAction("Index", "Productos", new { tab = returnTab });
            }

            _db.Marcas.Remove(marca);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Marca eliminada.";
            return RedirectToAction("Index", "Productos", new { tab = returnTab });
        }
    }
}
