using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace Valentina_Clear.ViewModels.Ventas
{
    public class VentasIndexVM
    {
        public VentasFiltrosVM Filtros { get; set; } = new();
        public VentasTableVM Table { get; set; } = new();
        public VentasKPIVM Kpis { get; set; } = new();


        public bool IsAdmin { get; set; }
        public List<SelectListItem> Locales { get; set; } = new();
    }


}
