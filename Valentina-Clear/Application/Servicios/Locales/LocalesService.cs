using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.ViewModels.Locales;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Locales
{
    public class LocalesService : ILocalesService
    {
        private readonly AppDbContext _db;

        public LocalesService(AppDbContext db) => _db = db;

        public async Task<LocalesIndexVM> BuildIndexAsync(string? q, int page, int pageSize)
        {
            var vm = new LocalesIndexVM
            {
                Filtros = new LocalesFiltrosVM { Q = q },
                Table = await BuildTableAsync(q, page, pageSize),
                TotalLocales = await _db.Locales.AsNoTracking().CountAsync()
            };

            return vm;
        }

        public async Task<LocalesTableVM> BuildTableAsync(string? q, int page, int pageSize)
        {
            var query = _db.Locales.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var p = Busqueda.Contiene(q);
                query = query.Where(l =>
                    EF.Functions.ILike(EF.Functions.Unaccent(l.Nombre), p) ||
                    (l.Direccion != null && EF.Functions.ILike(EF.Functions.Unaccent(l.Direccion), p)));
            }

            var total = await query.CountAsync();

            var pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total
            };
            pager.Clamp();

            var items = await query
                .OrderBy(l => l.Nombre)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(l => new LocalRowVM
                {
                    Id = l.Id,
                    Nombre = l.Nombre,
                    Direccion = l.Direccion,
                    Activo = l.Activo
                })
                .ToListAsync();

            return new LocalesTableVM
            {
                Filtros = new LocalesFiltrosVM { Q = q },
                Pager = pager,
                Items = items,
                TotalLocales = await _db.Locales.AsNoTracking().CountAsync()
            };
        }

        public async Task CreateAsync(LocalFormVM form)
        {
            _db.Locales.Add(new Local
            {
                Nombre = Texto.Obligatorio(form.Nombre, "El nombre del local es obligatorio."),
                Direccion = Texto.Opcional(form.Direccion),
                Activo = true
            });

            await _db.SaveChangesAsync();
        }

        public async Task UpdateAsync(LocalFormVM form)
        {
            var local = await BuscarAsync(form.Id);

            local.Nombre = Texto.Obligatorio(form.Nombre, "El nombre del local es obligatorio.");
            local.Direccion = Texto.Opcional(form.Direccion);

            await _db.SaveChangesAsync();
        }

        public async Task ToggleActivoAsync(int id)
        {
            var local = await BuscarAsync(id);

            if (local.Activo && !await _db.Locales.AnyAsync(l => l.Id != id && l.Activo))
                throw new ReglaNegocioException("No se puede desactivar: es el único local activo.");

            local.Activo = !local.Activo;
            await _db.SaveChangesAsync();
        }

        private async Task<Local> BuscarAsync(int? id)
            => (id == null ? null : await _db.Locales.FirstOrDefaultAsync(x => x.Id == id.Value))
               ?? throw new ReglaNegocioException("El local no existe.");
    }
}
