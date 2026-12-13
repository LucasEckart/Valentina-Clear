// site.js - Scripts para la interfaz administrativa (Valentina-Clear)
// Contiene handlers y utilidades organizadas por secciones:
//  - Sidebar (mobile)
//  - Util: sincronización de color (picker <-> hex <-> preview)
//  - Modales y helpers para: Categorías, Marcas, ProductoBase, SKUs
//  - Clientes: carga de tabla por AJAX, modales y operaciones (create/edit/delete/toggle)
//  - Locales: carga de tabla por AJAX, modales y operaciones (create/edit/delete/toggle)
// Cada bloque tiene una separación clara y una breve descripción para facilitar mantenimiento.


// ==============================
// Sidebar (mobile)
// ==============================
(function () {
    const sidebar = document.getElementById("sidebar");
    const overlay = document.getElementById("sidebarOverlay");
    const toggle = document.getElementById("sidebarToggle");

    if (!sidebar || !overlay || !toggle) return;

    function openSidebar() {
        sidebar.classList.add("show");
        overlay.classList.add("show");
    }

    function closeSidebar() {
        sidebar.classList.remove("show");
        overlay.classList.remove("show");
    }

    toggle.addEventListener("click", function () {
        const isOpen = sidebar.classList.contains("show");
        if (isOpen) closeSidebar();
        else openSidebar();
    });

    overlay.addEventListener("click", closeSidebar);

    // Cerrar al cambiar tamaño a desktop
    window.addEventListener("resize", function () {
        if (window.innerWidth >= 992) closeSidebar();
    });
})();


// ==============================
// Util: Sync Color (picker <-> hex <-> preview)
// ==============================
(function () {
    function isValidHex(v) {
        return /^#([0-9A-Fa-f]{6})$/.test(v);
    }

    // Wirea un set de inputs
    // pickerId: input type="color"
    // hexId:    input type="text"
    // previewId: elemento (span/div) que mostramos como swatch (opcional)
    function wireColorSync(pickerId, hexId, previewId) {
        const picker = document.getElementById(pickerId);
        const hex = document.getElementById(hexId);
        const preview = previewId ? document.getElementById(previewId) : null;

        if (!picker || !hex) return null;

        const setPreview = (value) => {
            if (!preview) return;
            const v = (value || "").trim();
            preview.style.background = v && isValidHex(v) ? v : "transparent";
        };

        // picker -> hex + preview
        picker.addEventListener("input", () => {
            hex.value = picker.value;
            setPreview(picker.value);
        });

        // hex -> picker + preview
        hex.addEventListener("input", () => {
            const v = hex.value.trim();
            if (isValidHex(v)) {
                picker.value = v;
                setPreview(v);
            } else {
                setPreview(""); // si está inválido, “apagamos” preview
            }
        });

        // Inicial
        const initial = hex.value.trim();
        if (isValidHex(initial)) {
            picker.value = initial;
            setPreview(initial);
        } else {
            setPreview("");
        }

        // helper para setear desde afuera al abrir modal
        return {
            set(valueOrNull) {
                const v = (valueOrNull || "").trim();
                hex.value = v;

                if (isValidHex(v)) {
                    picker.value = v;
                    // fuerza update de listeners y preview
                    picker.dispatchEvent(new Event("input"));
                } else {
                    // si no hay color, dejamos picker en default, y apagamos preview
                    picker.value = "#000000";
                    setPreview("");
                }
            }
        };
    }

    // Exponemos una mini “API” global para usar en modales
    window.__vcColor = { wireColorSync };
})();


// ==============================
// Categorías: Modales Edit/Delete + Color Sync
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

    const delModal = document.getElementById("modalEliminarCategoria");
    if (delModal) {
        delModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            const id = btn.getAttribute("data-id") || "";
            const nombre = btn.getAttribute("data-nombre") || "";

            document.getElementById("catDelId").value = id;
            document.getElementById("catDelNombre").textContent = nombre;
        });
    }
})();


// ==============================
// Marcas: cargar datos en modales Edit/Delete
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

    const delModal = document.getElementById("modalEliminarMarca");
    if (delModal) {
        delModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("marcaDelId").value = btn.getAttribute("data-id") || "";
            document.getElementById("marcaDelNombre").textContent = btn.getAttribute("data-nombre") || "";
        });
    }
})();


