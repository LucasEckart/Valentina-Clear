using System.Globalization;

namespace Valentina_Clear.Infrastructure
{
    /// <summary>
    /// Formato argentino para mostrar números en pantalla: "$1.499,50", "0,5".
    /// Usa la cultura es-AR de forma explícita, así no depende de cómo esté configurado el servidor.
    /// </summary>
    public static class Formato
    {
        public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

        /// <summary>Monto en pesos, con separador de miles y dos decimales: "$1.499,50"; negativo, "-$150,00".</summary>
        public static string Pesos(decimal monto)
            => (monto < 0 ? "-$" : "$") + Math.Abs(monto).ToString("N2", Cultura);

        /// <summary>Monto en pesos, o "-" si no está cargado.</summary>
        public static string Pesos(decimal? monto) => monto.HasValue ? Pesos(monto.Value) : "-";

        /// <summary>Cantidad sin ceros de más: "2", "0,5", "1,25".</summary>
        public static string Cantidad(decimal cantidad) => cantidad.ToString("0.###", Cultura);

        public const string SinContar = "Sin contar";

        /// <summary>F-06: stock de un producto. Null = todavía no se contó ni ingresó mercadería.</summary>
        public static string Stock(decimal? stock) => stock.HasValue ? Cantidad(stock.Value) : SinContar;
    }
}
