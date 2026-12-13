using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.Models.Entidades
{
    public class LocalVentaCounter
    {
        [Key]
        public int LocalId { get; set; }

        public Local Local { get; set; } = null!;

        public int UltimoNumero { get; set; }
    }
}