// ==============================
// ProductoBase: cargar datos en modales Edit/Delete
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

    const delModal = document.getElementById("modalEliminarProductoBase");
    if (delModal) {
        delModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("pbDelId").value = btn.getAttribute("data-id") || "";
            document.getElementById("pbDelNombre").textContent = btn.getAttribute("data-nombre") || "";
        });
    }
})();

// ==============================
// SKUs: cargar datos en modales Edit/Delete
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

    // DELETE modal (igual que antes)
    const delModal = document.getElementById("modalEliminarSku");
    if (delModal) {
        delModal.addEventListener("show.bs.modal", function (event) {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("skuDelId").value =
                btn.getAttribute("data-id") || "";

            document.getElementById("skuDelNombre").textContent =
                btn.getAttribute("data-nombre") || "";
        });
    }

    // opcional: submit via AJAX (si quieres que no recargue)
    const formEdit = document.getElementById("formSkuEdit");
    if (formEdit) {
        formEdit.addEventListener("submit", async (e) => {
            e.preventDefault();

            const data = new URLSearchParams(new FormData(formEdit));

            const res = await fetch(formEdit.action, {
                method: "POST",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body: data
            });

            if (!res.ok) {
                alert(await res.text());
                return;
            }

            // cerrar modal
            const modal = bootstrap.Modal.getInstance(editModal);
            if (modal) modal.hide();

            // opcional: recargar tabla de SKUs
            const host = document.getElementById("skusTableHost");
            if (host) host.innerHTML = await res.text();
        });
    }

})();


