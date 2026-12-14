using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Application.Servicios.Usuarios;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Tests.Infra;
using Valentina_Clear.ViewModels.Usuarios;

namespace Valentina_Clear.Tests
{
    /// <summary>F-01 — Perfiles Admin y Usuario, y administración de usuarios.</summary>
    [Collection(AppCollection.Nombre)]
    public class PerfilesYUsuariosTests
    {
        private readonly AppFixture _app;

        public PerfilesYUsuariosTests(AppFixture app) => _app = app;

        [Fact]
        public async Task Solo_existen_los_roles_Admin_y_Usuario()
        {
            await using var scope = _app.Scope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            Assert.True(await roles.RoleExistsAsync(Roles.Admin));
            Assert.True(await roles.RoleExistsAsync(Roles.Usuario));
            Assert.False(await roles.RoleExistsAsync("Moderador"));
        }

        [Fact]
        public async Task La_cuenta_del_local_no_ve_Usuarios_en_el_menu_ni_puede_entrar_por_la_direccion()
        {
            await _app.CrearUsuarioAsync("local-menu", Roles.Usuario);
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync("local-menu", "clave123"));

            var ventas = await nav.HtmlAsync("/Ventas/Index");
            Assert.DoesNotContain("href=\"/Usuarios/Index\"", ventas);

            var res = await nav.GetAsync("/Usuarios/Index");
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Contains("/Account/Denied", res.Headers.Location!.ToString());
        }

        [Fact]
        public async Task La_duenia_ve_Usuarios_en_el_menu_y_entra_a_la_pantalla()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            var ventas = await nav.HtmlAsync("/Ventas/Index");
            Assert.Contains("href=\"/Usuarios/Index\"", ventas);

            var usuarios = await nav.GetAsync("/Usuarios/Index");
            Assert.Equal(HttpStatusCode.OK, usuarios.StatusCode);
        }

        [Fact]
        public async Task La_pantalla_de_Locales_no_aparece_en_el_menu()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            var html = await nav.HtmlAsync("/Ventas/Index");
            Assert.DoesNotContain("href=\"/Locales/Index\"", html);
        }

        [Fact]
        public async Task La_duenia_puede_abrir_una_venta_nueva()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            var res = await nav.GetAsync("/Ventas/NuevaVentaModal");
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        [Fact]
        public async Task Un_usuario_desactivado_no_puede_ingresar()
        {
            var id = await _app.CrearUsuarioAsync("local-baja", Roles.Usuario);

            await using (var scope = _app.Scope())
            {
                var svc = scope.ServiceProvider.GetRequiredService<IUsuariosService>();
                Assert.False(await svc.AlternarActivoAsync(id));
            }

            var nav = Navegador.Nuevo(_app);
            Assert.False(await nav.IngresarAsync("local-baja", "clave123"));
        }

        [Fact]
        public async Task Crear_usuario_desde_el_servicio_lo_deja_activo_con_su_perfil_y_en_el_local()
        {
            await using var scope = _app.Scope();
            var svc = scope.ServiceProvider.GetRequiredService<IUsuariosService>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await svc.CrearAsync(new UsuarioFormVM { UserName = "local-nuevo", Rol = Roles.Usuario, Password = "clave123" });

            var u = await users.FindByNameAsync("local-nuevo");
            Assert.NotNull(u);
            Assert.True(u!.Activo);
            Assert.NotNull(u.LocalId);
            Assert.True(await users.IsInRoleAsync(u, Roles.Usuario));
        }

        [Fact]
        public async Task Nunca_queda_el_sistema_sin_un_Admin_activo()
        {
            await using var scope = _app.Scope();
            var svc = scope.ServiceProvider.GetRequiredService<IUsuariosService>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Si existe otra dueña activa (de otro test), se desactiva para dejar una sola.
            foreach (var otra in (await users.GetUsersInRoleAsync(Roles.Admin)).Where(a => a.UserName != AppFixture.AdminUser && a.Activo))
                await svc.AlternarActivoAsync(otra.Id);

            var admin = await users.FindByNameAsync(AppFixture.AdminUser);

            var desactivar = await Assert.ThrowsAsync<ReglaNegocioException>(() => svc.AlternarActivoAsync(admin!.Id));
            Assert.Contains("al menos una cuenta de dueña activa", desactivar.Message);

            var quitarPerfil = await Assert.ThrowsAsync<ReglaNegocioException>(() => svc.EditarAsync(new UsuarioFormVM
            {
                Id = admin!.Id,
                UserName = AppFixture.AdminUser,
                Rol = Roles.Usuario
            }));
            Assert.Contains("al menos una cuenta de dueña activa", quitarPerfil.Message);

            // Con una segunda dueña activa, sí se puede.
            var segunda = await _app.CrearUsuarioAsync("duenia-2", Roles.Admin);
            Assert.False(await svc.AlternarActivoAsync(admin!.Id));
            Assert.True(await svc.AlternarActivoAsync(admin.Id));
            Assert.False(await svc.AlternarActivoAsync(segunda));
        }
    }
}
