// stock.js - Pantallas de stock (F-06) y "Para reponer" (F-07).
// La ventana "Ingresó mercadería" se abre desde un botón con data-id y data-nombre del producto.
// Se escucha desde el documento: las ventanas "Contar" y "Mínimo" se reemplazan al actualizar la pantalla
// sin recargarla (parcial.js), y los eventos de Bootstrap suben hasta acá.
(function () {
    const enfocar = { modalIngreso: "ingresoCantidad", modalAjuste: "ajusteHay", modalMinimo: "minimoValor" };

    document.addEventListener("show.bs.modal", (ev) => {
        if (ev.target.id !== "modalIngreso") return;
        const btn = ev.relatedTarget;
        if (!btn) return;
        document.getElementById("ingresoProductoId").value = btn.dataset.id || "";
        document.getElementById("ingresoProductoNombre").textContent = btn.dataset.nombre || "";
        document.getElementById("ingresoCantidad").value = "";
        document.getElementById("ingresoNota").value = "";
    });

    // Al abrir una ventana, el foco va al número.
    document.addEventListener("shown.bs.modal", (ev) => {
        const campo = enfocar[ev.target.id];
        if (campo) document.getElementById(campo)?.focus();
    });
})();
