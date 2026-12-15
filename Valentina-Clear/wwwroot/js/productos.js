// productos.js - Pantalla Productos: formulario de producto y modales de Categorías y Marcas.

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
// Producto (F-10): un solo formulario para cargar y editar
// ==============================
(function () {
    const modal = document.getElementById("modalProducto");
    const form = document.getElementById("formProducto");
    if (!modal || !form) return;

    const $ = (id) => document.getElementById(id);
    const nombre = $("prodNombre");
    const categoria = $("prodCategoria");
    const marca = $("prodMarca");
    const cantidad = $("prodTamanoCantidad");
    const unidad = $("prodTamanoUnidad");
    const sugerido = $("prodNombreSugerido");
    const sugeridoTexto = $("prodNombreSugeridoTexto");
    const aviso = $("prodNombreAviso");
    const guardar = $("prodGuardar");

    // Para comparar sin mayúsculas ni acentos (igual que el servidor)
    const normalizar = (t) => (t || "").normalize("NFD").replace(/[̀-ͯ]/g, "").trim().toLowerCase();

    // ---------- Abrir: nuevo o editar ----------
    let nombreAvisado = null; // nombre repetido que ya se le mostró a la usuaria

    modal.addEventListener("show.bs.modal", (event) => {
        const btn = event.relatedTarget;
        const editar = btn && btn.getAttribute("data-modo") === "editar";
        const dato = (k) => (editar ? btn.getAttribute("data-" + k) : "") || "";

        form.reset();
        form.action = editar ? form.dataset.urlEditar : form.dataset.urlCrear;
        $("modalProductoTitulo").textContent = editar ? "Editar producto" : "Nuevo producto";

        $("prodId").value = dato("id");
        nombre.value = dato("nombre");
        categoria.value = dato("categoria");
        marca.value = dato("marca");
        cantidad.value = dato("tamanocantidad");
        unidad.value = dato("tamanounidad");
        $("prodCodigoBarra").value = dato("codigobarra");
        $("prodPrecioVenta").value = dato("precioventa");
        $("prodCosto").value = dato("costo");

        nombreAvisado = null;
        ocultarAviso();
        actualizarNuevas();
        actualizarSugerido();
    });

    modal.addEventListener("shown.bs.modal", () => nombre.focus());

    // ---------- "Se va a crear la categoría / marca nueva" ----------
    // Las listas se leen cada vez: se actualizan sin recargar la pantalla (parcial.js).
    const inactivasDe = (listaId) => { try { return JSON.parse($(listaId)?.dataset.inactivas || "[]"); } catch { return []; } };

    function marcarNueva(input, listaId, hintId, tipo) {
        const hint = $(hintId);
        const valor = input.value.trim();
        const igual = (n) => normalizar(n) === normalizar(valor);
        const activa = Array.from(document.querySelectorAll(`#${listaId} option`)).some((o) => igual(o.value));
        const desactivada = inactivasDe(listaId).some(igual);

        if (!valor || activa) {
            hint.classList.add("d-none");
            return;
        }

        // Si existe pero está desactivada, se usa esa (no se crea otra): se avisa tal cual.
        hint.textContent = desactivada
            ? `La ${tipo} "${valor}" ya existe, pero está desactivada. El producto va a quedar en ella.`
            : `Se va a crear la ${tipo} nueva "${valor}" al guardar.`;
        hint.classList.toggle("text-primary", !desactivada);
        hint.classList.toggle("text-warning-emphasis", desactivada);
        hint.classList.remove("d-none");
    }

    function actualizarNuevas() {
        marcarNueva(categoria, "dlCategorias", "prodCategoriaNueva", "categoría");
        marcarNueva(marca, "dlMarcas", "prodMarcaNueva", "marca");
    }

    categoria.addEventListener("input", actualizarNuevas);
    marca.addEventListener("input", actualizarNuevas);

    // ---------- Nombre sugerido con marca y tamaño ----------
    function textoTamano() {
        const c = Number(cantidad.value);
        if (!cantidad.value || !isFinite(c) || c <= 0 || !unidad.value) return "";
        const n = c.toString().replace(".", ",");
        return unidad.value === "Unidad" ? `x ${n}` : `${n} ${unidad.value}`;
    }

    function calcularSugerido() {
        const actual = nombre.value.trim();
        const partes = [actual];
        const m = marca.value.trim();
        const t = textoTamano();

        if (m && !normalizar(actual).includes(normalizar(m))) partes.push(m);
        if (t && !normalizar(actual).includes(normalizar(t))) partes.push(t);

        return partes.filter(Boolean).join(" ");
    }

    function actualizarSugerido() {
        const s = calcularSugerido();
        if (s && s !== nombre.value.trim()) {
            sugeridoTexto.textContent = s;
            sugerido.classList.remove("d-none");
        } else {
            sugerido.classList.add("d-none");
        }
    }

    $("prodUsarSugerido").addEventListener("click", () => {
        nombre.value = calcularSugerido();
        actualizarSugerido();
        revisarRepetido();
        nombre.focus();
    });

    [marca, cantidad].forEach((el) => el.addEventListener("input", actualizarSugerido));
    unidad.addEventListener("change", actualizarSugerido);

    // ---------- Aviso de nombre repetido (no bloquea) ----------
    function ocultarAviso() {
        aviso.classList.add("d-none");
        aviso.textContent = "";
        guardar.textContent = "Guardar";
    }

    async function buscarRepetido() {
        const n = nombre.value.trim();
        if (!n) return null;
        const url = `${form.dataset.urlRepetido}?nombre=${encodeURIComponent(n)}&id=${encodeURIComponent($("prodId").value)}`;
        try {
            const res = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
            if (!res.ok) return null;
            return (await res.json()).repetido || null;
        } catch {
            return null; // sin conexión: el aviso no bloquea, así que se sigue
        }
    }

    function mostrarAviso(repetido) {
        aviso.textContent = `Ya hay un producto que se llama "${repetido}". Revisá que no sea el mismo. Si es otro, podés guardarlo igual.`;
        aviso.classList.remove("d-none");
        guardar.textContent = "Guardar igual";
    }

    let timer = null;
    function revisarRepetido() {
        clearTimeout(timer);
        timer = setTimeout(async () => {
            const repetido = await buscarRepetido();
            if (repetido) {
                nombreAvisado = normalizar(nombre.value);
                mostrarAviso(repetido);
            } else {
                nombreAvisado = null;
                ocultarAviso();
            }
        }, 350);
    }

    nombre.addEventListener("input", () => {
        actualizarSugerido();
        revisarRepetido();
    });

    // Antes de guardar: si el nombre está repetido y todavía no se avisó, se avisa y se espera
    // a que toque "Guardar igual".
    // Si no está repetido, se vuelve a enviar con requestSubmit (no submit), para que lo guarde parcial.js
    // sin recargar la pantalla.
    let revisado = false;
    form.addEventListener("submit", async (e) => {
        if (revisado) { revisado = false; return; }
        if (nombreAvisado !== null && nombreAvisado === normalizar(nombre.value)) return; // ya avisado

        e.preventDefault();
        clearTimeout(timer);
        const repetido = await buscarRepetido();
        if (repetido) {
            nombreAvisado = normalizar(nombre.value);
            mostrarAviso(repetido);
            return;
        }
        revisado = true;
        form.requestSubmit();
    });
})();


