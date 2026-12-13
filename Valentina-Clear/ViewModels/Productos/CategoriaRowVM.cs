namespace Valentina_Clear.ViewModels.Productos
{
    public class CategoriaRowVM
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string? Descripcion { get; set; }
        public string? ColorHex { get; set; }
        public bool Activa { get; set; }
    }
}
