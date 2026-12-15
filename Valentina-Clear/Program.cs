using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Application.Servicios.Clientes;
using Valentina_Clear.Application.Servicios.Ganancia;
using Valentina_Clear.Application.Servicios.Historial;
using Valentina_Clear.Application.Servicios.Locales;
using Valentina_Clear.Application.Servicios.Productos;
using Valentina_Clear.Application.Servicios.Stock;
using Valentina_Clear.Application.Servicios.Usuarios;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Historial;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Infrastructure.Web;

var builder = WebApplication.CreateBuilder(args);

// MVC + manejo único de errores (ReglaNegocioException → mensaje para la usuaria)
// Los formularios se leen con punto decimal (ver FormularioConPuntoDecimal), aunque la app muestre todo en es-AR.
builder.Services.AddControllersWithViews(opt =>
{
    opt.Filters.Add<ManejoErroresFilter>();
    opt.ValueProviderFactories.Insert(0, new FormularioConPuntoDecimal());
});

// Claves que firman las cookies de login: en Docker se guardan en un volumen
// para que las sesiones sobrevivan a reinicios y recreaciones del contenedor.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    builder.Services.AddDataProtection()
        .SetApplicationName("Valentina-Clear")
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

// Historial (F-03): AppDbContext registra cada cambio con la cuenta que lo hizo.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();

// DbContext (PostgreSQL)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Salud: /salud responde 200 si la app llega a la base (healthcheck de docker-compose)
builder.Services.AddHealthChecks().AddCheck<BaseDeDatosHealthCheck>("base");

// Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(opt =>
    {
        opt.Password.RequireNonAlphanumeric = false;
        opt.Password.RequireUppercase = false;
        opt.Password.RequireLowercase = false;
        opt.Password.RequireDigit = true;
        opt.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(opt =>
{
    opt.LoginPath = "/Account/Login";
    opt.AccessDeniedPath = "/Account/Denied";
    opt.ExpireTimeSpan = TimeSpan.FromHours(12);
    opt.SlidingExpiration = true;
});

// Si se desactiva un usuario o se le cambia el perfil, su sesión abierta se cierra
// en el próximo pedido después de este intervalo (F-01).
builder.Services.Configure<SecurityStampValidatorOptions>(opt =>
    opt.ValidationInterval = TimeSpan.FromMinutes(1));

// Servicios de aplicación: toda escritura pasa por un servicio
builder.Services.AddScoped<ILocalActual, LocalActual>();
builder.Services.AddScoped<ILocalesService, LocalesService>();
builder.Services.AddScoped<IUsuariosService, UsuariosService>();
builder.Services.AddScoped<IClientesService, ClientesService>();
builder.Services.AddScoped<IVentasService, VentasService>();
builder.Services.AddScoped<IProductosService, ProductosService>();
builder.Services.AddScoped<ICategoriasService, CategoriasService>();
builder.Services.AddScoped<IMarcasService, MarcasService>();
builder.Services.AddScoped<IHistorialService, HistorialService>();
builder.Services.AddScoped<IGananciaService, GananciaService>();
builder.Services.AddScoped<IStockService, StockService>();


var app = builder.Build();


// Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Cultura fija es-AR para fechas y números en pantalla, sin importar el idioma del navegador
// ni del servidor (en Linux, sin esto los montos salen como "3000.00").
var culturaAr = new CultureInfo("es-AR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culturaAr),
    SupportedCultures = new[] { culturaAr },
    SupportedUICultures = new[] { culturaAr },
    RequestCultureProviders = new List<IRequestCultureProvider>()
});

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
   .WithStaticAssets();

app.MapHealthChecks("/salud").AllowAnonymous();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync(); // crea/actualiza la base al arrancar
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    await IdentitySeeder.SeedAsync(context, userManager, roleManager, app.Configuration);
}


app.Run();

// Visible para el proyecto de tests (WebApplicationFactory<Program>)
public partial class Program { }
