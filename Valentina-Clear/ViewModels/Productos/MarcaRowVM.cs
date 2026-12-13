namespace Valentina_Clear.ViewModels.Productos
{
    public class MarcaRowVM
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public bool Activo { get; set; }
        public string? ColorHex { get; internal set; }
    }
}
