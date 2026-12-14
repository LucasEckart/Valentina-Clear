// locales.js - Pantalla Locales (oculta mientras haya un solo local, D-03).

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

    // ---- Modales: cargar datos en Edit ----
    const editModal = document.getElementById("modalEditarLocal");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", (event) => {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("localEditId").value = btn.getAttribute("data-id") || "";
            document.getElementById("localEditNombre").value = btn.getAttribute("data-nombre") || "";
            document.getElementById("localEditDireccion").value = btn.getAttribute("data-direccion") || "";

        });
    }


    // ---- Submit forms (Create/Edit) -> reemplaza tabla ----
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

    // primera carga (para que el paginado/toggles queden wired)
    wireTableEvents();
})();




