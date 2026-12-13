using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Infrastructure.Identity
{
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {

            // =========================
            // 1) Roles
            // =========================
            string[] roles = { "Admin", "Moderador", "Usuario" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // =========================
            // 2) Usuario Admin inicial
            // =========================
            const string adminUserName = "admin";
            const string adminPassword = "Admin123!"; // luego se cambia

            var adminUser = await userManager.FindByNameAsync(adminUserName);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminUserName,
                    Email = "admin@valentinaclear.local",
                    EmailConfirmed = true,
                    LocalId = null,          // Admin NO pertenece a un local
                    Activo = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);

                if (!result.Succeeded)
                {
                    throw new Exception(
                        $"Error creando usuario admin: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }

            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
                await userManager.AddToRoleAsync(adminUser, "Admin");

            // =========================
            // 3) Catálogos: TipoVenta
            // =========================
            var tiposVenta = new[]
            {
                "En local",
                "Envío"
            };

            foreach (var desc in tiposVenta)
            {
                var exists = await context.TiposVenta.AnyAsync(t => t.Descripcion == desc);
                if (!exists)
                    context.TiposVenta.Add(new TipoVenta { Descripcion = desc });
            }

            // =========================
            // 4) Catálogos: MedioPago
            // =========================
            var mediosPago = new[]
            {
                "Efectivo",
                "Transferencia",
                "Débito",
                "Crédito",
                "QR"
            };

            foreach (var desc in mediosPago)
            {
                var exists = await context.MediosPago.AnyAsync(m => m.Descripcion == desc);
                if (!exists)
                    context.MediosPago.Add(new MedioPago { Descripcion = desc });
            }

            await context.SaveChangesAsync();
        }
    }
}
