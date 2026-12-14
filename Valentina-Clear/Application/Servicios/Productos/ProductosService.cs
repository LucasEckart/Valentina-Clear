using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Productos
{
    public class ProductosService : IProductosService
    {
        private readonly AppDbContext _db;

        public ProductosService(AppDbContext db) => _db = db;

        public async Task<ProductosIndexVM> BuildIndexAsync(string? tab, ProductosFiltrosVM filtros, int page, int pageSize)
        {
            var vm = new ProductosIndexVM
            {
                Tab = string.IsNullOrWhiteSpace(tab) ? "skus" : tab.Trim().ToLowerInvariant(),
                Page = page,
                Filtros = filtros
            };

            await CargarContadoresAsync(vm);
            await CargarDesplegablesAsync(vm);

            switch (vm.Tab)
            {
                case "categorias": await CargarCategoriasAsync(vm, page, pageSize); break;
                case "marcas": await CargarMarcasAsync(vm, page, pageSize); break;
                case "base": await CargarProductosBaseAsync(vm, page, pageSize); break;
                case "skus": await CargarSkusAsync(vm, page, pageSize); break;
            }

            return vm;
        }

        private async Task CargarContadoresAsync(ProductosIndexVM vm)
        {
            vm.TotalProductosBase = await _db.ProductosBase.AsNoTracking().CountAsync();
            vm.TotalSkusActivos = await _db.ProductosSku.AsNoTracking().CountAsync(s => s.Activo);
            vm.TotalCategorias = await _db.Categorias.AsNoTracking().CountAsync();
            vm.TotalMarcas = await _db.Marcas.AsNoTracking().CountAsync();
        }

        private async Task CargarDesplegablesAsync(ProductosIndexVM vm)
        {
            vm.CategoriasSelect = await _db.Categorias.AsNoTracking()
                .OrderBy(c => c.Nombre)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Nombre })
                .ToListAsync();

            vm.MarcasSelect = await _db.Marcas.AsNoTracking()
                .OrderBy(m => m.Nombre)
                .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Nombre })
                .ToListAsync();

            vm.ProductosBaseSelect = await _db.ProductosBase.AsNoTracking()
                .OrderBy(p => p.Nombre)
                .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Nombre })
                .ToListAsync();
        }

        private async Task CargarCategoriasAsync(ProductosIndexVM vm, int page, int pageSize)
        {
            IQueryable<Categoria> query = _db.Categorias.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(vm.Filtros.Q))
            {
                var p = Busqueda.Contiene(vm.Filtros.Q);
                query = query.Where(c =>
                    EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), p) ||
                    (c.Descripcion != null && EF.Functions.ILike(EF.Functions.Unaccent(c.Descripcion), p)));
            }

            vm.CategoriasPager = await PaginarAsync(query, page, pageSize);

            vm.Categorias = await query
                .OrderBy(c => c.Nombre)
                .Skip((vm.CategoriasPager.Page - 1) * pageSize)
                .Take(pageSize)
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

        private async Task CargarMarcasAsync(ProductosIndexVM vm, int page, int pageSize)
        {
            IQueryable<Marca> query = _db.Marcas.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(vm.Filtros.Q))
            {
                var p = Busqueda.Contiene(vm.Filtros.Q);
                query = query.Where(m => EF.Functions.ILike(EF.Functions.Unaccent(m.Nombre), p));
            }

            vm.MarcasPager = await PaginarAsync(query, page, pageSize);

            vm.Marcas = await query
                .OrderBy(m => m.Nombre)
                .Skip((vm.MarcasPager.Page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new MarcaRowVM
                {
                    Id = m.Id,
                    Nombre = m.Nombre,
                    Activo = m.Activo,
                    ColorHex = m.ColorHex
                })
                .ToListAsync();
        }

        private async Task CargarProductosBaseAsync(ProductosIndexVM vm, int page, int pageSize)
        {
            IQueryable<ProductoBase> query = _db.ProductosBase.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(vm.Filtros.Q))
            {
                var p = Busqueda.Contiene(vm.Filtros.Q);
                query = query.Where(x => EF.Functions.ILike(EF.Functions.Unaccent(x.Nombre), p));
            }

            if (vm.Filtros.CategoriaId.HasValue)
                query = query.Where(x => x.CategoriaId == vm.Filtros.CategoriaId.Value);

            vm.ProductosBasePager = await PaginarAsync(query, page, pageSize);

            vm.ProductosBase = await query
                .OrderBy(x => x.Nombre)
                .Skip((vm.ProductosBasePager.Page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ProductoBaseRowVM
                {
                    Id = x.Id,
                    Nombre = x.Nombre,
                    CategoriaNombre = x.Categoria.Nombre,
                    CategoriaColorHex = x.Categoria.ColorHex,
                    Activo = x.Activo,
                    CantSkus = x.Skus.Count
                })
                .ToListAsync();
        }

        private async Task CargarSkusAsync(ProductosIndexVM vm, int page, int pageSize)
        {
            IQueryable<ProductoSku> query = _db.ProductosSku.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(vm.Filtros.Q))
            {
                var p = Busqueda.Contiene(vm.Filtros.Q);
                query = query.Where(s =>
                    EF.Functions.ILike(EF.Functions.Unaccent(s.ProductoBase.Nombre), p) ||
                    (s.CodigoBarra != null && EF.Functions.ILike(s.CodigoBarra, p)));
            }

            if (vm.Filtros.CategoriaId.HasValue)
                query = query.Where(s => s.ProductoBase.CategoriaId == vm.Filtros.CategoriaId.Value);

            if (vm.Filtros.MarcaId.HasValue)
                query = query.Where(s => s.MarcaId == vm.Filtros.MarcaId.Value);

            vm.SkusPager = await PaginarAsync(query, page, pageSize);

            vm.Skus = await query
                .OrderBy(s => s.ProductoBase.Nombre)
                .ThenBy(s => s.Marca.Nombre)
                .ThenBy(s => s.TamanoUnidad)
                .ThenBy(s => s.TamanoCantidad)
                .Skip((vm.SkusPager.Page - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new SkuRowVM
                {
                    Id = s.Id,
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

        private static async Task<PagerVM> PaginarAsync<T>(IQueryable<T> query, int page, int pageSize)
        {
            var pager = new PagerVM { Page = page, PageSize = pageSize, TotalItems = await query.CountAsync() };
            pager.Clamp();
            return pager;
        }
    }
}
