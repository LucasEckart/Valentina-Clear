// productos.js - Pantalla Productos: modales de Categorías, Marcas, Productos y Presentaciones.

// ==============================
// Categorías: Modales Edit + Color Sync
// ==============================
(function () {
    // 1) Wire del modal NUEVA categoría (si existe)
    //   - ids actuales: catColorPicker <-> catColorHex
    //   - preview opcional: catColorPreview (si lo agregaste)
    if (window.__vcColor) {
        window.__vcColor.wireColorSync("catColorPicker", "catColorHex", "catColorPreview");
    }

    // 2) Wire del modal EDITAR categoría (recomendado)
    //   - Estos IDs los definimos para que el edit funcione “en vivo”
    //   - Si no existen, simplemente no hace nada (no rompe)
    let editColorApi = null;
    if (window.__vcColor) {
        editColorApi = window.__vcColor.wireColorSync("catEditColorPicker", "catEditColorHex", "catEditColorPreview");
    }

    const editModal = document.getElementById("modalEditarCategoria");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("catEditId").value = btn.getAttribute("data-id") || "";
            document.getElementById("catEditNombre").value = btn.getAttribute("data-nombre") || "";
            document.getElementById("catEditDescripcion").value = btn.getAttribute("data-descripcion") || "";

            const colorHex = btn.getAttribute("data-colorhex") || "";

            // Setea el input hex
            const hexInput = document.getElementById("catEditColorHex");
            if (hexInput) hexInput.value = colorHex;

            // Setea picker + preview (si están)
            if (editColorApi) {
                editColorApi.set(colorHex);
            } else {
                // fallback: si no existe api (porque no están los ids), intentamos al menos setear el picker si existe
                const picker = document.getElementById("catEditColorPicker");
                if (picker && /^#([0-9A-Fa-f]{6})$/.test(colorHex)) {
                    picker.value = colorHex;
                    picker.dispatchEvent(new Event("input"));
                }
            }
        });
    }

})();


// ==============================
// Marcas: cargar datos en modales Edit
// ==============================
(function () {
    const editModal = document.getElementById("modalEditarMarca");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("marcaEditId").value = btn.getAttribute("data-id") || "";
            document.getElementById("marcaEditNombre").value = btn.getAttribute("data-nombre") || "";
        });
    }

})();


// ==============================
// ProductoBase: cargar datos en modales Edit
// ==============================
(function () {
    const editModal = document.getElementById("modalEditarProductoBase");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            const id = btn.getAttribute("data-id") || "";
            const nombre = btn.getAttribute("data-nombre") || "";
            const categoriaNombre = btn.getAttribute("data-categorianombre") || "";

            document.getElementById("pbEditId").value = id;
            document.getElementById("pbEditNombre").value = nombre;

            // Seleccionar la categoría por el texto (simple, MVP)
            const sel = document.getElementById("pbEditCategoriaId");
            if (sel) {
                for (const opt of sel.options) {
                    opt.selected = (opt.text === categoriaNombre);
                }
            }
        });
    }

})();

// ==============================
// SKUs: cargar datos en modales Edit
// ==============================
(function () {

    function setSelectValue(select, value) {
        if (!select) return;

        if (value === null || value === undefined || value === "") {
            select.value = "";
            select.dispatchEvent(new Event("change"));
            return;
        }

        select.value = value;

        if (select.value != value) {
            for (const opt of select.options) {
                if (opt.value == value) { opt.selected = true; break; }
            }
        }

        select.dispatchEvent(new Event("change"));
    }

    // ✅ Normaliza números AR sin romper decimales:
    // "2.500,50" -> 2500.50
    // "5,00"     -> 5
    // "5.00"     -> 5
    // "500"      -> 500
    function normalizeNumber(input) {
        const raw = (input ?? "").toString().trim();
        if (!raw) return NaN;

        // si tiene coma, usamos formato AR (punto miles, coma decimal)
        if (raw.includes(",")) {
            return Number(raw.replace(/\./g, "").replace(",", "."));
        }

        // si no tiene coma, asumimos punto decimal normal
        return Number(raw);
    }

    // ✅ Para que el input muestre "5" en vez de "5.00"
    function toCleanNumberString(n) {
        if (n === null || n === undefined) return "";
        const num = Number(n);
        if (!isFinite(num)) return "";
        // evita "5.00": devuelve "5" o "1.5"
        return num.toString();
    }

    const editModal = document.getElementById("modalEditarSku");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", function (event) {

            const modal = event.target;
            const btn = event.relatedTarget;
            if (!btn) return;

            modal.querySelector("#skuEditId").value =
                btn.getAttribute("data-id") || "";

            setSelectValue(
                modal.querySelector("#skuEditProductoBaseId"),
                btn.getAttribute("data-productobaseid")
            );

            setSelectValue(
                modal.querySelector("#skuEditMarcaId"),
                btn.getAttribute("data-marcaid")
            );

            // ✅ FIX: cargar tamaño como número "crudo", sin formateo
            const tamRaw = btn.getAttribute("data-tamanocantidad") || "";
            const tamNum = normalizeNumber(tamRaw);
            modal.querySelector("#skuEditTamanoCantidad").value =
                isFinite(tamNum) ? toCleanNumberString(tamNum) : "";

            // unidad (esto está ok)
            setSelectValue(
                modal.querySelector("#skuEditTamanoUnidad"),
                btn.getAttribute("data-tamanounidad")
            );

            modal.querySelector("#skuEditCodigoBarra").value =
                btn.getAttribute("data-codigobarra") || "";

            const precioRaw = btn.getAttribute("data-precioventa");
            // opcional: también lo normalizamos para que no quede "500000,00" raro si viene con coma
            const precioNum = normalizeNumber(precioRaw);
            modal.querySelector("#skuEditPrecioVenta").value =
                (!precioRaw || !isFinite(precioNum)) ? "" : toCleanNumberString(precioNum);
        });
    }


    // La edición se envía como formulario normal: el servidor vuelve a la pestaña con el mensaje.

})();


