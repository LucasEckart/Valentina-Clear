using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Productos
{
    public class ProductosService : IProductosService
    {
        /// <summary>Unidades de tamaño que ofrece el formulario.</summary>
        public static readonly string[] Unidades = { "L", "ml", "kg", "g", "Unidad" };

        private readonly AppDbContext _db;
        private readonly ICategoriasService _categorias;
        private readonly IMarcasService _marcas;

        public ProductosService(AppDbContext db, ICategoriasService categorias, IMarcasService marcas)
        {
            _db = db;
            _categorias = categorias;
            _marcas = marcas;
        }

        // =========================================================
        // Escrituras
        // =========================================================

        public async Task<int> CrearAsync(ProductoDatos datos)
        {
            var d = Validar(datos);
            await ExigirCodigoLibreAsync(d.CodigoBarra, excluirId: null);

            // La categoría o la marca nuevas se crean junto con el producto: o se guarda todo o nada.
            await using var tx = await _db.Database.BeginTransactionAsync();

            var producto = new Producto { Activo = true };
            await AplicarAsync(producto, d);
            _db.Productos.Add(producto);
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            return producto.Id;
        }

        public async Task EditarAsync(int id, ProductoDatos datos)
        {
            var producto = await BuscarAsync(id);
            var d = Validar(datos);
            await ExigirCodigoLibreAsync(d.CodigoBarra, excluirId: id);

            await using var tx = await _db.Database.BeginTransactionAsync();

            await AplicarAsync(producto, d);
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
        }

        public async Task CambiarPrecioAsync(int id, decimal? precioVenta, decimal? costo)
        {
            var producto = await BuscarAsync(id);
            ValidarPrecioYCosto(precioVenta, costo);

            producto.PrecioVenta = precioVenta;
            producto.Costo = costo;
            await _db.SaveChangesAsync(); // el historial registra el antes y el después
        }

        public async Task<bool> AlternarActivoAsync(int id)
        {
            var producto = await BuscarAsync(id);
            producto.Activo = !producto.Activo;
            await _db.SaveChangesAsync();
            return producto.Activo;
        }

        public async Task<string?> NombreRepetidoAsync(string? nombre, int? excluirId)
        {
            var n = Texto.Opcional(nombre);
            if (n == null) return null;

            var patron = Busqueda.Igual(n);
            return await _db.Productos.AsNoTracking()
                .Where(p => (excluirId == null || p.Id != excluirId) &&
                            EF.Functions.ILike(EF.Functions.Unaccent(p.Nombre), patron))
                .Select(p => p.Nombre)
                .FirstOrDefaultAsync();
        }

        private async Task<Producto> BuscarAsync(int id)
            => await _db.Productos.FirstOrDefaultAsync(p => p.Id == id)
               ?? throw new ReglaNegocioException("El producto no existe.");

        /// <summary>Normaliza y valida los datos; no toca la base.</summary>
        private static ProductoDatos Validar(ProductoDatos datos)
        {
            var d = datos with
            {
                Nombre = Texto.Obligatorio(datos.Nombre, "Escribí el nombre del producto."),
                Categoria = Texto.Obligatorio(datos.Categoria, "Elegí una categoría o escribí una nueva."),
                Marca = Texto.Opcional(datos.Marca),
                TamanoUnidad = Texto.Opcional(datos.TamanoUnidad),
                CodigoBarra = Texto.Opcional(datos.CodigoBarra)
            };

            if (d.Nombre!.Length > 160)
                throw new ReglaNegocioException("El nombre puede tener hasta 160 letras.");

            // Tamaño: opcional, pero si se carga va completo (cantidad y unidad).
            var hayCantidad = d.TamanoCantidad.HasValue;
            var hayUnidad = d.TamanoUnidad != null;
            if (hayCantidad != hayUnidad)
                throw new ReglaNegocioException("Para el tamaño completá la cantidad y la unidad, o dejá los dos vacíos.");
            if (d.TamanoCantidad is <= 0)
                throw new ReglaNegocioException("La cantidad del tamaño tiene que ser mayor a cero.");
            if (hayUnidad && !Unidades.Contains(d.TamanoUnidad))
                throw new ReglaNegocioException("Elegí una unidad de la lista.");

            ValidarPrecioYCosto(d.PrecioVenta, d.Costo);

            if (d.CodigoBarra is { Length: > 40 })
                throw new ReglaNegocioException("El código de barras puede tener hasta 40 caracteres.");

            return d;
        }

        /// <summary>
        /// El precio puede quedar vacío ("sin precio") pero nunca en cero ni negativo (F-08).
        /// El costo puede quedar vacío ("sin costo") y nunca es negativo; $0 vale (F-04).
        /// </summary>
        private static void ValidarPrecioYCosto(decimal? precio, decimal? costo)
        {
            if (precio is <= 0)
                throw new ReglaNegocioException("El precio tiene que ser mayor a cero. Si todavía no lo sabés, dejalo vacío.");
            if (costo is < 0)
                throw new ReglaNegocioException("El costo no puede ser negativo. Si no lo sabés, dejalo vacío.");
        }

        /// <summary>Límite duro de F-10: dos productos no pueden tener el mismo código de barras.</summary>
        private async Task ExigirCodigoLibreAsync(string? codigo, int? excluirId)
        {
            if (codigo == null) return;

            var otro = await _db.Productos.AsNoTracking()
                .Where(p => p.CodigoBarra == codigo && (excluirId == null || p.Id != excluirId))
                .Select(p => p.Nombre)
                .FirstOrDefaultAsync();

            if (otro != null)
                throw new ReglaNegocioException($"El código de barras {codigo} ya lo tiene otro producto: {otro}.");
        }

        private async Task AplicarAsync(Producto producto, ProductoDatos d)
        {
            producto.Nombre = d.Nombre!;
            producto.CategoriaId = await _categorias.ObtenerOCrearAsync(d.Categoria!);
            producto.MarcaId = d.Marca == null ? null : await _marcas.ObtenerOCrearAsync(d.Marca);
            producto.TamanoCantidad = d.TamanoCantidad;
            producto.TamanoUnidad = d.TamanoUnidad;
            producto.CodigoBarra = d.CodigoBarra;
            producto.PrecioVenta = d.PrecioVenta;
            producto.Costo = d.Costo;
        }

        // =========================================================
        // Pantalla de Productos
        // =========================================================

        public async Task<ProductosIndexVM> BuildIndexAsync(string? tab, ProductosFiltrosVM filtros, int page, int pageSize)
        {
            var t = (tab ?? "").Trim().ToLowerInvariant();
            var vm = new ProductosIndexVM
            {
                Tab = t is "categorias" or "marcas" ? t : "productos",
                Page = page,
                Filtros = filtros
            };

            await CargarContadoresAsync(vm);
            await CargarListasAsync(vm);

            switch (vm.Tab)
            {
                case "categorias": await CargarCategoriasAsync(vm, page, pageSize); break;
                case "marcas": await CargarMarcasAsync(vm, page, pageSize); break;
                default: await CargarProductosAsync(vm, page, pageSize); break;
            }

            return vm;
        }

        private async Task CargarContadoresAsync(ProductosIndexVM vm)
        {
            vm.TotalProductosActivos = await _db.Productos.AsNoTracking().CountAsync(p => p.Activo);
            vm.TotalCategorias = await _db.Categorias.AsNoTracking().CountAsync();
            vm.TotalMarcas = await _db.Marcas.AsNoTracking().CountAsync();
            vm.TotalSinCosto = await _db.Productos.AsNoTracking().CountAsync(p => p.Activo && p.Costo == null);
        }

        private async Task CargarListasAsync(ProductosIndexVM vm)
        {
            vm.CategoriasSelect = await _db.Categorias.AsNoTracking()
                .OrderBy(c => c.Nombre)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Nombre })
                .ToListAsync();

            vm.MarcasSelect = await _db.Marcas.AsNoTracking()
                .OrderBy(m => m.Nombre)
                .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Nombre })
                .ToListAsync();

            // Sugerencias del formulario de producto: solo las activas.
            vm.CategoriasActivas = await _db.Categorias.AsNoTracking()
                .Where(c => c.Activa).OrderBy(c => c.Nombre).Select(c => c.Nombre).ToListAsync();

            vm.MarcasActivas = await _db.Marcas.AsNoTracking()
                .Where(m => m.Activo).OrderBy(m => m.Nombre).Select(m => m.Nombre).ToListAsync();

            vm.CategoriasInactivas = await _db.Categorias.AsNoTracking()
                .Where(c => !c.Activa).Select(c => c.Nombre).ToListAsync();

            vm.MarcasInactivas = await _db.Marcas.AsNoTracking()
                .Where(m => !m.Activo).Select(m => m.Nombre).ToListAsync();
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

        private async Task CargarProductosAsync(ProductosIndexVM vm, int page, int pageSize)
        {
            IQueryable<Producto> query = _db.Productos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(vm.Filtros.Q))
            {
                var p = Busqueda.Contiene(vm.Filtros.Q);
                query = query.Where(x =>
                    EF.Functions.ILike(EF.Functions.Unaccent(x.Nombre), p) ||
                    (x.CodigoBarra != null && EF.Functions.ILike(x.CodigoBarra, p)));
            }

            if (vm.Filtros.CategoriaId.HasValue)
                query = query.Where(x => x.CategoriaId == vm.Filtros.CategoriaId.Value);

            if (vm.Filtros.MarcaId.HasValue)
                query = query.Where(x => x.MarcaId == vm.Filtros.MarcaId.Value);

            // Los que faltan cargar: activos y sin costo (el mismo número que muestra el aviso).
            if (vm.Filtros.SinCosto)
                query = query.Where(x => x.Activo && x.Costo == null);

            vm.ProductosPager = await PaginarAsync(query, page, pageSize);

            vm.Productos = await query
                .OrderBy(x => x.Nombre)
                .Skip((vm.ProductosPager.Page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ProductoRowVM
                {
                    Id = x.Id,
                    Nombre = x.Nombre,
                    CategoriaNombre = x.Categoria.Nombre,
                    CategoriaColorHex = x.Categoria.ColorHex,
                    MarcaNombre = x.Marca != null ? x.Marca.Nombre : null,
                    TamanoCantidad = x.TamanoCantidad,
                    TamanoUnidad = x.TamanoUnidad,
                    CodigoBarra = x.CodigoBarra,
                    PrecioVenta = x.PrecioVenta,
                    Costo = x.Costo,
                    Activo = x.Activo,
                    // F-06: el stock es la suma de los movimientos; sin ingreso ni conteo, "sin contar".
                    Stock = x.MovimientosStock.Any(m => m.Tipo == TipoMovimientoStock.Ingreso || m.Tipo == TipoMovimientoStock.Ajuste)
                        ? x.MovimientosStock.Sum(m => m.Cantidad)
                        : null,
                    StockMinimo = x.StockMinimo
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
