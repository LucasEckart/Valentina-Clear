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

        public async Task<GananciaVM> PorProductoAsync(int localId, PeriodoGanancia periodo, DateTime? desde, DateTime? hasta,
            OrdenGanancia orden = OrdenGanancia.Ganancia)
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

            IEnumerable<GananciaProductoVM> productos = filas
                .Select(f => new GananciaProductoVM
                {
                    ProductoId = f.ProductoId,
                    Nombre = f.Nombre,
                    Cantidad = f.Cantidad,
                    Vendido = f.Vendido,
                    Costo = f.ConCosto > 0 ? Math.Round(f.Costo, 2) : null,
                    Ganancia = f.ConCosto > 0 ? Math.Round(f.Ganancia, 2) : null,
                    ItemsSinCosto = f.SinCosto
                });
            var lista = Ordenar(productos, orden).ToList();

            return new GananciaVM
            {
                Periodo = periodo,
                Orden = Enum.IsDefined(orden) ? orden : OrdenGanancia.Ganancia,
                Desde = d,
                Hasta = h,
                TextoPeriodo = TextoPeriodo(periodo, d, h),
                TotalVendido = lista.Sum(p => p.Vendido),
                Ganancia = lista.Sum(p => p.Ganancia ?? 0m),
                ItemsSinCosto = lista.Sum(p => p.ItemsSinCosto),
                Productos = lista
            };
        }

        /// <summary>
        /// Orden de la tabla. En cada caso, a igual valor desempata lo que más plata dejó y después el nombre,
        /// para que el orden no cambie de una consulta a otra.
        /// </summary>
        public static IEnumerable<GananciaProductoVM> Ordenar(IEnumerable<GananciaProductoVM> productos, OrdenGanancia orden)
        {
            var ordenados = orden switch
            {
                OrdenGanancia.Cantidad => productos.OrderByDescending(p => p.Cantidad).ThenByDescending(p => p.Vendido),
                OrdenGanancia.Vendido => productos.OrderByDescending(p => p.Vendido).ThenByDescending(p => p.Ganancia ?? decimal.MinValue),
                // Por ganancia: lo vendido sin ningún costo no tiene ganancia calculada y va al final.
                _ => productos.OrderByDescending(p => p.Ganancia.HasValue).ThenByDescending(p => p.Ganancia).ThenByDescending(p => p.Vendido)
            };
            return ordenados.ThenBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase);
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
