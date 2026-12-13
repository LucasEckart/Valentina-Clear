namespace Valentina_Clear.Infrastructure
{
    /// <summary>
    /// La base guarda todas las fechas en UTC (timestamptz en Postgres).
    /// Este helper convierte entre UTC y la hora de Argentina para filtros y pantallas.
    /// </summary>
    public static class Fechas
    {
        private static readonly TimeZoneInfo ZonaArgentina = ResolverZona();

        private static TimeZoneInfo ResolverZona()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires"); }
            catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time"); }
        }

        /// <summary>Fecha/hora UTC (de la base) → hora local argentina, para mostrar.</summary>
        public static DateTime ALocal(DateTime utc)
            => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), ZonaArgentina);

        /// <summary>Día calendario argentino → instante UTC en que empieza ese día.</summary>
        public static DateTime InicioDiaUtc(DateTime fechaLocal)
            => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(fechaLocal.Date, DateTimeKind.Unspecified), ZonaArgentina);

        /// <summary>Fecha de hoy en Argentina.</summary>
        public static DateTime HoyLocal()
            => ALocal(DateTime.UtcNow).Date;
    }
}
