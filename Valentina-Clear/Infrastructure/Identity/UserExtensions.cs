using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Valentina_Clear.Infrastructure.Data;

namespace Valentina_Clear.Infrastructure.Identity
{
    public static class UserExtensions
    {
        /// <summary>Texto del local para el pie del menú: la dirección, o el nombre si no tiene.</summary>
        public static async Task<string?> GetLocalDireccionAsync(this ClaimsPrincipal user, IServiceProvider services)
        {
            if (user.Identity?.IsAuthenticated != true) return null;

            var localActual = services.GetRequiredService<ILocalActual>();
            var db = services.GetRequiredService<AppDbContext>();

            var localId = await localActual.GetLocalIdAsync(user);

            return await db.Locales.AsNoTracking()
                .Where(l => l.Id == localId)
                .Select(l => l.Direccion ?? l.Nombre)
                .FirstOrDefaultAsync();
        }
    }
}
