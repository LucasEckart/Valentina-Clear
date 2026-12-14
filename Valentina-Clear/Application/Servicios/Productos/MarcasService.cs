using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Application.Servicios.Productos
{
    public class MarcasService : IMarcasService
    {
        private readonly AppDbContext _db;

        public MarcasService(AppDbContext db) => _db = db;

        public async Task CrearAsync(string? nombre)
        {
            var n = Texto.Obligatorio(nombre, "El nombre de la marca es obligatorio.");

            if (await ExisteNombreAsync(n, excluirId: null))
                throw new ReglaNegocioException($"Ya existe una marca llamada '{n}'.");

            _db.Marcas.Add(new Marca { Nombre = n, Activo = true });
            await _db.SaveChangesAsync();
        }

        public async Task EditarAsync(int id, string? nombre)
        {
            var n = Texto.Obligatorio(nombre, "El nombre es obligatorio.");
            var marca = await BuscarAsync(id);

            if (await ExisteNombreAsync(n, excluirId: id))
                throw new ReglaNegocioException($"Ya existe otra marca llamada '{n}'.");

            marca.Nombre = n;
            await _db.SaveChangesAsync();
        }

        public async Task<bool> AlternarActivoAsync(int id)
        {
            var marca = await BuscarAsync(id);
            marca.Activo = !marca.Activo;
            await _db.SaveChangesAsync();
            return marca.Activo;
        }

        public async Task<int> ObtenerOCrearAsync(string nombre)
        {
            var n = Texto.Obligatorio(nombre, "El nombre de la marca es obligatorio.");
            var patron = Busqueda.Igual(n);

            var existente = await _db.Marcas
                .Where(x => EF.Functions.ILike(EF.Functions.Unaccent(x.Nombre), patron))
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync();
            if (existente.HasValue) return existente.Value;

            if (n.Length > 60)
                throw new ReglaNegocioException("El nombre de la marca puede tener hasta 60 letras.");

            var nueva = new Marca { Nombre = n, Activo = true };
            _db.Marcas.Add(nueva);
            await _db.SaveChangesAsync();
            return nueva.Id;
        }

        private async Task<Marca> BuscarAsync(int id)
            => await _db.Marcas.FirstOrDefaultAsync(m => m.Id == id)
               ?? throw new ReglaNegocioException("La marca no existe.");

        private Task<bool> ExisteNombreAsync(string nombre, int? excluirId)
        {
            var patron = Busqueda.Igual(nombre);
            return _db.Marcas.AnyAsync(m =>
                (excluirId == null || m.Id != excluirId) &&
                EF.Functions.ILike(EF.Functions.Unaccent(m.Nombre), patron));
        }
    }
}
