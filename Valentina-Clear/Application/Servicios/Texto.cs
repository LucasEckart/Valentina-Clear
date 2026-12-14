namespace Valentina_Clear.Application.Servicios
{
    /// <summary>Normalización de textos que llegan de formularios.</summary>
    public static class Texto
    {
        /// <summary>Recorta espacios; si queda vacío, lanza la regla con el mensaje dado.</summary>
        public static string Obligatorio(string? valor, string mensajeSiFalta)
        {
            var v = (valor ?? "").Trim();
            if (v.Length == 0) throw new ReglaNegocioException(mensajeSiFalta);
            return v;
        }

        /// <summary>Recorta espacios; si queda vacío, devuelve null.</summary>
        public static string? Opcional(string? valor)
            => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }
}