//-------------------------------------
// ===== Clientes (AJAX + Partial) =====
//-------------------------------------
(function () {
    const host = document.getElementById("clientesTableHost");
    if (!host) return;

    const qInput = document.getElementById("clientesQ");
    const btnBuscar = document.getElementById("btnClientesBuscar");

    // ✅ estado actual (para no volver a página 1)
    let currentPage = 1;
    let currentQ = qInput ? (qInput.value || "") : "";

    // ---------- CARGAR TABLA ----------
    async function loadTable(page) {
        currentPage = page || 1;
        currentQ = qInput ? (qInput.value || "") : "";

        const url = `/Clientes/Table?q=${encodeURIComponent(currentQ)}&page=${currentPage}`;
        const html = await fetch(url, {
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).then(r => r.text());

        host.innerHTML = html;
    }

    if (btnBuscar) {
        btnBuscar.addEventListener("click", (e) => {
            e.preventDefault();
            loadTable(1);
        });
    }

    host.addEventListener("click", (e) => {
        const btn = e.target.closest(".clientes-page");
        if (!btn) return;
        e.preventDefault();
        const page = parseInt(btn.getAttribute("data-page") || "1", 10);
        loadTable(page);
    });

    // ---------- HELPERS ----------
    function digitsOnly(s) {
        return (s || "").replace(/\D/g, "");
    }

    function setCodeFromCel(celInputId, numInputId) {
        const cel = document.getElementById(celInputId);
        const num = document.getElementById(numInputId);
        if (!cel || !num) return;

        const d = digitsOnly(cel.value);
        num.value = d.length >= 4 ? d.slice(-4) : "";
    }

    const celCreate = document.getElementById("cliCreateCelular");
    if (celCreate) celCreate.addEventListener("input", () => setCodeFromCel("cliCreateCelular", "cliCreateNumero"));

    const celEdit = document.getElementById("cliEditCelular");
    if (celEdit) celEdit.addEventListener("input", () => setCodeFromCel("cliEditCelular", "cliEditNumero"));

    // helper token (usa el primero que encuentre)
    function getToken() {
        return document.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
    }

    // ---------- CREATE ----------
    const formCreate = document.getElementById("formClienteCreate");
    const createModalEl = document.getElementById("modalClienteCreate");
    const createModal = createModalEl ? new bootstrap.Modal(createModalEl) : null;

    if (formCreate) {
        formCreate.addEventListener("submit", async (e) => {
            e.preventDefault();
            if (!createModal) return;

            try {
                const res = await fetch(formCreate.action, {
                    method: "POST",
                    body: new FormData(formCreate),
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });

                if (!res.ok) {
                    alert(await res.text() || "Error al guardar");
                    return;
                }

                createModal.hide();
                host.innerHTML = await res.text();
                formCreate.reset();

                // ✅ después de render nuevo, sincronizamos estado a 1 (tu backend devuelve página 1)
                currentPage = 1;
                currentQ = qInput ? (qInput.value || "") : "";
            } catch {
                createModal.hide();
                alert("Error al guardar");
            }
        });
    }

    // ---------- EDIT ----------
    const formEdit = document.getElementById("formClienteEdit");
    const editModalEl = document.getElementById("modalClienteEdit");
    const editModal = editModalEl ? new bootstrap.Modal(editModalEl) : null;

    if (editModalEl) {
        editModalEl.addEventListener("show.bs.modal", (event) => {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("cliEditId").value = btn.dataset.id || "";
            document.getElementById("cliEditNombre").value = btn.dataset.nombre || "";
            document.getElementById("cliEditApellido").value = btn.dataset.apellido || "";
            document.getElementById("cliEditEmail").value = btn.dataset.email || "";
            document.getElementById("cliEditCelular").value = btn.dataset.celular || "";
            document.getElementById("cliEditNumero").value = btn.dataset.numero || "";
        });
    }

    if (formEdit) {
        formEdit.addEventListener("submit", async (e) => {
            e.preventDefault();
            if (!editModal) return;

            try {
                // ✅ mandamos q + page para que el controller devuelva la misma página
                const fd = new FormData(formEdit);
                fd.append("q", currentQ);
                fd.append("page", String(currentPage));

                const res = await fetch(formEdit.action, {
                    method: "POST",
                    body: fd,
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });

                if (!res.ok) {
                    alert(await res.text() || "Error al guardar");
                    return;
                }

                editModal.hide();
                host.innerHTML = await res.text();
                formEdit.reset();
            } catch {
                editModal.hide();
                alert("Error al guardar");
            }
        });
    }

    // ---------- PAGINACION Y TOGGLE ACTIVO ----------
    host.addEventListener("click", async (e) => {
        const btnToggle = e.target.closest(".btn-cli-toggle");
        if (btnToggle) {
            e.preventDefault();
            const id = btnToggle.dataset.id;
            if (!id) return;

            try {
                const res = await fetch("/Clientes/ToggleActivo", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: new URLSearchParams({
                        __RequestVerificationToken: getToken(),
                        id,
                        // ✅ mantener estado
                        q: currentQ,
                        page: String(currentPage)
                    })
                });

                if (!res.ok) {
                    alert(await res.text() || "Error al cambiar estado");
                    return;
                }

                host.innerHTML = await res.text();
            } catch {
                alert("Error al cambiar estado");
            }
            return;
        }
    });

    // ---------- DELETE ----------
    let deleteId = null;
    const deleteModalEl = document.getElementById("modalClienteDelete");
    const btnDeleteConfirm = document.getElementById("btnClienteDeleteConfirm");
    const deleteNombreEl = document.getElementById("cliDeleteNombre");
    const deleteModal = deleteModalEl ? new bootstrap.Modal(deleteModalEl) : null;

    host.addEventListener("click", (e) => {
        const btn = e.target.closest(".btn-accion.eliminar");
        if (!btn) return;

        e.preventDefault();

        deleteId = btn.dataset.id;
        const nombre = btn.dataset.nombre || "";
        const apellido = btn.dataset.apellido || "";

        if (deleteNombreEl) {
            deleteNombreEl.textContent = (apellido || nombre) ? `${apellido}, ${nombre}`.replace(/^,\s*/, "") : "este cliente";
        }

        deleteModal?.show();
    });

    if (btnDeleteConfirm && deleteModal) {
        btnDeleteConfirm.addEventListener("click", async () => {
            if (!deleteId) return;

            try {
                const form = new FormData();
                form.append("id", deleteId);
                form.append("__RequestVerificationToken", getToken());
                // ✅ mantener estado
                form.append("q", currentQ);
                form.append("page", String(currentPage));

                const res = await fetch("/Clientes/Delete", {
                    method: "POST",
                    body: form,
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });

                if (!res.ok) {
                    alert(await res.text() || "No se pudo eliminar.");
                    return;
                }

                deleteModal.hide();
                host.innerHTML = await res.text();
                deleteId = null;
            } catch {
                deleteModal.hide();
                alert("Error eliminando cliente.");
            }
        });
    }

})();



//-------------------------------------------

//--------------LOCALES-----------------------

