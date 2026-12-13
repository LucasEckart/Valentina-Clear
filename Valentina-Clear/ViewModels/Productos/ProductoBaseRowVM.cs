namespace Valentina_Clear.ViewModels.Productos
{
    public class ProductoBaseRowVM
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string CategoriaNombre { get; set; } = "";
        public bool Activo { get; set; }

        // útil para mostrar "tiene X SKUs"
        public int CantSkus { get; set; }
        public string? CategoriaColorHex { get; set; }

    }
}
