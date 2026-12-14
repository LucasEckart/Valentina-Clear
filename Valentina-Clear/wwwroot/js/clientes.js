// clientes.js - Pantalla Clientes: tabla por AJAX, modales y operaciones.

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

})();



