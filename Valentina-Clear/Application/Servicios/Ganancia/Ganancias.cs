using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Application.Servicios.Ganancia
{
    /// <summary>
    /// F-05: cómo se calcula la ganancia, en un solo lugar.
    /// - Ganancia de un ítem = (precio cobrado − costo congelado al vender) × cantidad.
    /// - Un ítem sin costo no suma (nunca cuenta como 100 % de ganancia): se informa aparte.
    /// - Las ventas anuladas no suman.
    /// </summary>
    public static class Ganancias
    {
        /// <summary>Ganancia de un ítem, o null si se vendió sin costo.</summary>
        public static decimal? DeItem(decimal precioUnitario, decimal? costoUnitario, decimal cantidad)
            => costoUnitario.HasValue ? Math.Round((precioUnitario - costoUnitario.Value) * cantidad, 2) : null;

        /// <summary>Ítems de ventas confirmadas del local, en el período [desdeUtc, hastaUtc).</summary>
        public static IQueryable<VentaItem> ItemsConfirmados(AppDbContext db, int localId, DateTime? desdeUtc, DateTime? hastaUtc)
        {
            var q = db.VentaItems.AsNoTracking()
                .Where(i => i.Venta.LocalId == localId && i.Venta.EstadoVenta == EstadoVenta.Confirmada);

            if (desdeUtc.HasValue) q = q.Where(i => i.Venta.FechaHora >= desdeUtc.Value);
            if (hastaUtc.HasValue) q = q.Where(i => i.Venta.FechaHora < hastaUtc.Value);
            return q;
        }

        /// <summary>Total de ganancia de los ítems con costo y cuántos quedaron sin calcular.</summary>
        public static async Task<(decimal Ganancia, int ItemsSinCosto)> TotalAsync(IQueryable<VentaItem> items)
        {
            var ganancia = await items
                .Where(i => i.CostoUnitario != null)
                .SumAsync(i => (decimal?)((i.PrecioUnitario - i.CostoUnitario!.Value) * i.Cantidad)) ?? 0m;

            var sinCosto = await items.CountAsync(i => i.CostoUnitario == null);
            return (Math.Round(ganancia, 2), sinCosto);
        }

        /// <summary>"1 producto vendido sin costo no se cuenta" / "3 productos vendidos sin costo no se cuentan".</summary>
        public static string? AvisoSinCosto(int itemsSinCosto) => itemsSinCosto switch
        {
            0 => null,
            1 => "1 producto vendido sin costo no se cuenta.",
            _ => $"{itemsSinCosto} productos vendidos sin costo no se cuentan."
        };
    }
}
