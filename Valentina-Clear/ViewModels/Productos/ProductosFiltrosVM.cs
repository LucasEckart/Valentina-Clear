namespace Valentina_Clear.ViewModels.Productos
{
    public class ProductosFiltrosVM
    {
        // Buscar (nombre/código/etc.)
        public string? Q { get; set; }

        // Para tabs skus/base
        public int? CategoriaId { get; set; }

        // Para tab skus
        public int? MarcaId { get; set; }

        // F-04: solo los que no tienen costo cargado
        public bool SinCosto { get; set; }
    }
}
