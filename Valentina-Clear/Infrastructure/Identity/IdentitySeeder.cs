using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Infrastructure.Identity
{
    public static class IdentitySeeder
    {
        /// <summary>Nombre del local que se crea si la base no tiene ninguno.</summary>
        public const string NombreLocalPorDefecto = "Valentina Clear";

        public static async Task SeedAsync(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration? config = null)
        {
            await SembrarRolesAsync(userManager, roleManager);

            var localId = await SembrarLocalAsync(context, config);
            await AsignarLocalASinLocalAsync(context, localId);

            await SembrarAdminAsync(userManager, localId);
            await SembrarCatalogosAsync(context);
        }

        // =========================
        // 1) Roles: solo Admin y Usuario (F-01). El rol Moderador se elimina.
        // =========================
        private static async Task SembrarRolesAsync(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            foreach (var role in Roles.Todos)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            var moderador = await roleManager.FindByNameAsync("Moderador");
            if (moderador != null)
            {
                foreach (var u in await userManager.GetUsersInRoleAsync("Moderador"))
                {
                    await userManager.RemoveFromRoleAsync(u, "Moderador");
                    if (!(await userManager.GetRolesAsync(u)).Any())
                        await userManager.AddToRoleAsync(u, Roles.Usuario);
                }

                await roleManager.DeleteAsync(moderador);
            }
        }

        // =========================
        // 2) Local único (D-03). Si no hay ninguno, se crea.
        // =========================
        private static async Task<int> SembrarLocalAsync(AppDbContext context, IConfiguration? config)
        {
            if (!await context.Locales.AnyAsync(l => l.Activo))
            {
                var nombre = config?["Negocio:NombreLocal"];
                context.Locales.Add(new Local
                {
                    Nombre = string.IsNullOrWhiteSpace(nombre) ? NombreLocalPorDefecto : nombre.Trim(),
                    Activo = true
                });
                await context.SaveChangesAsync();
            }

            return await LocalActual.LocalPrincipalIdAsync(context);
        }

        /// <summary>
        /// Todos los usuarios, la dueña incluida, trabajan en el local único.
        /// Pasa por SaveChangesAsync (no por una actualización directa en la base) para que quede en el historial (F-03).
        /// </summary>
        private static async Task AsignarLocalASinLocalAsync(AppDbContext context, int localId)
        {
            var sinLocal = await context.Users.Where(u => u.LocalId == null).ToListAsync();
            if (sinLocal.Count == 0) return;

            foreach (var u in sinLocal) u.LocalId = localId;
            await context.SaveChangesAsync();
        }

        // =========================
        // 3) Usuario Admin inicial (solo si no existe ninguno)
        // =========================
        private static async Task SembrarAdminAsync(UserManager<ApplicationUser> userManager, int localId)
        {
            const string adminUserName = "admin";
            const string adminPassword = "Admin123!"; // pendiente antes del deploy: pasarla a variable de entorno

            var adminUser = await userManager.FindByNameAsync(adminUserName);

            if (adminUser == null)
            {
                if ((await userManager.GetUsersInRoleAsync(Roles.Admin)).Any())
                    return;

                adminUser = new ApplicationUser
                {
                    UserName = adminUserName,
                    Email = "admin@valentinaclear.local",
                    EmailConfirmed = true,
                    LocalId = localId,
                    Activo = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (!result.Succeeded)
                {
                    throw new Exception(
                        $"Error creando usuario admin: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }

            if (!(await userManager.GetRolesAsync(adminUser)).Any())
                await userManager.AddToRoleAsync(adminUser, Roles.Admin);
        }

        // =========================
        // 4) Catálogos: TipoVenta y MedioPago
        // =========================
        private static async Task SembrarCatalogosAsync(AppDbContext context)
        {
            foreach (var desc in new[] { "En local", "Envío" })
            {
                if (!await context.TiposVenta.AnyAsync(t => t.Descripcion == desc))
                    context.TiposVenta.Add(new TipoVenta { Descripcion = desc });
            }

            foreach (var desc in new[] { "Efectivo", "Transferencia", "Débito", "Crédito", "QR" })
            {
                if (!await context.MediosPago.AnyAsync(m => m.Descripcion == desc))
                    context.MediosPago.Add(new MedioPago { Descripcion = desc });
            }

            await context.SaveChangesAsync();
        }
    }
}
