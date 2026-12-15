// site.js - Scripts globales de la interfaz (se cargan en todas las páginas):
//  - Sidebar (mobile)
//  - Util: sincronización de color (picker <-> hex <-> preview), expuesta como window.__vcColor
// Cada pantalla tiene su propio archivo: productos.js, clientes.js, ventas.js, usuarios.js, locales.js, stock.js.
// parcial.js actualiza solo una parte de la pantalla, sin recargarla (paginas, filtros y formularios).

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


