using Valentina_Clear.Models.Enums;

namespace Valentina_Clear.Models.Entidades
{
    /// <summary>
    /// F-03: un registro del historial. Solo se inserta: nunca se modifica ni se borra
    /// (lo impiden AppDbContext y un trigger de la base).
    /// Lo escribe AppDbContext al guardar, en la misma transacción que el cambio (ver Infrastructure/Historial).
    /// Los nombres se copian al registro, así se sigue leyendo aunque después cambie lo que nombra.
    /// </summary>
    public class RegistroHistorial
    {
        public long Id { get; set; }

        /// <summary>Cuándo (UTC).</summary>
        public DateTime FechaHora { get; set; }

        /// <summary>Quién. Null = lo hizo el sistema (por ejemplo, la carga inicial al arrancar).</summary>
        public string? UsuarioId { get; set; }
        public string UsuarioNombre { get; set; } = null!;

        public TipoRegistro Tipo { get; set; }
        public AccionHistorial Accion { get; set; }

        /// <summary>Sobre qué: su Id y su nombre en ese momento ("Lavandina Ayudín 1 L", "vc-012").</summary>
        public string EntidadId { get; set; } = null!;
        public string EntidadNombre { get; set; } = null!;

        /// <summary>Cómo estaba antes y cómo quedó, campo por campo, ya en texto del negocio.</summary>
        public List<CambioCampo> Cambios { get; set; } = new();
    }

    /// <summary>Un campo que cambió: "Precio", de "$1.200,00" a "$1.350,00". Null = vacío.</summary>
    public class CambioCampo
    {
        public string Campo { get; set; } = null!;
        public string? Antes { get; set; }
        public string? Despues { get; set; }
    }
}
