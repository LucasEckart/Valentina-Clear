using Microsoft.AspNetCore.Mvc.Rendering;

namespace Valentina_Clear.ViewModels.Productos
{
    public class ProductosIndexVM
    {
        // =========================
        // Estado de la página
        // =========================

        // Tabs: "skus" | "base" | "categorias" | "marcas"
        public string Tab { get; set; } = "skus";

        // Filtros (se aplican según tab activo)
        public ProductosFiltrosVM Filtros { get; set; } = new();

        // =========================
        // Contadores (cards)
        // =========================s
        public ProductosStatsVM Stats { get; set; } = new();

        // =========================
        // Dropdowns globales
        // =========================
        // Para filtros y modales (por ej: crear ProductoBase o SKU)
        public List<SelectListItem> CategoriasSelect { get; set; } = new();
        public List<SelectListItem> MarcasSelect { get; set; } = new();
        public List<SelectListItem> ProductosBaseSelect { get; set; } = new();
        public int TotalProductosBase { get; set; }
        public int TotalSkusActivos { get; set; }
        public int TotalCategorias { get; set; }
        public int TotalMarcas { get; set; }






        // =========================
        // Dataset del tab activo (uno solo)
        // =========================

        // Tab = categorias
        public List<CategoriaRowVM> Categorias { get; set; } = new();

        // Tab = marcas
        public List<MarcaRowVM> Marcas { get; set; } = new();

        // Tab = base
        public List<ProductoBaseRowVM> ProductosBase { get; set; } = new();

        // Tab = skus
        public List<SkuRowVM> Skus { get; set; } = new();


        // =========================
        // Helpers
        // =========================
        public bool IsTab(string tab) =>
            string.Equals(Tab ?? "", tab, StringComparison.OrdinalIgnoreCase);



        //Paginador
        public string? Q { get; set; } // search general (para el tab activo)
        public int Page { get; set; } = 1;

        public PagerVM CategoriasPager { get; set; } = new();

        public PagerVM MarcasPager { get; set; } = new();
        public PagerVM ProductosBasePager { get; set; } = new();
        public PagerVM SkusPager { get; set; } = new();



    }
}
