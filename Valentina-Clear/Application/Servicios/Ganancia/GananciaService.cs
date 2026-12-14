using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.ViewModels.Ganancia;

namespace Valentina_Clear.Application.Servicios.Ganancia
{
    public class GananciaService : IGananciaService
    {
        private readonly AppDbContext _db;

        public GananciaService(AppDbContext db) => _db = db;

        public async Task<GananciaVM> PorProductoAsync(int localId, PeriodoGanancia periodo, DateTime? desde, DateTime? hasta)
        {
            // Es una consulta: en vez de dar error, una fecha que falta se completa y un rango al revés se da vuelta.
            var (d, h) = Rango(periodo, desde, hasta);
            if (d > h) (d, h) = (h, d);

            var items = Ganancias.ItemsConfirmados(_db, localId, Fechas.InicioDiaUtc(d), Fechas.InicioDiaUtc(h.AddDays(1)));

            var filas = await items
                .GroupBy(i => new { i.ProductoId, i.Producto.Nombre })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.Nombre,
                    Cantidad = g.Sum(i => i.Cantidad),
                    Vendido = g.Sum(i => i.Subtotal),
                    Costo = g.Sum(i => i.CostoUnitario != null ? i.CostoUnitario.Value * i.Cantidad : 0m),
                    Ganancia = g.Sum(i => i.CostoUnitario != null ? (i.PrecioUnitario - i.CostoUnitario.Value) * i.Cantidad : 0m),
                    ConCosto = g.Count(i => i.CostoUnitario != null),
                    SinCosto = g.Count(i => i.CostoUnitario == null)
                })
                .ToListAsync();

            var productos = filas
                .Select(f => new GananciaProductoVM
                {
                    ProductoId = f.ProductoId,
                    Nombre = f.Nombre,
                    Cantidad = f.Cantidad,
                    Vendido = f.Vendido,
                    Costo = f.ConCosto > 0 ? Math.Round(f.Costo, 2) : null,
                    Ganancia = f.ConCosto > 0 ? Math.Round(f.Ganancia, 2) : null,
                    ItemsSinCosto = f.SinCosto
                })
                .OrderByDescending(p => p.Ganancia.HasValue)
                .ThenByDescending(p => p.Ganancia)
                .ThenByDescending(p => p.Vendido)
                .ToList();

            return new GananciaVM
            {
                Periodo = periodo,
                Desde = d,
                Hasta = h,
                TextoPeriodo = TextoPeriodo(periodo, d, h),
                TotalVendido = productos.Sum(p => p.Vendido),
                Ganancia = productos.Sum(p => p.Ganancia ?? 0m),
                ItemsSinCosto = productos.Sum(p => p.ItemsSinCosto),
                Productos = productos
            };
        }

        /// <summary>Días del período (hora argentina), inclusive. La semana empieza el lunes.</summary>
        public static (DateTime Desde, DateTime Hasta) Rango(PeriodoGanancia periodo, DateTime? desde, DateTime? hasta)
        {
            var hoy = Fechas.HoyLocal();
            return periodo switch
            {
                PeriodoGanancia.Hoy => (hoy, hoy),
                PeriodoGanancia.Semana => (hoy.AddDays(-(((int)hoy.DayOfWeek + 6) % 7)), hoy),
                PeriodoGanancia.Fechas => ((desde ?? hasta ?? hoy).Date, (hasta ?? desde ?? hoy).Date),
                _ => (new DateTime(hoy.Year, hoy.Month, 1), hoy)
            };
        }

        private static string TextoPeriodo(PeriodoGanancia periodo, DateTime d, DateTime h)
        {
            var rango = d == h ? $"el {d:dd/MM/yyyy}" : $"del {d:dd/MM/yyyy} al {h:dd/MM/yyyy}";
            return periodo switch
            {
                PeriodoGanancia.Hoy => "Hoy",
                PeriodoGanancia.Semana => $"Esta semana ({rango})",
                PeriodoGanancia.Mes => $"Este mes ({rango})",
                _ => char.ToUpper(rango[0]) + rango[1..]
            };
        }
    }
}
