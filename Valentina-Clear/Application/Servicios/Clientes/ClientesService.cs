using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.ViewModels.Clientes;
using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.Application.Services.Clientes
{
    public class ClientesService : IClientesService
    {
        private readonly AppDbContext _db;

        public ClientesService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<ClientesIndexVM> BuildIndexAsync(ClientesFiltrosVM filtros, int page, int pageSize)
        {
            var vm = new ClientesIndexVM
            {
                Filtros = filtros,
                Table = await BuildTableAsync(filtros, page, pageSize),
                TotalClientes = await _db.Clientes.CountAsync(),
                Form = new ClienteFormVM() // 👈 ACÁ
            };

            return vm;
        }


        public async Task<ClientesTableVM> BuildTableAsync(ClientesFiltrosVM filtros, int page, int pageSize)
        {
            var q = filtros.Q?.Trim();

            var query = _db.Clientes.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var p = Busqueda.Contiene(q);
                query = query.Where(c =>
                    EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), p) ||
                    EF.Functions.ILike(EF.Functions.Unaccent(c.Apellido!), p) ||
                    EF.Functions.ILike(c.NumeroCliente, p) ||
                    (c.Email != null && EF.Functions.ILike(c.Email, p)) ||
                    (c.Celular != null && EF.Functions.ILike(c.Celular, p)));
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
                .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(c => new ClienteRowVM
                {
                    Id = c.Id,
                    NumeroCliente = c.NumeroCliente,
                    Nombre = c.Nombre,
                    Apellido = c.Apellido,
                    Email = c.Email,
                    Celular = c.Celular,
                    Activo = c.Activo,
                    FechaAlta = c.FechaAlta
                })
                .ToListAsync();

            return new ClientesTableVM
            {
                Filtros = filtros,
                Pager = pager,
                Items = items,
                TotalClientes = total
            };
        }

        public async Task CreateAsync(ClienteFormVM form, int localAltaId)
        {
            var celular = NormalizeDigits(form.Celular);

            if (string.IsNullOrWhiteSpace(celular) || celular.Length < 4)
                throw new InvalidOperationException("Celular inválido. Debe tener al menos 4 dígitos.");

            // SIEMPRE se calcula desde celular (últimos 4)
            var numero = celular[^4..];

            // check unicidad por local
            var exists = await _db.Clientes.AsNoTracking()
                .AnyAsync(c => c.LocalAltaId == localAltaId && c.NumeroCliente == numero);

            if (exists)
                throw new InvalidOperationException(
                    "Ese código de cliente ya existe en este local. Cambiá el celular."
                );

            var entity = new Cliente
            {
                NumeroCliente = numero,
                Nombre = form.Nombre.Trim(),
                Apellido = form.Apellido.Trim(),
                Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim(),
                Celular = string.IsNullOrWhiteSpace(form.Celular) ? null : form.Celular.Trim(),
                Activo = true,
                LocalAltaId = localAltaId,
                FechaAlta = DateTime.UtcNow
            };

            _db.Clientes.Add(entity);
            await _db.SaveChangesAsync();
        }


        public async Task UpdateAsync(ClienteFormVM form)
        {
            if (form.Id == null)
                throw new InvalidOperationException("Id requerido");

            var c = await _db.Clientes.FirstOrDefaultAsync(x => x.Id == form.Id.Value);
            if (c == null)
                throw new InvalidOperationException("Cliente no encontrado");

            var celular = NormalizeDigits(form.Celular);

            if (string.IsNullOrWhiteSpace(celular) || celular.Length < 4)
                throw new InvalidOperationException("Celular inválido. Debe tener al menos 4 dígitos.");

            // SIEMPRE se recalcula desde celular
            var numero = celular[^4..];

            // unicidad por local (excepto el mismo)
            var exists = await _db.Clientes.AsNoTracking()
                .AnyAsync(x =>
                    x.LocalAltaId == c.LocalAltaId &&
                    x.NumeroCliente == numero &&
                    x.Id != c.Id
                );

            if (exists)
                throw new InvalidOperationException(
                    "Ese código de cliente ya existe en este local. Cambiá el celular."
                );

            c.NumeroCliente = numero;
            c.Nombre = form.Nombre.Trim();
            c.Apellido = form.Apellido.Trim();
            c.Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim();
            c.Celular = string.IsNullOrWhiteSpace(form.Celular) ? null : form.Celular.Trim();

            await _db.SaveChangesAsync();
        }


        public async Task ToggleActivoAsync(int id)
        {
            var c = await _db.Clientes.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) throw new InvalidOperationException("Cliente no encontrado");
            c.Activo = !c.Activo;
            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            // si está en uso: Ventas -> no borrar
            var enUso = await _db.Ventas.AsNoTracking().AnyAsync(v => v.ClienteId == id);
            if (enUso) throw new InvalidOperationException("No se puede eliminar: el cliente está en uso (tiene ventas).");

            var c = await _db.Clientes.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return;

            _db.Clientes.Remove(c);
            await _db.SaveChangesAsync();
        }

        public async Task<ClienteFormVM?> GetFormAsync(int id)
        {
            return await _db.Clientes.AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new ClienteFormVM
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Apellido = c.Apellido,
                    Email = c.Email,
                    Celular = c.Celular,
                    NumeroCliente = c.NumeroCliente
                })
                .FirstOrDefaultAsync();
        }

        // ✅ lo usa el botón "Generar código"
        public async Task<string> GenerateNumeroClienteAsync(int localAltaId)
        {
            for (int i = 0; i < 100; i++)
            {
                var num = Random.Shared.Next(0, 10000).ToString("D4");

                var exists = await _db.Clientes.AsNoTracking()
                    .AnyAsync(c => c.LocalAltaId == localAltaId && c.NumeroCliente == num);

                if (!exists) return num;
            }

            throw new InvalidOperationException("No se pudo generar un código libre. Probá de nuevo.");
        }

        private static string? NormalizeDigits(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var digits = new string(input.Where(char.IsDigit).ToArray());
            return string.IsNullOrWhiteSpace(digits) ? null : digits;
        }
    }
}
