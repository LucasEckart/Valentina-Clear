namespace Valentina_Clear.Models.Enums
{
    /// <summary>F-06: de dónde sale un movimiento de stock.</summary>
    public enum TipoMovimientoStock
    {
        /// <summary>Ingreso de mercadería, cargado a mano. Suma.</summary>
        Ingreso = 1,

        /// <summary>Venta confirmada. Descuenta.</summary>
        Venta = 2,

        /// <summary>Venta anulada. Devuelve lo que la venta descontó.</summary>
        Anulacion = 3,

        /// <summary>Venta anulada que se vuelve a confirmar. Descuenta otra vez.</summary>
        Reconfirmacion = 4,

        /// <summary>Corrección contra un conteo real ("Contar"), con motivo obligatorio. Suma o resta la diferencia.</summary>
        Ajuste = 5
    }
}
