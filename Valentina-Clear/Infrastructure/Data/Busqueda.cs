using System.Globalization;
using System.Text;

namespace Valentina_Clear.Infrastructure.Data
{
    /// <summary>
    /// Arma patrones para EF.Functions.ILike(EF.Functions.Unaccent(columna), patron).
    /// En Postgres las comparaciones distinguen mayúsculas y tildes; con ILIKE + unaccent
    /// "ayudin" encuentra "Ayudín", igual que pasaba en SQL Server.
    /// </summary>
    public static class Busqueda
    {
        /// <summary>Patrón "contiene": %texto%.</summary>
        public static string Contiene(string texto) => "%" + Normalizar(texto) + "%";

        /// <summary>Patrón de igualdad (sin comodines), para chequear duplicados.</summary>
        public static string Igual(string texto) => Normalizar(texto);

        private static string Normalizar(string texto)
        {
            var sinTildes = QuitarTildes(texto.Trim());

            // Escapar comodines de LIKE para que se busquen literalmente
            return sinTildes
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }

        private static string QuitarTildes(string s)
        {
            var descompuesto = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
