using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Models.Entidades
{
    public class Venta
    {
        public int Id { get; set; }

        // Ej: V-000123
        [Required, StringLength(20)]
        public string Numero { get; set; } = null!;

        public DateTime FechaHora { get; set; } = DateTime.UtcNow;

        public int LocalId { get; set; }
        public Local Local { get; set; } = null!;

        // F-02: quién confirmó la venta. Obligatorio, lo asigna el servidor y no se cambia después.
        [Required]
        public string UsuarioId { get; set; } = null!;
        public Infrastructure.Identity.ApplicationUser Usuario { get; set; } = null!;

        // Cliente opcional (ventas mostrador sin registrar cliente)
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        public int TipoVentaId { get; set; }
        public TipoVenta TipoVenta { get; set; } = null!;

        public EstadoVenta EstadoVenta { get; set; } = EstadoVenta.Confirmada;

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999999)]
        public decimal Total { get; set; }

        [StringLength(250)]
        public string? Observacion { get; set; }

        public int MedioPagoId { get; set; }
        public MedioPago MedioPago { get; set; } = null!;

        // Nav
        public ICollection<VentaItem> Items { get; set; } = new List<VentaItem>();

        /// <summary>
        /// F-06: productos que quedaron con stock negativo al confirmar o volver a confirmar esta venta
        /// ("Lavandina Ayudín 1 L (queda -1)"). No se guarda: lo completa el servicio para el historial.
        /// </summary>
        [NotMapped]
        public string? StockNegativo { get; set; }
    }
}
