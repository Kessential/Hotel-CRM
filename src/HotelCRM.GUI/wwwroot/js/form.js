// Shared modal and field-error behaviour (09-giao-dien.md 1). The server decides everything; this file
// only moves the focus, opens the right modal and keeps a POST form from being sent twice.

// A row button can fill a shared modal before it opens, e.g. the "Sửa" button of a row:
//   <button data-bs-toggle="modal" data-bs-target="#m-edit"
//           data-hc-title="Sửa khách KH001" data-hc-values='{"Input.Id":"1","Input.FullName":"Trần Minh Đức"}'>
// Names are the form field names (asp-for), so the same JSON works for any page.
//
// Opened by a button, the modal always starts from an empty form: the "Thêm" button after a "Sửa" must
// not keep the row's values, above all its hidden Input.Id (review of PR #38). form.reset() is not enough:
// a hidden field set by script has no separate default to go back to, and after a failed POST the server
// renders the posted values as the defaults. A field that must not start empty on "Thêm" (a default date,
// a default choice) is given by the "Thêm" button in its own data-hc-values. Input.Id is best an int?, so
// an empty Id means a new row.
const modalTitles = new Map(); // title written in the page, kept before any button changes it
document.querySelectorAll(".modal .modal-title").forEach(t => modalTitles.set(t, t.textContent));

document.addEventListener("show.bs.modal", e => {
    const button = e.relatedTarget; // null when form.js reopens the modal after a failed POST: keep it as is
    if (!button) {
        return;
    }
    const modal = e.target;
    const title = modal.querySelector(".modal-title");
    if (title) {
        title.textContent = button.dataset.hcTitle ?? modalTitles.get(title);
    }
    const form = modal.querySelector("form");
    if (!form) {
        fillReadOnly(modal, JSON.parse(button.dataset.hcValues ?? "{}"));
        return;
    }
    clearErrors(form);
    clearFields(form);
    if (button.dataset.hcValues) {
        const values = JSON.parse(button.dataset.hcValues);
        for (const [name, value] of Object.entries(values)) {
            setField(form, name, String(value));
        }
    }
});

// A read-only modal (no form) is filled from the same data-hc-values: data-hc-field="Name" takes the text,
// data-hc-class="Name" the CSS classes, data-hc-href="Name" the address, and data-hc-if="Name" is shown only when the
// value is not empty.
function fillReadOnly(modal, values) {
    const each = (key, apply) => modal.querySelectorAll(`[data-hc-${key}]`)
        .forEach(e => apply(e, String(values[e.getAttribute(`data-hc-${key}`)] ?? "")));
    each("field", (e, value) => { e.textContent = value; });
    each("class", (e, value) => { e.className = value; });
    each("href", (e, value) => { e.setAttribute("href", value); });
    each("if", (e, value) => { e.hidden = value === ""; });
}

// Errors from an earlier failed POST belong to another row: drop the marks the server put on the fields
// (FieldErrorTagHelper) and the messages under them (<hc-error>), keeping any hint the page linked itself.
function clearErrors(form) {
    for (const message of form.querySelectorAll(".invalid-feedback[id]")) {
        for (const field of form.querySelectorAll(`[aria-describedby~="${CSS.escape(message.id)}"]`)) {
            const rest = field.getAttribute("aria-describedby").split(/\s+/).filter(id => id !== message.id);
            if (rest.length > 0) {
                field.setAttribute("aria-describedby", rest.join(" "));
            } else {
                field.removeAttribute("aria-describedby");
            }
        }
        message.remove();
    }
    for (const field of form.querySelectorAll(".is-invalid")) {
        field.classList.remove("is-invalid");
        field.removeAttribute("aria-invalid");
    }
}

// Empties every field the user can fill, and every hidden field that carries data (Input.Id). Kept as is:
// hidden fields of the framework, whose names start with "_" (the antiforgery token, the "_modal" mark of
// ModalFormTagHelper), and the hidden "false" that asp-for writes next to a checkbox of the same name.
const NOT_DATA = ["submit", "button", "reset", "image"]; // inputs whose value is their caption

function clearFields(form) {
    for (const f of form.elements) {
        if (f.type === "hidden") {
            const pairedWithCheckbox = [...form.elements].some(o => o !== f && o.name === f.name);
            if (!f.name.startsWith("_") && !pairedWithCheckbox) {
                f.value = "";
            }
        } else if (f.type === "checkbox" || f.type === "radio") {
            f.checked = false;
        } else if (f.tagName === "SELECT") {
            f.selectedIndex = 0;
        } else if (f.tagName === "TEXTAREA" || (f.tagName === "INPUT" && !NOT_DATA.includes(f.type))) {
            f.value = "";
        }
    }
}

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

// The box itself: date.js and combo.js also mark the wrapper around theirs, which cannot take the cursor.
const WRONG_FIELD = ":is(input, select, textarea).is-invalid";

// On open, the cursor goes to the first field with an error, or else the first field.
document.addEventListener("shown.bs.modal", e => {
    const field = e.target.querySelector(WRONG_FIELD)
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

// A POST form is sent once. A second click or Enter while the answer is on its way would post twice, e.g. two
// gift redemptions while the balance still allows it. The button is marked busy, not disabled: a disabled button
// is left out of the posted data, and "Xem trước" of frm206 posts its own handler through its formaction.
// GET forms (filters) are left alone: sending them twice changes nothing.
const busyButtons = new Map(); // button -> its caption, given back when the page comes back from history

document.addEventListener("submit", e => {
    const form = e.target;
    if (form.method !== "post" || e.defaultPrevented) {
        return;
    }
    if (form.dataset.hcBusy) {
        e.preventDefault();
        return;
    }
    form.dataset.hcBusy = "true";
    form.setAttribute("aria-busy", "true");
    const button = e.submitter;
    if (button?.classList.contains("btn")) { // the "Đăng xuất" icon button of the top bar keeps its look
        busyButtons.set(button, [...button.childNodes]);
        const spinner = document.createElement("span");
        spinner.className = "spinner-border spinner-border-sm";
        spinner.setAttribute("aria-hidden", "true");
        button.replaceChildren(spinner, " Đang thực hiện…");
        button.classList.add("disabled");
        button.setAttribute("aria-disabled", "true");
    }
});

// "Back" can show this page from the browser cache, still busy: give the forms and buttons back.
window.addEventListener("pageshow", e => {
    if (!e.persisted) {
        return;
    }
    for (const form of document.querySelectorAll("form[data-hc-busy]")) {
        delete form.dataset.hcBusy;
        form.removeAttribute("aria-busy");
    }
    for (const [button, caption] of busyButtons) {
        button.replaceChildren(...caption);
        button.classList.remove("disabled");
        button.removeAttribute("aria-disabled");
    }
    busyButtons.clear();
});

// After a POST that came back with errors: reopen its modal, or, for a form on the page itself, put the
// cursor on the first field with an error.
const reopen = document.querySelector(".modal[data-hc-reopen]");
if (reopen) {
    bootstrap.Modal.getOrCreateInstance(reopen).show();
} else {
    document.querySelector(WRONG_FIELD)?.focus();
}
