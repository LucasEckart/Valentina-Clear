using Microsoft.AspNetCore.Identity;
using Valentina_Clear.Models.Entidades;

namespace Valentina_Clear.Infrastructure.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public int? LocalId { get; set; }
        public Local? Local { get; set; }


        public bool Activo { get; set; } = true;

        public DateTime? UltimoAcceso { get; set; }
    }
}
