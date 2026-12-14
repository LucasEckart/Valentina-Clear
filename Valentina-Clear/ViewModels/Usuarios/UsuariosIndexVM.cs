namespace Valentina_Clear.ViewModels.Usuarios
{
    public class UsuariosIndexVM
    {
        public List<UsuarioRowVM> Items { get; set; } = new();
        public int TotalActivos => Items.Count(u => u.Activo);
    }
}
