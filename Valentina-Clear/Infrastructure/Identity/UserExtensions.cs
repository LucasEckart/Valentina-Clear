using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Valentina_Clear.Infrastructure.Data;

namespace Valentina_Clear.Infrastructure.Identity
{
    public static class UserExtensions
    {
        public static async Task<int?> GetLocalIdAsync(this ClaimsPrincipal user, IServiceProvider services)
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var appUser = await userManager.GetUserAsync(user);
            return appUser?.LocalId;
        }

        public static async Task<string?> GetLocalDireccionAsync(this ClaimsPrincipal user, IServiceProvider services)
        {
            var db = services.GetRequiredService<AppDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            var appUser = await userManager.GetUserAsync(user);
            if (appUser == null) return null;

            if (appUser.LocalId == null) return "Administrador";

            return await db.Locales
                .Where(l => l.Id == appUser.LocalId)
                .Select(l => l.Direccion)
                .FirstOrDefaultAsync();
        }
    }
}
