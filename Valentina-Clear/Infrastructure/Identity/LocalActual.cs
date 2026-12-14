using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Application.Servicios;
using Valentina_Clear.Infrastructure.Data;

namespace Valentina_Clear.Infrastructure.Identity
{
    /// <summary>
    /// Resuelve en qué local trabaja la persona logueada.
    /// Hoy hay un solo local (D-03): todos los usuarios, la dueña incluida, trabajan en él.
    /// Si en el futuro hay sucursales, cada usuario tendrá su LocalId y esto lo respeta.
    /// </summary>
    public interface ILocalActual
    {
        Task<int> GetLocalIdAsync(ClaimsPrincipal user);
    }

    public class LocalActual : ILocalActual
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public LocalActual(AppDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task<int> GetLocalIdAsync(ClaimsPrincipal user)
        {
            var appUser = await _users.GetUserAsync(user);
            if (appUser?.LocalId is int propio) return propio;

            return await LocalPrincipalIdAsync(_db);
        }

        /// <summary>El local principal: el primero activo (hoy, el único).</summary>
        public static async Task<int> LocalPrincipalIdAsync(AppDbContext db)
        {
            var id = await db.Locales.AsNoTracking()
                .Where(l => l.Activo)
                .OrderBy(l => l.Id)
                .Select(l => (int?)l.Id)
                .FirstOrDefaultAsync();

            return id ?? throw new ReglaNegocioException("No hay un local configurado.");
        }
    }
}
