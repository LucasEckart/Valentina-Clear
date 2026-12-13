using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels.Clientes
{
    public class ClientesIndexVM
    {
        public ClientesFiltrosVM Filtros { get; set; } = new();

        public ClientesTableVM Table { get; set; } = new();
        public ClienteFormVM Form { get; set; } = new();

        public int TotalClientes { get; set; }
    }
}
