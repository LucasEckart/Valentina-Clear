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

        /// <summary>F-04: null = "sin costo".</summary>
        public decimal? Costo { get; set; }

        /// <summary>Precio − costo, por unidad. Null si falta alguno de los dos.</summary>
        public decimal? Diferencia => PrecioVenta.HasValue && Costo.HasValue ? PrecioVenta - Costo : null;

        public bool Activo { get; set; }

        /// <summary>F-06: stock actual. Null = "sin contar".</summary>
        public decimal? Stock { get; set; }

        /// <summary>F-07: mínimo. Null = sin mínimo.</summary>
        public decimal? StockMinimo { get; set; }

        public bool ParaReponer => Activo && Stock.HasValue && StockMinimo.HasValue && Stock <= StockMinimo;

        /// <summary>"900 ml", "1,5 L" o null si no tiene tamaño.</summary>
        public string? Tamano => TamanoCantidad.HasValue && TamanoUnidad != null
            ? $"{TamanoCantidad.Value.ToString("0.####", Valentina_Clear.Infrastructure.Formato.Cultura)} {TamanoUnidad}"
            : null;
    }
}
