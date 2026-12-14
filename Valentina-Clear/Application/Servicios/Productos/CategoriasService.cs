using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Application.Servicios.Productos
{
    public class CategoriasService : ICategoriasService
    {
        private readonly AppDbContext _db;

        public CategoriasService(AppDbContext db) => _db = db;

        public async Task CrearAsync(string? nombre, string? descripcion, string? colorHex)
        {
            var n = Texto.Obligatorio(nombre, "El nombre de la categoría es obligatorio.");

            if (await ExisteNombreAsync(n, excluirId: null))
                throw new ReglaNegocioException($"Ya existe una categoría llamada '{n}'.");

            _db.Categorias.Add(new Categoria
            {
                Nombre = n,
                Descripcion = Texto.Opcional(descripcion),
                ColorHex = Texto.Opcional(colorHex),
                Activa = true
            });

            await _db.SaveChangesAsync();
        }

        public async Task EditarAsync(int id, string? nombre, string? descripcion, string? colorHex)
        {
            var n = Texto.Obligatorio(nombre, "El nombre es obligatorio.");
            var cat = await BuscarAsync(id);

            if (await ExisteNombreAsync(n, excluirId: id))
                throw new ReglaNegocioException($"Ya existe otra categoría llamada '{n}'.");

            cat.Nombre = n;
            cat.Descripcion = Texto.Opcional(descripcion);
            cat.ColorHex = Texto.Opcional(colorHex);

            await _db.SaveChangesAsync();
        }

        public async Task<bool> AlternarActivaAsync(int id)
        {
            var cat = await BuscarAsync(id);
            cat.Activa = !cat.Activa;
            await _db.SaveChangesAsync();
            return cat.Activa;
        }

        public async Task<int> ObtenerOCrearAsync(string nombre)
        {
            var n = Texto.Obligatorio(nombre, "El nombre de la categoría es obligatorio.");
            var patron = Busqueda.Igual(n);

            var existente = await _db.Categorias
                .Where(x => EF.Functions.ILike(EF.Functions.Unaccent(x.Nombre), patron))
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync();
            if (existente.HasValue) return existente.Value;

            if (n.Length > 60)
                throw new ReglaNegocioException("El nombre de la categoría puede tener hasta 60 letras.");

            var nueva = new Categoria { Nombre = n, Activa = true };
            _db.Categorias.Add(nueva);
            await _db.SaveChangesAsync();
            return nueva.Id;
        }

        private async Task<Categoria> BuscarAsync(int id)
            => await _db.Categorias.FirstOrDefaultAsync(c => c.Id == id)
               ?? throw new ReglaNegocioException("La categoría no existe.");

        private Task<bool> ExisteNombreAsync(string nombre, int? excluirId)
        {
            var patron = Busqueda.Igual(nombre);
            return _db.Categorias.AnyAsync(c =>
                (excluirId == null || c.Id != excluirId) &&
                EF.Functions.ILike(EF.Functions.Unaccent(c.Nombre), patron));
        }
    }
}
