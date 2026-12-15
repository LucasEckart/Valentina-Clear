using Valentina_Clear.ViewModels.Productos;

namespace Valentina_Clear.ViewModels
{
    /// <summary>
    /// Paginación única de todas las tablas (Views/Shared/_Paginador): primera, anterior, números, siguiente y última.
    /// Hay dos formas:
    /// - Con Url: enlaces comunes; parcial.js los sigue sin recargar la pantalla.
    /// - Con ClaseJs: botones con data-page, para las pantallas que cargan su tabla con su propio script
    ///   (Clientes, Locales, Ventas). Un botón apagado no se puede tocar.
    /// </summary>
    public class PaginadorVM
    {
        public PagerVM Pager { get; init; } = new();

        /// <summary>Dirección de una página, con los filtros de la pantalla.</summary>
        public Func<int, string>? Url { get; init; }

        /// <summary>Clase que busca el script de la pantalla (por ejemplo, "clientes-page").</summary>
        public string? ClaseJs { get; init; }

        /// <summary>Clases extra del contenedor (por ejemplo, "card-footer bg-white" o "mt-3").</summary>
        public string? Clase { get; init; }

        /// <summary>Para lectores de pantalla: "Páginas de productos".</summary>
        public string Etiqueta { get; init; } = "Páginas";

        /// <summary>Historial y movimientos van de lo más nuevo a lo más viejo: ahí los botones lo dicen así.</summary>
        public string TextoPrimera { get; init; } = "Primera";
        public string TextoAnterior { get; init; } = "Anterior";
        public string TextoSiguiente { get; init; } = "Siguiente";
        public string TextoUltima { get; init; } = "Última";

        public static PaginadorVM DeLoMasNuevo(PagerVM pager, Func<int, string> url, string etiqueta, string? clase = null) => new()
        {
            Pager = pager,
            Url = url,
            Etiqueta = etiqueta,
            Clase = clase,
            TextoPrimera = "Lo más nuevo",
            TextoAnterior = "Más nuevos",
            TextoSiguiente = "Más viejos",
            TextoUltima = "Lo más viejo"
        };
    }
}
