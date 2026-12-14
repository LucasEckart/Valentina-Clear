using Valentina_Clear.Infrastructure.Historial;
using Valentina_Clear.Models.Entidades;
using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Application.Servicios.Historial
{
    /// <summary>
    /// F-03: convierte un registro del historial en texto del negocio.
    /// "Cambió el precio de Lavandina Ayudín 1 L de $1.200,00 a $1.350,00".
    /// </summary>
    public static class FrasesHistorial
    {
        public const string Vacio = "(vacío)";

        /// <summary>Campos que forman el nombre que ya aparece en la frase ("Creó el cliente Gómez, Ana").</summary>
        private static readonly string[] CamposDelNombre = { "Nombre", "Apellido", "Usuario" };

        /// <summary>Nombre del tipo, para la etiqueta de cada línea.</summary>
        public static string Tipo(TipoRegistro tipo) => tipo switch
        {
            TipoRegistro.Venta => "Venta",
            TipoRegistro.Producto => "Producto",
            TipoRegistro.Categoria => "Categoría",
            TipoRegistro.Marca => "Marca",
            TipoRegistro.Cliente => "Cliente",
            TipoRegistro.Usuario => "Cuenta",
            TipoRegistro.Local => "Local",
            TipoRegistro.TipoVenta => "Tipo de venta",
            TipoRegistro.MedioPago => "Medio de pago",
            _ => tipo.ToString()
        };

        private static string ConArticulo(TipoRegistro tipo) => tipo switch
        {
            TipoRegistro.Venta => "la venta",
            TipoRegistro.Producto => "el producto",
            TipoRegistro.Categoria => "la categoría",
            TipoRegistro.Marca => "la marca",
            TipoRegistro.Cliente => "el cliente",
            TipoRegistro.Usuario => "la cuenta",
            TipoRegistro.Local => "el local",
            TipoRegistro.TipoVenta => "el tipo de venta",
            TipoRegistro.MedioPago => "el medio de pago",
            _ => tipo.ToString()
        };

        public static string Frase(RegistroHistorial r)
        {
            var cosa = $"{ConArticulo(r.Tipo)} {r.EntidadNombre}";

            switch (r.Accion)
            {
                case AccionHistorial.Alta when r.Tipo == TipoRegistro.Venta:
                    var total = r.Cambios.FirstOrDefault(c => c.Campo == ReglasHistorial.CampoTotal)?.Despues;
                    return $"Confirmó la venta {r.EntidadNombre}" + (total != null ? $" por {total}" : "");

                case AccionHistorial.Alta: return $"Creó {cosa}";
                case AccionHistorial.Activacion: return $"Activó {cosa}";
                case AccionHistorial.Desactivacion: return $"Desactivó {cosa}";
                case AccionHistorial.Anulacion: return $"Anuló {cosa}";
                case AccionHistorial.Reconfirmacion: return $"Volvió a confirmar {cosa}";
                case AccionHistorial.Baja: return $"Borró {cosa}";
            }

            // Cambio: si es un solo campo, entra todo en la frase.
            if (r.Cambios.Count == 1)
            {
                var c = r.Cambios[0];
                if (c.Campo == ReglasHistorial.CampoContrasena)
                    return $"Cambió la contraseña de {cosa}";

                return $"Cambió {ReglasHistorial.ConArticulo(c.Campo)} de {r.EntidadNombre} de {Valor(c.Antes)} a {Valor(c.Despues)}";
            }

            return $"Cambió {cosa}";
        }

        /// <summary>Los campos que no entran en la frase, uno por línea.</summary>
        public static List<string> Detalle(RegistroHistorial r)
        {
            switch (r.Accion)
            {
                case AccionHistorial.Alta:
                    // Sin repetir lo que ya dice la frase: el total de la venta y el nombre de lo creado.
                    return r.Cambios
                        .Where(c => !(r.Tipo == TipoRegistro.Venta && c.Campo == ReglasHistorial.CampoTotal))
                        .Where(c => !(CamposDelNombre.Contains(c.Campo) && c.Despues != null && r.EntidadNombre.Contains(c.Despues)))
                        .Select(c => $"{c.Campo}: {Valor(c.Despues)}")
                        .ToList();

                case AccionHistorial.Baja:
                    return r.Cambios.Select(c => $"{c.Campo}: {Valor(c.Antes)}").ToList();

                case AccionHistorial.Cambio when r.Cambios.Count == 1:
                    return new List<string>();

                default:
                    return r.Cambios.Select(Linea).ToList();
            }
        }

        private static string Linea(CambioCampo c)
            => c.Campo == ReglasHistorial.CampoContrasena
                ? $"{c.Campo}: {ReglasHistorial.ContrasenaCambiada}"
                : $"{c.Campo}: {Valor(c.Antes)} → {Valor(c.Despues)}";

        private static string Valor(string? v) => string.IsNullOrEmpty(v) ? Vacio : v;
    }
}
