using Microsoft.AspNetCore.Mvc;

namespace Valentina_Clear.Controllers
{
    /// <summary>
    /// Los formularios de Productos (productos, categorías y marcas) vuelven con un mensaje de éxito
    /// a donde estaban: misma pestaña, página y filtros (el formulario manda returnUrl; ver parcial.js).
    /// Sin returnUrl, vuelven a la primera página de la pestaña.
    /// Los errores de negocio los maneja ManejoErroresFilter.
    /// </summary>
    internal static class ProductosRedirect
    {
        public static IActionResult VolverAProductos(this Controller controller, string returnTab, string mensaje)
        {
            controller.TempData["Success"] = mensaje;

            var returnUrl = controller.Request.HasFormContentType ? controller.Request.Form["returnUrl"].ToString() : null;
            if (!string.IsNullOrEmpty(returnUrl)
                && controller.Url.IsLocalUrl(returnUrl)
                && returnUrl.StartsWith("/Productos", StringComparison.OrdinalIgnoreCase))
            {
                return controller.LocalRedirect(returnUrl);
            }

            return controller.RedirectToAction("Index", "Productos", new { tab = returnTab });
        }
    }
}
