using Valentina_Clear.ViewModels.Locales;

namespace Valentina_Clear.Application.Servicios.Locales
{
    public interface ILocalesService
    {
        Task<LocalesIndexVM> BuildIndexAsync(string? q, int page, int pageSize);
        Task<LocalesTableVM> BuildTableAsync(string? q, int page, int pageSize);

        Task CreateAsync(LocalFormVM form);
        Task UpdateAsync(LocalFormVM form);
        Task ToggleActivoAsync(int id);
        Task DeleteAsync(int id);

    }
}
