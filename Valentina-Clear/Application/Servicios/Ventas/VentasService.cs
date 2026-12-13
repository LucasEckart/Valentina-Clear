using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Application.Services.Ventas
{
    public class VentasService : IVentasService
    {
        private readonly AppDbContext _db;

        public VentasService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<VentasIndexVM> BuildIndexAsync(int? localId, VentasFiltrosVM filtros, int page, int pageSize)
        {
            var kpis = await BuildKpisHoyAsync(localId);

            return new VentasIndexVM
            {
                Filtros = filtros,
                Table = await BuildTableAsync(localId, filtros, page, pageSize),
                Kpis = kpis
            };
        }
        public async Task<VentasKPIVM> BuildKpisHoyAsync(int? localId)
        {
            // "Hoy" según la hora argentina, convertido al rango UTC que guarda la base
            var hoyLocal = Fechas.HoyLocal();
            var hoyUtc = Fechas.InicioDiaUtc(hoyLocal);
            var manianaUtc = Fechas.InicioDiaUtc(hoyLocal.AddDays(1));

            var query = _db.Ventas.AsNoTracking()
                .Where(v => v.FechaHora >= hoyUtc && v.FechaHora < manianaUtc)
                .Where(v => v.EstadoVenta == EstadoVenta.Confirmada);

            if (localId.HasValue)
                query = query.Where(v => v.LocalId == localId.Value);

            var ventasDelDia = await query.CountAsync();
            var totalDelDia = await query.SumAsync(v => (decimal?)v.Total) ?? 0m;
            var ticketPromedio = ventasDelDia > 0 ? Math.Round(totalDelDia / ventasDelDia, 2) : 0m;

            return new VentasKPIVM
            {
                VentasDelDia = ventasDelDia,
                TotalDelDia = totalDelDia,
                TicketPromedio = ticketPromedio
            };
        }


        public async Task<VentasTableVM> BuildTableAsync(int? localId, VentasFiltrosVM filtros, int page, int pageSize)
        {
            var q = filtros.Q?.Trim();

            var query = _db.Ventas.AsNoTracking().AsQueryable();

            // ✅ si viene localId => filtra. Si es null => admin ve todo.
            if (localId.HasValue)
                query = query.Where(v => v.LocalId == localId.Value);

            if (filtros.Desde.HasValue)
            {
                var desde = Fechas.InicioDiaUtc(filtros.Desde.Value);
                query = query.Where(v => v.FechaHora >= desde);
            }

            if (filtros.Hasta.HasValue)
            {
                var hastaExclusive = Fechas.InicioDiaUtc(filtros.Hasta.Value.Date.AddDays(1));
                query = query.Where(v => v.FechaHora < hastaExclusive);
            }

            if (filtros.Estado.HasValue)
                query = query.Where(v => v.EstadoVenta == filtros.Estado.Value);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var p = Busqueda.Contiene(q);
                query = query.Where(v =>
                    EF.Functions.ILike(EF.Functions.Unaccent(v.Numero), p) ||
                    (v.Observacion != null && EF.Functions.ILike(EF.Functions.Unaccent(v.Observacion), p)) ||
                    (v.Cliente != null && (
                        EF.Functions.ILike(EF.Functions.Unaccent(v.Cliente.Nombre), p) ||
                        EF.Functions.ILike(EF.Functions.Unaccent(v.Cliente.Apellido!), p) ||
                        EF.Functions.ILike(EF.Functions.Unaccent(v.Cliente.NumeroCliente), p)
                    )));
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
                .OrderByDescending(v => v.FechaHora)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(v => new VentaRowVM
                {
                    Id = v.Id,
                    FechaHora = v.FechaHora,
                    Numero = v.Numero,
                    ItemsCount = v.Items.Count,
                    Total = v.Total,
                    Observacion = v.Observacion,
                    EstadoVenta = v.EstadoVenta,
                    TipoVenta = v.TipoVenta.Descripcion,
                    MedioPago = v.MedioPago.Descripcion,
                    ClienteDisplay = v.Cliente != null ? (v.Cliente.Apellido + ", " + v.Cliente.Nombre) : null,
                    NumeroCliente = v.Cliente != null ? v.Cliente.NumeroCliente : null
                })
                .ToListAsync();

            return new VentasTableVM
            {
                Filtros = filtros,
                Pager = pager,
                Items = items,
                TotalResultados = total
            };
        }

        public async Task<NuevaVentaVM> BuildNuevaVentaAsync(int localId)
        {
            var tiposVenta = await _db.TiposVenta.AsNoTracking()
                .OrderBy(x => x.Descripcion)
                .Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Descripcion
                })
                .ToListAsync();

            var mediosPago = await _db.MediosPago.AsNoTracking()
                .OrderBy(x => x.Descripcion)
                .Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Descripcion
                })
                .ToListAsync();

            return new NuevaVentaVM
            {
                TiposVenta = tiposVenta,
                MediosPago = mediosPago,
                Draft = new VentaDraftVM
                {
                    TipoVentaId = tiposVenta.FirstOrDefault() is { } tv ? int.Parse(tv.Value) : 0,
                    MedioPagoId = mediosPago.FirstOrDefault() is { } mp ? int.Parse(mp.Value) : 0
                }
            };
        }

        public async Task<List<ProductoSkuPickVM>> BuscarSkusAsync(int localId, string term, int take = 20)
        {
            term = (term ?? "").Trim();
            if (term.Length < 1) return new List<ProductoSkuPickVM>();

            var query = _db.ProductosSku.AsNoTracking()
                .Include(s => s.ProductoBase)
                .Include(s => s.Marca)
                .Where(s => s.Activo);

            var p = Busqueda.Contiene(term);
            query = query.Where(s =>
                EF.Functions.ILike(EF.Functions.Unaccent(s.ProductoBase.Nombre), p) ||
                EF.Functions.ILike(EF.Functions.Unaccent(s.Marca.Nombre), p) ||
                (s.CodigoBarra != null && EF.Functions.ILike(s.CodigoBarra, p)) ||
                EF.Functions.ILike(s.TamanoUnidad, p)
            );

            return await query
                .OrderBy(s => s.ProductoBase.Nombre)
                .ThenBy(s => s.Marca.Nombre)
                .Take(take)
                .Select(s => new ProductoSkuPickVM
                {
                    Id = s.Id,
                    Display = $"{s.ProductoBase.Nombre} {s.TamanoCantidad}{s.TamanoUnidad} - {s.Marca.Nombre}" +
                              (s.CodigoBarra != null ? $" ({s.CodigoBarra})" : ""),
                    PrecioSugerido = s.PrecioVenta
                })
                .ToListAsync();
        }


        public async Task<List<ClientePickVM>> BuscarClientesAsync(int localId, string term, int take = 20)
        {
            term = (term ?? "").Trim();
            if (term.Length < 1) return new List<ClientePickVM>();

            // Cliente es global, pero podés filtrar por activos si querés
            var query = _db.Clientes.AsNoTracking()
                .Where(c => c.Activo);

            var p = Busqueda.Contiene(term);
            query = query.Where(c =>
                EF.Functions.ILike(c.NumeroCliente, p) ||
                EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), p) ||
                EF.Functions.ILike(EF.Functions.Unaccent(c.Apellido!), p));

            return await query
                .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)
                .Take(take)
                .Select(c => new ClientePickVM
                {
                    Id = c.Id,
                    NumeroCliente = c.NumeroCliente,
                    NombreCompleto = c.Apellido + ", " + c.Nombre
                })
                .ToListAsync();
        }

        public async Task<int> ConfirmarAsync(int localId, ConfirmarVentaVM form)
        {
            if (form.Items == null || form.Items.Count == 0)
                throw new InvalidOperationException("Agregá al menos un producto.");

            if (form.TipoVentaId <= 0) throw new InvalidOperationException("Tipo de venta inválido.");
            if (form.MedioPagoId <= 0) throw new InvalidOperationException("Medio de pago inválido.");

            // Validación A3+B3: precio y cantidad deben estar cargados
            foreach (var it in form.Items)
            {
                if (it.Cantidad <= 0) throw new InvalidOperationException("Cantidad inválida.");
                if (it.PrecioUnitario <= 0) throw new InvalidOperationException("Faltan precios en uno o más ítems.");
            }

            // Validar que existan FK
            var tipoOk = await _db.TiposVenta.AsNoTracking().AnyAsync(x => x.Id == form.TipoVentaId);
            if (!tipoOk) throw new InvalidOperationException("Tipo de venta no existe.");

            var mpOk = await _db.MediosPago.AsNoTracking().AnyAsync(x => x.Id == form.MedioPagoId);
            if (!mpOk) throw new InvalidOperationException("Medio de pago no existe.");

            if (form.ClienteId.HasValue)
            {
                var cliOk = await _db.Clientes.AsNoTracking().AnyAsync(x => x.Id == form.ClienteId.Value);
                if (!cliOk) throw new InvalidOperationException("Cliente inválido.");
            }

            var localNombre = await _db.Locales.AsNoTracking()
                .Where(l => l.Id == localId)
                .Select(l => l.Nombre)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(localNombre))
                throw new InvalidOperationException("Local inválido.");

            // Transacción para número + inserción
            using var tx = await _db.Database.BeginTransactionAsync();

            // 1) Crear o incrementar el contador del local en UNA sola sentencia atómica.
            //    El lock de fila de Postgres evita que dos ventas simultáneas reciban el mismo número.
            //    Si la venta falla, el rollback de la transacción deshace el incremento.
            var ultimoNumero = (await _db.Database.SqlQuery<int>($"""
                INSERT INTO "LocalVentaCounters" ("LocalId", "UltimoNumero")
                VALUES ({localId}, 1)
                ON CONFLICT ("LocalId")
                DO UPDATE SET "UltimoNumero" = "LocalVentaCounters"."UltimoNumero" + 1
                RETURNING "UltimoNumero" AS "Value"
                """).ToListAsync()).Single();

            // 2) Prefijo v1 (primera + última)
            var prefijo = BuildLocalPrefix(localNombre);

            // padding fijo a 3 (luego crece solo)
            var numero = $"{prefijo}-{ultimoNumero:000}";

            // 4) Crear Venta + Items
            var venta = new Venta
            {
                Numero = numero,
                FechaHora = DateTime.UtcNow,
                LocalId = localId,
                ClienteId = form.ClienteId,
                TipoVentaId = form.TipoVentaId,
                MedioPagoId = form.MedioPagoId,
                EstadoVenta = EstadoVenta.Confirmada,
                Observacion = string.IsNullOrWhiteSpace(form.Observacion) ? null : form.Observacion.Trim(),
            };

            decimal total = 0m;

            // Consolidar por SKU (si repiten: sumo cantidad y recalculo con precio del payload)
            // Nota: si repiten SKU con distinto precio, acá tomamos el último (podés cambiar si querés)
            var grouped = form.Items
                .GroupBy(i => i.ProductoSkuId)
                .Select(g =>
                {
                    var last = g.Last();
                    return new
                    {
                        ProductoSkuId = g.Key,
                        Cantidad = g.Sum(x => x.Cantidad),
                        PrecioUnitario = last.PrecioUnitario
                    };
                })
                .ToList();

            foreach (var it in grouped)
            {
                var subtotal = Math.Round(it.Cantidad * it.PrecioUnitario, 2);
                total += subtotal;

                venta.Items.Add(new VentaItem
                {
                    ProductoSkuId = it.ProductoSkuId,
                    Cantidad = it.Cantidad,
                    PrecioUnitario = it.PrecioUnitario,
                    Subtotal = subtotal
                });
            }

            venta.Total = Math.Round(total, 2);

            _db.Ventas.Add(venta);
            await _db.SaveChangesAsync();

            await tx.CommitAsync();

            return venta.Id;
        }

        public async Task AnularAsync(int ventaId, int localId)
        {
            var venta = await _db.Ventas.FirstOrDefaultAsync(v => v.Id == ventaId && v.LocalId == localId);
            if (venta == null) throw new InvalidOperationException("Venta no encontrada.");
            if (venta.EstadoVenta == EstadoVenta.Anulada) return;

            venta.EstadoVenta = EstadoVenta.Anulada;
            await _db.SaveChangesAsync();
        }

        public async Task<VentaDetalleVM?> GetDetalleAsync(int ventaId, int? localId)
        {
            var query = _db.Ventas.AsNoTracking().AsQueryable();

            if (localId.HasValue)
                query = query.Where(v => v.LocalId == localId.Value);

            return await query
                .Where(v => v.Id == ventaId)
                .Select(v => new VentaDetalleVM
                {
                    Id = v.Id,
                    Numero = v.Numero,
                    FechaHora = v.FechaHora,
                    TipoVenta = v.TipoVenta.Descripcion,
                    MedioPago = v.MedioPago.Descripcion,
                    ClienteDisplay = v.Cliente != null ? (v.Cliente.Apellido + ", " + v.Cliente.Nombre) : null,
                    NumeroCliente = v.Cliente != null ? v.Cliente.NumeroCliente : null,
                    EstadoVenta = v.EstadoVenta,
                    Total = v.Total,
                    Observacion = v.Observacion,
                    Items = v.Items.Select(i => new VentaDetalleItemVM
                    {
                        ProductoSkuId = i.ProductoSkuId,
                        ProductoDisplay =
                            i.ProductoSku.ProductoBase.Nombre + " " +
                            i.ProductoSku.TamanoCantidad + i.ProductoSku.TamanoUnidad + " - " +
                            i.ProductoSku.Marca.Nombre +
                            (i.ProductoSku.CodigoBarra != null ? " (" + i.ProductoSku.CodigoBarra + ")" : ""),
                        Cantidad = i.Cantidad,
                        PrecioUnitario = i.PrecioUnitario,
                        Subtotal = i.Subtotal
                    }).ToList()
                })
                .FirstOrDefaultAsync();
        }


        private static string BuildLocalPrefix(string localNombre)
        {
            var s = localNombre.Trim();
            if (s.Length == 0) return "xx";

            // primera y última letra (incluye dígitos como el "1" de "Valentina 1")
            var first = char.ToLowerInvariant(s[0]);
            var last = char.ToLowerInvariant(s[^1]);

            return $"{first}{last}";
        }

        public async Task ToggleEstadoAsync(int ventaId, int? localId)
        {
            var query = _db.Ventas.AsQueryable();

            // ✅ no-admin: filtra por local obligatorio
            if (localId.HasValue)
                query = query.Where(v => v.LocalId == localId.Value);

            var venta = await query.FirstOrDefaultAsync(v => v.Id == ventaId);

            if (venta == null)
                throw new InvalidOperationException("Venta no encontrada.");

            venta.EstadoVenta =
                venta.EstadoVenta == EstadoVenta.Confirmada
                ? EstadoVenta.Anulada
                : EstadoVenta.Confirmada;

            await _db.SaveChangesAsync();
        }


    }
}
