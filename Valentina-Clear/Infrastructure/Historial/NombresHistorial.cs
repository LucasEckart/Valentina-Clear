using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Infrastructure.Identity;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Infrastructure.Historial
{
    /// <summary>
    /// Busca el nombre de lo que se referencia por Id (la categoría de un producto, el cliente de una venta…)
    /// para copiarlo al historial. Primero mira lo que ya está en memoria y, si no, consulta la base
    /// sin seguir los cambios (no altera lo que se está guardando).
    /// </summary>
    public sealed class NombresHistorial
    {
        private readonly AppDbContext _db;
        private readonly Dictionary<(Type, object), string?> _cache = new();

        public NombresHistorial(AppDbContext db) => _db = db;

        public ValueTask<string?> CategoriaAsync(int? id) => PorIdAsync<Categoria>(id, c => c.Nombre);
        public ValueTask<string?> MarcaAsync(int? id) => PorIdAsync<Marca>(id, m => m.Nombre);
        public ValueTask<string?> ProductoAsync(int? id) => PorIdAsync<Producto>(id, p => p.Nombre);
        public ValueTask<string?> MedioPagoAsync(int? id) => PorIdAsync<MedioPago>(id, m => m.Descripcion);
        public ValueTask<string?> TipoVentaAsync(int? id) => PorIdAsync<TipoVenta>(id, t => t.Descripcion);
        public ValueTask<string?> LocalAsync(int? id) => PorIdAsync<Local>(id, l => l.Nombre);
        public ValueTask<string?> ClienteAsync(int? id) => PorIdAsync<Cliente>(id, c => c.Apellido + ", " + c.Nombre);

        public async ValueTask<string?> UsuarioAsync(string? id)
        {
            if (id == null) return null;
            if (_cache.TryGetValue((typeof(ApplicationUser), id), out var n)) return n;

            var enMemoria = _db.ChangeTracker.Entries<ApplicationUser>().FirstOrDefault(e => e.Entity.Id == id);
            n = enMemoria != null
                ? enMemoria.Entity.UserName
                : await _db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => u.UserName).FirstOrDefaultAsync();

            return _cache[(typeof(ApplicationUser), id)] = n;
        }

        /// <summary>Nombre del perfil para mostrar ("Dueña", "Local").</summary>
        public async ValueTask<string?> PerfilAsync(string? rolId)
        {
            if (rolId == null) return null;
            var nombre = await _db.Roles.AsNoTracking().Where(r => r.Id == rolId).Select(r => r.Name).FirstOrDefaultAsync();
            return Roles.Mostrar(nombre);
        }

        private async ValueTask<string?> PorIdAsync<T>(int? id, Expression<Func<T, string?>> nombre) where T : class
        {
            if (id == null) return null;
            if (_cache.TryGetValue((typeof(T), id.Value), out var n)) return n;

            var enMemoria = _db.ChangeTracker.Entries<T>()
                .FirstOrDefault(e => Equals(e.Property("Id").CurrentValue, id.Value));

            n = enMemoria != null
                ? nombre.Compile()(enMemoria.Entity)
                : await _db.Set<T>().AsNoTracking()
                    .Where(x => EF.Property<int>(x, "Id") == id.Value)
                    .Select(nombre)
                    .FirstOrDefaultAsync();

            return _cache[(typeof(T), id.Value)] = n;
        }
    }
}
