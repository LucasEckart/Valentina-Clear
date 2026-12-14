namespace Valentina_Clear.ViewModels.Historial
{
    public class HistorialRowVM
    {
        /// <summary>UTC (se muestra con Fechas.ALocal).</summary>
        public DateTime FechaHora { get; set; }
        public string Cuenta { get; set; } = "";

        /// <summary>"Producto", "Venta", "Cuenta"…</summary>
        public string Tipo { get; set; } = "";

        /// <summary>"Cambió el precio de Lavandina Ayudín 1 L de $1.200,00 a $1.350,00".</summary>
        public string Frase { get; set; } = "";

        /// <summary>Los campos, uno por línea, cuando no entran en la frase.</summary>
        public List<string> Detalle { get; set; } = new();
    }
}
