namespace Valentina_Clear.ViewModels.Ventas
{
    public class ConfirmarVentaVM
    {
        public int TipoVentaId { get; set; }
        public int MedioPagoId { get; set; }

        public int? ClienteId { get; set; }
        public string? Observacion { get; set; }

        public List<ConfirmarVentaItemVM> Items { get; set; } = new();
    }
}
