using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Valentina_Clear.Application.Servicios;

namespace Valentina_Clear.Infrastructure.Web
{
    /// <summary>
    /// Manejo único de errores de los controllers.
    /// - ReglaNegocioException: el mensaje se muestra a la usuaria.
    ///   Pedido AJAX → 400 con el mensaje. Formulario → TempData["Error"] y vuelta a la página anterior.
    /// - Cualquier otra excepción: se registra en el log. Pedido AJAX → 500 con un mensaje genérico.
    ///   Formulario → la maneja el pipeline (página /Error).
    /// </summary>
    public class ManejoErroresFilter : IExceptionFilter
    {
        public const string MensajeInesperado = "Ocurrió un error inesperado. Probá de nuevo.";

        private readonly ITempDataDictionaryFactory _tempData;
        private readonly ILogger<ManejoErroresFilter> _logger;

        public ManejoErroresFilter(ITempDataDictionaryFactory tempData, ILogger<ManejoErroresFilter> logger)
        {
            _tempData = tempData;
            _logger = logger;
        }

        public void OnException(ExceptionContext context)
        {
            var http = context.HttpContext;
            var esAjax = EsAjax(http.Request);

            if (context.Exception is ReglaNegocioException regla)
            {
                if (esAjax)
                {
                    context.Result = new ContentResult
                    {
                        StatusCode = StatusCodes.Status400BadRequest,
                        Content = regla.Message,
                        ContentType = "text/plain; charset=utf-8"
                    };
                }
                else
                {
                    _tempData.GetTempData(http)["Error"] = regla.Message;
                    context.Result = new LocalRedirectResult(UrlDeVuelta(http.Request));
                }

                context.ExceptionHandled = true;
                return;
            }

            _logger.LogError(context.Exception, "Error inesperado en {Path}", http.Request.Path);

            if (esAjax)
            {
                context.Result = new ContentResult
                {
                    StatusCode = StatusCodes.Status500InternalServerError,
                    Content = MensajeInesperado,
                    ContentType = "text/plain; charset=utf-8"
                };
                context.ExceptionHandled = true;
            }
        }

        /// <summary>
        /// fetch() manda Accept "*/*"; un formulario o una navegación del navegador manda "text/html".
        /// </summary>
        private static bool EsAjax(HttpRequest request)
        {
            if (request.Headers.XRequestedWith == "XMLHttpRequest") return true;
            var accept = request.Headers.Accept.ToString();
            return !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private static string UrlDeVuelta(HttpRequest request)
        {
            if (Uri.TryCreate(request.Headers.Referer.ToString(), UriKind.Absolute, out var referer)
                && string.Equals(referer.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase))
            {
                return referer.PathAndQuery;
            }

            return "/";
        }
    }
}
