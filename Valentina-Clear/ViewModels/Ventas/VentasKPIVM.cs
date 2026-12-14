namespace Valentina_Clear.ViewModels.Ventas
{
    /// <summary>
    /// Números de arriba de Ventas, del período filtrado (sin fechas: hoy). Solo ventas confirmadas.
    /// </summary>
    public class VentasKPIVM
    {
        /// <summary>"Hoy", "Del 01/12/2026 al 14/12/2026"…</summary>
        public string Periodo { get; set; } = "Hoy";

        public int CantidadVentas { get; set; }
        public decimal Total { get; set; }
        public decimal PromedioPorVenta { get; set; }

        /// <summary>F-05: ganancia de los productos vendidos con costo.</summary>
        public decimal Ganancia { get; set; }

        /// <summary>Productos vendidos sin costo: no se cuentan en la ganancia.</summary>
        public int ItemsSinCosto { get; set; }
    }
}
