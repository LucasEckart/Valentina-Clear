using Valentina_Clear.ViewModels.Clientes;

namespace Valentina_Clear.Application.Services.Clientes
{
    public interface IClientesService
    {
        Task<ClientesTableVM> BuildTableAsync(ClientesFiltrosVM filtros, int page, int pageSize);
        Task<string> GenerateNumeroClienteAsync(int localAltaId);

        Task<ClientesIndexVM> BuildIndexAsync(ClientesFiltrosVM filtros, int page, int pageSize);

        Task CreateAsync(ClienteFormVM form, int localAltaId);
        Task UpdateAsync(ClienteFormVM form);
        Task ToggleActivoAsync(int id);
        Task DeleteAsync(int id);

        Task<ClienteFormVM?> GetFormAsync(int id);
    }
}
