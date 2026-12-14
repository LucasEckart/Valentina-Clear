using Microsoft.AspNetCore.Mvc.Rendering;

namespace Valentina_Clear.ViewModels.Productos
{
    public class ProductosIndexVM
    {
        // Pestañas: "productos" | "categorias" | "marcas"
        public string Tab { get; set; } = "productos";
        public int Page { get; set; } = 1;

        // Filtros (se aplican según la pestaña activa)
        public ProductosFiltrosVM Filtros { get; set; } = new();

        // Contadores
        public int TotalProductosActivos { get; set; }
        public int TotalCategorias { get; set; }
        public int TotalMarcas { get; set; }

        /// <summary>F-04: productos activos sin costo cargado.</summary>
        public int TotalSinCosto { get; set; }

        // Filtros por categoría y marca
        public List<SelectListItem> CategoriasSelect { get; set; } = new();
        public List<SelectListItem> MarcasSelect { get; set; } = new();

        // Sugerencias del formulario de producto (se puede escribir una nueva)
        public List<string> CategoriasActivas { get; set; } = new();
        public List<string> MarcasActivas { get; set; } = new();

        // Existen pero están desactivadas: el formulario lo avisa en vez de decir "se va a crear"
        public List<string> CategoriasInactivas { get; set; } = new();
        public List<string> MarcasInactivas { get; set; } = new();

        // Datos de la pestaña activa
        public List<ProductoRowVM> Productos { get; set; } = new();
        public List<CategoriaRowVM> Categorias { get; set; } = new();
        public List<MarcaRowVM> Marcas { get; set; } = new();

        public PagerVM ProductosPager { get; set; } = new();
        public PagerVM CategoriasPager { get; set; } = new();
        public PagerVM MarcasPager { get; set; } = new();

        public bool IsTab(string tab) =>
            string.Equals(Tab ?? "", tab, StringComparison.OrdinalIgnoreCase);
    }
}
