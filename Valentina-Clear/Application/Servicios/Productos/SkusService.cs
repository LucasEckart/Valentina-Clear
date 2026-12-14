using Microsoft.EntityFrameworkCore;
using Valentina_Clear.Infrastructure.Data;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Application.Servicios.Productos
{
    public class SkusService : ISkusService
    {
        private readonly AppDbContext _db;

        public SkusService(AppDbContext db) => _db = db;

        public async Task CrearAsync(SkuDatos datos)
        {
            var d = await ValidarAsync(datos, excluirId: null);

            _db.ProductosSku.Add(new ProductoSku
            {
                ProductoBaseId = d.ProductoBaseId,
                MarcaId = d.MarcaId,
                TamanoCantidad = d.TamanoCantidad,
                TamanoUnidad = d.TamanoUnidad!,
                CodigoBarra = d.CodigoBarra,
                PrecioVenta = d.PrecioVenta,
                Activo = true
            });

            await _db.SaveChangesAsync();
        }

        public async Task EditarAsync(int id, SkuDatos datos)
        {
            var sku = await BuscarAsync(id);
            var d = await ValidarAsync(datos, excluirId: id);

            sku.ProductoBaseId = d.ProductoBaseId;
            sku.MarcaId = d.MarcaId;
            sku.TamanoCantidad = d.TamanoCantidad;
            sku.TamanoUnidad = d.TamanoUnidad!;
            sku.CodigoBarra = d.CodigoBarra;
            sku.PrecioVenta = d.PrecioVenta;

            await _db.SaveChangesAsync();
        }

        public async Task<bool> AlternarActivoAsync(int id)
        {
            var sku = await BuscarAsync(id);
            sku.Activo = !sku.Activo;
            await _db.SaveChangesAsync();
            return sku.Activo;
        }

        private async Task<ProductoSku> BuscarAsync(int id)
            => await _db.ProductosSku.FirstOrDefaultAsync(s => s.Id == id)
               ?? throw new ReglaNegocioException("La presentación no existe.");

        /// <summary>Normaliza y valida; devuelve los datos limpios.</summary>
        private async Task<SkuDatos> ValidarAsync(SkuDatos datos, int? excluirId)
        {
            var d = datos with
            {
                TamanoUnidad = Texto.Opcional(datos.TamanoUnidad),
                CodigoBarra = Texto.Opcional(datos.CodigoBarra)
            };

            if (d.ProductoBaseId <= 0 || d.MarcaId <= 0)
                throw new ReglaNegocioException("Producto y marca son obligatorios.");

            if (d.TamanoCantidad <= 0 || d.TamanoUnidad == null)
                throw new ReglaNegocioException("El tamaño (cantidad y unidad) es obligatorio.");

            if (d.PrecioVenta is < 0)
                throw new ReglaNegocioException("El precio no puede ser negativo.");

            var pbExiste = await _db.ProductosBase.AnyAsync(p => p.Id == d.ProductoBaseId);
            var marcaExiste = await _db.Marcas.AnyAsync(m => m.Id == d.MarcaId);
            if (!pbExiste || !marcaExiste)
                throw new ReglaNegocioException("El producto o la marca no existen.");

            var duplicado = await _db.ProductosSku.AnyAsync(s =>
                (excluirId == null || s.Id != excluirId) &&
                s.ProductoBaseId == d.ProductoBaseId &&
                s.MarcaId == d.MarcaId &&
                s.TamanoCantidad == d.TamanoCantidad &&
                s.TamanoUnidad == d.TamanoUnidad);

            if (duplicado)
                throw new ReglaNegocioException("Ya existe una presentación con ese producto, marca y tamaño.");

            return d;
        }
    }
}
