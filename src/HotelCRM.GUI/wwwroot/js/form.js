// Shared modal and field-error behaviour (09-giao-dien.md 1). The server decides everything; this file
// only moves the focus and opens the right modal.

// A row button can fill a shared modal before it opens, e.g. the "Sửa" button of a row:
//   <button data-bs-toggle="modal" data-bs-target="#m-edit"
//           data-hc-title="Sửa khách KH001" data-hc-values='{"Input.Id":"1","Input.FullName":"Trần Minh Đức"}'>
// Names are the form field names (asp-for), so the same JSON works for any page.
document.addEventListener("show.bs.modal", e => {
    const button = e.relatedTarget; // null when form.js reopens the modal after a failed POST
    if (!button) {
        return;
    }
    const modal = e.target;
    if (button.dataset.hcTitle) {
        modal.querySelector(".modal-title").textContent = button.dataset.hcTitle;
    }
    if (button.dataset.hcValues) {
        const form = modal.querySelector("form");
        // Errors from an earlier failed POST belong to another row: clear them before filling this one.
        form.querySelectorAll(".is-invalid").forEach(f => f.classList.remove("is-invalid"));
        const values = JSON.parse(button.dataset.hcValues);
        for (const [name, value] of Object.entries(values)) {
            setField(form, name, String(value));
        }
    }
});

// Checkbox (asp-for renders it with a hidden "false" of the same name), radio group, or a single field.
function setField(form, name, value) {
    const field = form.elements.namedItem(name);
    if (!field) {
        return;
    }
    const fields = field instanceof RadioNodeList ? [...field] : [field];
    for (const f of fields) {
        if (f.type === "checkbox") {
            f.checked = value === "true";
        } else if (f.type === "radio") {
            f.checked = f.value === value;
        } else if (f.type !== "hidden" || fields.length === 1) {
            f.value = value;
        }
    }
}

// On open, the cursor goes to the first field with an error, or else the first field.
document.addEventListener("shown.bs.modal", e => {
    const field = e.target.querySelector(".is-invalid")
        ?? e.target.querySelector(".modal-body :is(input, select, textarea):not([type=hidden]):not(:disabled)");
    field?.focus();
});

// Bootstrap gives focus back to the button that opened the modal, but a modal reopened by script has no
// such button: give it to the first button that opens this modal.
document.addEventListener("hidden.bs.modal", e => {
    if (document.activeElement !== document.body) {
        return; // Bootstrap already gave it back (this listener runs after Bootstrap's own)
    }
    document.querySelector(`[data-bs-target="#${e.target.id}"]`)?.focus();
});

// After a POST that came back with errors: reopen its modal, or, for a form on the page itself, put the
// cursor on the first field with an error.
const reopen = document.querySelector(".modal[data-hc-reopen]");
if (reopen) {
    bootstrap.Modal.getOrCreateInstance(reopen).show();
} else {
    document.querySelector(".is-invalid")?.focus();
}
