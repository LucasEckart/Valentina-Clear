// ventas.js - Pantalla Ventas: modal de nueva venta, detalle y anular/reactivar.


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
        let productoElegido = null;
        let selectedClienteId = null;

        // -------------------------
        // DOM
        // -------------------------
        const body = document.getElementById("itemsBody");
        const totalEl = document.getElementById("ventaTotal");
        const totalPieEl = document.getElementById("ventaTotalPie"); // total fijo abajo, en el celular
        const btnConfirmar = document.getElementById("btnConfirmar");

        const productoInput = document.getElementById("productoBuscar");
        const productoResultados = document.getElementById("productoResultados");
        const qtyInput = document.getElementById("productoCantidad");

        const clienteInput = document.getElementById("clienteSearch");
        const clienteResults = document.getElementById("clienteResults");

        const btnAgregar = document.getElementById("btnAgregar");

        // Si faltan piezas clave del modal, salimos sin romper
        if (
            !body ||
            !totalEl ||
            !btnConfirmar ||
            !productoInput ||
            !productoResultados ||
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
            // Acepta el formato argentino y el del teclado del celular:
            // "2500", "2.500" y "1.499,50" (punto de miles, coma decimal),
            // y también "1499.50" o "1499.5" (punto decimal, como escriben algunos teclados numéricos).
            const raw = (input ?? "").toString().trim().replace(/\s|\$/g, "");
            if (!raw) return NaN;
            if (raw.includes(",")) return Number(raw.replace(/\./g, "").replace(",", "."));
            // Sin coma: un único punto seguido de 1 o 2 cifras es decimal; si no, son puntos de miles.
            if (/^\d+\.\d{1,2}$/.test(raw)) return Number(raw);
            return Number(raw.replace(/\./g, ""));
        }

        function round2(n) {
            return Math.round(Number(n || 0) * 100) / 100;
        }

        const cantidad = (v) => Number(v).toLocaleString("es-AR", { maximumFractionDigits: 3 });

        // F-06: si la cantidad supera lo que hay, se avisa en la línea. No frena la venta (D-62):
        // el stock puede no coincidir con la realidad. Un producto sin contar (stock null) no avisa.
        function avisoStock(it) {
            if (it.stock === null || it.stock === undefined) return "";
            const queda = round2(Number(it.stock) - Number(it.cantidad));
            if (queda >= 0) return "";
            return `<div class="small text-warning-emphasis venta-aviso-stock">
                      <i class="bi bi-exclamation-circle"></i> Hay ${cantidad(it.stock)}: el stock va a quedar en ${cantidad(queda)}
                    </div>`;
        }

        function recalc() {
            let total = 0;

            for (const it of items) {
                it.subtotal = round2(Number(it.cantidad) * Number(it.precio));
                total += it.subtotal;
            }

            total = round2(total);
            totalEl.innerText = money(total);
            if (totalPieEl) totalPieEl.innerText = money(total);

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
          <td class="celda-titulo">${it.display}${avisoStock(it)}</td>

          <td class="text-center" data-label="Cantidad">
            <input type="number"
                   class="form-control form-control-sm text-center venta-item-cantidad"
                   style="max-width:90px; margin:auto"
                   min="1" step="1"
                   data-qty="${idx}"
                   value="${it.cantidad}">
          </td>

          <td class="text-end" data-label="Precio">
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
                     class="form-control form-control-sm text-end d-none venta-item-precio-input"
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

          <td class="text-end fw-semibold" data-label="Subtotal">${money(it.subtotal)}</td>

          <td class="text-end celda-acciones">
            <button type="button"
                    class="btn btn-sm btn-outline-danger"
                    data-remove="${idx}"
                    title="Quitar">🗑<span class="texto-celular ms-1">Quitar</span></button>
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
        // Buscador de productos
        // -------------------------
        const buscarProductos = debounce(async () => {
            const term = (productoInput.value || "").trim();
            if (term.length < 2) {
                clearList(productoResultados);
                return;
            }

            const res = await fetch(
                `/Ventas/BuscarProductos?term=${encodeURIComponent(term)}&take=20`,
                {
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                }
            );

            if (!res.ok) {
                clearList(productoResultados);
                return;
            }

            const data = await res.json();
            productoResultados.innerHTML = "";

            if (!data || data.length === 0) {
                clearList(productoResultados);
                return;
            }

            data.forEach((x) => {
                const id = x.id ?? x.Id;
                const display = x.display ?? x.Display;
                const precioSugerido = x.precioSugerido ?? x.PrecioSugerido ?? null;
                const stock = x.stock ?? x.Stock ?? null;
                const textoStock = stock === null ? "sin contar" : `quedan ${cantidad(stock)}`;

                const a = document.createElement("button");
                a.type = "button";
                a.className = "list-group-item list-group-item-action";
                a.innerHTML = `
          <div class="d-flex justify-content-between">
            <div class="fw-semibold">${display}</div>
            <div class="text-muted small text-end">${precioSugerido ? money(precioSugerido) : "sin precio"
                    }<div class="${stock !== null && stock <= 0 ? "text-danger" : ""}">${textoStock}</div></div>
          </div>
        `;

                a.addEventListener("click", () => {
                    productoElegido = { id, display, precio: precioSugerido, stock };
                    productoInput.value = display;
                    clearList(productoResultados);
                });

                productoResultados.appendChild(a);
            });

            showList(productoResultados);
        }, 250);

        productoInput.addEventListener("input", () => {
            productoElegido = null;
            buscarProductos();
        });

        productoInput.addEventListener("keydown", (e) => {
            if (e.key === "Escape") clearList(productoResultados);
            if (e.key === "Enter" && productoElegido) {
                e.preventDefault();
                btnAgregar.click();
            }
        });

        productoInput.addEventListener("blur", () => {
            setTimeout(() => clearList(productoResultados), 200);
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
            if (!productoElegido) return;

            const cantidad = parseInt(qtyInput.value || "1", 10);
            if (!cantidad || cantidad <= 0) return;

            const existing = items.find((i) => i.id === productoElegido.id);

            if (existing) {
                existing.cantidad += cantidad;

                // si no tenía precio y ahora el producto trae, lo seteo
                if ((!existing.precio || existing.precio <= 0) && productoElegido.precio) {
                    existing.precio = Number(productoElegido.precio);
                }
            } else {
                items.push({
                    id: productoElegido.id,
                    display: productoElegido.display,
                    cantidad: cantidad,
                    precio: productoElegido.precio ? Number(productoElegido.precio) : 0,
                    stock: productoElegido.stock,
                    subtotal: 0,
                });
            }

            productoElegido = null;
            productoInput.value = "";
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
            // Un doble toque no tiene que cargar la venta dos veces.
            if (btnConfirmar.disabled) return;
            btnConfirmar.disabled = true;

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
                    ProductoId: i.id,
                    Cantidad: i.cantidad,
                    PrecioUnitario: i.precio,
                })),
            };

            let res;
            try {
                res = await fetch("/Ventas/Confirmar", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        RequestVerificationToken: token,
                    },
                    body: JSON.stringify(payload),
                });
            } catch {
                btnConfirmar.disabled = false;
                alert("No se pudo conectar con el sistema. Probá de nuevo.");
                return;
            }

            if (res.ok) {
                // Sin recargar la pantalla: se cierra la ventana, se muestran los mensajes ("Venta confirmada"
                // y el aviso de stock, si hay) y se actualizan la tabla y los números con los filtros actuales.
                if (window.parcial) await window.parcial.recargar();
                else bootstrap.Modal.getInstance(modalEl)?.hide();
                if (window.ventas) await window.ventas.refreshTable();
            } else {
                btnConfirmar.disabled = false;
                const msg = await res.text();
                alert(msg || "Error al confirmar venta.");
            }
        });

        // -------------------------
        // Init + Reset al abrir modal
        // -------------------------
        function resetModalState() {
            items.length = 0;
            productoElegido = null;
            selectedClienteId = null;

            productoInput.value = "";
            qtyInput.value = "1";
            clienteInput.value = "";
            const nota = document.getElementById("nota");
            if (nota) nota.value = "";

            clearList(productoResultados);
            clearList(clienteResults);
            render();
        }

        // Bootstrap events
        modalEl.addEventListener("shown.bs.modal", () => {
            // foco al buscador de productos al abrir
            productoInput.focus();
        });

        modalEl.addEventListener("hidden.bs.modal", () => {
            // cuando cerrás, resetea para la próxima
            resetModalState();
        });

        // Init
        clearList(productoResultados);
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

    function mostrarAviso(texto) {
        const kpis = document.getElementById("ventasKpisWrap");
        if (!kpis) return;
        const div = document.createElement("div");
        div.className = "alert alert-warning alert-dismissible fade show";
        div.setAttribute("role", "status");
        div.textContent = texto;
        const cerrar = document.createElement("button");
        cerrar.type = "button";
        cerrar.className = "btn-close";
        cerrar.setAttribute("data-bs-dismiss", "alert");
        cerrar.setAttribute("aria-label", "Cerrar");
        div.appendChild(cerrar);
        kpis.parentNode.insertBefore(div, kpis);
    }

    document.addEventListener("click", async (e) => {
        const btn = e.target.closest("[data-toggle-estado]");
        if (!btn) return;

        const id = btn.dataset.toggleEstado;
        const token = getAntiForgeryToken();

        // Mientras espera, el botón no se puede volver a tocar (un doble toque anularía dos veces).
        if (btn.disabled) return;
        btn.disabled = true;

        try {
            // Enviamos el id como FORM (más compatible con MVC + antiforgery), con lo que muestra el botón.
            const body = new URLSearchParams();
            body.append("id", id);
            if (btn.dataset.anular) body.append("anular", btn.dataset.anular);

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
                alert(text || "No se pudo cambiar la venta. Recargá la página y probá de nuevo.");
                return;
            }

            // F-06: volver a confirmar descuenta otra vez; si algo quedó negativo, se avisa arriba (no se frena).
            const aviso = res.headers.get("X-Aviso");
            if (aviso) mostrarAviso(decodeURIComponent(aviso));

            // Anular o reactivar cambia los totales y la ganancia: se recargan tabla y números con los filtros actuales.
            // Se queda en la misma página (anular algo de la página 3 no la manda a la 1).
            if (window.ventas) await window.ventas.refreshTable(window.ventas.paginaActual());
            else await refreshVentasTableHtml(text);
        } catch (err) {
            alert("No se pudo conectar con el sistema. Probá de nuevo.");
        } finally {
            // Si la tabla se recargó, este botón ya no está; si hubo error, se vuelve a poder tocar.
            btn.disabled = false;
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


// ===============================
// Pantalla Ventas: filtros, paginado, nueva venta y detalle
// ===============================
(function () {
    const wrap = document.getElementById("ventasTableWrap");
    if (!wrap) return;

    const modalsHost = document.getElementById("modalsHost");

    const getFilters = () => ({
        desde: document.getElementById("fDesde").value || null,
        hasta: document.getElementById("fHasta").value || null,
        q: document.getElementById("fQ").value || null
    });

    let paginaActual = 1;

    async function refreshTable(page = 1) {
        paginaActual = page;
        const f = getFilters();
        const qs = new URLSearchParams({ page });

        if (f.desde) qs.set("desde", f.desde);
        if (f.hasta) qs.set("hasta", f.hasta);
        if (f.q) qs.set("q", f.q);

        const res = await fetch(`/Ventas/Table?${qs.toString()}`, {
            headers: { "X-Requested-With": "XMLHttpRequest" }
        });

        const html = await res.text();
        if (!res.ok) {
            alert(html);
            return;
        }
        wrap.innerHTML = html;

        // Los números de arriba siguen al período filtrado (sin fechas: hoy).
        const kpis = document.getElementById("ventasKpisWrap");
        if (kpis) {
            qs.delete("page");
            qs.delete("q");
            const resKpis = await fetch(`/Ventas/Kpis?${qs.toString()}`, { headers: { "X-Requested-With": "XMLHttpRequest" } });
            if (resKpis.ok) kpis.innerHTML = await resKpis.text();
        }

        // Vender, anular o volver a confirmar mueve el stock: "Para reponer" (menú y aviso) se pone al día.
        if (window.actualizarParaReponer) window.actualizarParaReponer();
    }

    async function openModal(url, modalId) {
        const res = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
        const html = await res.text();

        if (!res.ok) {
            alert(html);
            return;
        }

        modalsHost.innerHTML = html;

        const el = document.getElementById(modalId);
        const modal = new bootstrap.Modal(el);
        modal.show();

        el.addEventListener("hidden.bs.modal", () => {
            modalsHost.innerHTML = "";
        }, { once: true });
    }

    const openNuevaVentaModal = () => openModal("/Ventas/NuevaVentaModal", "modalNuevaVenta");
    const openDetalle = (id) => openModal(`/Ventas/Detalle?id=${encodeURIComponent(id)}`, "modalVentaDetalle");

    // Delegación: la tabla se reemplaza por AJAX, así que los botones se escuchan desde el contenedor.
    wrap.addEventListener("click", (e) => {
        const pageBtn = e.target.closest("[data-page]");
        if (pageBtn) {
            refreshTable(parseInt(pageBtn.dataset.page, 10));
            return;
        }

        const detalleBtn = e.target.closest("[data-venta-detalle]");
        if (detalleBtn) openDetalle(detalleBtn.dataset.ventaDetalle);
    });

    document.getElementById("btnFiltrar").addEventListener("click", () => refreshTable(1));
    document.getElementById("btnNuevaVenta").addEventListener("click", openNuevaVentaModal);

    // API de la pantalla, por si otro script necesita refrescar la tabla o abrir un modal.
    window.ventas = { refreshTable, openNuevaVentaModal, openDetalle, paginaActual: () => paginaActual };
})();
