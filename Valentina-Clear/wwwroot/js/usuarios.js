// usuarios.js - Pantalla Usuarios (solo la dueña): tabla, alta, edición y activar/desactivar.

(function () {
    const host = document.getElementById("usuariosTableHost");
    if (!host) return;

    function getAntiForgeryToken(form) {
        const token = form.querySelector('input[name="__RequestVerificationToken"]');
        return token ? token.value : "";
    }

    async function replaceTable(res) {
        const text = await res.text();
        if (!res.ok) {
            alert(text);
            return false;
        }
        host.innerHTML = text;
        return true;
    }

    // Activar / desactivar (delegación: la tabla se reemplaza por AJAX)
    host.addEventListener("click", async (e) => {
        const btn = e.target.closest(".btnUsuarioToggle");
        if (!btn) return;

        const form = btn.closest("form");
        const body = new URLSearchParams();
        body.append("__RequestVerificationToken", form ? getAntiForgeryToken(form) : "");
        body.append("id", btn.getAttribute("data-id") || "");

        const res = await fetch("/Usuarios/ToggleActivo", {
            method: "POST",
            headers: { "X-Requested-With": "XMLHttpRequest" },
            body
        });

        await replaceTable(res);
    });

    // Modal editar: precargar datos
    const editModal = document.getElementById("modalEditarUsuario");
    if (editModal) {
        editModal.addEventListener("show.bs.modal", (event) => {
            const btn = event.relatedTarget;
            if (!btn) return;

            document.getElementById("usuarioEditId").value = btn.getAttribute("data-id") || "";
            document.getElementById("usuarioEditUserName").value = btn.getAttribute("data-username") || "";
            document.getElementById("usuarioEditEmail").value = btn.getAttribute("data-email") || "";
            document.getElementById("usuarioEditRol").value = btn.getAttribute("data-rol") || "Usuario";
            document.getElementById("usuarioEditPassword").value = "";
            document.getElementById("usuarioEditPasswordConfirm").value = "";
        });
    }

    // Crear / editar -> reemplaza la tabla
    function hijackForm(formId) {
        const form = document.getElementById(formId);
        if (!form) return;

        form.addEventListener("submit", async (e) => {
            e.preventDefault();

            const res = await fetch(form.action, {
                method: "POST",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body: new URLSearchParams(new FormData(form))
            });

            if (!(await replaceTable(res))) return;

            const modalEl = form.closest(".modal");
            const m = modalEl ? bootstrap.Modal.getInstance(modalEl) : null;
            if (m) m.hide();
            form.reset();
        });
    }

    hijackForm("formUsuarioCreate");
    hijackForm("formUsuarioEdit");
})();
