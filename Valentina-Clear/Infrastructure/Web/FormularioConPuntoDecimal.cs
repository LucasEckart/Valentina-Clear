using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Valentina_Clear.Infrastructure.Web
{
    /// <summary>
    /// La app muestra todo en es-AR (coma decimal), pero los campos numéricos del navegador
    /// (input type="number") siempre envían el número con punto: "1499.5".
    /// Sin esto, con la cultura es-AR el punto se leería como separador de miles y 1499.5 pasaría a ser 14995.
    /// Por eso los formularios se leen siempre con cultura invariante (punto decimal).
    /// Se agrega primero, así gana sobre el lector de formularios estándar.
    /// </summary>
    public sealed class FormularioConPuntoDecimal : IValueProviderFactory
    {
        public async Task CreateValueProviderAsync(ValueProviderFactoryContext context)
        {
            var request = context.ActionContext.HttpContext.Request;
            if (!request.HasFormContentType) return;

            var form = await request.ReadFormAsync();
            context.ValueProviders.Add(new FormValueProvider(BindingSource.Form, form, CultureInfo.InvariantCulture));
        }
    }
}