// ==============================
// Cambio rápido de precio y costo (F-08 / F-04)
// ==============================
(function () {
    const modal = document.getElementById("modalPrecio");
    if (!modal) return;

    const $ = (id) => document.getElementById(id);
    const precio = $("precioPrecioVenta");
    const costo = $("precioCosto");
    const diferencia = $("precioDiferencia");
    const pesos = (n) => "$" + n.toLocaleString("es-AR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    function mostrarDiferencia() {
        const p = parseFloat(precio.value);
        const c = parseFloat(costo.value);
        if (!isFinite(p) || !isFinite(c)) {
            diferencia.textContent = costo.value === "" ? "Sin costo: no se puede calcular cuánto deja." : "";
            diferencia.className = "text-muted";
            return;
        }
        const d = p - c;
        diferencia.textContent = d < 0 ? `Se vende a pérdida: pierde ${pesos(-d)} por unidad.` : `Deja ${pesos(d)} por unidad.`;
        diferencia.className = d < 0 ? "text-danger fw-semibold" : "text-success fw-semibold";
    }

    modal.addEventListener("show.bs.modal", (event) => {
        const btn = event.relatedTarget;
        if (!btn) return;
        $("precioId").value = btn.getAttribute("data-id") || "";
        $("precioProductoNombre").textContent = btn.getAttribute("data-nombre") || "";
        precio.value = btn.getAttribute("data-precioventa") || "";
        costo.value = btn.getAttribute("data-costo") || "";
        mostrarDiferencia();
    });

    modal.addEventListener("shown.bs.modal", () => { precio.focus(); precio.select(); });
    precio.addEventListener("input", mostrarDiferencia);
    costo.addEventListener("input", mostrarDiferencia);
})();

// Formulario de producto: muestra en vivo cuánto deja (F-04).
(function () {
    const precio = document.getElementById("prodPrecioVenta");
    const costo = document.getElementById("prodCosto");
    const salida = document.getElementById("prodDiferencia");
    const modal = document.getElementById("productoModal") || precio?.closest(".modal");
    if (!precio || !costo || !salida) return;

    const textoVacio = salida.textContent;
    const pesos = (n) => "$" + n.toLocaleString("es-AR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    function mostrar() {
        const p = parseFloat(precio.value);
        const c = parseFloat(costo.value);
        if (!isFinite(p) || !isFinite(c)) {
            salida.textContent = textoVacio;
            salida.className = "form-text";
            return;
        }
        const d = p - c;
        salida.textContent = d < 0 ? `Se vende a pérdida: pierde ${pesos(-d)} por unidad.` : `Deja ${pesos(d)} por unidad.`;
        salida.className = "form-text fw-semibold " + (d < 0 ? "text-danger" : "text-success");
    }

    precio.addEventListener("input", mostrar);
    costo.addEventListener("input", mostrar);
    modal?.addEventListener("shown.bs.modal", mostrar);
})();
