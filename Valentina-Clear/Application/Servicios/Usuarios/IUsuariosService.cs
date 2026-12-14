using Valentina_Clear.ViewModels.Usuarios;

namespace Valentina_Clear.Application.Servicios.Usuarios
{
    /// <summary>
    /// Administración de usuarios (F-01). Solo la usa el Admin.
    /// Los usuarios nunca se borran: se desactivan, para que el historial siga
    /// mostrando quién hizo cada cosa.
    /// </summary>
    public interface IUsuariosService
    {
        Task<UsuariosIndexVM> ListarAsync(string? idActual);
        Task CrearAsync(UsuarioFormVM form);
        Task EditarAsync(UsuarioFormVM form);

        /// <summary>Devuelve el estado nuevo (true = activo).</summary>
        Task<bool> AlternarActivoAsync(string id);

        /// <summary>Anota la fecha del ingreso (se muestra en la pantalla de Usuarios).</summary>
        Task RegistrarIngresoAsync(string id);
    }
}
