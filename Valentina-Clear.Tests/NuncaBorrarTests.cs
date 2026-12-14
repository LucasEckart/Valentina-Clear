using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace Valentina_Clear.Tests
{
    /// <summary>
    /// Regla de CLAUDE.md: "Nunca se borra nada de verdad". Solo se activa y desactiva
    /// (las ventas se anulan). Ningún servicio ni pantalla ofrece borrar.
    /// </summary>
    public class NuncaBorrarTests
    {
        private static readonly Assembly App = typeof(Program).Assembly;

        private static bool PareceBorrar(string nombre) =>
            nombre.Contains("Elimin") || nombre.Contains("Delete") || nombre.Contains("Borr") || nombre.Contains("Remove");

        [Fact]
        public void Ningun_servicio_tiene_metodos_para_borrar()
        {
            var culpables = App.GetTypes()
                .Where(t => t.IsInterface && t.Namespace?.StartsWith("Valentina_Clear.Application.Servicios") == true)
                .SelectMany(t => t.GetMethods().Select(m => $"{t.Name}.{m.Name}"))
                .Where(PareceBorrar)
                .ToList();

            Assert.Empty(culpables);
        }

        [Fact]
        public void Ningun_controller_tiene_acciones_para_borrar()
        {
            var culpables = App.GetTypes()
                .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract)
                .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                    .Select(m => $"{t.Name}.{m.Name}"))
                .Where(PareceBorrar)
                .ToList();

            Assert.Empty(culpables);
        }
    }
}
