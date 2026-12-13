namespace Valentina_Clear.ViewModels.Clientes
{
    public class ClienteRowVM
    {
        public int Id { get; set; }

        public string NumeroCliente { get; set; } = "";

        public string Nombre { get; set; } = "";
        public string Apellido { get; set; } = "";

        public string? Email { get; set; }
        public string? Celular { get; set; }

        public bool Activo { get; set; }

        public DateTime FechaAlta { get; set; }
    }
}
