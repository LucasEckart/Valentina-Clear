namespace Valentina_Clear.ViewModels.Productos
{
    public class SkuRowVM
    {
        public int Id { get; set; }

        public int ProductoBaseId { get; set; }
        public string ProductoBaseNombre { get; set; } = "";

        public string CategoriaNombre { get; set; } = "";

        public int MarcaId { get; set; }
        public string MarcaNombre { get; set; } = "";

        public decimal TamanoCantidad { get; set; }
        public string TamanoUnidad { get; set; } = "";

        public string? CodigoBarra { get; set; }
        public decimal? PrecioVenta { get; set; }

        public bool Activo { get; set; }
        public string? CategoriaColorHex { get; set; }
        public string? MarcaColorHex { get; set; }

    }
}
