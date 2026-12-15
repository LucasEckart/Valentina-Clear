using System.Net;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Valentina_Clear.Application.Servicios.Historial;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Application.Servicios.Usuarios;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Historial;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;
using Valentina_Clear.Tests.Infra;
using Valentina_Clear.ViewModels.Usuarios;

namespace Valentina_Clear.Tests
{
    /// <summary>F-03 — Historial de todo lo que se hace.</summary>
    [Collection(AppCollection.Nombre)]
    public class HistorialTests
    {
        private readonly AppFixture _app;

        public HistorialTests(AppFixture app) => _app = app;

        private static string Sufijo() => Guid.NewGuid().ToString("N")[..6];

        // =========================================================
        // El entregable: la cuenta del local cambia un producto, anula una venta y edita un cliente
        // =========================================================

        [Fact]
        public async Task Cambiar_un_precio_queda_con_la_cuenta_el_valor_anterior_y_el_nuevo()
        {
            var s = Sufijo();
            var nombre = "Lavandina " + s;
            var id = await CrearProductoAsync(nombre, 1200m);

            var cuenta = "local-precio-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);
            var token = await nav.TokenDeAsync("/Productos/Index");
            var res = await nav.Http.PostAsync("/Productos/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["nombre"] = nombre,
                ["categoria"] = "Limpieza " + nombre,
                ["precioVenta"] = "1350",
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);

            var r = await UltimoAsync(TipoRegistro.Producto, id.ToString());
            Assert.Equal(AccionHistorial.Cambio, r.Accion);
            Assert.Equal(cuenta, r.UsuarioNombre);
            Assert.NotNull(r.UsuarioId);
            var cambio = Assert.Single(r.Cambios);
            Assert.Equal("Precio", cambio.Campo);
            Assert.Equal("$1.200,00", cambio.Antes);
            Assert.Equal("$1.350,00", cambio.Despues);
            Assert.Equal($"Cambió el precio de {nombre} de $1.200,00 a $1.350,00", FrasesHistorial.Frase(r));
        }

        [Fact]
        public async Task Anular_y_volver_a_confirmar_una_venta_queda_con_la_cuenta()
        {
            var s = Sufijo();
            var productoId = await CrearProductoAsync("Detergente " + s, 900m);
            var cuenta = "local-venta-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);

            var ventaId = await VenderAsync(nav, productoId, 2, 900m);

            var alta = await UltimoAsync(TipoRegistro.Venta, ventaId.ToString());
            Assert.Equal(AccionHistorial.Alta, alta.Accion);
            Assert.Equal(cuenta, alta.UsuarioNombre);
            Assert.Equal("$1.800,00", alta.Cambios.Single(c => c.Campo == "Total").Despues);
            Assert.Equal($"2 × Detergente {s} a $900,00", alta.Cambios.Single(c => c.Campo == "Productos").Despues);
            Assert.StartsWith($"Confirmó la venta {alta.EntidadNombre} por $1.800,00", FrasesHistorial.Frase(alta));

            await AlternarVentaAsync(nav, ventaId);
            var anulada = await UltimoAsync(TipoRegistro.Venta, ventaId.ToString());
            Assert.Equal(AccionHistorial.Anulacion, anulada.Accion);
            Assert.Equal(cuenta, anulada.UsuarioNombre);
            Assert.Equal($"Anuló la venta {alta.EntidadNombre}", FrasesHistorial.Frase(anulada));

            await AlternarVentaAsync(nav, ventaId);
            var otraVez = await UltimoAsync(TipoRegistro.Venta, ventaId.ToString());
            Assert.Equal(AccionHistorial.Reconfirmacion, otraVez.Accion);
        }

        [Fact]
        public async Task Editar_un_cliente_queda_con_cada_campo_antes_y_despues()
        {
            var s = Sufijo();
            var cuenta = "local-cliente-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);
            var token = await nav.TokenDeAsync("/Clientes/Index");
            var apellido = "Prueba" + s;

            await nav.Http.PostAsync("/Clientes/Create", Form(token, ("Nombre", "Ana"), ("Apellido", apellido), ("Celular", "1155551234")));

            int clienteId;
            await using (var scope = _app.Scope())
                clienteId = await Db(scope).Clientes.Where(c => c.Apellido == apellido).Select(c => c.Id).SingleAsync();

            var alta = await UltimoAsync(TipoRegistro.Cliente, clienteId.ToString());
            Assert.Equal(AccionHistorial.Alta, alta.Accion);
            Assert.Equal(cuenta, alta.UsuarioNombre);

            await nav.Http.PostAsync("/Clientes/Edit", Form(token,
                ("Id", clienteId.ToString()), ("Nombre", "Ana María"), ("Apellido", apellido), ("Celular", "1155559876")));

            var r = await UltimoAsync(TipoRegistro.Cliente, clienteId.ToString());
            Assert.Equal(AccionHistorial.Cambio, r.Accion);
            Assert.Equal(cuenta, r.UsuarioNombre);
            Assert.Equal($"{apellido}, Ana María", r.EntidadNombre);
            Assert.Contains(r.Cambios, c => c.Campo == "Nombre" && c.Antes == "Ana" && c.Despues == "Ana María");
            Assert.Contains(r.Cambios, c => c.Campo == "Celular" && c.Antes == "1155551234" && c.Despues == "1155559876");
            Assert.Contains("Nombre: Ana → Ana María", FrasesHistorial.Detalle(r));
        }

