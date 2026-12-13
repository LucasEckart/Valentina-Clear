using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.ViewModels.Locales;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Servicios.Locales
{
    public class LocalesService : ILocalesService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public LocalesService(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<LocalesIndexVM> BuildIndexAsync(string? q, int page, int pageSize)
        {
            var vm = new LocalesIndexVM
            {
                Filtros = new LocalesFiltrosVM { Q = q },
                Table = await BuildTableAsync(q, page, pageSize),
                TotalLocales = await _db.Locales.AsNoTracking().CountAsync()
            };

            return vm;
        }

        public async Task<LocalesTableVM> BuildTableAsync(string? q, int page, int pageSize)
        {
            var query = _db.Locales.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var p = Busqueda.Contiene(q);
                query = query.Where(l =>
                    EF.Functions.ILike(EF.Functions.Unaccent(l.Nombre), p) ||
                    (l.Direccion != null && EF.Functions.ILike(EF.Functions.Unaccent(l.Direccion), p)));
            }

            var total = await query.CountAsync();

            var pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total
            };
            pager.Clamp();

            var items = await query
                .OrderBy(l => l.Nombre)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(l => new LocalRowVM
                {
                    Id = l.Id,
                    Nombre = l.Nombre,
                    Direccion = l.Direccion,
                    Activo = l.Activo
                })
                .ToListAsync();

            return new LocalesTableVM
            {
                Filtros = new LocalesFiltrosVM { Q = q },
                Pager = pager,
                Items = items,
                TotalLocales = await _db.Locales.AsNoTracking().CountAsync()
            };
        }

        public async Task CreateAsync(LocalFormVM form)
        {
            var nombre = form.Nombre.Trim();
            var direccion = string.IsNullOrWhiteSpace(form.Direccion) ? null : form.Direccion.Trim();

            if (string.IsNullOrWhiteSpace(form.UserName))
                throw new InvalidOperationException("Usuario requerido");

            if (string.IsNullOrWhiteSpace(form.Password))
                throw new InvalidOperationException("Contraseña requerida");

            // 1) Crear Local
            var local = new Local
            {
                Nombre = nombre,
                Direccion = direccion,
                Activo = true
            };

            _db.Locales.Add(local);
            await _db.SaveChangesAsync();

            // 2) Crear IdentityUser ligado al Local
            var user = new ApplicationUser
            {
                UserName = form.UserName.Trim(),
                Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim(),
                EmailConfirmed = true,   // si querés evitar confirmaciones
                LocalId = local.Id,
                Activo = true
            };

            var result = await _userManager.CreateAsync(user, form.Password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" | ", result.Errors.Select(e => e.Description)));

            // Rol por defecto (si querés)
            await _userManager.AddToRoleAsync(user, "Usuario");
        }

        public async Task UpdateAsync(LocalFormVM form)
        {
            if (form.Id == null) throw new InvalidOperationException("Id requerido");

            var local = await _db.Locales.FirstOrDefaultAsync(x => x.Id == form.Id.Value);
            if (local == null) throw new InvalidOperationException("Local no encontrado");

            local.Nombre = form.Nombre.Trim();
            local.Direccion = string.IsNullOrWhiteSpace(form.Direccion) ? null : form.Direccion.Trim();

            // Buscar user del local
            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.LocalId == local.Id);
            if (user == null) throw new InvalidOperationException("No se encontró el usuario asociado al local.");

            // Username / Email
            var newUserName = form.UserName.Trim();
            if (!string.Equals(user.UserName, newUserName, StringComparison.OrdinalIgnoreCase))
            {
                user.UserName = newUserName;
                user.NormalizedUserName = _userManager.NormalizeName(newUserName);
            }

            var newEmail = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim();
            user.Email = newEmail;
            user.NormalizedEmail = newEmail == null ? null : _userManager.NormalizeEmail(newEmail);

            var upd = await _userManager.UpdateAsync(user);
            if (!upd.Succeeded)
                throw new InvalidOperationException(string.Join(" | ", upd.Errors.Select(e => e.Description)));

            // Cambiar contraseña solo si vino
            if (!string.IsNullOrWhiteSpace(form.Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var pass = await _userManager.ResetPasswordAsync(user, token, form.Password);
                if (!pass.Succeeded)
                    throw new InvalidOperationException(string.Join(" | ", pass.Errors.Select(e => e.Description)));
            }

            await _db.SaveChangesAsync();
        }


        public async Task ToggleActivoAsync(int id)
        {
            var local = await _db.Locales.FirstOrDefaultAsync(x => x.Id == id);
            if (local == null) throw new InvalidOperationException("Local no encontrado");

            local.Activo = !local.Activo;

            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.LocalId == id);
            if (user != null)
            {
                user.Activo = local.Activo;
                await _userManager.UpdateAsync(user);
            }

            await _db.SaveChangesAsync();
        }


        public async Task DeleteAsync(int id)
        {
            var enUso = await _db.Ventas.AsNoTracking().AnyAsync(v => v.LocalId == id);
            if (enUso) throw new InvalidOperationException("No se puede eliminar: el local está en uso (tiene ventas).");

            var local = await _db.Locales.FirstOrDefaultAsync(x => x.Id == id);
            if (local == null) return;

            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.LocalId == id);
            if (user != null)
            {
                var delUser = await _userManager.DeleteAsync(user);
                if (!delUser.Succeeded)
                    throw new InvalidOperationException(string.Join(" | ", delUser.Errors.Select(e => e.Description)));
            }

            _db.Locales.Remove(local);
            await _db.SaveChangesAsync();
        }

    }
}
