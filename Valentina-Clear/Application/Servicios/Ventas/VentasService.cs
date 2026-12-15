using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Application.Servicios.Ganancia;
using Valentina_Clear.Application.Servicios.Stock;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Application.Servicios.Ventas
{
    public class VentasService : IVentasService
    {
        private readonly AppDbContext _db;
        private readonly IStockService _stock;

        public VentasService(AppDbContext db, IStockService stock)
        {
            _db = db;
            _stock = stock;
        }

        public async Task<VentasIndexVM> BuildIndexAsync(int localId, VentasFiltrosVM filtros, int page, int pageSize)
        {
            return new VentasIndexVM
            {
                Filtros = filtros,
                Table = await BuildTableAsync(localId, filtros, page, pageSize),
                Kpis = await BuildKpisAsync(localId, filtros),
                ParaReponer = await _stock.CantidadParaReponerAsync()
            };
        }

        /// <summary>
        /// KPIs del período filtrado (pendiente 15): sin fechas, el día de hoy. Solo cuentan las ventas confirmadas.
        /// F-05: la ganancia es la de los productos vendidos con costo; los que no tenían costo se informan aparte.
        /// </summary>
        public async Task<VentasKPIVM> BuildKpisAsync(int localId, VentasFiltrosVM filtros)
        {
            DateTime? desde = filtros.Desde?.Date;
            DateTime? hasta = filtros.Hasta?.Date;
            if (desde == null && hasta == null) desde = hasta = Fechas.HoyLocal();

            DateTime? desdeUtc = desde.HasValue ? Fechas.InicioDiaUtc(desde.Value) : null;
            DateTime? hastaUtc = hasta.HasValue ? Fechas.InicioDiaUtc(hasta.Value.AddDays(1)) : null;

            var ventas = _db.Ventas.AsNoTracking()
                .Where(v => v.LocalId == localId && v.EstadoVenta == EstadoVenta.Confirmada);
            if (desdeUtc.HasValue) ventas = ventas.Where(v => v.FechaHora >= desdeUtc.Value);
            if (hastaUtc.HasValue) ventas = ventas.Where(v => v.FechaHora < hastaUtc.Value);

            var cantidad = await ventas.CountAsync();
            var total = await ventas.SumAsync(v => (decimal?)v.Total) ?? 0m;
            var (ganancia, sinCosto) = await Ganancias.TotalAsync(Ganancias.ItemsConfirmados(_db, localId, desdeUtc, hastaUtc));

            return new VentasKPIVM
            {
                Periodo = TextoPeriodo(desde, hasta),
                CantidadVentas = cantidad,
                Total = total,
                PromedioPorVenta = cantidad > 0 ? Math.Round(total / cantidad, 2) : 0m,
                Ganancia = ganancia,
                ItemsSinCosto = sinCosto
            };
        }

        private static string TextoPeriodo(DateTime? desde, DateTime? hasta)
        {
            var hoy = Fechas.HoyLocal();
            string F(DateTime d) => d.ToString("dd/MM/yyyy");

            if (desde.HasValue && hasta.HasValue)
            {
                if (desde == hasta) return desde == hoy ? "Hoy" : $"El {F(desde.Value)}";
                return $"Del {F(desde.Value)} al {F(hasta.Value)}";
            }
            return desde.HasValue ? $"Desde el {F(desde.Value)}" : $"Hasta el {F(hasta!.Value)}";
        }


        public async Task<VentasTableVM> BuildTableAsync(int localId, VentasFiltrosVM filtros, int page, int pageSize)
        {
            var q = filtros.Q?.Trim();

            var query = _db.Ventas.AsNoTracking().AsQueryable();

            query = query.Where(v => v.LocalId == localId);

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
                    NumeroCliente = v.Cliente != null ? v.Cliente.NumeroCliente : null,
                    Vendio = v.Usuario.UserName ?? ""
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

        public async Task<List<ProductoPickVM>> BuscarProductosAsync(int localId, string term, int take = 20)
        {
            term = (term ?? "").Trim();
            if (term.Length < 1) return new List<ProductoPickVM>();

            // Un producto inactivo no aparece al vender (F-10).
            var p = Busqueda.Contiene(term);
            return await _db.Productos.AsNoTracking()
                .Where(x => x.Activo)
                .Where(x =>
                    EF.Functions.ILike(EF.Functions.Unaccent(x.Nombre), p) ||
                    (x.Marca != null && EF.Functions.ILike(EF.Functions.Unaccent(x.Marca.Nombre), p)) ||
                    (x.CodigoBarra != null && EF.Functions.ILike(x.CodigoBarra, p)))
                .OrderBy(x => x.Nombre)
                .Take(take)
                .Select(x => new ProductoPickVM
                {
                    Id = x.Id,
                    Display = x.Nombre + (x.CodigoBarra != null ? " (" + x.CodigoBarra + ")" : ""),
                    PrecioSugerido = x.PrecioVenta,
                    // F-06: cuánto hay, para avisar antes de confirmar. Sin contar = null (no avisa).
                    Stock = x.MovimientosStock.Any(m => m.Tipo == TipoMovimientoStock.Ingreso || m.Tipo == TipoMovimientoStock.Ajuste)
                        ? x.MovimientosStock.Sum(m => m.Cantidad)
                        : null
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

        public async Task<VentaConfirmada> ConfirmarAsync(int localId, string usuarioId, ConfirmarVentaVM form)
        {
            // F-02: no puede existir una venta sin usuario.
            if (string.IsNullOrWhiteSpace(usuarioId))
                throw new ReglaNegocioException("No se pudo identificar quién hace la venta. Volvé a iniciar sesión.");

            if (form.Items == null || form.Items.Count == 0)
                throw new ReglaNegocioException("Agregá al menos un producto.");

            if (form.TipoVentaId <= 0) throw new ReglaNegocioException("Elegí si la venta es en el local o con envío.");
            if (form.MedioPagoId <= 0) throw new ReglaNegocioException("Elegí cómo se pagó.");

            // Validación A3+B3: precio y cantidad deben estar cargados
            foreach (var it in form.Items)
            {
                if (it.Cantidad <= 0) throw new ReglaNegocioException("La cantidad de cada producto tiene que ser mayor a cero.");
                if (it.PrecioUnitario <= 0) throw new ReglaNegocioException("Faltan precios en uno o más ítems.");
            }

            // Validar que existan FK
            var tipoOk = await _db.TiposVenta.AsNoTracking().AnyAsync(x => x.Id == form.TipoVentaId);
            if (!tipoOk) throw new ReglaNegocioException("Tipo de venta no existe.");

            var mpOk = await _db.MediosPago.AsNoTracking().AnyAsync(x => x.Id == form.MedioPagoId);
            if (!mpOk) throw new ReglaNegocioException("Medio de pago no existe.");

            if (form.ClienteId.HasValue)
            {
                var cliOk = await _db.Clientes.AsNoTracking().AnyAsync(x => x.Id == form.ClienteId.Value);
                if (!cliOk) throw new ReglaNegocioException("El cliente elegido no existe.");
            }

            // El mismo producto en dos líneas con precios distintos: no se sabe cuál cobrar (F-08).
            if (form.Items.GroupBy(i => i.ProductoId).Any(g => g.Select(i => i.PrecioUnitario).Distinct().Count() > 1))
                throw new ReglaNegocioException("Un producto aparece dos veces con precios distintos. Dejalo en una sola línea.");

            // Todos los productos tienen que existir y estar activos.
            // F-08: el servidor conoce el precio de cada producto; F-05: y su costo. Los dos se congelan en el ítem.
            var ids = form.Items.Select(i => i.ProductoId).Distinct().ToList();
            var productos = await _db.Productos.AsNoTracking()
                .Where(x => ids.Contains(x.Id) && x.Activo)
                .Select(x => new { x.Id, x.PrecioVenta, x.Costo })
                .ToDictionaryAsync(x => x.Id);
            if (productos.Count != ids.Count)
                throw new ReglaNegocioException("Uno de los productos ya no está disponible. Sacalo de la venta y buscalo de nuevo.");

            var localNombre = await _db.Locales.AsNoTracking()
                .Where(l => l.Id == localId)
                .Select(l => l.Nombre)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(localNombre))
                throw new ReglaNegocioException("No hay un local configurado.");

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
                UsuarioId = usuarioId,
                ClienteId = form.ClienteId,
                TipoVentaId = form.TipoVentaId,
                MedioPagoId = form.MedioPagoId,
                EstadoVenta = EstadoVenta.Confirmada,
                Observacion = string.IsNullOrWhiteSpace(form.Observacion) ? null : form.Observacion.Trim(),
            };

            decimal total = 0m;

            // Consolidar por producto (si se repite con el mismo precio, se suman las cantidades)
            var grouped = form.Items
                .GroupBy(i => i.ProductoId)
                .Select(g => new
                {
                    ProductoId = g.Key,
                    Cantidad = g.Sum(x => x.Cantidad),
                    PrecioUnitario = g.First().PrecioUnitario
                })
                .ToList();

            foreach (var it in grouped)
            {
                var subtotal = Math.Round(it.Cantidad * it.PrecioUnitario, 2);
                total += subtotal;

                venta.Items.Add(new VentaItem
                {
                    ProductoId = it.ProductoId,
                    Cantidad = it.Cantidad,
                    PrecioUnitario = it.PrecioUnitario,
                    Subtotal = subtotal,
                    PrecioProducto = productos[it.ProductoId].PrecioVenta,
                    CostoUnitario = productos[it.ProductoId].Costo
                });
            }

            venta.Total = Math.Round(total, 2);

            _db.Ventas.Add(venta);

            // F-06: descuenta el stock en la misma transacción. Un negativo se avisa, no frena la venta (D-62).
            var negativos = await _stock.MoverPorVentaAsync(venta, TipoMovimientoStock.Venta);

            await _db.SaveChangesAsync();

            await tx.CommitAsync();

            return new VentaConfirmada(venta.Id, negativos);
        }

        public async Task<VentaDetalleVM?> GetDetalleAsync(int ventaId, int localId)
        {
            var query = _db.Ventas.AsNoTracking().AsQueryable();

            query = query.Where(v => v.LocalId == localId);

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
                    Vendio = v.Usuario.UserName ?? "",
                    EstadoVenta = v.EstadoVenta,
                    Total = v.Total,
                    Observacion = v.Observacion,
                    Items = v.Items.Select(i => new VentaDetalleItemVM
                    {
                        ProductoId = i.ProductoId,
                        ProductoDisplay =
                            i.Producto.Nombre +
                            (i.Producto.CodigoBarra != null ? " (" + i.Producto.CodigoBarra + ")" : ""),
                        Cantidad = i.Cantidad,
                        PrecioUnitario = i.PrecioUnitario,
                        Subtotal = i.Subtotal,
                        PrecioProducto = i.PrecioProducto,
                        CostoUnitario = i.CostoUnitario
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

        /// <summary>Espacio de los bloqueos de una venta al anularla o volver a confirmarla (7303, venta).</summary>
        private const int BloqueoVenta = 7303;

        public async Task<List<string>> ToggleEstadoAsync(int ventaId, int localId, bool? anular = null)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            // Dos toques seguidos en "Anular" llegan casi juntos: el segundo espera a que termine el primero
            // y lee la venta ya anulada. Sin esto, los dos devolverían el stock. No escribe datos.
            await _db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({BloqueoVenta}, {ventaId})");

            var venta = await _db.Ventas
                .Include(v => v.Items)
                .Where(v => v.LocalId == localId)
                .FirstOrDefaultAsync(v => v.Id == ventaId);

            if (venta == null)
                throw new ReglaNegocioException("La venta no existe.");

            var estaConfirmada = venta.EstadoVenta == EstadoVenta.Confirmada;

            // Ya está como se pidió (el segundo de dos toques): no se hace nada, ni stock ni historial.
            if (anular.HasValue && anular.Value != estaConfirmada)
                return new List<string>();

            var anula = estaConfirmada;
            venta.EstadoVenta = anula ? EstadoVenta.Anulada : EstadoVenta.Confirmada;

            // F-06: anular devuelve el stock; volver a confirmar lo descuenta otra vez. En la misma transacción.
            var negativos = await _stock.MoverPorVentaAsync(venta,
                anula ? TipoMovimientoStock.Anulacion : TipoMovimientoStock.Reconfirmacion);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return negativos;
        }


    }
}