        [Fact]
        public async Task La_duenia_ve_las_acciones_en_la_pantalla_de_historial()
        {
            var s = Sufijo();
            var nombre = "Suavizante " + s;
            var id = await CrearProductoAsync(nombre, 1000m);

            var cuenta = "local-pantalla-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);
            var token = await nav.TokenDeAsync("/Productos/Index");
            await nav.Http.PostAsync("/Productos/ToggleActivo", Form(token, ("id", id.ToString())));

            var duenia = Navegador.Nuevo(_app);
            Assert.True(await duenia.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));
            var html = WebUtility.HtmlDecode(await duenia.HtmlAsync("/Historial/Index?Grupo=Productos"));

            Assert.Contains($"Desactivó el producto {nombre}", html);
            Assert.Contains(cuenta, html);
        }

        // =========================================================
        // Qué se registra
        // =========================================================

        [Fact]
        public async Task Crear_un_producto_con_categoria_y_marca_nuevas_registra_las_tres_altas()
        {
            var s = Sufijo();
            int id;
            await using (var scope = _app.Scope())
                id = await scope.ServiceProvider.GetRequiredService<IProductosService>().CrearAsync(
                    new ProductoDatos("Suavizante Vivere 900 ml " + s, "Lavado " + s, "Vivere " + s, 900, "ml", null, 2500m, null));

            await using var check = _app.Scope();
            var db = Db(check);
            var producto = await db.Historial.SingleAsync(r => r.Tipo == TipoRegistro.Producto && r.EntidadId == id.ToString());
            Assert.Equal(AccionHistorial.Alta, producto.Accion);
            Assert.Equal("Sistema", producto.UsuarioNombre); // sin sesión (llamada directa al servicio)
            Assert.Contains(producto.Cambios, c => c.Campo == "Categoría" && c.Despues == "Lavado " + s);
            Assert.Contains(producto.Cambios, c => c.Campo == "Marca" && c.Despues == "Vivere " + s);
            Assert.Contains(producto.Cambios, c => c.Campo == "Tamaño" && c.Despues == "900 ml");
            Assert.Contains(producto.Cambios, c => c.Campo == "Precio" && c.Despues == "$2.500,00");

            Assert.True(await db.Historial.AnyAsync(r => r.Tipo == TipoRegistro.Categoria && r.Accion == AccionHistorial.Alta && r.EntidadNombre == "Lavado " + s));
            Assert.True(await db.Historial.AnyAsync(r => r.Tipo == TipoRegistro.Marca && r.Accion == AccionHistorial.Alta && r.EntidadNombre == "Vivere " + s));
        }

        [Fact]
        public async Task Las_cuentas_quedan_registradas_sin_mostrar_la_contrasenia()
        {
            var s = Sufijo();
            var nombre = "juana-" + s;

            await using (var scope = _app.Scope())
                await Usuarios(scope).CrearAsync(new UsuarioFormVM { UserName = nombre, Rol = Roles.Usuario, Password = "clave123" });

            string id;
            await using (var scope = _app.Scope())
                id = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByNameAsync(nombre))!.Id;

            // Crear la cuenta y darle el perfil es una sola acción: un solo registro.
            var alta = Assert.Single(await RegistrosAsync(TipoRegistro.Usuario, id));
            Assert.Equal(AccionHistorial.Alta, alta.Accion);
            Assert.Contains(alta.Cambios, c => c.Campo == "Perfil" && c.Despues == "Local");
            Assert.DoesNotContain(alta.Cambios, c => c.Campo == "Contraseña");

            // Cambio de perfil y de contraseña, juntos.
            await using (var scope = _app.Scope())
                await Usuarios(scope).EditarAsync(new UsuarioFormVM { Id = id, UserName = nombre, Rol = Roles.Admin, Password = "otra456" });

