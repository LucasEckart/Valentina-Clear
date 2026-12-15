using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Tests.Infra;

namespace Valentina_Clear.Tests
{
    /// <summary>
    /// F-09 — Toda la app usable desde el celular.
    /// Lo visual se prueba a mano (docs/fase-1-recorrido.md). Acá se controla la convención
    /// que lo hace posible, para que ninguna pantalla nueva se olvide de adaptarse:
    /// - toda tabla se ve como tarjetas en el celular (class="tabla-tarjetas");
    /// - toda celda tiene rótulo (data-label), o es el título o las acciones de la tarjeta;
    /// - toda ventana ocupa la pantalla completa en el celular (modal-fullscreen-sm-down).
    /// </summary>
    [Collection(AppCollection.Nombre)]
    public class CelularTests
    {
        private readonly AppFixture _app;

        public CelularTests(AppFixture app) => _app = app;

        private static string Sufijo() => Guid.NewGuid().ToString("N")[..6];

        [Fact]
        public async Task Todas_las_pantallas_siguen_la_convencion_de_celular()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            // Datos para que cada listado tenga al menos una fila de verdad.
            var s = Sufijo();
            int productoId;
            await using (var scope = _app.Scope())
                productoId = await scope.ServiceProvider.GetRequiredService<IProductosService>().CrearAsync(
                    new ProductoDatos("Detergente " + s, "Cocina " + s, "Marca " + s, 750, "ml", null, 1800m, null));

            var tokenClientes = await nav.TokenDeAsync("/Clientes/Index");
            var resCliente = await nav.Http.PostAsync("/Clientes/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Nombre"] = "Ana",
                ["Apellido"] = "Prueba " + s,
                ["Celular"] = "1155550000",
                ["__RequestVerificationToken"] = tokenClientes
            }));
            Assert.True(resCliente.IsSuccessStatusCode || resCliente.StatusCode == HttpStatusCode.Redirect);

            var ventaId = await VenderAsync(nav, productoId);

            // F-06 / F-07: con stock contado y un mínimo, el producto tiene movimientos y aparece para reponer.
            await using (var scope = _app.Scope())
            {
                var stock = scope.ServiceProvider.GetRequiredService<Valentina_Clear.Application.Servicios.Stock.IStockService>();
                await stock.AjustarAsync(productoId, 1m, "Conteo");
                await stock.CambiarMinimoAsync(productoId, 3m);
            }

            var pantallas = new[]
            {
                "/Ventas/Index",
                $"/Ventas/Detalle/{ventaId}",
                "/Ventas/NuevaVentaModal",
                "/Clientes/Index",
                "/Productos/Index?tab=productos",
                "/Productos/Index?tab=categorias",
                "/Productos/Index?tab=marcas",
                "/Usuarios/Index",
                "/Locales/Index",
                "/Historial/Index",
                "/Ganancia/Index",
                $"/Stock/Producto/{productoId}",
                "/Stock/ParaReponer"
            };

            var problemas = new List<string>();
            foreach (var url in pantallas)
                problemas.AddRange(RevisarConvencion(url, await nav.HtmlAsync(url)));

            Assert.True(problemas.Count == 0, "Pantallas sin adaptar al celular:\n" + string.Join("\n", problemas));
        }

        [Fact]
        public async Task Las_pantallas_cargan_los_estilos_del_celular()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.Contains("/css/celular.css", await nav.HtmlAsync("/Account/Login"));

            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var html = await nav.HtmlAsync("/Ventas/Index");
            Assert.Contains("/css/celular.css", html);
            Assert.Contains("width=device-width", html);
        }

        [Fact]
        public async Task Los_montos_se_ven_en_formato_argentino_y_el_formulario_lee_el_punto_decimal()
        {
            var s = Sufijo();
            var nombre = "Jabón líquido " + s;

            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var token = await nav.TokenDeAsync("/Productos/Index");

            // Los campos numéricos del navegador envían el número con punto.
            var res = await nav.Http.PostAsync("/Productos/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["nombre"] = nombre,
                ["categoria"] = "Lavado de ropa " + s,
                ["marca"] = "",
                ["tamanoCantidad"] = "0.5",
                ["tamanoUnidad"] = "L",
                ["codigoBarra"] = "",
                ["precioVenta"] = "1499.5",
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);

            await using (var scope = _app.Scope())
            {
                var p = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Productos.SingleAsync(x => x.Nombre == nombre);
                Assert.Equal(1499.50m, p.PrecioVenta);
                Assert.Equal(0.5m, p.TamanoCantidad);
            }

            var lista = WebUtility.HtmlDecode(await nav.HtmlAsync("/Productos/Index?q=" + Uri.EscapeDataString(nombre)));
            Assert.Contains("$1.499,50", lista);
            Assert.Contains("0,5 L", lista);
        }

        // ---------- helpers ----------

        private static readonly Regex Tabla = new(@"<table\b[^>]*>", RegexOptions.IgnoreCase);
        private static readonly Regex Cuerpo = new(@"<tbody\b[^>]*>(.*?)</tbody>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex Celda = new(@"<td\b[^>]*>", RegexOptions.IgnoreCase);
        private static readonly Regex Ventana = new(@"class=""modal-dialog\b[^""]*""", RegexOptions.IgnoreCase);

        private static IEnumerable<string> RevisarConvencion(string url, string html)
        {
            foreach (Match t in Tabla.Matches(html))
                if (!t.Value.Contains("tabla-tarjetas"))
                    yield return $"{url}: tabla sin class=\"tabla-tarjetas\": {t.Value}";

            foreach (Match b in Cuerpo.Matches(html))
                foreach (Match td in Celda.Matches(b.Groups[1].Value))
                {
                    var v = td.Value;
                    var ok = v.Contains("data-label=") || v.Contains("celda-titulo") || v.Contains("celda-acciones") || v.Contains("colspan=");
                    if (!ok) yield return $"{url}: celda sin rótulo (data-label), ni celda-titulo ni celda-acciones: {v}";
                }

            foreach (Match m in Ventana.Matches(html))
                if (!m.Value.Contains("modal-fullscreen-sm-down"))
                    yield return $"{url}: ventana que no ocupa la pantalla en el celular: {m.Value}";
        }

        private async Task<int> VenderAsync(Navegador nav, int productoId)
        {
            var token = await nav.TokenDeAsync("/Ventas/Index");
            string json;
            await using (var scope = _app.Scope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var tipo = await db.TiposVenta.Select(t => t.Id).FirstAsync();
                var medio = await db.MediosPago.Select(m => m.Id).FirstAsync();
                json = $$"""{"tipoVentaId":{{tipo}},"medioPagoId":{{medio}},"items":[{"productoId":{{productoId}},"cantidad":1,"precioUnitario":1800}]}""";
            }

            var req = new HttpRequestMessage(HttpMethod.Post, "/Ventas/Confirmar")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            Assert.Equal(HttpStatusCode.OK, (await nav.Http.SendAsync(req)).StatusCode);

            await using var check = _app.Scope();
            return await check.ServiceProvider.GetRequiredService<AppDbContext>().Ventas
                .Where(v => v.Items.Any(i => i.ProductoId == productoId))
                .Select(v => v.Id).SingleAsync();
        }
    }
}
