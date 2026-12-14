using Microsoft.AspNetCore.Mvc;

namespace Valentina_Clear.Controllers
{
    /// <summary>
    /// Los formularios de Productos (categorías, marcas, productos, presentaciones)
    /// vuelven siempre a la misma pestaña con un mensaje de éxito.
    /// Los errores de negocio los maneja ManejoErroresFilter.
    /// </summary>
    internal static class ProductosRedirect
    {
        public static IActionResult VolverAProductos(this Controller controller, string returnTab, string mensaje)
        {
            controller.TempData["Success"] = mensaje;
            return controller.RedirectToAction("Index", "Productos", new { tab = returnTab });
        }
    }
}