//-------------------------------------------
(function () {
    const host = document.getElementById("localesTableHost");
    if (!host) return;

    const qInput = document.getElementById("localesQ");
    const btnBuscar = document.getElementById("btnLocalesBuscar");

    function getAntiForgeryToken(form) {
        const token = form.querySelector('input[name="__RequestVerificationToken"]');
        return token ? token.value : "";
    }

    async function loadTable(page = 1) {
        const q = qInput ? qInput.value : "";
        const url = `/Locales/Table?q=${encodeURIComponent(q)}&page=${page}`;
        const res = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
        host.innerHTML = await res.text();
        wireTableEvents();
    }

    function wireTableEvents() {
        // paginado
        document.querySelectorAll(".locales-page").forEach(a => {
            a.addEventListener("click", (e) => {
                e.preventDefault();
                const p = parseInt(a.getAttribute("data-page") || "1", 10);
                if (!isNaN(p)) loadTable(p);
            });
        });

        // toggle activo (POST)
        document.querySelectorAll(".btnLocalToggle").forEach(btn => {
            btn.addEventListener("click", async () => {
                const id = btn.getAttribute("data-id");
                const form = btn.closest("form");
                const token = form ? getAntiForgeryToken(form) : "";

                const res = await fetch("/Locales/ToggleActivo", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: `__RequestVerificationToken=${encodeURIComponent(token)}&id=${encodeURIComponent(id)}`
                });

                if (!res.ok) {
                    alert(await res.text());
                    return;
                }

                host.innerHTML = await res.text();
                wireTableEvents();
            });
        });
    }

    // Buscar
    if (btnBuscar) {
        btnBuscar.addEventListener("click", () => loadTable(1));
    }

    // Enter en input
    if (qInput) {
        qInput.addEventListener("keydown", (e) => {
            if (e.key === "Enter") {
                e.preventDefault();
                loadTable(1);
            }
        });
    }

    // ---- Modales: cargar datos en Edit/Delete ----
    const editModal = document.getElementById("modalEditarLocal");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", (event) => {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("localEditId").value = btn.getAttribute("data-id") || "";
            document.getElementById("localEditNombre").value = btn.getAttribute("data-nombre") || "";
            document.getElementById("localEditDireccion").value = btn.getAttribute("data-direccion") || "";

            // Estos dos dependen de que los tengas en data-... (ver nota abajo)
            document.getElementById("localEditUserName").value = btn.getAttribute("data-username") || "";
            document.getElementById("localEditEmail").value = btn.getAttribute("data-email") || "";

            document.getElementById("localEditPassword").value = "";
            document.getElementById("localEditPasswordConfirm").value = "";
        });
    }

    const delModal = document.getElementById("modalEliminarLocal");
    if (delModal) {
        delModal.addEventListener("show.bs.modal", (event) => {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("localDelId").value = btn.getAttribute("data-id") || "";
            document.getElementById("localDelNombre").textContent = btn.getAttribute("data-nombre") || "";
        });
    }

    // ---- Submit forms (Create/Edit/Delete) -> reemplaza tabla ----
    async function hijackForm(formId) {
        const form = document.getElementById(formId);
        if (!form) return;

        form.addEventListener("submit", async (e) => {
            e.preventDefault();

            const data = new URLSearchParams(new FormData(form));

            const res = await fetch(form.action, {
                method: "POST",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body: data
            });

            if (!res.ok) {
                alert(await res.text());
                return;
            }

            // cerrar modal
            const modalEl = form.closest(".modal");
            if (modalEl) {
                const m = bootstrap.Modal.getInstance(modalEl);
                if (m) m.hide();
            }

            host.innerHTML = await res.text();
            wireTableEvents();
        });
    }

    hijackForm("formLocalCreate");
    hijackForm("formLocalEdit");
    hijackForm("formLocalDelete");

    // primera carga (para que el paginado/toggles queden wired)
    wireTableEvents();
})();





//------------------------------//------------------------------//-----------------------------------
//------------------------------//------------------------------//-----------------------------------
//------------------------------//------------------------------//-----------------------------------

