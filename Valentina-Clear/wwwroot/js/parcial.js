// parcial.js - Actualizar solo una parte de la pantalla, sin recargarla entera.
//
// Una pantalla se suma marcando con data-parcial (y un id) las zonas que cambian: tabla, números, filtros.
// Desde ahí, los enlaces a la misma pantalla (páginas, pestañas, "Limpiar") y sus formularios (filtrar,
// guardar, activar/desactivar) se piden por detrás y se reemplazan solo esas zonas y los mensajes (#mensajes).
// La dirección del navegador se mantiene al día, así que "Atrás" y recargar siguen funcionando.
//
// - Una ventana abierta se cierra al guardar bien. Si el guardado da un error, queda abierta con el error
//   adentro, para no perder lo escrito.
// - Todo formulario manda returnUrl con la dirección actual, para volver a la misma página y filtros.
// - Un enlace o formulario con data-recargar recarga la pantalla como siempre.
// - window.parcial.recargar() actualiza las zonas (y los mensajes) de la pantalla actual.
(function () {
    const SELECTOR_ZONA = "[data-parcial]";
    let ocupado = false;

    const normal = (p) => p.toLowerCase().replace(/\/index\/?$/, "").replace(/\/+$/, "") || "/";
    const mismaPantalla = (url) => url.origin === location.origin && normal(url.pathname) === normal(location.pathname);
    const aqui = () => location.pathname + location.search;

    // La pantalla se suma si tiene alguna zona propia (los mensajes están en todas).
    const pantallaParcial = () => document.querySelector(`${SELECTOR_ZONA}:not(#mensajes)`) !== null;

    // ---------- Mensajes ----------
    function alerta(tipo, texto) {
        const div = document.createElement("div");
        div.className = `alert alert-${tipo} alert-dismissible fade show`;
        div.setAttribute("role", tipo === "danger" ? "alert" : "status");
        div.textContent = texto;
        const cerrar = document.createElement("button");
        cerrar.type = "button";
        cerrar.className = "btn-close";
        cerrar.setAttribute("data-bs-dismiss", "alert");
        cerrar.setAttribute("aria-label", "Cerrar");
        div.appendChild(cerrar);
        return div;
    }

    // Si los mensajes están arriba, fuera de la vista (por ejemplo, al tocar algo en la página 3 de una
    // lista larga), se muestran flotando abajo. Se decide antes de mostrarlos, para que la lista no se corra.
    const fueraDeVista = (host) => host.getBoundingClientRect().top < 0;

    function mostrarMensaje(tipo, texto) {
        const host = document.getElementById("mensajes");
        if (!host) { alert(texto); return; }
        host.classList.toggle("flotante", fueraDeVista(host));
        host.replaceChildren(alerta(tipo, texto));
        acomodarMensajes();
    }

    // El "Hecho" se va solo; los errores y avisos quedan hasta cerrarlos.
    function acomodarMensajes() {
        const host = document.getElementById("mensajes");
        if (!host || !host.querySelector(".alert")) return;

        host.querySelectorAll(".alert-success").forEach((a) => {
            setTimeout(() => bootstrap.Alert.getOrCreateInstance(a).close(), 4000);
        });
    }

    // ---------- Ventanas ----------
    function cerrarVentanas() {
        const abiertas = Array.from(document.querySelectorAll(".modal.show"));
        return Promise.all(abiertas.map((el) => new Promise((listo) => {
            el.addEventListener("hidden.bs.modal", listo, { once: true });
            setTimeout(listo, 700); // por si la animación no avisa
            bootstrap.Modal.getOrCreateInstance(el).hide();
        })));
    }

    function errorEnVentana(form, doc) {
        const ventana = form && form.closest(".modal");
        const error = doc.querySelector("#mensajes .alert-danger");
        if (!ventana || !error) return false;

        const cuerpo = ventana.querySelector(".modal-body") || form;
        cuerpo.querySelector(".alert-parcial")?.remove();
        const copia = document.importNode(error, true);
        copia.classList.add("alert-parcial");
        cuerpo.prepend(copia);
        copia.scrollIntoView({ block: "nearest" });
        return true;
    }

    // ---------- Reemplazo de zonas ----------
    function reemplazarZonas(doc) {
        document.querySelectorAll(SELECTOR_ZONA).forEach((zona) => {
            const nueva = zona.id && doc.getElementById(zona.id);
            if (!nueva) return;
            if (zona.id === "mensajes" && fueraDeVista(zona)) nueva.classList.add("flotante");
            zona.replaceWith(document.importNode(nueva, true));
        });
        if (doc.title) document.title = doc.title;
    }

    /**
     * Pide la pantalla por detrás y reemplaza sus zonas.
     * historial: "push" (navegar), "replace" (después de guardar) o null (no tocar la dirección).
     */
    async function cargar(url, opciones, historial, form) {
        if (ocupado) return;
        ocupado = true;
        document.body.classList.add("parcial-cargando");

        try {
            const res = await fetch(url, {
                ...opciones,
                credentials: "same-origin",
                // Con text/html el servidor responde como a un formulario común (mensaje y vuelta a la pantalla).
                headers: { Accept: "text/html" }
            });
            const final = new URL(res.url);

            // Otra pantalla (por ejemplo, se venció la sesión y pide ingresar): se va ahí como siempre.
            if (res.ok && !mismaPantalla(final)) {
                location.href = res.url;
                return;
            }
            if (!res.ok) {
                mostrarMensaje("danger", "Ocurrió un error inesperado. Probá de nuevo.");
                return;
            }

            const doc = new DOMParser().parseFromString(await res.text(), "text/html");

            // Error al guardar desde una ventana: no cambió nada, se muestra adentro y queda abierta.
            if (errorEnVentana(form, doc)) return;

            await cerrarVentanas();
            reemplazarZonas(doc);

            const nueva = final.pathname + final.search;
            if (historial === "push" && nueva !== aqui()) history.pushState({ parcial: true }, "", nueva);
            else if (historial) history.replaceState({ parcial: true }, "", nueva);

            acomodarMensajes();
            document.dispatchEvent(new CustomEvent("parcial:actualizada"));
        } catch {
            mostrarMensaje("danger", "No se pudo conectar con el sistema. Probá de nuevo.");
        } finally {
            ocupado = false;
            document.body.classList.remove("parcial-cargando");
        }
    }

    // ---------- Enlaces a la misma pantalla ----------
    document.addEventListener("click", (e) => {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        if (!pantallaParcial()) return;

        const a = e.target.closest("a[href]");
        if (!a || a.target || a.hasAttribute("download") || a.hasAttribute("data-recargar") || a.hasAttribute("data-bs-toggle")) return;

        const url = new URL(a.href, location.href);
        if (!mismaPantalla(url) || (url.hash && url.search === location.search)) return;

        e.preventDefault();
        if (a.classList.contains("disabled")) return;
        cargar(url.href, {}, "push");
    });

    // ---------- Formularios de la pantalla ----------
    // Escucha al final (en document): si el script de la pantalla ya manejó el envío, no hace nada.
    document.addEventListener("submit", (e) => {
        if (e.defaultPrevented || !pantallaParcial()) return;

        const form = e.target;
        if (form.hasAttribute("data-recargar") || !form.closest(".contenido-pagina")) return;

        const metodo = (form.getAttribute("method") || "get").toLowerCase();
        const accion = new URL(form.getAttribute("action") || location.href, location.href);

        let datos;
        try { datos = new FormData(form, e.submitter); } catch { datos = new FormData(form); }

        if (metodo === "get") {
            if (!mismaPantalla(accion)) return;
            e.preventDefault();
            accion.search = new URLSearchParams(datos).toString();
            cargar(accion.href, {}, "push", form);
            return;
        }

        e.preventDefault();
        datos.set("returnUrl", aqui()); // volver a la misma página, pestaña y filtros
        cargar(accion.href, { method: "POST", body: new URLSearchParams(datos) }, "replace", form);
    });

    // ---------- Atrás / Adelante ----------
    if (pantallaParcial()) history.replaceState({ parcial: true }, "");
    window.addEventListener("popstate", (e) => {
        if (e.state && e.state.parcial) cargar(location.href, {}, null);
    });

    window.parcial = {
        recargar: () => cargar(location.href, {}, null),
        mostrarMensaje
    };
})();
