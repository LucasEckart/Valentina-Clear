using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Historial;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Stock;

namespace Valentina_Clear.Application.Servicios.Stock
{
    public class StockService : IStockService
    {
        /// <summary>Espacio de los bloqueos de stock (pg_advisory_xact_lock de dos claves: 7302, producto).</summary>
        private const int BloqueoStock = 7302;

        private const decimal Maximo = 999999m;

        private readonly AppDbContext _db;
        private readonly IUsuarioActual _usuario;

        public StockService(AppDbContext db, IUsuarioActual usuario)
        {
            _db = db;
            _usuario = usuario;
        }

        // =========================================================
        // Escrituras
        // =========================================================

        public async Task IngresarAsync(int productoId, decimal cantidad, string? nota)
        {
            cantidad = Math.Round(cantidad, 2);
            if (cantidad <= 0) throw new ReglaNegocioException("La cantidad que ingresó tiene que ser mayor a cero.");
            if (cantidad > Maximo) throw new ReglaNegocioException("La cantidad es demasiado grande. Revisala.");
            nota = Texto.Opcional(nota);
            if (nota is { Length: > 250 }) throw new ReglaNegocioException("La nota puede tener hasta 250 letras.");

            await ExigirProductoAsync(productoId);

            await using var tx = await _db.Database.BeginTransactionAsync();
            await BloquearAsync([productoId]);

            var antes = (await SaldosAsync([productoId])).GetValueOrDefault(productoId);
            Agregar(new MovimientoStock
            {
                ProductoId = productoId,
                Tipo = TipoMovimientoStock.Ingreso,
                Cantidad = cantidad,
                Motivo = nota,
                StockAntes = antes.Contado ? antes.Suma : null,
                StockDespues = antes.Suma + cantidad
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task AjustarAsync(int productoId, decimal hay, string? motivo)
        {
            hay = Math.Round(hay, 2);
            if (hay < 0) throw new ReglaNegocioException("Lo que hay no puede ser negativo. Si no queda nada, poné 0.");
            if (hay > Maximo) throw new ReglaNegocioException("La cantidad es demasiado grande. Revisala.");
            motivo = Texto.Obligatorio(motivo, "Escribí el motivo (por ejemplo: \"conteo\", \"se rompió\", \"vencido\").");
            if (motivo.Length > 250) throw new ReglaNegocioException("El motivo puede tener hasta 250 letras.");

            await ExigirProductoAsync(productoId);

            // Bajo bloqueo: una venta al mismo tiempo no puede cambiar el stock entre la cuenta y el ajuste.
            await using var tx = await _db.Database.BeginTransactionAsync();
            await BloquearAsync([productoId]);

            var antes = (await SaldosAsync([productoId])).GetValueOrDefault(productoId);

            // Aunque no haya diferencia, el conteo queda registrado (y el producto pasa a estar contado).
            Agregar(new MovimientoStock
            {
                ProductoId = productoId,
                Tipo = TipoMovimientoStock.Ajuste,
                Cantidad = hay - antes.Suma,
                Motivo = motivo,
                StockAntes = antes.Contado ? antes.Suma : null,
                StockDespues = hay
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task CambiarMinimoAsync(int productoId, decimal? minimo)
        {
            if (minimo.HasValue) minimo = Math.Round(minimo.Value, 2);
            if (minimo is < 0) throw new ReglaNegocioException("El mínimo no puede ser negativo. Si no querés aviso, dejalo vacío.");
            if (minimo > Maximo) throw new ReglaNegocioException("El mínimo es demasiado grande. Revisalo.");

            var producto = await _db.Productos.FirstOrDefaultAsync(p => p.Id == productoId)
                           ?? throw new ReglaNegocioException("El producto no existe.");

            producto.StockMinimo = minimo;
            await _db.SaveChangesAsync(); // el historial registra el antes y el después
        }

        public async Task<List<string>> MoverPorVentaAsync(Venta venta, TipoMovimientoStock tipo)
        {
            if (_db.Database.CurrentTransaction == null)
                throw new InvalidOperationException("El stock de una venta se mueve dentro de la transacción de la venta.");

            var signo = tipo switch
            {
                TipoMovimientoStock.Venta or TipoMovimientoStock.Reconfirmacion => -1m,
                TipoMovimientoStock.Anulacion => 1m,
                _ => throw new ArgumentOutOfRangeException(nameof(tipo), "Solo movimientos de una venta.")
            };

            var ids = venta.Items.Select(i => i.ProductoId).Distinct().ToList();
            await BloquearAsync(ids);

            var saldos = await SaldosAsync(ids);
            var nombres = await _db.Productos.AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Nombre);

            var negativos = new List<string>();
            foreach (var item in venta.Items.OrderBy(i => nombres.GetValueOrDefault(i.ProductoId)))
            {
                var cantidad = signo * item.Cantidad;
                Agregar(new MovimientoStock
                {
                    ProductoId = item.ProductoId,
                    Tipo = tipo,
                    Cantidad = cantidad,
                    Venta = venta
                });

                // Solo avisa si el stock se conoce: un producto sin contar no tiene con qué comparar.
                var saldo = saldos.GetValueOrDefault(item.ProductoId);
                var queda = saldo.Suma + cantidad;
                if (signo < 0 && saldo.Contado && queda < 0)
                    negativos.Add($"{nombres.GetValueOrDefault(item.ProductoId)} (queda {Formato.Cantidad(queda)})");
            }

            venta.StockNegativo = negativos.Count == 0 ? null : string.Join("; ", negativos);
            return negativos;
        }

        private void Agregar(MovimientoStock m)
        {
            m.FechaHora = DateTime.UtcNow;
            m.UsuarioId = _usuario.Id;
            _db.MovimientosStock.Add(m);
        }

        private async Task ExigirProductoAsync(int productoId)
        {
            if (!await _db.Productos.AsNoTracking().AnyAsync(p => p.Id == productoId))
                throw new ReglaNegocioException("El producto no existe.");
        }

        /// <summary>
        /// Bloquea el stock de esos productos hasta el fin de la transacción (en orden, para no trabarse entre dos ventas).
        /// No escribe datos: solo evita que un conteo y una venta simultáneos se pisen.
        /// </summary>
        private Task BloquearAsync(List<int> ids)
        {
            var orden = ids.Distinct().Order().ToArray();
            return _db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({BloqueoStock}, x) FROM (SELECT unnest({orden}) AS x ORDER BY 1) s");
        }

        /// <summary>Suma de movimientos por producto y si ya se contó (tuvo un ingreso o un conteo).</summary>
        private async Task<Dictionary<int, (decimal Suma, bool Contado)>> SaldosAsync(List<int> ids)
        {
            var filas = await _db.MovimientosStock.AsNoTracking()
                .Where(m => ids.Contains(m.ProductoId))
                .GroupBy(m => m.ProductoId)
                .Select(g => new
                {
                    ProductoId = g.Key,
                    Suma = g.Sum(m => m.Cantidad),
                    Contados = g.Count(m => m.Tipo == TipoMovimientoStock.Ingreso || m.Tipo == TipoMovimientoStock.Ajuste)
                })
                .ToListAsync();

            return filas.ToDictionary(f => f.ProductoId, f => (f.Suma, f.Contados > 0));
        }

        // =========================================================
        // Pantallas
        // =========================================================

        public async Task<StockProductoVM> BuildProductoAsync(int productoId, int page, int pageSize)
        {
            var producto = await _db.Productos.AsNoTracking()
                .Where(p => p.Id == productoId)
                .Select(p => new { p.Id, p.Nombre, p.Activo, p.StockMinimo })
                .FirstOrDefaultAsync()
                ?? throw new ReglaNegocioException("El producto no existe.");

            var movimientos = await _db.MovimientosStock.AsNoTracking()
                .Where(m => m.ProductoId == productoId)
                .OrderBy(m => m.Id)
                .Select(m => new
                {
                    m.FechaHora,
                    m.Tipo,
                    m.Cantidad,
                    m.Motivo,
                    m.VentaId,
                    VentaNumero = m.Venta != null ? m.Venta.Numero : null,
                    m.UsuarioId
                })
                .ToListAsync();

            var cuentaIds = movimientos.Where(m => m.UsuarioId != null).Select(m => m.UsuarioId!).Distinct().ToList();
            var cuentas = await _db.Users.AsNoTracking()
                .Where(u => cuentaIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.UserName ?? "");

            // El saldo de cada momento se arma recorriendo los movimientos en orden.
            var filas = new List<MovimientoRowVM>(movimientos.Count);
            decimal suma = 0;
            var contado = false;
            foreach (var m in movimientos)
            {
                suma += m.Cantidad;
                contado |= MovimientoStock.Cuenta(m.Tipo);
                filas.Add(new MovimientoRowVM
                {
                    FechaHora = m.FechaHora,
                    Que = Que(m.Tipo, m.VentaNumero),
                    Motivo = m.Motivo,
                    VentaId = m.VentaId,
                    Cantidad = m.Cantidad,
                    Quedo = contado ? suma : null,
                    Cuenta = m.UsuarioId == null ? "Sistema" : cuentas.GetValueOrDefault(m.UsuarioId, "")
                });
            }

            var pager = new PagerVM { Page = page, PageSize = pageSize, TotalItems = filas.Count };
            pager.Clamp();

            return new StockProductoVM
            {
                ProductoId = producto.Id,
                Nombre = producto.Nombre,
                Activo = producto.Activo,
                StockMinimo = producto.StockMinimo,
                Stock = contado ? suma : null,
                Pager = pager,
                // Lo más nuevo primero.
                Movimientos = Enumerable.Reverse(filas).Skip((pager.Page - 1) * pageSize).Take(pageSize).ToList()
            };
        }

        private static string Que(TipoMovimientoStock tipo, string? venta) => tipo switch
        {
            TipoMovimientoStock.Ingreso => "Ingreso de mercadería",
            TipoMovimientoStock.Ajuste => "Conteo",
            TipoMovimientoStock.Venta => $"Venta {venta}",
            TipoMovimientoStock.Anulacion => $"Anuló la venta {venta}",
            TipoMovimientoStock.Reconfirmacion => $"Volvió a confirmar la venta {venta}",
            _ => tipo.ToString()
        };

        public async Task<ParaReponerVM> BuildParaReponerAsync(int page = 1, int pageSize = 15)
        {
            var pager = new PagerVM { Page = page, PageSize = pageSize, TotalItems = await ParaReponer().CountAsync() };
            pager.Clamp();

            return new()
            {
                Pager = pager,
                Productos = await ParaReponer().Skip((pager.Page - 1) * pageSize).Take(pageSize).ToListAsync()
            };
        }

        public Task<int> CantidadParaReponerAsync() => ParaReponer().CountAsync();

        /// <summary>
        /// F-07: activos, con mínimo, ya contados y con stock en el mínimo o por debajo.
        /// Lo más urgente primero: lo que más lejos está de su mínimo.
        /// </summary>
        private IQueryable<ParaReponerRowVM> ParaReponer()
            => _db.Productos.AsNoTracking()
                .Where(p => p.Activo && p.StockMinimo != null)
                .Where(p => p.MovimientosStock.Any(m => m.Tipo == TipoMovimientoStock.Ingreso || m.Tipo == TipoMovimientoStock.Ajuste))
                .Select(p => new ParaReponerRowVM
                {
                    ProductoId = p.Id,
                    Nombre = p.Nombre,
                    Stock = p.MovimientosStock.Sum(m => m.Cantidad),
                    StockMinimo = p.StockMinimo!.Value
                })
                .Where(x => x.Stock <= x.StockMinimo)
                .OrderBy(x => x.Stock - x.StockMinimo)
                .ThenBy(x => x.Nombre)
                .ThenBy(x => x.ProductoId); // orden fijo, para que las páginas no se mezclen
    }
}
