using System.ComponentModel.DataAnnotations;

namespace Valentina_Clear.Models.Entidades
{
    public class ProductoBase
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Nombre { get; set; } = null!;

        public int CategoriaId { get; set; }
        public Categoria Categoria { get; set; } = null!;

        public bool Activo { get; set; } = true;

        // Nav
        public ICollection<ProductoSku> Skus { get; set; } = new List<ProductoSku>();
    }
}
