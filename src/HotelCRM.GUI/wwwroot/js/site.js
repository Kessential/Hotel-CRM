// Sidebar collapse (B2). The class sits on <html> so the inline script in _Layout's <head>
// can restore it before the first paint; localStorage remembers the choice between pages.
const toggle = document.getElementById("hc-toggle");
if (toggle) {
    const root = document.documentElement;
    toggle.setAttribute("aria-expanded", String(!root.classList.contains("hc-collapsed")));
    toggle.addEventListener("click", () => {
        const collapsed = root.classList.toggle("hc-collapsed");
        toggle.setAttribute("aria-expanded", String(!collapsed));
        try {
            localStorage.setItem("hc-side", collapsed ? "collapsed" : "open");
        } catch {
            // Storage blocked (private window): the sidebar still toggles, the choice is just not remembered.
        }
    });
}

// Toasts written by the server (TempData) appear on load. Success toasts hide after 5 s; error toasts stay until closed.
document.querySelectorAll(".toast").forEach(el => bootstrap.Toast.getOrCreateInstance(el).show());

// Server-side field errors (input-validation-error) get aria-invalid for screen readers, and focus goes to the first one.
const invalid = document.querySelectorAll(".input-validation-error");
invalid.forEach(el => el.setAttribute("aria-invalid", "true"));

// A modal with class hc-open opens on load: the server sent its form back with errors.
document.querySelectorAll(".modal.hc-open").forEach(el => {
    el.addEventListener("shown.bs.modal", () => (el.querySelector(".input-validation-error") ?? el.querySelector("input, select"))?.focus(), { once: true });
    bootstrap.Modal.getOrCreateInstance(el).show();
});

// Forms marked data-hc-confirm ask first in the shared confirm modal; "Thực hiện" then submits the form.
const confirmModal = document.getElementById("hc-confirm");
if (confirmModal) {
    let pending = null;
    let trigger = null;
    document.addEventListener("submit", e => {
        const form = e.target;
        if (!form.dataset.hcConfirm) {
            return;
        }
        e.preventDefault();
        pending = form;
        trigger = e.submitter;
        confirmModal.querySelector(".modal-title").textContent = form.dataset.hcConfirm;
        // Red for deletes and cancels (C9); data-hc-confirm-tone="primary" for an ordinary action such as a redemption.
        const primary = form.dataset.hcConfirmTone === "primary";
        const ok = confirmModal.querySelector("[data-hc-confirm-ok]");
        ok.classList.toggle("btn-danger", !primary);
        ok.classList.toggle("btn-primary", primary);
        confirmModal.querySelector(".modal-body").hidden = primary;
        bootstrap.Modal.getOrCreateInstance(confirmModal).show();
    });
    confirmModal.querySelector("[data-hc-confirm-ok]").addEventListener("click", () => {
        const form = pending;
        pending = null;
        form?.submit(); // submit() skips the submit event, so the form does not ask again.
    });
    // Back to the button that opened the dialog when it is closed without confirming.
    confirmModal.addEventListener("hidden.bs.modal", () => {
        if (pending && trigger) {
            trigger.focus();
        }
        pending = null;
    });
}
