using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.ViewModels.Historial;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Historial
{
    public class HistorialService : IHistorialService
    {
        private readonly AppDbContext _db;

        public HistorialService(AppDbContext db) => _db = db;

        public async Task<HistorialIndexVM> BuildIndexAsync(HistorialFiltrosVM filtros, int page, int pageSize)
        {
            var query = Filtrar(_db.Historial.AsNoTracking(), filtros);

            var pager = new PagerVM { Page = page, PageSize = pageSize, TotalItems = await query.CountAsync() };
            pager.Clamp();

            // Lo más nuevo primero.
            var registros = await query
                .OrderByDescending(r => r.FechaHora).ThenByDescending(r => r.Id)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .ToListAsync();

            return new HistorialIndexVM
            {
                Filtros = filtros,
                Pager = pager,
                Cuentas = await CuentasAsync(filtros.Cuenta),
                Grupos = Grupos(filtros.Grupo),
                Acciones = Acciones(filtros.Accion),
                Items = registros.Select(r => new HistorialRowVM
                {
                    FechaHora = r.FechaHora,
                    Cuenta = r.UsuarioNombre,
                    Tipo = FrasesHistorial.Tipo(r.Tipo),
                    Frase = FrasesHistorial.Frase(r),
                    Detalle = FrasesHistorial.Detalle(r)
                }).ToList()
            };
        }

        private static IQueryable<RegistroHistorial> Filtrar(IQueryable<RegistroHistorial> query, HistorialFiltrosVM f)
        {
            // Las fechas del filtro son días de Argentina; la base guarda UTC.
            if (f.Desde.HasValue)
            {
                var desde = Fechas.InicioDiaUtc(f.Desde.Value);
                query = query.Where(r => r.FechaHora >= desde);
            }

            if (f.Hasta.HasValue)
            {
                var hasta = Fechas.InicioDiaUtc(f.Hasta.Value.Date.AddDays(1));
                query = query.Where(r => r.FechaHora < hasta);
            }

            if (f.Cuenta == HistorialFiltrosVM.Sistema)
                query = query.Where(r => r.UsuarioId == null);
            else if (!string.IsNullOrEmpty(f.Cuenta))
                query = query.Where(r => r.UsuarioId == f.Cuenta);

            if (f.Grupo.HasValue)
            {
                var tipos = TiposDe(f.Grupo.Value);
                query = query.Where(r => tipos.Contains(r.Tipo));
            }

            if (f.Accion.HasValue)
            {
                var acciones = AccionesDe(f.Accion.Value);
                query = query.Where(r => acciones.Contains(r.Accion));
            }

            return query;
        }

        private static AccionHistorial[] AccionesDe(AccionFiltro accion) => accion switch
        {
            AccionFiltro.Altas => [AccionHistorial.Alta],
            AccionFiltro.Cambios => [AccionHistorial.Cambio],
            AccionFiltro.Anulaciones => [AccionHistorial.Anulacion, AccionHistorial.Reconfirmacion],
            _ => [AccionHistorial.Activacion, AccionHistorial.Desactivacion]
        };

        private static List<SelectListItem> Acciones(AccionFiltro? elegida)
        {
            var opciones = new (AccionFiltro Valor, string Texto)[]
            {
                (AccionFiltro.Altas, "Altas, ventas, ingresos y conteos"),
                (AccionFiltro.Cambios, "Cambios"),
                (AccionFiltro.Anulaciones, "Anulaciones"),
                (AccionFiltro.Activaciones, "Activó o desactivó")
            };

            return opciones
                .Select(o => new SelectListItem(o.Texto, o.Valor.ToString(), o.Valor == elegida))
                .Prepend(new SelectListItem("Todas", "", elegida == null))
                .ToList();
        }

        private static TipoRegistro[] TiposDe(GrupoHistorial grupo) => grupo switch
        {
            GrupoHistorial.Ventas => [TipoRegistro.Venta],
            GrupoHistorial.Productos => [TipoRegistro.Producto],
            GrupoHistorial.CategoriasYMarcas => [TipoRegistro.Categoria, TipoRegistro.Marca],
            GrupoHistorial.Clientes => [TipoRegistro.Cliente],
            GrupoHistorial.Usuarios => [TipoRegistro.Usuario],
            GrupoHistorial.Stock => [TipoRegistro.Stock],
            _ => [TipoRegistro.Local, TipoRegistro.TipoVenta, TipoRegistro.MedioPago]
        };

        private static List<SelectListItem> Grupos(GrupoHistorial? elegido)
        {
            var opciones = new (GrupoHistorial Valor, string Texto)[]
            {
                (GrupoHistorial.Ventas, "Ventas"),
                (GrupoHistorial.Productos, "Productos"),
                (GrupoHistorial.Stock, "Stock (ingresos y conteos)"),
                (GrupoHistorial.CategoriasYMarcas, "Categorías y marcas"),
                (GrupoHistorial.Clientes, "Clientes"),
                (GrupoHistorial.Usuarios, "Usuarios"),
                (GrupoHistorial.Otros, "Otros (local, medios de pago)")
            };

            return opciones
                .Select(o => new SelectListItem(o.Texto, o.Valor.ToString(), o.Valor == elegido))
                .Prepend(new SelectListItem("Todo", "", elegido == null))
                .ToList();
        }

        /// <summary>Todas las cuentas (también las desactivadas: su historial se sigue viendo) y "Sistema".</summary>
        private async Task<List<SelectListItem>> CuentasAsync(string? elegida)
        {
            var cuentas = await _db.Users.AsNoTracking()
                .OrderBy(u => u.UserName)
                .Select(u => new { u.Id, u.UserName, u.Activo })
                .ToListAsync();

            var items = new List<SelectListItem> { new("Todas", "", string.IsNullOrEmpty(elegida)) };
            items.AddRange(cuentas.Select(c =>
                new SelectListItem(c.UserName + (c.Activo ? "" : " (desactivada)"), c.Id, c.Id == elegida)));
            items.Add(new SelectListItem("Sistema", HistorialFiltrosVM.Sistema, elegida == HistorialFiltrosVM.Sistema));
            return items;
        }
    }
}
