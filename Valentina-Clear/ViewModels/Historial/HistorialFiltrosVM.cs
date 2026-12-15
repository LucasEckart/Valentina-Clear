namespace Valentina_Clear.ViewModels.Historial
{
    /// <summary>Grupos del filtro "Tipo" de la pantalla de historial.</summary>
    public enum GrupoHistorial
    {
        Ventas = 1,
        Productos = 2,
        CategoriasYMarcas = 3,
        Clientes = 4,
        Usuarios = 5,
        Otros = 6,
        Stock = 7
    }

    /// <summary>Grupos del filtro "Acción" (F-03: filtro por tipo de acción).</summary>
    public enum AccionFiltro
    {
        Altas = 1,          // creó / confirmó una venta
        Cambios = 2,
        Anulaciones = 3,    // anuló / volvió a confirmar una venta
        Activaciones = 4    // activó / desactivó
    }

    public class HistorialFiltrosVM
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }

        /// <summary>Id de la cuenta, o <see cref="Sistema"/> para lo que hizo el sistema.</summary>
        public string? Cuenta { get; set; }

        public GrupoHistorial? Grupo { get; set; }

        public AccionFiltro? Accion { get; set; }

        public const string Sistema = "sistema";

        public bool HayFiltros => Desde.HasValue || Hasta.HasValue || !string.IsNullOrEmpty(Cuenta) || Grupo.HasValue || Accion.HasValue;
    }
}
