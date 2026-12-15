using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Ganancia;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.Tests.Infra;
using Valentina_Clear.ViewModels.Ganancia;
using Valentina_Clear.ViewModels.Productos;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Tests
{
    /// <summary>Fase 3 — F-04 (costo), F-08 (cambio de precio registrado) y F-05 (ganancia).</summary>
    [Collection(AppCollection.Nombre)]
    public class CostosPreciosGananciaTests
    {
        private readonly AppFixture _app;

        public CostosPreciosGananciaTests(AppFixture app) => _app = app;

        private static string Sufijo() => Guid.NewGuid().ToString("N")[..6];

        [Theory]
        [InlineData(OrdenGanancia.Ganancia, "Mucha ganancia,Poca ganancia,Sin costo")] // sin costo, al final
        [InlineData(OrdenGanancia.Cantidad, "Sin costo,Poca ganancia,Mucha ganancia")]
        [InlineData(OrdenGanancia.Vendido, "Poca ganancia,Mucha ganancia,Sin costo")]
        public void La_ganancia_por_producto_se_ordena_por_ganancia_cantidad_o_total_vendido(OrdenGanancia orden, string esperado)
        {
            var productos = new[]
            {
                new GananciaProductoVM { Nombre = "Poca ganancia", Cantidad = 5, Vendido = 9000m, Ganancia = 100m },
                new GananciaProductoVM { Nombre = "Sin costo", Cantidad = 20, Vendido = 2000m, Ganancia = null },
                new GananciaProductoVM { Nombre = "Mucha ganancia", Cantidad = 2, Vendido = 3000m, Ganancia = 1500m },
            };

            Assert.Equal(esperado, string.Join(",", GananciaService.Ordenar(productos, orden).Select(p => p.Nombre)));
        }

        // =========================================================
        // F-04 — Costo
        // =========================================================

        [Fact]
        public async Task El_costo_no_puede_ser_negativo_y_el_precio_no_puede_ser_cero()
        {
            var s = Sufijo();
            await using var scope = _app.Scope();
            var svc = Productos(scope);

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.CrearAsync(new ProductoDatos("Negativo " + s, "Cat " + s, null, null, null, null, 100m, -1m)));
            Assert.Contains("costo no puede ser negativo", ex.Message);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.CrearAsync(new ProductoDatos("Precio cero " + s, "Cat " + s, null, null, null, null, 0m, 10m)));

            var id = await svc.CrearAsync(new ProductoDatos("Rapido " + s, "Cat " + s, null, null, null, null, 100m, null));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => svc.CambiarPrecioAsync(id, 100m, -5m));
            await Assert.ThrowsAsync<ReglaNegocioException>(() => svc.CambiarPrecioAsync(id, -1m, 5m));
        }

        [Fact]
        public async Task Sin_costo_no_es_lo_mismo_que_costo_cero_y_se_puede_filtrar()
        {
            var s = Sufijo();
            int sinCosto, costoCero;
            await using (var scope = _app.Scope())
            {
                sinCosto = await Productos(scope).CrearAsync(new ProductoDatos("Filtro sin costo " + s, "Cat " + s, null, null, null, null, 100m, null));
                costoCero = await Productos(scope).CrearAsync(new ProductoDatos("Filtro costo cero " + s, "Cat " + s, null, null, null, null, 100m, 0m));

                // Uno inactivo sin costo no cuenta como "falta cargar": no aparece en el filtro (igual que en el aviso).
                var inactivo = await Productos(scope).CrearAsync(new ProductoDatos("Filtro inactivo " + s, "Cat " + s, null, null, null, null, 100m, null));
                await Productos(scope).AlternarActivoAsync(inactivo);
            }

            await using var check = _app.Scope();
            var vm = await Productos(check).BuildIndexAsync("productos", new ProductosFiltrosVM { Q = s, SinCosto = true }, 1, 50);

            var fila = Assert.Single(vm.Productos);
            Assert.Equal(sinCosto, fila.Id);
            Assert.Null(fila.Costo);
            Assert.Null(fila.Diferencia);
            Assert.True(vm.TotalSinCosto >= 1);

            var todos = await Productos(check).BuildIndexAsync("productos", new ProductosFiltrosVM { Q = s }, 1, 50);
            Assert.Equal(0m, todos.Productos.Single(p => p.Id == costoCero).Costo);
            Assert.Equal(100m, todos.Productos.Single(p => p.Id == costoCero).Diferencia);
        }

        [Fact]
        public async Task La_lista_muestra_costo_precio_diferencia_y_sin_costo()
        {
            var s = Sufijo();
            await using (var scope = _app.Scope())
            {
                await Productos(scope).CrearAsync(new ProductoDatos("Lista con costo " + s, "Cat " + s, null, null, null, null, 1200m, 800m));
                await Productos(scope).CrearAsync(new ProductoDatos("Lista sin costo " + s, "Cat " + s, null, null, null, null, 900m, null));
            }

            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var html = WebUtility.HtmlDecode(await nav.HtmlAsync("/Productos/Index?tab=productos&q=" + s));

            Assert.Contains("$800,00", html);
            Assert.Contains("$400,00", html);   // diferencia
            Assert.Contains("Sin costo", html);
            Assert.Contains("costo cargado", html); // aviso de cuántos no tienen costo, con "Ver cuáles"
            Assert.Contains("sinCosto=true", html);
        }

        // =========================================================
        // F-08 — Cambio de precio, registrado
        // =========================================================

        [Fact]
        public async Task El_cambio_rapido_de_precio_y_costo_queda_en_el_historial()
        {
            var s = Sufijo();
            var nombre = "Rápido " + s;
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos(nombre, "Cat " + s, null, null, null, null, 1200m, null));

            var cuenta = "local-rapido-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);
            var token = await nav.TokenDeAsync("/Productos/Index");
            var volver = "/Productos/Index?tab=productos&q=" + s;

            var res = await nav.Http.PostAsync("/Productos/CambiarPrecio", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["precioVenta"] = "1350",
                ["costo"] = "800",
                ["returnUrl"] = volver,
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Equal(volver, res.Headers.Location!.ToString()); // vuelve a la misma lista, con sus filtros

            await using var check = _app.Scope();
            var db = Db(check);
            var p = await db.Productos.SingleAsync(x => x.Id == id);
            Assert.Equal(1350m, p.PrecioVenta);
            Assert.Equal(800m, p.Costo);

            var r = await db.Historial.Where(x => x.Tipo == TipoRegistro.Producto && x.EntidadId == id.ToString())
                .OrderByDescending(x => x.Id).FirstAsync();
            Assert.Equal(cuenta, r.UsuarioNombre);
            Assert.Contains(r.Cambios, c => c.Campo == "Precio" && c.Antes == "$1.200,00" && c.Despues == "$1.350,00");
            Assert.Contains(r.Cambios, c => c.Campo == "Costo" && c.Antes == null && c.Despues == "$800,00");
        }

        [Fact]
        public async Task Cobrar_distinto_en_la_venta_queda_en_el_historial_y_no_cambia_el_producto()
        {
            var s = Sufijo();
            var nombre = "Lavandina " + s;
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos(nombre, "Cat " + s, null, null, null, null, 1200m, 800m));

            var cuenta = "local-cobro-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);
            var ventaId = await VenderAsync(nav, (id, 1m, 1000m));

            await using var check = _app.Scope();
            var db = Db(check);

            var item = await db.VentaItems.SingleAsync(i => i.VentaId == ventaId);
            Assert.Equal(1000m, item.PrecioUnitario);
            Assert.Equal(1200m, item.PrecioProducto);
            Assert.Equal(800m, item.CostoUnitario);

            Assert.Equal(1200m, (await db.Productos.SingleAsync(p => p.Id == id)).PrecioVenta); // el producto sigue valiendo lo mismo

            var r = await db.Historial.SingleAsync(x => x.Tipo == TipoRegistro.Venta && x.EntidadId == ventaId.ToString());
            Assert.Equal(cuenta, r.UsuarioNombre);
            var cobro = Assert.Single(r.Cambios, c => c.Campo == "Cobró distinto");
            Assert.Equal($"{nombre} a $1.000,00 (vale $1.200,00)", cobro.Despues);

            var detalle = await Ventas(check).GetDetalleAsync(ventaId, await LocalAsync(check));
            Assert.True(Assert.Single(detalle!.Items).PrecioCambiado);
        }

        [Fact]
        public async Task Cobrar_el_precio_del_producto_no_registra_diferencia()
        {
            var s = Sufijo();
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos("Precio justo " + s, "Cat " + s, null, null, null, null, 500m, null));

            var nav = await IngresarComoLocalAsync("local-justo-" + s);
            var ventaId = await VenderAsync(nav, (id, 2m, 500m));

            await using var check = _app.Scope();
            var r = await Db(check).Historial.SingleAsync(x => x.Tipo == TipoRegistro.Venta && x.EntidadId == ventaId.ToString());
            Assert.DoesNotContain(r.Cambios, c => c.Campo == "Cobró distinto");
        }

        [Fact]
        public async Task El_mismo_producto_con_dos_precios_distintos_se_rechaza()
        {
            var s = Sufijo();
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos("Dos precios " + s, "Cat " + s, null, null, null, null, 500m, null));

            var nav = await IngresarComoLocalAsync("local-dos-" + s);
            var res = await ConfirmarAsync(nav, (id, 1m, 500m), (id, 1m, 400m));

            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            Assert.Contains("dos veces con precios distintos", await res.Content.ReadAsStringAsync());
        }

        // =========================================================
        // F-05 — Ganancia (el entregable de la fase)
        // =========================================================

        [Fact]
        public async Task Costo_800_precio_1200_se_venden_2_y_la_ganancia_es_800_hasta_que_se_anula()
        {
            var s = Sufijo();
            var nombre = "Suavizante " + s;
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos(nombre, "Cat " + s, null, null, null, null, 1200m, 800m));

            var antes = await KpisHoyAsync();

            var nav = await IngresarComoLocalAsync("local-ganancia-" + s);
            var ventaId = await VenderAsync(nav, (id, 2m, 1200m));

            await using (var scope = _app.Scope())
            {
                // Detalle de la venta
                var detalle = await Ventas(scope).GetDetalleAsync(ventaId, await LocalAsync(scope));
                Assert.Equal(800m, detalle!.Ganancia);
                Assert.Equal(800m, Assert.Single(detalle.Items).Ganancia);

                // Vista por producto
                var porProducto = await Ganancia(scope).PorProductoAsync(await LocalAsync(scope), PeriodoGanancia.Hoy, null, null);
                var fila = porProducto.Productos.Single(p => p.ProductoId == id);
                Assert.Equal(800m, fila.Ganancia);
                Assert.Equal(2400m, fila.Vendido);
                Assert.Equal(1600m, fila.Costo);
            }

            // Totales del listado de ventas (hoy)
            var despues = await KpisHoyAsync();
            Assert.Equal(antes.Ganancia + 800m, despues.Ganancia);
            Assert.Equal(antes.CantidadVentas + 1, despues.CantidadVentas);

            // Al anular, la ganancia desaparece de los totales
            await AlternarVentaAsync(nav, ventaId);
            var anulada = await KpisHoyAsync();
            Assert.Equal(antes.Ganancia, anulada.Ganancia);
            Assert.Equal(antes.CantidadVentas, anulada.CantidadVentas);

            await using var check = _app.Scope();
            var vista = await Ganancia(check).PorProductoAsync(await LocalAsync(check), PeriodoGanancia.Hoy, null, null);
            Assert.DoesNotContain(vista.Productos, p => p.ProductoId == id);
        }

        [Fact]
        public async Task Un_producto_sin_costo_no_cuenta_como_ganancia_y_se_avisa()
        {
            var s = Sufijo();
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos("Sin costo vendido " + s, "Cat " + s, null, null, null, null, 700m, null));

            var antes = await KpisHoyAsync();
            var nav = await IngresarComoLocalAsync("local-sincosto-" + s);
            var ventaId = await VenderAsync(nav, (id, 1m, 700m));
            var despues = await KpisHoyAsync();

            Assert.Equal(antes.Ganancia, despues.Ganancia);
            Assert.Equal(antes.ItemsSinCosto + 1, despues.ItemsSinCosto);
            Assert.Equal(antes.Total + 700m, despues.Total);

            await using var scope2 = _app.Scope();
            var detalle = await Ventas(scope2).GetDetalleAsync(ventaId, await LocalAsync(scope2));
            Assert.Null(Assert.Single(detalle!.Items).Ganancia);
            Assert.Equal(1, detalle.ItemsSinCosto);

            var fila = (await Ganancia(scope2).PorProductoAsync(await LocalAsync(scope2), PeriodoGanancia.Hoy, null, null))
                .Productos.Single(p => p.ProductoId == id);
            Assert.Null(fila.Ganancia);
            Assert.Equal(1, fila.ItemsSinCosto);
        }

        [Fact]
        public async Task Cambiar_el_costo_despues_no_cambia_la_ganancia_de_una_venta_hecha()
        {
            var s = Sufijo();
            int id;
            await using (var scope = _app.Scope())
                id = await Productos(scope).CrearAsync(new ProductoDatos("Costo congelado " + s, "Cat " + s, null, null, null, null, 1000m, 600m));

            var nav = await IngresarComoLocalAsync("local-congelado-" + s);
            var ventaId = await VenderAsync(nav, (id, 1m, 1000m));

            await using (var scope = _app.Scope())
                await Productos(scope).CambiarPrecioAsync(id, 1000m, 900m);

            await using var check = _app.Scope();
            var detalle = await Ventas(check).GetDetalleAsync(ventaId, await LocalAsync(check));
            Assert.Equal(400m, detalle!.Ganancia);
        }

        [Fact]
        public async Task Los_numeros_de_ventas_siguen_al_periodo_filtrado()
        {
            await using var scope = _app.Scope();
            var localId = await LocalAsync(scope);
            var ayer = Fechas.HoyLocal().AddDays(-1);

            var hoy = await Ventas(scope).BuildKpisAsync(localId, new VentasFiltrosVM());
            Assert.Equal("Hoy", hoy.Periodo);

            var deAyer = await Ventas(scope).BuildKpisAsync(localId, new VentasFiltrosVM { Desde = ayer, Hasta = ayer });
            Assert.Equal($"El {ayer:dd/MM/yyyy}", deAyer.Periodo);
            Assert.Equal(0, deAyer.CantidadVentas); // los tests venden hoy

            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var html = WebUtility.HtmlDecode(await nav.HtmlAsync("/Ventas/Index"));
            Assert.Contains("Promedio por venta", html);
            Assert.DoesNotContain("Ticket promedio", html);
            Assert.Contains("Ganancia", html);
        }

        [Fact]
        public async Task La_cuenta_del_local_ve_la_pantalla_de_ganancia()
        {
            var nav = await IngresarComoLocalAsync("local-ve-ganancia-" + Sufijo());

            Assert.Contains("href=\"/Ganancia/Index\"", await nav.HtmlAsync("/Ventas/Index"));
            foreach (var url in new[] { "/Ganancia/Index", "/Ganancia/Index?periodo=Hoy", "/Ganancia/Index?periodo=Semana",
                                        "/Ganancia/Index?periodo=Fechas&desde=2026-12-10&hasta=2026-12-01" })
                Assert.Equal(HttpStatusCode.OK, (await nav.GetAsync(url)).StatusCode);
        }

        [Fact]
        public void La_semana_empieza_el_lunes()
        {
            var (desde, hasta) = GananciaService.Rango(PeriodoGanancia.Semana, null, null);
            Assert.Equal(DayOfWeek.Monday, desde.DayOfWeek);
            Assert.Equal(Fechas.HoyLocal(), hasta);
            Assert.True((hasta - desde).TotalDays is >= 0 and < 7);
        }

        // ---------- helpers ----------

        private static AppDbContext Db(AsyncServiceScope s) => s.ServiceProvider.GetRequiredService<AppDbContext>();
        private static IProductosService Productos(AsyncServiceScope s) => s.ServiceProvider.GetRequiredService<IProductosService>();
        private static IVentasService Ventas(AsyncServiceScope s) => s.ServiceProvider.GetRequiredService<IVentasService>();
        private static IGananciaService Ganancia(AsyncServiceScope s) => s.ServiceProvider.GetRequiredService<IGananciaService>();
        private static Task<int> LocalAsync(AsyncServiceScope s) => LocalActual.LocalPrincipalIdAsync(Db(s));

        private async Task<VentasKPIVM> KpisHoyAsync()
        {
            await using var scope = _app.Scope();
            return await Ventas(scope).BuildKpisAsync(await LocalAsync(scope), new VentasFiltrosVM());
        }

        private async Task<Navegador> IngresarComoLocalAsync(string cuenta)
        {
            await _app.CrearUsuarioAsync(cuenta, Roles.Usuario);
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(cuenta, "clave123"));
            return nav;
        }

        private async Task<HttpResponseMessage> ConfirmarAsync(Navegador nav, params (int ProductoId, decimal Cantidad, decimal Precio)[] items)
        {
            var token = await nav.TokenDeAsync("/Ventas/Index");
            int tipo, medio;
            await using (var scope = _app.Scope())
            {
                tipo = await Db(scope).TiposVenta.Select(t => t.Id).FirstAsync();
                medio = await Db(scope).MediosPago.Select(m => m.Id).FirstAsync();
            }

            var lineas = string.Join(",", items.Select(i => string.Format(CultureInfo.InvariantCulture,
                "{{\"productoId\":{0},\"cantidad\":{1},\"precioUnitario\":{2}}}", i.ProductoId, i.Cantidad, i.Precio)));
            var json = $$"""{"tipoVentaId":{{tipo}},"medioPagoId":{{medio}},"items":[{{lineas}}]}""";

            var req = new HttpRequestMessage(HttpMethod.Post, "/Ventas/Confirmar")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            return await nav.Http.SendAsync(req);
        }

        private async Task<int> VenderAsync(Navegador nav, params (int ProductoId, decimal Cantidad, decimal Precio)[] items)
        {
            var res = await ConfirmarAsync(nav, items);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);

            await using var check = _app.Scope();
            var id = items[0].ProductoId;
            return await Db(check).Ventas.Where(v => v.Items.Any(i => i.ProductoId == id))
                .OrderByDescending(v => v.Id).Select(v => v.Id).FirstAsync();
        }

        private async Task AlternarVentaAsync(Navegador nav, int ventaId)
        {
            var token = await nav.TokenDeAsync("/Ventas/Index");
            var req = new HttpRequestMessage(HttpMethod.Post, "/Ventas/ToggleEstado")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = ventaId.ToString() })
            };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            Assert.Equal(HttpStatusCode.OK, (await nav.Http.SendAsync(req)).StatusCode);
        }
    }
}
