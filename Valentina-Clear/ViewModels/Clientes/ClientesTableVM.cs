using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels.Clientes
{
    public class ClientesTableVM
    {
        public ClientesFiltrosVM Filtros { get; set; } = new();
        public PagerVM Pager { get; set; } = new();
        public List<ClienteRowVM> Items { get; set; } = new();
        public int TotalClientes { get; set; }
    }
}
