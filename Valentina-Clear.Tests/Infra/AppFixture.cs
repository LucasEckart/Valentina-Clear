using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;

namespace Valentina_Clear.Tests.Infra
{
    /// <summary>
    /// Levanta la app completa (Program.cs real: migraciones + seeder) contra una base
    /// PostgreSQL temporal, creada para esta corrida y borrada al terminar.
    ///
    /// Necesita el Postgres del docker-compose levantado. Conexión:
    /// - variable VC_TEST_PG (cadena de conexión SIN Database), o
    /// - por defecto Host=127.0.0.1;Port=5433 (el puerto que publica el compose);Username=postgres
    ///   y la contraseña POSTGRES_PASSWORD del archivo .env de la raíz del repo.
    /// </summary>
    public class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string AdminUser = "admin";
        public const string AdminPassword = "Admin123!";

        private readonly string _servidor;
        private readonly string _baseDeTest = "vc_tests_" + Guid.NewGuid().ToString("N")[..12];

        public AppFixture()
        {
            _servidor = Environment.GetEnvironmentVariable("VC_TEST_PG") ?? CadenaPorDefecto();
        }

        public string ConnectionString =>
            new NpgsqlConnectionStringBuilder(_servidor) { Database = _baseDeTest }.ConnectionString;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = ConnectionString
                });
            });
        }

        public async Task InitializeAsync()
        {
            // Fuerza el arranque: corre migraciones y seeder sobre la base temporal.
            _ = Server;
            await Task.CompletedTask;
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await base.DisposeAsync();

            NpgsqlConnection.ClearAllPools();
            await using var conn = new NpgsqlConnection(
                new NpgsqlConnectionStringBuilder(_servidor) { Database = "postgres" }.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_baseDeTest}\" WITH (FORCE)", conn);
            await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>Scope de DI para usar servicios y la base directamente desde un test.</summary>
        public AsyncServiceScope Scope() => Services.CreateAsyncScope();

        /// <summary>Crea un usuario con el perfil dado y devuelve su Id.</summary>
        public async Task<string> CrearUsuarioAsync(string userName, string rol, string password = "clave123")
        {
            await using var scope = Scope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var user = new ApplicationUser
            {
                UserName = userName,
                EmailConfirmed = true,
                Activo = true,
                LocalId = await LocalActual.LocalPrincipalIdAsync(db)
            };

            var r = await users.CreateAsync(user, password);
            if (!r.Succeeded) throw new Exception(string.Join(", ", r.Errors.Select(e => e.Description)));
            await users.AddToRoleAsync(user, rol);
            return user.Id;
        }

        private static string CadenaPorDefecto()
        {
            var password = LeerPasswordDeEnv() ?? throw new InvalidOperationException(
                "No hay conexión para los tests: definí VC_TEST_PG o POSTGRES_PASSWORD en el .env de la raíz.");

            return new NpgsqlConnectionStringBuilder
            {
                Host = "127.0.0.1",
                Port = 5433,
                Timeout = 10,
                Username = "postgres",
                Password = password
            }.ConnectionString;
        }

        private static string? LeerPasswordDeEnv()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var env = Path.Combine(dir.FullName, ".env");
                if (!File.Exists(env)) continue;

                return File.ReadAllLines(env)
                    .Select(l => l.Trim())
                    .Where(l => l.StartsWith("POSTGRES_PASSWORD="))
                    .Select(l => l["POSTGRES_PASSWORD=".Length..].Trim())
                    .FirstOrDefault();
            }

            return null;
        }
    }

    /// <summary>Todos los tests comparten una sola app y una sola base (corren en serie).</summary>
    [CollectionDefinition(Nombre)]
    public class AppCollection : ICollectionFixture<AppFixture>
    {
        public const string Nombre = "app";
    }
}
