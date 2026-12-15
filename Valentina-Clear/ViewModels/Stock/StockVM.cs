using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels.Stock
{
    /// <summary>F-06: pantalla de stock de un producto (cuánto hay, mínimo y movimientos).</summary>
    public class StockProductoVM
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = "";
        public bool Activo { get; set; }

        /// <summary>Null = "sin contar": todavía no se contó ni ingresó mercadería.</summary>
        public decimal? Stock { get; set; }
        public decimal? StockMinimo { get; set; }

        /// <summary>Igual que la lista "Para reponer": los inactivos nunca avisan (F-07).</summary>
        public bool ParaReponer => Activo && Stock.HasValue && StockMinimo.HasValue && Stock <= StockMinimo;

        public List<MovimientoRowVM> Movimientos { get; set; } = new();
        public PagerVM Pager { get; set; } = new();
    }

    public class MovimientoRowVM
    {
        public DateTime FechaHora { get; set; }

        /// <summary>"Ingreso de mercadería", "Venta vc-012", "Anuló la venta vc-012", "Conteo"…</summary>
        public string Que { get; set; } = "";
        public string? Motivo { get; set; }
        public int? VentaId { get; set; }

        /// <summary>Con signo: +10, -3.</summary>
        public decimal Cantidad { get; set; }

        /// <summary>Cómo quedó el stock después. Null = todavía sin contar.</summary>
        public decimal? Quedo { get; set; }

        public string Cuenta { get; set; } = "";
    }

    /// <summary>F-07: lo que está en el mínimo o por debajo, lo más urgente primero.</summary>
    public class ParaReponerVM
    {
        /// <summary>Los de la página actual.</summary>
        public List<ParaReponerRowVM> Productos { get; set; } = new();
        public PagerVM Pager { get; set; } = new();
    }

    public class ParaReponerRowVM
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = "";
        public decimal Stock { get; set; }
        public decimal StockMinimo { get; set; }
    }
}