// =========================
// Ventas - Modal Nueva Venta
// =========================
window.VentasModal = (function () {
    function init() {
        const modalEl = document.getElementById("modalNuevaVenta");
        if (!modalEl) return;

        // -------------------------
        // Estado
        // -------------------------
        const items = [];
        let selectedSku = null;
        let selectedClienteId = null;

        // -------------------------
        // DOM
        // -------------------------
        const body = document.getElementById("itemsBody");
        const totalEl = document.getElementById("ventaTotal");
        const btnConfirmar = document.getElementById("btnConfirmar");

        const skuInput = document.getElementById("skuSearch");
        const skuResults = document.getElementById("skuResults");
        const qtyInput = document.getElementById("skuCantidad");

        const clienteInput = document.getElementById("clienteSearch");
        const clienteResults = document.getElementById("clienteResults");

        const btnAgregar = document.getElementById("btnAgregar");

        // Si faltan piezas clave del modal, salimos sin romper
        if (
            !body ||
            !totalEl ||
            !btnConfirmar ||
            !skuInput ||
            !skuResults ||
            !qtyInput ||
            !clienteInput ||
            !clienteResults ||
            !btnAgregar
        ) {
            return;
        }

        // -------------------------
        // Utils
        // -------------------------
        const money = (v) =>
            "$" + Number(v ?? 0).toLocaleString("es-AR", { minimumFractionDigits: 2 });

        function clearList(el) {
            if (!el) return;
            el.innerHTML = "";
            el.style.display = "none";
        }
        function showList(el) {
            if (!el) return;
            el.style.display = "block";
        }

        function normalizeNumber(input) {
            // permite "2500", "2.500", "2,500" (AR)
            const raw = (input ?? "").toString().trim();
            if (!raw) return NaN;
            const normalized = raw.replace(/\./g, "").replace(",", ".");
            return Number(normalized);
        }

        function round2(n) {
            return Math.round(Number(n || 0) * 100) / 100;
        }

        function recalc() {
            let total = 0;

            for (const it of items) {
                it.subtotal = round2(Number(it.cantidad) * Number(it.precio));
                total += it.subtotal;
            }

            total = round2(total);
            totalEl.innerText = money(total);

            // Confirmar habilitado si hay items y todos tienen precio/cant válidos
            btnConfirmar.disabled =
                items.length === 0 ||
                items.some(
                    (x) =>
                        !x.precio ||
                        x.precio <= 0 ||
                        !x.cantidad ||
                        Number(x.cantidad) <= 0
                );
        }

        function render() {
            body.innerHTML = "";

            items.forEach((it, idx) => {
                it.subtotal = round2(Number(it.cantidad) * Number(it.precio));

                // =========================================================
                // [AGREGADO] Marca visual si el producto NO tiene precio
                // - badge "Sin precio"
                // - precio en rojo y negrita
                // - fila resaltada (table-warning)
                // =========================================================
                const sinPrecio = !it.precio || Number(it.precio) <= 0;
                // =========================================================

                const tr = document.createElement("tr");

                // [AGREGADO] resaltar fila si falta precio
                if (sinPrecio) tr.classList.add("table-warning");

                tr.innerHTML = `
          <td>${it.display}</td>

          <td class="text-center">
            <input type="number"
                   class="form-control form-control-sm text-center"
                   style="max-width:90px; margin:auto"
                   min="1" step="1"
                   data-qty="${idx}"
                   value="${it.cantidad}">
          </td>

          <td class="text-end">
            <div class="d-flex justify-content-end align-items-center gap-2">

              ${
                    // [AGREGADO] badge si falta precio
                    sinPrecio
                        ? `<span class="badge bg-danger-subtle text-danger border border-danger-subtle">Sin precio</span>`
                        : ``
                    }

              <span class="precio-text ${
                    // [AGREGADO] estilo del precio si falta precio
                    sinPrecio ? "text-danger fw-semibold" : ""
                    }" data-price-text="${idx}">${money(it.precio)}</span>

              <input type="text"
                     class="form-control form-control-sm text-end d-none"
                     style="max-width:120px"
                     inputmode="decimal"
                     data-price-input="${idx}"
                     value="${Number(it.precio || 0).toLocaleString("es-AR", {
                        minimumFractionDigits: 2,
                    })}">

              <button type="button"
                      class="btn btn-sm btn-link p-0"
                      title="Editar precio"
                      data-edit-price="${idx}">✏️</button>

              <button type="button"
                      class="btn btn-sm btn-success p-0 d-none"
                      style="width:28px; height:28px"
                      title="Guardar"
                      data-save-price="${idx}">✓</button>

              <button type="button"
                      class="btn btn-sm btn-outline-secondary p-0 d-none"
                      style="width:28px; height:28px"
                      title="Cancelar"
                      data-cancel-price="${idx}">✕</button>
            </div>
          </td>

          <td class="text-end fw-semibold">${money(it.subtotal)}</td>

          <td class="text-end">
            <button type="button"
                    class="btn btn-sm btn-outline-danger"
                    data-remove="${idx}"
                    title="Quitar">🗑</button>
          </td>
        `;
                body.appendChild(tr);
            });

            recalc();
        }

        // -------------------------
        // Debounce
        // -------------------------
        function debounce(fn, ms = 250) {
            let t = null;
            return (...args) => {
                clearTimeout(t);
                t = setTimeout(() => fn(...args), ms);
            };
        }

        // -------------------------
        // SKU Autocomplete
        // -------------------------
        const fetchSkus = debounce(async () => {
            const term = (skuInput.value || "").trim();
            if (term.length < 2) {
                clearList(skuResults);
                return;
            }

            const res = await fetch(
                `/Ventas/BuscarSkus?term=${encodeURIComponent(term)}&take=20`,
                {
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                }
            );

            if (!res.ok) {
                clearList(skuResults);
                return;
            }

            const data = await res.json();
            skuResults.innerHTML = "";

            if (!data || data.length === 0) {
                clearList(skuResults);
                return;
            }

            data.forEach((x) => {
                const id = x.id ?? x.Id;
                const display = x.display ?? x.Display;
                const precioSugerido = x.precioSugerido ?? x.PrecioSugerido ?? null;

                const a = document.createElement("button");
                a.type = "button";
                a.className = "list-group-item list-group-item-action";
                a.innerHTML = `
          <div class="d-flex justify-content-between">
            <div class="fw-semibold">${display}</div>
            <div class="text-muted small">${precioSugerido ? money(precioSugerido) : "sin precio"
                    }</div>
          </div>
        `;

                a.addEventListener("click", () => {
                    selectedSku = { id, display, precio: precioSugerido };
                    skuInput.value = display;
                    clearList(skuResults);
                });

                skuResults.appendChild(a);
            });

            showList(skuResults);
        }, 250);

        skuInput.addEventListener("input", () => {
            selectedSku = null;
            fetchSkus();
        });

        skuInput.addEventListener("keydown", (e) => {
            if (e.key === "Escape") clearList(skuResults);
            if (e.key === "Enter" && selectedSku) {
                e.preventDefault();
                btnAgregar.click();
            }
        });

        skuInput.addEventListener("blur", () => {
            setTimeout(() => clearList(skuResults), 200);
        });

        // -------------------------
        // Cliente Autocomplete
        // -------------------------
        const fetchClientes = debounce(async () => {
            const term = (clienteInput.value || "").trim();
            if (term.length < 2) {
                clearList(clienteResults);
                return;
            }

            const res = await fetch(
                `/Ventas/BuscarClientes?term=${encodeURIComponent(term)}&take=20`,
                {
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                }
            );

            if (!res.ok) {
                clearList(clienteResults);
                return;
            }

            const data = await res.json();
            clienteResults.innerHTML = "";

            if (!data || data.length === 0) {
                clearList(clienteResults);
                return;
            }

            data.forEach((x) => {
                const id = x.Id ?? x.id;
                const numero = x.NumeroCliente ?? x.numeroCliente ?? "";
                const nombre = x.NombreCompleto ?? x.nombreCompleto ?? "";
                const display = `${numero} · ${nombre}`.trim();

                const a = document.createElement("button");
                a.type = "button";
                a.className = "list-group-item list-group-item-action";
                a.innerHTML = `
          <div class="d-flex justify-content-between align-items-center">
            <div class="fw-semibold">${nombre}</div>
            <div class="text-muted small">${numero}</div>
          </div>
        `;

                a.addEventListener("click", () => {
                    selectedClienteId = id;
                    clienteInput.value = display;
                    clearList(clienteResults);
                });

                clienteResults.appendChild(a);
            });

            showList(clienteResults);
        }, 250);

        clienteInput.addEventListener("input", () => {
            selectedClienteId = null;
            fetchClientes();
        });

        clienteInput.addEventListener("keydown", (e) => {
            if (e.key === "Escape") clearList(clienteResults);
        });

        clienteInput.addEventListener("blur", () => {
            setTimeout(() => clearList(clienteResults), 200);
        });

        // -------------------------
        // Agregar item (1A)
        // -------------------------
        btnAgregar.addEventListener("click", () => {
            if (!selectedSku) return;

            const cantidad = parseInt(qtyInput.value || "1", 10);
            if (!cantidad || cantidad <= 0) return;

            const existing = items.find((i) => i.id === selectedSku.id);

            if (existing) {
                existing.cantidad += cantidad;

                // si no tenía precio y ahora el sku trae, lo seteo
                if ((!existing.precio || existing.precio <= 0) && selectedSku.precio) {
                    existing.precio = Number(selectedSku.precio);
                }
            } else {
                items.push({
                    id: selectedSku.id,
                    display: selectedSku.display,
                    cantidad: cantidad,
                    precio: selectedSku.precio ? Number(selectedSku.precio) : 0,
                    subtotal: 0,
                });
            }

            selectedSku = null;
            skuInput.value = "";
            qtyInput.value = "1";
            render();
        });

        // Enter desde cantidad
        qtyInput.addEventListener("keydown", (e) => {
            if (e.key === "Enter") {
                e.preventDefault();
                btnAgregar.click();
            }
        });

        // -------------------------
        // Editar precio inline / qty / quitar
        // -------------------------
        function enterEditPrice(idx) {
            const input = body.querySelector(`[data-price-input="${idx}"]`);
            const text = body.querySelector(`[data-price-text="${idx}"]`);
            const btnSave = body.querySelector(`[data-save-price="${idx}"]`);
            const btnCancel = body.querySelector(`[data-cancel-price="${idx}"]`);
            const btnEdit = body.querySelector(`[data-edit-price="${idx}"]`);

            if (!input || !text || !btnSave || !btnCancel || !btnEdit) return;

            text.classList.add("d-none");
            input.classList.remove("d-none");
            btnSave.classList.remove("d-none");
            btnCancel.classList.remove("d-none");
            btnEdit.classList.add("d-none");

            input.focus();
            input.select();
        }

        function exitEditPrice(idx, save) {
            const input = body.querySelector(`[data-price-input="${idx}"]`);
            const text = body.querySelector(`[data-price-text="${idx}"]`);
            const btnSave = body.querySelector(`[data-save-price="${idx}"]`);
            const btnCancel = body.querySelector(`[data-cancel-price="${idx}"]`);
            const btnEdit = body.querySelector(`[data-edit-price="${idx}"]`);

            if (!input || !text || !btnSave || !btnCancel || !btnEdit) return;

            if (save) {
                const val = normalizeNumber(input.value);
                if (!val || val <= 0) {
                    alert("Precio inválido.");
                    input.focus();
                    input.select();
                    return;
                }
                items[idx].precio = round2(val);
            } else {
                input.value = Number(items[idx].precio || 0).toLocaleString("es-AR", {
                    minimumFractionDigits: 2,
                });
            }

            text.classList.remove("d-none");
            input.classList.add("d-none");
            btnSave.classList.add("d-none");
            btnCancel.classList.add("d-none");
            btnEdit.classList.remove("d-none");

            render();
        }

        body.addEventListener("click", (e) => {
            const rem = e.target.closest("[data-remove]");
            if (rem) {
                const idx = parseInt(rem.dataset.remove, 10);
                items.splice(idx, 1);
                render();
                return;
            }

            const edit = e.target.closest("[data-edit-price]");
            if (edit) {
                const idx = parseInt(edit.dataset.editPrice, 10);
                enterEditPrice(idx);
                return;
            }

            const save = e.target.closest("[data-save-price]");
            if (save) {
                const idx = parseInt(save.dataset.savePrice, 10);
                exitEditPrice(idx, true);
                return;
            }

            const cancel = e.target.closest("[data-cancel-price]");
            if (cancel) {
                const idx = parseInt(cancel.dataset.cancelPrice, 10);
                exitEditPrice(idx, false);
                return;
            }
        });

        body.addEventListener("keydown", (e) => {
            const input = e.target.closest("[data-price-input]");
            if (!input) return;

            const idx = parseInt(input.dataset.priceInput, 10);

            if (e.key === "Enter") {
                e.preventDefault();
                exitEditPrice(idx, true);
            } else if (e.key === "Escape") {
                e.preventDefault();
                exitEditPrice(idx, false);
            }
        });

        body.addEventListener("change", (e) => {
            const q = e.target.closest("[data-qty]");
            if (!q) return;

            const idx = parseInt(q.dataset.qty, 10);
            const val = parseInt(q.value || "1", 10);

            if (!val || val <= 0) {
                q.value = items[idx].cantidad;
                return;
            }

            items[idx].cantidad = val;
            render();
        });

        // -------------------------
        // Confirmar (POST JSON)
        // -------------------------
        btnConfirmar.addEventListener("click", async () => {
            const tokenInput =
                document.querySelector("#antiForgeryForm input[name='__RequestVerificationToken']") ||
                document.querySelector("input[name='__RequestVerificationToken']");

            const token = tokenInput ? tokenInput.value : "";

            const payload = {
                TipoVentaId: parseInt(document.getElementById("tipoVenta").value, 10),
                MedioPagoId: parseInt(document.getElementById("medioPago").value, 10),
                Observacion: document.getElementById("nota").value,
                ClienteId: selectedClienteId,
                Items: items.map((i) => ({
                    ProductoSkuId: i.id,
                    Cantidad: i.cantidad,
                    PrecioUnitario: i.precio,
                })),
            };

            const res = await fetch("/Ventas/Confirmar", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    RequestVerificationToken: token,
                },
                body: JSON.stringify(payload),
            });

            if (res.ok) {
                location.reload();
            } else {
                const msg = await res.text();
                alert(msg || "Error al confirmar venta.");
            }
        });

        // -------------------------
        // Init + Reset al abrir modal
        // -------------------------
        function resetModalState() {
            items.length = 0;
            selectedSku = null;
            selectedClienteId = null;

            skuInput.value = "";
            qtyInput.value = "1";
            clienteInput.value = "";
            const nota = document.getElementById("nota");
            if (nota) nota.value = "";

            clearList(skuResults);
            clearList(clienteResults);
            render();
        }

        // Bootstrap events
        modalEl.addEventListener("shown.bs.modal", () => {
            // foco al sku al abrir
            skuInput.focus();
        });

        modalEl.addEventListener("hidden.bs.modal", () => {
            // cuando cerrás, resetea para la próxima
            resetModalState();
        });

        // Init
        clearList(skuResults);
        clearList(clienteResults);
        render();
    }

    return { init };
})();


