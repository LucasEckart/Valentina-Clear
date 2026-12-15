using System.Net;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.Tests.Infra;
using Valentina_Clear.ViewModels.Ventas;

namespace Valentina_Clear.Tests
{
    /// <summary>F-02 (usuario en la venta) y reglas existentes de ventas.</summary>
    [Collection(AppCollection.Nombre)]
    public class VentasTests
    {
        private readonly AppFixture _app;

        public VentasTests(AppFixture app) => _app = app;

        [Fact]
        public async Task La_venta_guarda_el_usuario_que_la_hizo_y_calcula_el_total()
        {
            var usuarioId = await _app.CrearUsuarioAsync("local-vende", Roles.Usuario);
            var productoId = await CrearProductoAsync("Lavandina A");

            await using var scope = _app.Scope();
            var ventas = scope.ServiceProvider.GetRequiredService<IVentasService>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var localId = await LocalActual.LocalPrincipalIdAsync(db);

            var ventaId = (await ventas.ConfirmarAsync(localId, usuarioId, await VentaDeAsync(db, productoId, cantidad: 2, precio: 1200m))).Id;

            var venta = await db.Ventas.AsNoTracking().FirstAsync(v => v.Id == ventaId);
            Assert.Equal(usuarioId, venta.UsuarioId);
            Assert.Equal(2400m, venta.Total);

            var detalle = await ventas.GetDetalleAsync(ventaId, localId);
            Assert.Equal("local-vende", detalle!.Vendio);

            var tabla = await ventas.BuildTableAsync(localId, new VentasFiltrosVM(), 1, 50);
            Assert.Equal("local-vende", tabla.Items.First(i => i.Id == ventaId).Vendio);
        }

        [Fact]
        public async Task No_puede_existir_una_venta_sin_usuario()
        {
            var productoId = await CrearProductoAsync("Lavandina B");

            await using var scope = _app.Scope();
            var ventas = scope.ServiceProvider.GetRequiredService<IVentasService>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var localId = await LocalActual.LocalPrincipalIdAsync(db);
            var form = await VentaDeAsync(db, productoId, 1, 100m);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => ventas.ConfirmarAsync(localId, "", form));
        }

        [Fact]
        public async Task El_usuario_de_una_venta_no_se_puede_cambiar()
        {
            var usuarioId = await _app.CrearUsuarioAsync("local-fijo", Roles.Usuario);
            var otroId = await _app.CrearUsuarioAsync("local-otro", Roles.Usuario);
            var productoId = await CrearProductoAsync("Lavandina C");

            await using var scope = _app.Scope();
            var ventas = scope.ServiceProvider.GetRequiredService<IVentasService>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var localId = await LocalActual.LocalPrincipalIdAsync(db);
            var ventaId = (await ventas.ConfirmarAsync(localId, usuarioId, await VentaDeAsync(db, productoId, 1, 100m))).Id;

            var venta = await db.Ventas.FirstAsync(v => v.Id == ventaId);
            venta.UsuarioId = otroId;
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        [Fact]
        public async Task La_venta_por_pantalla_toma_el_usuario_de_la_sesion_y_no_del_formulario()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var productoId = await CrearProductoAsync("Lavandina D");

            var token = await nav.TokenDeAsync("/Ventas/Index");
            string json;
            await using (var scope = _app.Scope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var tipo = await db.TiposVenta.Select(t => t.Id).FirstAsync();
                var medio = await db.MediosPago.Select(m => m.Id).FirstAsync();
                // UsuarioId "intruso" en el cuerpo: tiene que ignorarse.
                json = $$"""{"tipoVentaId":{{tipo}},"medioPagoId":{{medio}},"usuarioId":"intruso","items":[{"productoId":{{productoId}},"cantidad":1,"precioUnitario":500}]}""";
            }

            var req = new HttpRequestMessage(HttpMethod.Post, "/Ventas/Confirmar")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            var res = await nav.Http.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);

            await using var check = _app.Scope();
            var db2 = check.ServiceProvider.GetRequiredService<AppDbContext>();
            var users = check.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await users.FindByNameAsync(AppFixture.AdminUser);
            var ultima = await db2.Ventas.AsNoTracking().OrderByDescending(v => v.Id).FirstAsync();
            Assert.Equal(admin!.Id, ultima.UsuarioId);
        }

        [Fact]
        public async Task Anular_y_volver_a_confirmar_cambia_el_estado_sin_borrar_la_venta()
        {
            var usuarioId = await _app.CrearUsuarioAsync("local-anula", Roles.Usuario);
            var productoId = await CrearProductoAsync("Lavandina E");

            await using var scope = _app.Scope();
            var ventas = scope.ServiceProvider.GetRequiredService<IVentasService>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var localId = await LocalActual.LocalPrincipalIdAsync(db);
            var ventaId = (await ventas.ConfirmarAsync(localId, usuarioId, await VentaDeAsync(db, productoId, 1, 100m))).Id;

            await ventas.ToggleEstadoAsync(ventaId, localId);
            Assert.Equal(EstadoVenta.Anulada, (await db.Ventas.AsNoTracking().FirstAsync(v => v.Id == ventaId)).EstadoVenta);

            await ventas.ToggleEstadoAsync(ventaId, localId);
            Assert.Equal(EstadoVenta.Confirmada, (await db.Ventas.AsNoTracking().FirstAsync(v => v.Id == ventaId)).EstadoVenta);
        }

        [Fact]
        public async Task Ventas_simultaneas_reciben_numeros_distintos()
        {
            var usuarioId = await _app.CrearUsuarioAsync("local-rapido", Roles.Usuario);
            var productoId = await CrearProductoAsync("Lavandina F");

            int localId;
            ConfirmarVentaVM form;
            await using (var scope = _app.Scope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                localId = await LocalActual.LocalPrincipalIdAsync(db);
                form = await VentaDeAsync(db, productoId, 1, 100m);
            }

            var ids = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var s = _app.Scope();
                return (await s.ServiceProvider.GetRequiredService<IVentasService>().ConfirmarAsync(localId, usuarioId, form)).Id;
            }));

            await using var check = _app.Scope();
            var numeros = await check.ServiceProvider.GetRequiredService<AppDbContext>()
                .Ventas.Where(v => ids.Contains(v.Id)).Select(v => v.Numero).ToListAsync();

            Assert.Equal(10, numeros.Distinct().Count());
        }

        // ---------- helpers ----------

        private async Task<int> CrearProductoAsync(string producto)
        {
            await using var scope = _app.Scope();
            var sufijo = Guid.NewGuid().ToString("N")[..6];
            return await scope.ServiceProvider.GetRequiredService<IProductosService>().CrearAsync(
                new ProductoDatos(producto + " " + sufijo, "Cat " + sufijo, "Marca " + sufijo, 1, "L", null, 1200m, null));
        }

        private static async Task<ConfirmarVentaVM> VentaDeAsync(AppDbContext db, int productoId, decimal cantidad, decimal precio) => new()
        {
            TipoVentaId = await db.TiposVenta.Select(t => t.Id).FirstAsync(),
            MedioPagoId = await db.MediosPago.Select(m => m.Id).FirstAsync(),
            Items = new() { new ConfirmarVentaItemVM { ProductoId = productoId, Cantidad = cantidad, PrecioUnitario = precio } }
        };
    }
}