            var cambio = await UltimoAsync(TipoRegistro.Usuario, id);
            Assert.Equal(AccionHistorial.Cambio, cambio.Accion);
            Assert.Contains(cambio.Cambios, c => c.Campo == "Perfil" && c.Antes == "Local" && c.Despues == "Dueña");
            var clave = Assert.Single(cambio.Cambios, c => c.Campo == "Contraseña");
            Assert.Null(clave.Antes);
            Assert.Equal("cambiada", clave.Despues);

            // Solo la contraseña.
            await using (var scope = _app.Scope())
                await Usuarios(scope).EditarAsync(new UsuarioFormVM { Id = id, UserName = nombre, Rol = Roles.Admin, Password = "otra789" });
            Assert.Equal($"Cambió la contraseña de la cuenta {nombre}", FrasesHistorial.Frase(await UltimoAsync(TipoRegistro.Usuario, id)));

            // Desactivar.
            await using (var scope = _app.Scope())
                await Usuarios(scope).AlternarActivoAsync(id);
            Assert.Equal(AccionHistorial.Desactivacion, (await UltimoAsync(TipoRegistro.Usuario, id)).Accion);

            // Ningún registro guarda la contraseña ni su hash.
            await using var check = _app.Scope();
            var hash = (await check.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(id))!.PasswordHash!;
            var todo = string.Join("|", (await RegistrosAsync(TipoRegistro.Usuario, id)).SelectMany(r => r.Cambios).Select(c => c.Antes + c.Despues));
            Assert.DoesNotContain("otra", todo);
            Assert.DoesNotContain(hash, todo);
        }

        [Fact]
        public async Task Ingresar_al_sistema_no_deja_registro()
        {
            var s = Sufijo();
            var cuenta = "local-ingreso-" + s;
            var id = await _app.CrearUsuarioAsync(cuenta, Roles.Usuario);
            var antes = (await RegistrosAsync(TipoRegistro.Usuario, id)).Count;

            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(cuenta, "clave123"));

            await using var scope = _app.Scope();
            Assert.Equal(antes, (await RegistrosAsync(TipoRegistro.Usuario, id)).Count);
            Assert.False(await Db(scope).Historial.AnyAsync(r => r.UsuarioId == id));
        }

        [Fact]
        public async Task Guardar_sin_cambios_reales_no_deja_registro()
        {
            var s = Sufijo();
            var nombre = "Esponja " + s;
            var id = await CrearProductoAsync(nombre, 500m);
            var antes = (await RegistrosAsync(TipoRegistro.Producto, id.ToString())).Count;

            await using (var scope = _app.Scope())
                await scope.ServiceProvider.GetRequiredService<IProductosService>()
                    .EditarAsync(id, new ProductoDatos(nombre, "Limpieza " + nombre, null, null, null, null, 500m, null));

            Assert.Equal(antes, (await RegistrosAsync(TipoRegistro.Producto, id.ToString())).Count);
        }

        // =========================================================
        // Límites duros
        // =========================================================

        [Fact]
        public async Task Un_cambio_que_no_se_guarda_no_deja_registro()
        {
            var s = Sufijo();
            var nombre = "Repetida " + s;

            // Falla en la base (nombre de categoría único): ni la categoría ni su registro.
            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                db.Categorias.Add(new Categoria { Nombre = nombre, Activa = true });
                await db.SaveChangesAsync();
            }

            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                db.Categorias.Add(new Categoria { Nombre = nombre, Activa = true });
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            }

            // Transacción que se deshace: el cambio y su registro se descartan juntos.
            var id = await CrearProductoAsync("Rollback " + s, 100m);
            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                await using var tx = await db.Database.BeginTransactionAsync();
                (await db.Productos.SingleAsync(p => p.Id == id)).PrecioVenta = 999m;
                await db.SaveChangesAsync();
                await tx.RollbackAsync();
            }

            await using var check = _app.Scope();
            var dbc = Db(check);
            Assert.Equal(1, await dbc.Historial.CountAsync(r => r.Tipo == TipoRegistro.Categoria && r.EntidadNombre == nombre));
            Assert.Equal(100m, (await dbc.Productos.SingleAsync(p => p.Id == id)).PrecioVenta);
            Assert.Single(await RegistrosAsync(TipoRegistro.Producto, id.ToString())); // solo el alta
        }

        [Fact]
        public async Task El_historial_no_se_puede_modificar_ni_borrar()
        {
            await CrearProductoAsync("Intocable " + Sufijo(), 100m);

            // Desde la app.
            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                var r = await db.Historial.OrderByDescending(x => x.Id).FirstAsync();
                r.EntidadNombre = "otra cosa";
                await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            }

            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                db.Historial.Remove(await db.Historial.OrderByDescending(x => x.Id).FirstAsync());
                await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            }

            // Desde la base, con SQL directo: el trigger lo rechaza.
            await using var conn = new NpgsqlConnection(_app.ConnectionString);
            await conn.OpenAsync();
            var total = await ContarAsync(conn);

            foreach (var sql in new[]
            {
                """UPDATE "Historial" SET "EntidadNombre" = 'otra cosa'""",
                """DELETE FROM "Historial" """,
                """TRUNCATE "Historial" """
            })
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
                Assert.Contains("no se puede modificar ni borrar", ex.MessageText);
            }

            Assert.Equal(total, await ContarAsync(conn));
        }

        [Fact]
        public async Task La_cuenta_del_local_no_ve_el_historial_ni_puede_entrar_por_la_direccion()
        {
            var nav = await IngresarComoLocalAsync("local-sin-historial-" + Sufijo());

            Assert.DoesNotContain("href=\"/Historial/Index\"", await nav.HtmlAsync("/Ventas/Index"));

            var res = await nav.GetAsync("/Historial/Index");
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Contains("/Account/Denied", res.Headers.Location!.ToString());
        }

        [Fact]
        public async Task La_duenia_ve_el_historial_en_el_menu()
        {
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(AppFixture.AdminUser, AppFixture.AdminPassword));

            Assert.Contains("href=\"/Historial/Index\"", await nav.HtmlAsync("/Ventas/Index"));
            Assert.Equal(HttpStatusCode.OK, (await nav.GetAsync("/Historial/Index")).StatusCode);
        }

        [Fact]
        public async Task Todo_tipo_de_dato_tiene_decidido_si_va_al_historial()
        {
            await using var scope = _app.Scope();
            var sinDecision = Db(scope).Model.GetEntityTypes()
                .Select(t => t.ClrType)
                .Where(t => !ReglasHistorial.Reglas.ContainsKey(t)
                            && !ReglasHistorial.Especiales.ContainsKey(t)
                            && !ReglasHistorial.Excluidos.ContainsKey(t))
                .Select(t => t.Name)
                .ToList();

            Assert.True(sinDecision.Count == 0,
                "Sin decisión de historial (agregar a ReglasHistorial): " + string.Join(", ", sinDecision));
        }

        [Fact]
        public async Task Se_filtra_por_tipo_de_accion()
        {
            var s = Sufijo();
            var productoId = await CrearProductoAsync("Filtro " + s, 700m);
            var cuenta = "local-filtro-" + s;
            var nav = await IngresarComoLocalAsync(cuenta);
            var ventaId = await VenderAsync(nav, productoId, 1, 700m);
            await AlternarVentaAsync(nav, ventaId);

            string usuarioId;
            await using (var scope = _app.Scope())
                usuarioId = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByNameAsync(cuenta))!.Id;

            await using var check = _app.Scope();
            var historial = check.ServiceProvider.GetRequiredService<IHistorialService>();
            var vm = await historial.BuildIndexAsync(
                new ViewModels.Historial.HistorialFiltrosVM { Cuenta = usuarioId, Accion = ViewModels.Historial.AccionFiltro.Anulaciones }, 1, 30);

            var fila = Assert.Single(vm.Items);
            Assert.StartsWith("Anuló la venta", fila.Frase);
            Assert.Equal(cuenta, fila.Cuenta);
        }

        [Fact]
        public async Task La_carga_inicial_al_arrancar_tambien_queda_registrada()
        {
            var s = Sufijo();
            var cuenta = "sin-local-" + s;

            // Una cuenta sin local (como las de antes de la fase 0): el seeder se la asigna al arrancar.
            await using (var scope = _app.Scope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                Assert.True((await users.CreateAsync(new ApplicationUser { UserName = cuenta, Activo = true }, "clave123")).Succeeded);
            }

            string id;
            await using (var scope = _app.Scope())
            {
                var sp = scope.ServiceProvider;
                await IdentitySeeder.SeedAsync(Db(scope), sp.GetRequiredService<UserManager<ApplicationUser>>(),
                    sp.GetRequiredService<RoleManager<IdentityRole>>());
                id = (await sp.GetRequiredService<UserManager<ApplicationUser>>().FindByNameAsync(cuenta))!.Id;
            }

            var r = await UltimoAsync(TipoRegistro.Usuario, id);
            Assert.Equal("Sistema", r.UsuarioNombre);
            var local = Assert.Single(r.Cambios);
            Assert.Equal("Local", local.Campo);
            Assert.Null(local.Antes);
            Assert.NotNull(local.Despues);
        }

        [Fact]
        public void Nada_escribe_salteando_el_historial()
        {
            // ExecuteUpdate, ExecuteDelete y el SQL directo no pasan por SaveChangesAsync: no quedarían registrados.
            // Excepciones permitidas, cada una con su motivo:
            var permitidas = new Dictionary<string, int>
            {
                ["UsuariosService.cs"] = 1, // pg_advisory_xact_lock: bloqueo, no escribe datos
                ["VentasService.cs"] = 2,   // contador de números de venta (LocalVentaCounters, excluido del historial)
                                            // y pg_advisory_xact_lock por venta al anular: bloqueo, no escribe datos
                ["StockService.cs"] = 1     // pg_advisory_xact_lock por producto: bloqueo, no escribe datos
            };

            var raiz = new DirectoryInfo(AppContext.BaseDirectory);
            while (raiz != null && !Directory.Exists(Path.Combine(raiz.FullName, "Valentina-Clear", "Application", "Servicios")))
                raiz = raiz.Parent;
            Assert.NotNull(raiz);

            // Todo el código que puede escribir: servicios, controllers e infraestructura (seeder incluido).
            var carpetas = new[] { "Application", "Controllers", "Infrastructure" }
                .Select(c => Path.Combine(raiz!.FullName, "Valentina-Clear", c));

            var patrones = new[] { "ExecuteUpdate", "ExecuteDelete", "ExecuteSql", "SqlQuery" };
            var problemas = carpetas.SelectMany(c => Directory.GetFiles(c, "*.cs", SearchOption.AllDirectories))
                .Select(f => (Archivo: Path.GetFileName(f), Usos: File.ReadAllLines(f).Count(l => patrones.Any(l.Contains))))
                .Where(x => x.Usos > permitidas.GetValueOrDefault(x.Archivo))
                .Select(x => $"{x.Archivo}: {x.Usos}")
                .ToList();

            Assert.True(problemas.Count == 0, "Escrituras que no pasan por el historial: " + string.Join(", ", problemas));
        }

        // ---------- helpers ----------

        private static AppDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AppDbContext>();
        private static IUsuariosService Usuarios(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUsuariosService>();

        private async Task<int> CrearProductoAsync(string nombre, decimal precio)
        {
            await using var scope = _app.Scope();
            return await scope.ServiceProvider.GetRequiredService<IProductosService>().CrearAsync(
                new ProductoDatos(nombre, "Limpieza " + nombre, null, null, null, null, precio, null));
        }

        private async Task<Navegador> IngresarComoLocalAsync(string cuenta)
        {
            await _app.CrearUsuarioAsync(cuenta, Roles.Usuario);
            var nav = Navegador.Nuevo(_app);
            Assert.True(await nav.IngresarAsync(cuenta, "clave123"));
            return nav;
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

        private static async Task<long> ContarAsync(NpgsqlConnection conn)
        {
            await using var cmd = new NpgsqlCommand("""SELECT COUNT(*) FROM "Historial" """, conn);
            return (long)(await cmd.ExecuteScalarAsync())!;
        }

        private static FormUrlEncodedContent Form(string token, params (string Clave, string Valor)[] campos)
            => new(campos.Select(c => new KeyValuePair<string, string>(c.Clave, c.Valor))
                .Append(new("__RequestVerificationToken", token)));

        private async Task<int> VenderAsync(Navegador nav, int productoId, decimal cantidad, decimal precio)
        {
            var token = await nav.TokenDeAsync("/Ventas/Index");
            string json;
            await using (var scope = _app.Scope())
            {
                var db = Db(scope);
                var tipo = await db.TiposVenta.Select(t => t.Id).FirstAsync();
                var medio = await db.MediosPago.Select(m => m.Id).FirstAsync();
                json = $$"""{"tipoVentaId":{{tipo}},"medioPagoId":{{medio}},"items":[{"productoId":{{productoId}},"cantidad":{{cantidad}},"precioUnitario":{{precio}}}]}""";
            }

            var req = new HttpRequestMessage(HttpMethod.Post, "/Ventas/Confirmar")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            Assert.Equal(HttpStatusCode.OK, (await nav.Http.SendAsync(req)).StatusCode);

            await using var check = _app.Scope();
            return await Db(check).Ventas.Where(v => v.Items.Any(i => i.ProductoId == productoId)).Select(v => v.Id).SingleAsync();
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