// ===============================
// Toggle Estado (tabla ventas)
// ===============================
(function () {
    function getAntiForgeryToken() {
        // primero intenta el global, después cualquier token que exista
        const el =
            document.querySelector("#antiForgeryFormGlobal input[name='__RequestVerificationToken']") ||
            document.querySelector("#antiForgeryForm input[name='__RequestVerificationToken']") ||
            document.querySelector("input[name='__RequestVerificationToken']");
        return el ? el.value : null;
    }

    async function refreshVentasTableHtml(html) {
        // tu partial usa #ventasTableWrap
        const wrap = document.getElementById("ventasTableWrap");
        if (wrap) {
            wrap.innerHTML = html;
            return;
        }
        // fallback
        const alt = document.getElementById("ventasTableContainer");
        if (alt) alt.innerHTML = html;
    }

    document.addEventListener("click", async (e) => {
        const btn = e.target.closest("[data-toggle-estado]");
        if (!btn) return;

        const id = btn.dataset.toggleEstado;
        const token = getAntiForgeryToken();

        try {
            // Enviamos el id como FORM (más compatible con MVC + antiforgery)
            const body = new URLSearchParams();
            body.append("id", id);

            const res = await fetch("/Ventas/ToggleEstado", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                    "X-Requested-With": "XMLHttpRequest",
                    ...(token ? { "RequestVerificationToken": token } : {})
                },
                body: body.toString()
            });

            const text = await res.text();

            if (!res.ok) {
                alert(text || `Error cambiando estado. (${res.status})`);
                return;
            }

            await refreshVentasTableHtml(text);
        } catch (err) {
            alert("Error de red.");
        }
    });
})();


// Hook recomendado: cuando se abre el modal de bootstrap, inicializa
document.addEventListener("shown.bs.modal", function (ev) {
    const id = ev.target?.id;
    if (id === "modalNuevaVenta") {
        window.VentasModal?.init("modalNuevaVenta");
    }
});
