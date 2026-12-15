using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Historial;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Application.Servicios.Stock;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Historial;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.Tests.Infra;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Tests
{
    /// <summary>F-06 (stock por movimientos, envasados) y F-07 (stock mínimo y "Para reponer").</summary>
    [Collection(AppCollection.Nombre)]
    public class StockTests
    {
        private readonly AppFixture _app;

        public StockTests(AppFixture app) => _app = app;

        private static string Sufijo() => Guid.NewGuid().ToString("N")[..6];

        // =========================================================
        // El entregable de F-06: ingresar 10, vender 3, anular
        // =========================================================

        [Fact]
        public async Task Ingresar_10_y_vender_3_deja_7_anular_devuelve_y_volver_a_confirmar_descuenta_otra_vez()
        {
            var id = await CrearProductoAsync("Detergente " + Sufijo());

            await Stock(s => s.IngresarAsync(id, 10m, "compra"));
            Assert.Equal(10m, await StockDeAsync(id));

            var venta = await VenderAsync(id, 3m);
            Assert.Empty(venta.StockNegativo);
            Assert.Equal(7m, await StockDeAsync(id));

            await AlternarAsync(venta.Id);   // anular
            Assert.Equal(10m, await StockDeAsync(id));

            await AlternarAsync(venta.Id);   // volver a confirmar
            Assert.Equal(7m, await StockDeAsync(id));

            // La lista de movimientos muestra cada paso, lo más nuevo primero, con cómo quedó el stock.
            await using var scope = _app.Scope();
            var vm = await Servicio(scope).BuildProductoAsync(id, 1, 50);
            Assert.Equal(7m, vm.Stock);
            Assert.Collection(vm.Movimientos,
                m => { Assert.StartsWith("Volvió a confirmar la venta", m.Que); Assert.Equal(-3m, m.Cantidad); Assert.Equal(7m, m.Quedo); },
                m => { Assert.StartsWith("Anuló la venta", m.Que); Assert.Equal(3m, m.Cantidad); Assert.Equal(10m, m.Quedo); },
                m => { Assert.StartsWith("Venta", m.Que); Assert.Equal(-3m, m.Cantidad); Assert.Equal(7m, m.Quedo); },
                m => { Assert.Equal("Ingreso de mercadería", m.Que); Assert.Equal("compra", m.Motivo); Assert.Equal(10m, m.Quedo); });
        }

        [Fact]
        public async Task Dos_toques_juntos_en_Anular_devuelven_el_stock_una_sola_vez()
        {
            var id = await CrearProductoAsync("Balde " + Sufijo());
            await Stock(s => s.IngresarAsync(id, 10m, null));
            var venta = await VenderAsync(id, 3m);

            // Los dos pedidos dicen "anular" (lo que mostraba el botón) y llegan al mismo tiempo.
            await Task.WhenAll(AnularAsync(venta.Id), AnularAsync(venta.Id));

            Assert.Equal(10m, await StockDeAsync(id));
            Assert.Single(await RegistrosAsync(TipoRegistro.Venta, venta.Id.ToString()), r => r.Accion == AccionHistorial.Anulacion);
        }

        // =========================================================
        // D-62: el stock negativo se avisa, pero no frena la venta
        // =========================================================

        [Fact]
        public async Task Una_venta_que_deja_el_stock_negativo_se_confirma_igual_y_avisa()
        {
            var nombre = "Esponja " + Sufijo();
            var id = await CrearProductoAsync(nombre);
            await Stock(s => s.IngresarAsync(id, 2m, null));

            var venta = await VenderAsync(id, 3m);

            Assert.True(venta.Id > 0);
            var aviso = Assert.Single(venta.StockNegativo);
            Assert.Contains(nombre, aviso);
            Assert.Contains("-1", aviso);
            Assert.Equal(-1m, await StockDeAsync(id));

            // Queda en el registro de la venta, en el historial.
            var registro = await UltimoAsync(TipoRegistro.Venta, venta.Id.ToString());
            Assert.Contains(registro.Cambios, c => c.Campo == ReglasHistorial.CampoStockNegativo && c.Despues!.Contains(nombre));
        }

        [Fact]
        public async Task Volver_a_confirmar_una_venta_que_deja_el_stock_negativo_avisa_y_queda_en_el_historial()
        {
            var nombre = "Trapo " + Sufijo();
            var id = await CrearProductoAsync(nombre);
            await Stock(s => s.IngresarAsync(id, 3m, null));

            var venta = await VenderAsync(id, 3m);
            await AlternarAsync(venta.Id);              // anular: vuelve a 3
            await Stock(s => s.AjustarAsync(id, 1m, "Se rompieron dos"));

            var negativos = await AlternarAsync(venta.Id); // volver a confirmar: 1 - 3
            Assert.Single(negativos);
            Assert.Equal(-2m, await StockDeAsync(id));

            var registro = await UltimoAsync(TipoRegistro.Venta, venta.Id.ToString());
            Assert.Equal(AccionHistorial.Reconfirmacion, registro.Accion);
            Assert.Contains(FrasesHistorial.Detalle(registro), l => l.StartsWith(ReglasHistorial.CampoStockNegativo + ": " + nombre));
        }

        [Fact]
        public async Task Un_producto_sin_contar_no_avisa_negativo_ni_muestra_un_numero()
        {
            var id = await CrearProductoAsync("Sin contar " + Sufijo());
            await Stock(s => s.CambiarMinimoAsync(id, 5m));

            var venta = await VenderAsync(id, 2m);

            Assert.Empty(venta.StockNegativo);
            Assert.Null(await StockDeAsync(id));

            await using var scope = _app.Scope();
            Assert.DoesNotContain((await Servicio(scope).BuildParaReponerAsync(pageSize: 1000)).Productos, p => p.ProductoId == id);

            // Al contar, el stock queda en lo que hay de verdad, sin importar lo vendido antes.
            await Servicio(scope).AjustarAsync(id, 6m, "Primer conteo");
            Assert.Equal(6m, await StockDeAsync(id));
        }

        // =========================================================
        // Conteo (ajuste) e ingreso
        // =========================================================

        [Fact]
        public async Task Contar_registra_la_diferencia_y_exige_motivo()
        {
            var nombre = "Bolsas " + Sufijo();
            var id = await CrearProductoAsync(nombre);
            await Stock(s => s.IngresarAsync(id, 7m, null));

            await Assert.ThrowsAsync<ReglaNegocioException>(() => Stock(s => s.AjustarAsync(id, 5m, "  ")));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => Stock(s => s.AjustarAsync(id, -1m, "conteo")));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => Stock(s => s.IngresarAsync(id, 0m, null)));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => Stock(s => s.CambiarMinimoAsync(id, -1m)));
            Assert.Equal(7m, await StockDeAsync(id));

            await Stock(s => s.AjustarAsync(id, 5m, "Se rompieron"));
            Assert.Equal(5m, await StockDeAsync(id));

            await using var scope = _app.Scope();
            var ultimo = await Db(scope).MovimientosStock.Where(m => m.ProductoId == id).OrderBy(m => m.Id).LastAsync();
            Assert.Equal(TipoMovimientoStock.Ajuste, ultimo.Tipo);
            Assert.Equal(-2m, ultimo.Cantidad);
            Assert.Equal("Se rompieron", ultimo.Motivo);

            // Historial: "Ajustó el stock de … de 7 a 5", con el motivo.
            var registro = await UltimoAsync(TipoRegistro.Stock, ultimo.Id.ToString());
            Assert.Equal($"Ajustó el stock de {nombre} de 7 a 5", FrasesHistorial.Frase(registro));
            Assert.Contains("Motivo: Se rompieron", FrasesHistorial.Detalle(registro));
        }

        [Fact]
        public async Task El_ingreso_y_el_minimo_quedan_en_el_historial_y_los_movimientos_de_la_venta_van_en_la_venta()
        {
            var nombre = "Rejilla " + Sufijo();
            var id = await CrearProductoAsync(nombre);

            await Stock(s => s.IngresarAsync(id, 10m, "proveedor"));
            await Stock(s => s.CambiarMinimoAsync(id, 4m));
            var venta = await VenderAsync(id, 1m);

            await using var scope = _app.Scope();
            var db = Db(scope);
            var movimientos = await db.MovimientosStock.Where(m => m.ProductoId == id).OrderBy(m => m.Id).ToListAsync();
            Assert.Equal(2, movimientos.Count);

            var ingreso = await UltimoAsync(TipoRegistro.Stock, movimientos[0].Id.ToString());
            Assert.Equal($"Ingresó 10 de {nombre}", FrasesHistorial.Frase(ingreso));
            Assert.Contains("Había: Sin contar", FrasesHistorial.Detalle(ingreso));
            Assert.Contains("Quedó: 10", FrasesHistorial.Detalle(ingreso));
            Assert.Contains("Motivo: proveedor", FrasesHistorial.Detalle(ingreso));

            // El movimiento de la venta no tiene registro propio: está en el de la venta (un solo registro por venta).
            Assert.Empty(await RegistrosAsync(TipoRegistro.Stock, movimientos[1].Id.ToString()));
            Assert.Single(await RegistrosAsync(TipoRegistro.Venta, venta.Id.ToString()));

            var minimo = await UltimoAsync(TipoRegistro.Producto, id.ToString());
            Assert.Equal($"Cambió el stock mínimo de {nombre} de (vacío) a 4", FrasesHistorial.Frase(minimo));
        }

        [Fact]
        public async Task Los_movimientos_no_se_modifican_ni_se_borran()
        {
            var id = await CrearProductoAsync("Intocable " + Sufijo());
            await Stock(s => s.IngresarAsync(id, 3m, null));

            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                var m = await db.MovimientosStock.FirstAsync(x => x.ProductoId == id);
                m.Cantidad = 100m;
                await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            }

            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                db.MovimientosStock.Remove(await db.MovimientosStock.FirstAsync(x => x.ProductoId == id));
                await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            }

            // Desde la base, con SQL directo: el trigger lo rechaza.
            await using var conn = new NpgsqlConnection(_app.ConnectionString);
            await conn.OpenAsync();
            foreach (var sql in new[]
            {
                $"""UPDATE "MovimientosStock" SET "Cantidad" = 100 WHERE "ProductoId" = {id}""",
                $"""DELETE FROM "MovimientosStock" WHERE "ProductoId" = {id}""",
                """TRUNCATE "MovimientosStock" """
            })
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
                Assert.Contains("no se pueden modificar ni borrar", ex.MessageText);
            }

            Assert.Equal(3m, await StockDeAsync(id));
        }

        // =========================================================
        // F-07: stock mínimo y "Para reponer"
        // =========================================================

        [Fact]
        public async Task Con_minimo_8_y_stock_7_aparece_para_reponer_y_al_ingresar_5_desaparece()
        {
            var id = await CrearProductoAsync("Reponer " + Sufijo());
            await Stock(s => s.IngresarAsync(id, 7m, null));
            Assert.False(await ParaReponerAsync(id));      // sin mínimo, nunca aparece

            await Stock(s => s.CambiarMinimoAsync(id, 8m));
            Assert.True(await ParaReponerAsync(id));

            await Stock(s => s.IngresarAsync(id, 5m, null));
            Assert.False(await ParaReponerAsync(id));

            await Stock(s => s.AjustarAsync(id, 8m, "conteo"));
            Assert.True(await ParaReponerAsync(id));       // en el mínimo justo, también
        }

        [Fact]
        public async Task Los_inactivos_no_aparecen_para_reponer_y_lo_mas_urgente_va_primero()
        {
            var s = Sufijo();
            var poco = await CrearProductoAsync("Urgente poco " + s);
            var mucho = await CrearProductoAsync("Urgente mucho " + s);
            var inactivo = await CrearProductoAsync("Urgente inactivo " + s);

            foreach (var (id, hay, min) in new[] { (poco, 4m, 5m), (mucho, 0m, 10m), (inactivo, 0m, 10m) })
            {
                await Stock(x => x.AjustarAsync(id, hay, "conteo"));
                await Stock(x => x.CambiarMinimoAsync(id, min));
            }

            await using (var scope = _app.Scope())
                await scope.ServiceProvider.GetRequiredService<IProductosService>().AlternarActivoAsync(inactivo);

            await using var check = _app.Scope();
            var lista = (await Servicio(check).BuildParaReponerAsync(pageSize: 1000)).Productos.Select(p => p.ProductoId).ToList();
            Assert.DoesNotContain(inactivo, lista);
            Assert.True(lista.IndexOf(mucho) < lista.IndexOf(poco), "Le faltan 10 contra 1: va primero.");
            Assert.True(await Servicio(check).CantidadParaReponerAsync() >= 2);

            // Su pantalla de stock tampoco dice "Para reponer"; la de un activo, sí.
            Assert.False((await Servicio(check).BuildProductoAsync(inactivo, 1, 15)).ParaReponer);
            Assert.True((await Servicio(check).BuildProductoAsync(mucho, 1, 15)).ParaReponer);

            // La lista pagina con _Paginador: el total cuenta todos, la página trae solo los suyos.
            var pagina = await Servicio(check).BuildParaReponerAsync(1, 1);
            Assert.Single(pagina.Productos);
            Assert.True(pagina.Pager.TotalItems >= 2);
        }

        // =========================================================
        // Pantallas (con la cuenta del local)
        // =========================================================

        [Fact]
        public async Task La_cuenta_del_local_ingresa_mercaderia_ve_los_movimientos_y_el_aviso_de_reponer()
        {
            var s = Sufijo();
            var nombre = "Pantalla " + s;
            var id = await CrearProductoAsync(nombre);
            var nav = await IngresarComoLocalAsync("local-stock-" + s);

            // Ingreso desde la pantalla de stock del producto.
            var token = await nav.TokenDeAsync($"/Stock/Producto/{id}");
            var res = await nav.Http.PostAsync("/Stock/Ingresar", Form(token, ("id", id.ToString()), ("cantidad", "7.5"), ("nota", "")));
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Equal(7.5m, await StockDeAsync(id));

            res = await nav.Http.PostAsync("/Stock/Minimo", Form(token, ("id", id.ToString()), ("minimo", "8")));
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);

            var pantalla = WebUtility.HtmlDecode(await nav.HtmlAsync($"/Stock/Producto/{id}"));
            Assert.Contains(nombre, pantalla);
            Assert.Contains("7,5", pantalla);
            Assert.Contains("Ingreso de mercadería", pantalla);
            Assert.Contains("Para reponer", pantalla);

            // Aparece en "Para reponer", en el menú y en el aviso de Ventas (la pantalla de inicio).
            // La lista pagina y va por urgencia: este (le falta 0,5) puede no estar en la primera página.
            Assert.True(await ParaReponerAsync(id));
            var paraReponer = WebUtility.HtmlDecode(await nav.HtmlAsync("/Stock/ParaReponer"));
            Assert.Contains("Mostrando 1-", paraReponer);
            var ventas = await nav.HtmlAsync("/Ventas/Index");
            Assert.Contains("avisoParaReponer", ventas);
            Assert.Contains("menuParaReponer", ventas);

            // El número que site.js usa para poner al día el menú y el aviso sin recargar.
            Assert.True(int.Parse(await nav.HtmlAsync("/Stock/CantidadParaReponer")) >= 1);

            // La lista de productos muestra el stock.
            var lista = WebUtility.HtmlDecode(await nav.HtmlAsync("/Productos/Index?q=" + Uri.EscapeDataString(nombre)));
            Assert.Contains("7,5", lista);
            Assert.Contains($"/Stock/Producto/{id}", lista);

            // Contar sin decir cuánto hay no se toma como 0.
            res = await nav.Http.PostAsync("/Stock/Ajustar", Form(token, ("id", id.ToString()), ("hay", ""), ("motivo", "conteo")));
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode); // sin Accept text/html, el filtro lo trata como AJAX
            Assert.Contains("Escribí cuánto hay", await res.Content.ReadAsStringAsync());
            Assert.Equal(7.5m, await StockDeAsync(id));
        }

        [Fact]
        public async Task La_venta_que_deja_negativo_se_confirma_por_la_pantalla_y_muestra_el_aviso()
        {
            var s = Sufijo();
            var nombre = "Aviso " + s;
            var id = await CrearProductoAsync(nombre);
            await Stock(x => x.IngresarAsync(id, 1m, null));

            var nav = await IngresarComoLocalAsync("local-aviso-" + s);

            // El buscador de la venta trae cuánto hay.
            var busqueda = await nav.Http.GetStringAsync("/Ventas/BuscarProductos?term=" + Uri.EscapeDataString(nombre));
            Assert.Contains("\"stock\":1", busqueda);

            var token = await nav.TokenDeAsync("/Ventas/Index");
            string json;
            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                json = $$"""{"tipoVentaId":{{await db.TiposVenta.Select(t => t.Id).FirstAsync()}},"medioPagoId":{{await db.MediosPago.Select(m => m.Id).FirstAsync()}},"items":[{"productoId":{{id}},"cantidad":2,"precioUnitario":100}]}""";
            }
            var req = new HttpRequestMessage(HttpMethod.Post, "/Ventas/Confirmar") { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            Assert.Equal(HttpStatusCode.OK, (await nav.Http.SendAsync(req)).StatusCode);

            // Al recargar, arriba: venta confirmada y el aviso del negativo.
            var pagina = WebUtility.HtmlDecode(await nav.HtmlAsync("/Ventas/Index"));
            Assert.Contains("Venta confirmada.", pagina);
            Assert.Contains("quedó con stock negativo", pagina);
            Assert.Contains(nombre, pagina);
            Assert.Equal(-1m, await StockDeAsync(id));
        }

        // ---------- helpers ----------

        private static AppDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AppDbContext>();
        private static IStockService Servicio(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<IStockService>();

        private async Task Stock(Func<IStockService, Task> accion)
        {
            await using var scope = _app.Scope();
            await accion(Servicio(scope));
        }

        private async Task<decimal?> StockDeAsync(int id)
        {
            await using var scope = _app.Scope();
            return (await Servicio(scope).BuildProductoAsync(id, 1, 1)).Stock;
        }

        private async Task<bool> ParaReponerAsync(int id)
        {
            await using var scope = _app.Scope();
            return (await Servicio(scope).BuildParaReponerAsync(pageSize: 1000)).Productos.Any(p => p.ProductoId == id);
        }

        private async Task<int> CrearProductoAsync(string nombre)
        {
            await using var scope = _app.Scope();
            return await scope.ServiceProvider.GetRequiredService<IProductosService>().CrearAsync(
                new ProductoDatos(nombre, "Stock " + nombre, null, null, null, null, 100m, 60m));
        }

        private async Task<VentaConfirmada> VenderAsync(int productoId, decimal cantidad)
        {
            var usuarioId = await _app.CrearUsuarioAsync("vende-" + Sufijo(), Roles.Usuario);
            await using var scope = _app.Scope();
            var db = Db(scope);
            var form = new ConfirmarVentaVM
            {
                TipoVentaId = await db.TiposVenta.Select(t => t.Id).FirstAsync(),
                MedioPagoId = await db.MediosPago.Select(m => m.Id).FirstAsync(),
                Items = new() { new ConfirmarVentaItemVM { ProductoId = productoId, Cantidad = cantidad, PrecioUnitario = 100m } }
            };
            return await scope.ServiceProvider.GetRequiredService<IVentasService>()
                .ConfirmarAsync(await LocalActual.LocalPrincipalIdAsync(db), usuarioId, form);
        }

        private async Task<List<string>> AlternarAsync(int ventaId)
        {
            await using var scope = _app.Scope();
            var localId = await LocalActual.LocalPrincipalIdAsync(Db(scope));
            return await scope.ServiceProvider.GetRequiredService<IVentasService>().ToggleEstadoAsync(ventaId, localId);
        }

        private async Task AnularAsync(int ventaId)
        {
            await using var scope = _app.Scope();
            var localId = await LocalActual.LocalPrincipalIdAsync(Db(scope));
            await scope.ServiceProvider.GetRequiredService<IVentasService>().ToggleEstadoAsync(ventaId, localId, anular: true);
        }

        private async Task<List<RegistroHistorial>> RegistrosAsync(TipoRegistro tipo, string entidadId)
        {
            await using var scope = _app.Scope();
            return await Db(scope).Historial
                .Where(r => r.Tipo == tipo && r.EntidadId == entidadId)
                .OrderBy(r => r.Id)
                .ToListAsync();
        }

        private async Task<RegistroHistorial> UltimoAsync(TipoRegistro tipo, string entidadId)
            => (await RegistrosAsync(tipo, entidadId)).Last();

        private async Task<Navegador> IngresarComoLocalAsync(string cuenta)
        {
            await _app.CrearUsuarioAsync(cuenta, Roles.Usuario);
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(cuenta, "clave123"));
            return nav;
        }

        private static FormUrlEncodedContent Form(string token, params (string Clave, string Valor)[] campos)
            => new(campos.Select(c => new KeyValuePair<string, string>(c.Clave, c.Valor))
                .Append(new("__RequestVerificationToken", token)));
    }
}
