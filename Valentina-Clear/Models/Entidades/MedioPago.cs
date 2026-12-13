using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.Models.Entidades
{
    public class MedioPago
    {
        public int Id { get; set; }

        [Required, StringLength(60)]
        public string Descripcion { get; set; } = null!;

        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }

}
