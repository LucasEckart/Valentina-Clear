using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Controllers
{
    [Authorize]

    public class ProductosController : Controller
    {
        private readonly AppDbContext _db;

        public ProductosController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tab,
            string? q,
            int? categoriaId,
            int? marcaId,
            int page = 1
        )
        {
            const int pageSize = 10;

            // Tab default
            tab = string.IsNullOrWhiteSpace(tab)
                ? "skus"
                : tab.Trim().ToLowerInvariant();

            var vm = new ProductosIndexVM
            {
                Tab = tab,
                Page = page,
                Filtros = new ProductosFiltrosVM
                {
                    Q = q,
                    CategoriaId = categoriaId,
                    MarcaId = marcaId
                }
            };

            var qTerm = vm.Filtros.Q;

            // ===== Stats =====
            vm.TotalProductosBase = await _db.ProductosBase.AsNoTracking().CountAsync();
            vm.TotalSkusActivos = await _db.ProductosSku.AsNoTracking().CountAsync(s => s.Activo);
            vm.TotalCategorias = await _db.Categorias.AsNoTracking().CountAsync();
            vm.TotalMarcas = await _db.Marcas.AsNoTracking().CountAsync();

            // ===== Dropdowns =====
            vm.CategoriasSelect = await _db.Categorias
                .AsNoTracking()
                .OrderBy(c => c.Nombre)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Nombre
                })
                .ToListAsync();

            vm.MarcasSelect = await _db.Marcas
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = m.Nombre
                })
                .ToListAsync();

            vm.ProductosBaseSelect = await _db.ProductosBase
                .AsNoTracking()
                .OrderBy(p => p.Nombre)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.Nombre
                })
                .ToListAsync();

            // ===== TAB: CATEGORIAS (CON PAGINADOR) =====
            if (tab == "categorias")
            {
                IQueryable<Categoria> query = _db.Categorias.AsNoTracking();

                if (!string.IsNullOrWhiteSpace(qTerm))
                {
                    var p = Busqueda.Contiene(qTerm);
                    query = query.Where(c =>
                        EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), p) ||
                        (c.Descripcion != null && EF.Functions.ILike(EF.Functions.Unaccent(c.Descripcion), p)));
                }

                var total = await query.CountAsync();

                vm.CategoriasPager = new PagerVM
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = total
                };
                vm.CategoriasPager.Clamp();

                vm.Categorias = await query
                    .OrderBy(c => c.Nombre)
                    .Skip((vm.CategoriasPager.Page - 1) * vm.CategoriasPager.PageSize)
                    .Take(vm.CategoriasPager.PageSize)
                    .Select(c => new CategoriaRowVM
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        Descripcion = c.Descripcion,
                        ColorHex = c.ColorHex,
                        Activa = c.Activa
                    })
                    .ToListAsync();
            }

            // ===== TAB: MARCAS =====
            if (tab == "marcas")
            {
                var query = _db.Marcas.AsNoTracking();

                if (!string.IsNullOrWhiteSpace(q))
                {
                    var p = Busqueda.Contiene(q);
                    query = query.Where(m => EF.Functions.ILike(EF.Functions.Unaccent(m.Nombre), p));
                }

                var total = await query.CountAsync();

                vm.MarcasPager = new PagerVM
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = total
                };
                vm.MarcasPager.Clamp();

                vm.Marcas = await query
                    .OrderBy(m => m.Nombre)
                    .Skip((vm.MarcasPager.Page - 1) * vm.MarcasPager.PageSize)
                    .Take(vm.MarcasPager.PageSize)
                    .Select(m => new MarcaRowVM
                    {
                        Id = m.Id,
                        Nombre = m.Nombre,
                        Activo = m.Activo,
                        ColorHex = m.ColorHex
                    })
                    .ToListAsync();
            }

            // ===== TAB: BASE =====
            if (tab == "base")
            {
                IQueryable<ProductoBase> query = _db.ProductosBase
                    .AsNoTracking()
                    .Include(p => p.Categoria);

                if (!string.IsNullOrWhiteSpace(qTerm))
                {
                    var patron = Busqueda.Contiene(qTerm);
                    query = query.Where(p => EF.Functions.ILike(EF.Functions.Unaccent(p.Nombre), patron));
                }

                if (categoriaId.HasValue)
                {
                    query = query.Where(p => p.CategoriaId == categoriaId.Value);
                }

                var total = await query.CountAsync();

                vm.ProductosBasePager = new PagerVM
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = total
                };
                vm.ProductosBasePager.Clamp();

                vm.ProductosBase = await query
                    .OrderBy(p => p.Nombre)
                    .Skip((vm.ProductosBasePager.Page - 1) * vm.ProductosBasePager.PageSize)
                    .Take(vm.ProductosBasePager.PageSize)
                    .Select(p => new ProductoBaseRowVM
                    {
                        Id = p.Id,
                        Nombre = p.Nombre,
                        CategoriaNombre = p.Categoria.Nombre,
                        CategoriaColorHex = p.Categoria.ColorHex,
                        Activo = p.Activo,
                        CantSkus = p.Skus.Count
                    })
                    .ToListAsync();
            }

            // ===== TAB: SKUS =====
            if (tab == "skus")
            {
                IQueryable<ProductoSku> query = _db.ProductosSku
                    .AsNoTracking()
                    .Include(s => s.ProductoBase).ThenInclude(pb => pb.Categoria)
                    .Include(s => s.Marca);

                if (!string.IsNullOrWhiteSpace(qTerm))
                {
                    var p = Busqueda.Contiene(qTerm);
                    query = query.Where(s =>
                        EF.Functions.ILike(EF.Functions.Unaccent(s.ProductoBase.Nombre), p) ||
                        (s.CodigoBarra != null && EF.Functions.ILike(s.CodigoBarra, p)));
                }

                if (categoriaId.HasValue)
                {
                    query = query.Where(s => s.ProductoBase.CategoriaId == categoriaId.Value);
                }

                if (marcaId.HasValue)
                {
                    query = query.Where(s => s.MarcaId == marcaId.Value);
                }

                var total = await query.CountAsync();

                vm.SkusPager = new PagerVM
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = total
                };
                vm.SkusPager.Clamp();

                vm.Skus = await query
                    .OrderBy(s => s.ProductoBase.Nombre)
                    .ThenBy(s => s.Marca.Nombre)
                    .ThenBy(s => s.TamanoUnidad)
                    .ThenBy(s => s.TamanoCantidad)
                    .Skip((vm.SkusPager.Page - 1) * vm.SkusPager.PageSize)
                    .Take(vm.SkusPager.PageSize)
                    .Select(s => new SkuRowVM
                    {
                        Id = s.Id,

                        // ✅ CORRECCIÓN: estos 2 IDs son los que necesitás para precargar los <select>
                        ProductoBaseId = s.ProductoBaseId,
                        MarcaId = s.MarcaId,

                        ProductoBaseNombre = s.ProductoBase.Nombre,
                        CategoriaNombre = s.ProductoBase.Categoria.Nombre,
                        CategoriaColorHex = s.ProductoBase.Categoria.ColorHex,
                        MarcaNombre = s.Marca.Nombre,
                        MarcaColorHex = s.Marca.ColorHex,
                        TamanoCantidad = s.TamanoCantidad,
                        TamanoUnidad = s.TamanoUnidad,
                        CodigoBarra = s.CodigoBarra,
                        PrecioVenta = s.PrecioVenta,
                        Activo = s.Activo
                    })
                    .ToListAsync();
            }

            ViewData["Title"] = "Productos";
            return View(vm);
        }
    }
}
