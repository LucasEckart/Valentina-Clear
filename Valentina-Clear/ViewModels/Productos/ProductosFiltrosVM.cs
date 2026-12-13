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

        // Reservado para v2 (si querés Activo/Todos)
        // public bool? Activo { get; set; 
    }
}
