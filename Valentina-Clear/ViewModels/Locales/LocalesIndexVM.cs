namespace Valentina_Clear.ViewModels.Locales
{
    public class LocalesIndexVM
    {
        public LocalesFiltrosVM Filtros { get; set; } = new();
        public LocalesTableVM Table { get; set; } = new();
        public int TotalLocales { get; set; }
    }
}
