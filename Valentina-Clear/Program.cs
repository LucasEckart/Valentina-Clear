using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Application.Services.Clientes;
using Valentina_Clear.Application.Services.Ventas;
using Valentina_Clear.Application.Servicios.Locales;
using Valentina_Clear.Application.Servicios.Ventas;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// DbContext (PostgreSQL)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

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

// Servicios de aplicación
builder.Services.AddScoped<ILocalesService, LocalesService>();
builder.Services.AddScoped<IClientesService, ClientesService>();
builder.Services.AddScoped<IVentasService, VentasService>();


var app = builder.Build();


// Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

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

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services.GetRequiredService<AppDbContext>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    await IdentitySeeder.SeedAsync(context, userManager, roleManager);
}


app.Run();
