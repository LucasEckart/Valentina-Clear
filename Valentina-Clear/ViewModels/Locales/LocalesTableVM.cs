using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels.Locales
{
    public class LocalesTableVM
    {
        public LocalesFiltrosVM Filtros { get; set; } = new();
        public PagerVM Pager { get; set; } = new();
        public List<LocalRowVM> Items { get; set; } = new();
        public int TotalLocales { get; set; }
    }
}
