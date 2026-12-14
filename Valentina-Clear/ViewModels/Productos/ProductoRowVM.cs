using System.Globalization;

namespace Valentina_Clear.ViewModels.Productos
{
    public class ProductoRowVM
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";

        public string CategoriaNombre { get; set; } = "";
        public string? CategoriaColorHex { get; set; }

        public string? MarcaNombre { get; set; }

        public decimal? TamanoCantidad { get; set; }
        public string? TamanoUnidad { get; set; }

        public string? CodigoBarra { get; set; }
        public decimal? PrecioVenta { get; set; }

        public bool Activo { get; set; }

        /// <summary>"900 ml", "1,5 L" o null si no tiene tamaño.</summary>
        public string? Tamano => TamanoCantidad.HasValue && TamanoUnidad != null
            ? $"{TamanoCantidad.Value.ToString("0.####", Valentina_Clear.Infrastructure.Formato.Cultura)} {TamanoUnidad}"
            : null;
    }
}
