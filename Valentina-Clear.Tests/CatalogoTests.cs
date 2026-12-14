using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Tests.Infra;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Tests
{
    /// <summary>F-10 — Catálogo simple: un producto es lo que se vende.</summary>
    [Collection(AppCollection.Nombre)]
    public class CatalogoTests
    {
        private readonly AppFixture _app;

        public CatalogoTests(AppFixture app) => _app = app;

        private static string Sufijo() => Guid.NewGuid().ToString("N")[..6];

        [Fact]
        public async Task Se_carga_un_producto_desde_un_solo_formulario_creando_la_marca_en_el_momento()
        {
            var s = Sufijo();
            var categoria = "Lavado de ropa " + s;
            var marca = "Vivere" + s;
            var nombre = $"Suavizante {marca} 900 ml";

            // La categoría ya existe; la marca no.
            await using (var scope = _app.Scope())
                await scope.ServiceProvider.GetRequiredService<ICategoriasService>().CrearAsync(categoria, null, null);

            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var token = await nav.TokenDeAsync("/Productos/Index");

            var res = await nav.Http.PostAsync("/Productos/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["nombre"] = nombre,
                ["categoria"] = categoria.ToUpperInvariant(), // se elige la existente aunque cambien mayúsculas
                ["marca"] = marca,
                ["tamanoCantidad"] = "900",
                ["tamanoUnidad"] = "ml",
                ["codigoBarra"] = "",
                ["precioVenta"] = "2500",
                ["__RequestVerificationToken"] = token
            }));

            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Equal("/Productos/Index?tab=productos", res.Headers.Location!.ToString());

            await using var check = _app.Scope();
            var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
            var p = await db.Productos.Include(x => x.Categoria).Include(x => x.Marca).SingleAsync(x => x.Nombre == nombre);

            Assert.Equal(categoria, p.Categoria.Nombre);
            Assert.Equal(1, await db.Categorias.CountAsync(c => c.Nombre.ToLower() == categoria.ToLower()));
            Assert.Equal(marca, p.Marca!.Nombre);
            Assert.Equal(900m, p.TamanoCantidad);
            Assert.Equal("ml", p.TamanoUnidad);
            Assert.Equal(2500m, p.PrecioVenta);
            Assert.True(p.Activo);

            // Aparece en la lista y al vender se encuentra escribiendo "suav".
            var lista = WebUtility.HtmlDecode(await nav.HtmlAsync("/Productos/Index?q=" + Uri.EscapeDataString(marca)));
            Assert.Contains(nombre, lista);

            var json = await nav.Http.GetStringAsync("/Ventas/BuscarProductos?term=suav&take=200");
            Assert.Contains(nombre, json);
        }

        [Fact]
        public async Task Un_nombre_repetido_se_avisa_pero_no_bloquea()
        {
            var s = Sufijo();
            await using var scope = _app.Scope();
            var svc = scope.ServiceProvider.GetRequiredService<IProductosService>();

            var nombre = $"Suavizante Vivere{s} 900 ml";
            var id = await svc.CrearAsync(new ProductoDatos(nombre, "Cat " + s, null, null, null, null, 100m, null));

            // Mismo nombre con otras mayúsculas y acentos: se avisa.
            Assert.Equal(nombre, await svc.NombreRepetidoAsync($"suavízante VIVERE{s} 900 ML", excluirId: null));
            // El propio producto no cuenta como repetido al editarlo.
            Assert.Null(await svc.NombreRepetidoAsync(nombre, excluirId: id));

            // Se puede guardar igual.
            await svc.CrearAsync(new ProductoDatos($"suavizante vivere{s} 900 ml", "Cat " + s, null, null, null, null, 100m, null));

            // El aviso también está disponible para la pantalla.
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var json = await nav.Http.GetStringAsync("/Productos/NombreRepetido?nombre=" + Uri.EscapeDataString(nombre.ToUpper()));
            Assert.False(JsonDocument.Parse(json).RootElement.GetProperty("repetido").ValueKind == JsonValueKind.Null);
        }

        [Fact]
        public async Task Se_carga_un_producto_sin_marca_ni_tamano()
        {
            var s = Sufijo();
            await using var scope = _app.Scope();
            var id = await scope.ServiceProvider.GetRequiredService<IProductosService>()
                .CrearAsync(new ProductoDatos("Lavandina suelta " + s, "Sueltos " + s, "  ", null, null, null, 800m, null));

            var p = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Productos.AsNoTracking().SingleAsync(x => x.Id == id);
            Assert.Null(p.MarcaId);
            Assert.Null(p.TamanoCantidad);
            Assert.Null(p.TamanoUnidad);
        }

        [Fact]
        public async Task Dos_productos_no_pueden_tener_el_mismo_codigo_de_barras()
        {
            var s = Sufijo();
            var codigo = "779" + s;
            await using var scope = _app.Scope();
            var svc = scope.ServiceProvider.GetRequiredService<IProductosService>();

            var primero = await svc.CrearAsync(new ProductoDatos("Producto A " + s, "Cat " + s, null, null, null, codigo, 10m, null));
            var otro = await svc.CrearAsync(new ProductoDatos("Producto B " + s, "Cat " + s, null, null, null, null, 10m, null));

            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.CrearAsync(new ProductoDatos("Producto C " + s, "Cat " + s, null, null, null, codigo, 10m, null)));
            Assert.Contains("ya lo tiene otro producto", ex.Message);

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.EditarAsync(otro, new ProductoDatos("Producto B " + s, "Cat " + s, null, null, null, codigo, 10m, null)));

            // El mismo producto puede guardarse con su propio código.
            await svc.EditarAsync(primero, new ProductoDatos("Producto A editado " + s, "Cat " + s, null, null, null, codigo, 12m, null));
        }

        [Fact]
        public async Task El_tamano_va_completo_o_vacio()
        {
            await using var scope = _app.Scope();
            var svc = scope.ServiceProvider.GetRequiredService<IProductosService>();
            var s = Sufijo();

            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.CrearAsync(new ProductoDatos("Sin unidad " + s, "Cat " + s, null, 900m, null, null, 10m, null)));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.CrearAsync(new ProductoDatos("Sin cantidad " + s, "Cat " + s, null, null, "ml", null, 10m, null)));
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                svc.CrearAsync(new ProductoDatos("Sin categoria " + s, " ", null, null, null, null, 10m, null)));
        }

        [Fact]
        public async Task Un_producto_inactivo_no_aparece_al_vender_ni_se_puede_vender()
        {
            var s = Sufijo();
            await using var scope = _app.Scope();
            var sp = scope.ServiceProvider;
            var productos = sp.GetRequiredService<IProductosService>();
            var ventas = sp.GetRequiredService<IVentasService>();
            var db = sp.GetRequiredService<AppDbContext>();

            var id = await productos.CrearAsync(new ProductoDatos("Detergente Inactivo " + s, "Cat " + s, null, null, null, null, 10m, null));
            var localId = await Infrastructure.Identity.LocalActual.LocalPrincipalIdAsync(db);

            Assert.Contains(await ventas.BuscarProductosAsync(localId, "Inactivo " + s), x => x.Id == id);

            Assert.False(await productos.AlternarActivoAsync(id));
            Assert.DoesNotContain(await ventas.BuscarProductosAsync(localId, "Inactivo " + s), x => x.Id == id);

            var adminId = await db.Users.Where(u => u.UserName == AppFixture.AdminUser).Select(u => u.Id).SingleAsync();
            var form = new ConfirmarVentaVM
            {
                TipoVentaId = await db.TiposVenta.Select(t => t.Id).FirstAsync(),
                MedioPagoId = await db.MediosPago.Select(m => m.Id).FirstAsync(),
                Items = new() { new ConfirmarVentaItemVM { ProductoId = id, Cantidad = 1, PrecioUnitario = 10m } }
            };
            await Assert.ThrowsAsync<ReglaNegocioException>(() => ventas.ConfirmarAsync(localId, adminId, form));
        }

        [Fact]
        public async Task En_pantalla_no_aparecen_producto_base_presentacion_ni_SKU()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            foreach (var url in new[] { "/Productos/Index", "/Productos/Index?tab=categorias", "/Productos/Index?tab=marcas", "/Ventas/Index" })
            {
                var html = WebUtility.HtmlDecode(await nav.HtmlAsync(url)).ToLowerInvariant();
                // Solo el texto visible: fuera los <script> y las etiquetas.
                var texto = System.Text.RegularExpressions.Regex.Replace(html, "<script[\\s\\S]*?</script>|<[^>]+>", " ");

                Assert.DoesNotContain("producto base", texto);
                Assert.DoesNotContain("productos base", texto);
                Assert.DoesNotContain("presentaci", texto);
                Assert.DoesNotContain("sku", texto);
            }
        }
    }
}
