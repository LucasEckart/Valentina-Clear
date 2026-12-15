using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Tests.Infra;

namespace Valentina_Clear.Tests
{
    /// <summary>Reorganización (fase 0): reglas de productos dentro de los servicios y errores visibles.</summary>
    [Collection(AppCollection.Nombre)]
    public class ProductosTests
    {
        private readonly AppFixture _app;

        public ProductosTests(AppFixture app) => _app = app;

        [Fact]
        public async Task No_se_puede_crear_una_categoria_repetida_aunque_cambien_mayusculas_o_tildes()
        {
            await using var scope = _app.Scope();
            var svc = scope.ServiceProvider.GetRequiredService<ICategoriasService>();

            await svc.CrearAsync("Lavandinas Únicas", null, null);
            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => svc.CrearAsync("lavandinas unicas", null, null));
            Assert.Contains("Ya existe", ex.Message);
        }

        [Fact]
        public async Task Un_error_de_negocio_en_un_formulario_vuelve_a_la_pantalla_con_el_mensaje()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            var token = await nav.TokenDeAsync("/Productos/Index?tab=categorias");
            var req = new HttpRequestMessage(HttpMethod.Post, "/Categorias/Create")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["nombre"] = "   ",
                    ["returnTab"] = "categorias",
                    ["__RequestVerificationToken"] = token
                })
            };
            req.Headers.Add("Accept", "text/html");
            req.Headers.Referrer = new Uri("http://localhost/Productos/Index?tab=categorias");

            var res = await nav.Http.SendAsync(req);
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Equal("/Productos/Index?tab=categorias", res.Headers.Location!.ToString());

            var html = await nav.HtmlAsync("/Productos/Index?tab=categorias");
            Assert.Contains("El nombre de la categoría es obligatorio.", WebUtility.HtmlDecode(html));
        }

        [Theory]
        [InlineData("/Productos/Index?tab=productos&q=x&page=3", "/Productos/Index?tab=productos&q=x&page=3")] // mismo lugar
        [InlineData("/Clientes", "/Productos/Index?tab=productos")]                                            // otra pantalla: no
        [InlineData("https://otro.sitio/Productos", "/Productos/Index?tab=productos")]                         // afuera: nunca
        public async Task Al_activar_o_desactivar_un_producto_vuelve_a_la_misma_pagina_y_filtros(string returnUrl, string esperado)
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            int id;
            await using (var scope = _app.Scope())
            {
                id = await scope.ServiceProvider.GetRequiredService<IProductosService>().CrearAsync(
                    new ProductoDatos("Vuelta " + Guid.NewGuid().ToString("N")[..8], "Limpieza", null, null, null, null, 100m, null));
            }

            var token = await nav.TokenDeAsync("/Productos/Index?tab=productos");
            var res = await nav.Http.PostAsync("/Productos/ToggleActivo", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["returnUrl"] = returnUrl,
                ["__RequestVerificationToken"] = token
            }));

            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Equal(esperado, res.Headers.Location!.ToString());
        }

        [Fact]
        public async Task El_detalle_de_una_venta_que_no_existe_da_no_encontrado()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            // Detalle de una venta que no existe → 404, nunca un mensaje de excepción.
            var res = await nav.GetAsync("/Ventas/Detalle?id=999999");
            Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        }
    }
}
