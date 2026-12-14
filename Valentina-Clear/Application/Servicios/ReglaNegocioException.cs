namespace Valentina_Clear.Application.Servicios
{
    /// <summary>
    /// Error esperado del negocio (dato inválido, duplicado, algo que no se puede hacer).
    /// Su mensaje se le muestra tal cual a la usuaria, así que tiene que estar escrito
    /// en lenguaje del negocio. Cualquier otra excepción es un error inesperado y nunca
    /// se muestra su mensaje.
    /// </summary>
    public class ReglaNegocioException : Exception
    {
        public ReglaNegocioException(string mensaje) : base(mensaje) { }
    }
}
