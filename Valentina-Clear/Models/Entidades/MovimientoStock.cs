using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Models.Entidades
{
    /// <summary>
    /// F-06: un movimiento de stock. El stock de un producto es la suma de sus movimientos (D-11):
    /// nunca es un número que se edita.
    /// Solo se inserta: nunca se modifica ni se borra (lo impiden AppDbContext y un trigger de la base).
    /// Un error se corrige con otro movimiento.
    /// </summary>
    public class MovimientoStock
    {
        public long Id { get; set; }

        public int ProductoId { get; set; }
        public Producto Producto { get; set; } = null!;

        public TipoMovimientoStock Tipo { get; set; }

        /// <summary>Con signo: positivo suma (ingreso, anulación), negativo descuenta (venta).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal Cantidad { get; set; }

        /// <summary>La venta que lo generó (venta, anulación, nueva confirmación). Null en ingresos y ajustes.</summary>
        public int? VentaId { get; set; }
        public Venta? Venta { get; set; }

        /// <summary>Motivo del ajuste (obligatorio) o nota del ingreso (opcional).</summary>
        [StringLength(250)]
        public string? Motivo { get; set; }

        /// <summary>Cuándo (UTC).</summary>
        public DateTime FechaHora { get; set; } = DateTime.UtcNow;

        /// <summary>Quién. Null = lo hizo el sistema.</summary>
        public string? UsuarioId { get; set; }

        /// <summary>
        /// Stock del producto justo antes de este movimiento (null = "sin contar").
        /// No se guarda: lo completa el servicio para el historial ("Había 7, quedó 5").
        /// </summary>
        [NotMapped]
        public decimal? StockAntes { get; set; }

        /// <summary>Stock del producto después de este movimiento. No se guarda: es para el historial.</summary>
        [NotMapped]
        public decimal? StockDespues { get; set; }

        /// <summary>Lo que cuenta como "contado": desde el primer ingreso o conteo, el stock se conoce.</summary>
        public static bool Cuenta(TipoMovimientoStock tipo) => tipo is TipoMovimientoStock.Ingreso or TipoMovimientoStock.Ajuste;
    }
}
