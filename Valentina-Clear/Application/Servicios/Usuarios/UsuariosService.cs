using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.ViewModels.Usuarios;

namespace Valentina_Clear.Application.Servicios.Usuarios
{
    public class UsuariosService : IUsuariosService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public UsuariosService(AppDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task<UsuariosIndexVM> ListarAsync(string? idActual)
        {
            var rolesPorUsuario = await (
                from ur in _db.UserRoles
                join r in _db.Roles on ur.RoleId equals r.Id
                select new { ur.UserId, r.Name }
            ).ToListAsync();

            var usuarios = await _users.Users.AsNoTracking()
                .OrderByDescending(u => u.Activo)
                .ThenBy(u => u.UserName)
                .ToListAsync();

            return new UsuariosIndexVM
            {
                Items = usuarios.Select(u => new UsuarioRowVM
                {
                    Id = u.Id,
                    UserName = u.UserName ?? "",
                    Email = u.Email,
                    Rol = rolesPorUsuario.FirstOrDefault(x => x.UserId == u.Id)?.Name ?? "",
                    Activo = u.Activo,
                    UltimoAcceso = u.UltimoAcceso,
                    EsYo = u.Id == idActual
                }).ToList()
            };
        }

        public async Task CrearAsync(UsuarioFormVM form)
        {
            var userName = Texto.Obligatorio(form.UserName, "El nombre de usuario es obligatorio.");
            var rol = ValidarRol(form.Rol);

            if (string.IsNullOrWhiteSpace(form.Password))
                throw new ReglaNegocioException("La contraseña es obligatoria.");

            if (await _users.FindByNameAsync(userName) != null)
                throw new ReglaNegocioException($"Ya existe un usuario '{userName}'.");

            var user = new ApplicationUser
            {
                UserName = userName,
                Email = Texto.Opcional(form.Email),
                EmailConfirmed = true,
                LocalId = await LocalActual.LocalPrincipalIdAsync(_db),
                Activo = true
            };

            await using var tx = await _db.Database.BeginTransactionAsync();

            Verificar(await _users.CreateAsync(user, form.Password));
            Verificar(await _users.AddToRoleAsync(user, rol));

            await tx.CommitAsync();
        }

        public async Task EditarAsync(UsuarioFormVM form)
        {
            var user = await BuscarAsync(form.Id);
            var userName = Texto.Obligatorio(form.UserName, "El nombre de usuario es obligatorio.");
            var rolNuevo = ValidarRol(form.Rol);

            var otro = await _users.FindByNameAsync(userName);
            if (otro != null && otro.Id != user.Id)
                throw new ReglaNegocioException($"Ya existe un usuario '{userName}'.");

            var rolActual = (await _users.GetRolesAsync(user)).FirstOrDefault();
            var cambiaRol = rolActual != rolNuevo;

            await using var tx = await _db.Database.BeginTransactionAsync();

            if (cambiaRol && rolActual == Roles.Admin && user.Activo)
            {
                await BloquearCambiosDeDueñasAsync();
                await ExigirOtroAdminActivoAsync(user.Id, "No se puede quitar el perfil de dueña: tiene que quedar al menos una cuenta de dueña activa.");
            }

            user.UserName = userName;
            user.Email = Texto.Opcional(form.Email);
            Verificar(await _users.UpdateAsync(user));

            if (cambiaRol)
            {
                if (rolActual != null) Verificar(await _users.RemoveFromRoleAsync(user, rolActual));
                Verificar(await _users.AddToRoleAsync(user, rolNuevo));
            }

            if (!string.IsNullOrWhiteSpace(form.Password))
            {
                var token = await _users.GeneratePasswordResetTokenAsync(user);
                Verificar(await _users.ResetPasswordAsync(user, token, form.Password));
            }

            // Un cambio de perfil o de contraseña cierra las sesiones abiertas de esa cuenta.
            if (cambiaRol) Verificar(await _users.UpdateSecurityStampAsync(user));

            await tx.CommitAsync();
        }

        public async Task<bool> AlternarActivoAsync(string id)
        {
            var user = await BuscarAsync(id);

            await using var tx = await _db.Database.BeginTransactionAsync();

            if (user.Activo && await _users.IsInRoleAsync(user, Roles.Admin))
            {
                await BloquearCambiosDeDueñasAsync();
                await ExigirOtroAdminActivoAsync(user.Id, "No se puede desactivar: tiene que quedar al menos una cuenta de dueña activa.");
            }

            user.Activo = !user.Activo;
            Verificar(await _users.UpdateAsync(user));

            // Al desactivar, se cierran las sesiones abiertas de esa cuenta.
            if (!user.Activo) Verificar(await _users.UpdateSecurityStampAsync(user));

            await tx.CommitAsync();
            return user.Activo;
        }

        public async Task RegistrarIngresoAsync(string id)
        {
            var user = await BuscarAsync(id);
            user.UltimoAcceso = DateTime.UtcNow;
            Verificar(await _users.UpdateAsync(user));
        }

        private async Task<ApplicationUser> BuscarAsync(string? id)
            => (string.IsNullOrWhiteSpace(id) ? null : await _users.FindByIdAsync(id))
               ?? throw new ReglaNegocioException("El usuario no existe.");

        private static string ValidarRol(string? rol)
            => Roles.Todos.Contains(rol) ? rol! : throw new ReglaNegocioException("Elegí un perfil válido.");

        /// <summary>
        /// Bloqueo de Postgres que dura hasta el fin de la transacción: dos pedidos que quitan una dueña
        /// a la vez se hacen uno después del otro, y el segundo ya ve el cambio del primero.
        /// </summary>
        private Task BloquearCambiosDeDueñasAsync()
            => _db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7301)");

        /// <summary>Límite duro de F-01: nunca puede quedar el sistema sin un Admin activo.</summary>
        private async Task ExigirOtroAdminActivoAsync(string excluirId, string mensaje)
        {
            var admins = await _users.GetUsersInRoleAsync(Roles.Admin);
            if (!admins.Any(a => a.Id != excluirId && a.Activo))
                throw new ReglaNegocioException(mensaje);
        }

        private static void Verificar(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new ReglaNegocioException(string.Join(" ", result.Errors.Select(TraducirError)));
        }

        /// <summary>Los mensajes de Identity vienen en inglés; se traducen los que puede ver la dueña.</summary>
        private static string TraducirError(IdentityError e) => e.Code switch
        {
            nameof(IdentityErrorDescriber.PasswordTooShort) => "La contraseña tiene que tener al menos 6 caracteres.",
            nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "La contraseña tiene que tener al menos un número.",
            nameof(IdentityErrorDescriber.DuplicateUserName) => "Ya existe un usuario con ese nombre.",
            nameof(IdentityErrorDescriber.InvalidUserName) => "El nombre de usuario solo puede tener letras, números y . - _ @",
            nameof(IdentityErrorDescriber.InvalidEmail) => "El email no es válido.",
            _ => "No se pudo guardar el usuario."
        };
    }
}
