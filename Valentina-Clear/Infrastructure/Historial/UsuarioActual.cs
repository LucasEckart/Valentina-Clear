using System.Security.Claims;

namespace Valentina_Clear.Infrastructure.Historial
{
    /// <summary>Quién está haciendo el cambio, para el historial (F-03).</summary>
    public interface IUsuarioActual
    {
        /// <summary>Id de la cuenta logueada, o null si no hay nadie (el sistema).</summary>
        string? Id { get; }

        /// <summary>Nombre de la cuenta según la sesión (se usa si no se encuentra en la base).</summary>
        string? Nombre { get; }
    }

    public class UsuarioActual : IUsuarioActual
    {
        private readonly IHttpContextAccessor _http;

        public UsuarioActual(IHttpContextAccessor http) => _http = http;

        private ClaimsPrincipal? User => _http.HttpContext?.User;

        public string? Id => User?.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

        public string? Nombre => User?.Identity?.IsAuthenticated == true ? User.Identity.Name : null;
    }
}
