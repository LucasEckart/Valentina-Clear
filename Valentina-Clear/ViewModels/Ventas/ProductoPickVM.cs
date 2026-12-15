namespace Valentina_Clear.ViewModels.Ventas
{
    public class ProductoPickVM
    {
        public int Id { get; set; }

        public string Display { get; set; } = null!;

        public decimal? PrecioSugerido { get; set; }

        /// <summary>F-06: stock actual. Null = "sin contar" (no se avisa si queda negativo).</summary>
        public decimal? Stock { get; set; }
    }
}
