using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Application.Servicios.Productos
{
    public class ProductosBaseService : IProductosBaseService
    {
        private readonly AppDbContext _db;

        public ProductosBaseService(AppDbContext db) => _db = db;

        public async Task CrearAsync(string? nombre, int categoriaId)
        {
            var n = Texto.Obligatorio(nombre, "El nombre del producto es obligatorio.");
            await ValidarCategoriaAsync(categoriaId);

            if (await ExisteNombreAsync(n, categoriaId, excluirId: null))
                throw new ReglaNegocioException($"Ya existe un producto '{n}' en esa categoría.");

            _db.ProductosBase.Add(new ProductoBase { Nombre = n, CategoriaId = categoriaId, Activo = true });
            await _db.SaveChangesAsync();
        }

        public async Task EditarAsync(int id, string? nombre, int categoriaId)
        {
            var n = Texto.Obligatorio(nombre, "El nombre es obligatorio.");
            var pb = await BuscarAsync(id);
            await ValidarCategoriaAsync(categoriaId);

            if (await ExisteNombreAsync(n, categoriaId, excluirId: id))
                throw new ReglaNegocioException($"Ya existe otro producto '{n}' en esa categoría.");

            pb.Nombre = n;
            pb.CategoriaId = categoriaId;
            await _db.SaveChangesAsync();
        }

        public async Task<bool> AlternarActivoAsync(int id)
        {
            var pb = await BuscarAsync(id);
            pb.Activo = !pb.Activo;
            await _db.SaveChangesAsync();
            return pb.Activo;
        }

        private async Task<ProductoBase> BuscarAsync(int id)
            => await _db.ProductosBase.FirstOrDefaultAsync(p => p.Id == id)
               ?? throw new ReglaNegocioException("El producto no existe.");

        private async Task ValidarCategoriaAsync(int categoriaId)
        {
            if (!await _db.Categorias.AnyAsync(c => c.Id == categoriaId))
                throw new ReglaNegocioException("La categoría seleccionada no existe.");
        }

        private Task<bool> ExisteNombreAsync(string nombre, int categoriaId, int? excluirId)
        {
            var patron = Busqueda.Igual(nombre);
            return _db.ProductosBase.AnyAsync(p =>
                (excluirId == null || p.Id != excluirId) &&
                p.CategoriaId == categoriaId &&
                EF.Functions.ILike(EF.Functions.Unaccent(p.Nombre), patron));
        }
    }
}
