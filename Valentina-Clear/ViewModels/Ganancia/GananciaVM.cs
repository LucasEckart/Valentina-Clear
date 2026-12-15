namespace Valentina_Clear.ViewModels.Ganancia
{
    /// <summary>Períodos rápidos de la pantalla Ganancia.</summary>
    public enum PeriodoGanancia
    {
        Hoy = 1,
        Semana = 2,
        Mes = 3,
        Fechas = 4
    }

    /// <summary>Cómo se ordena la tabla "Por producto" de la pantalla Ganancia.</summary>
    public enum OrdenGanancia
    {
        /// <summary>De mayor a menor ganancia (el de siempre).</summary>
        Ganancia = 1,
        /// <summary>De lo que más se vendió (cantidad) a lo que menos.</summary>
        Cantidad = 2,
        /// <summary>De mayor a menor total vendido (plata cobrada).</summary>
        Vendido = 3
    }

    /// <summary>F-05: ganancia por producto en un período.</summary>
    public class GananciaVM
    {
        public PeriodoGanancia Periodo { get; set; } = PeriodoGanancia.Mes;
        public OrdenGanancia Orden { get; set; } = OrdenGanancia.Ganancia;

        /// <summary>Días (hora argentina) del período, inclusive.</summary>
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }

        /// <summary>"Este mes (del 01/12/2026 al 14/12/2026)".</summary>
        public string TextoPeriodo { get; set; } = "";

        public decimal TotalVendido { get; set; }
        public decimal Ganancia { get; set; }
        public int ItemsSinCosto { get; set; }

        /// <summary>Según Orden. Por ganancia, los que no tienen ninguna venta con costo van al final.</summary>
        public List<GananciaProductoVM> Productos { get; set; } = new();
    }

    public class GananciaProductoVM
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = "";
        public decimal Cantidad { get; set; }
        public decimal Vendido { get; set; }

        /// <summary>Costo y ganancia de lo vendido con costo. Null si nada tenía costo.</summary>
        public decimal? Costo { get; set; }
        public decimal? Ganancia { get; set; }

        /// <summary>Veces que se vendió sin costo (no se cuentan).</summary>
        public int ItemsSinCosto { get; set; }
    }
}
