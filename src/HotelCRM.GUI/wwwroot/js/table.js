// Column chooser of the shared table (09-giao-dien.md 1). Every <th>/<td> of a chooser table carries
// data-col; the menu is built from the headers, and the hidden columns are remembered per table in
// localStorage, so the choice survives paging and coming back to the page. A header with
// data-hc-default-hidden starts hidden until the user picks columns for that table (e.g. phone, email).
document.querySelectorAll("[data-hc-colmenu]").forEach(menu => {
    const id = menu.dataset.hcColmenu;
    const table = document.querySelector(`[data-hc-table="${id}"]`);
    if (!table) {
        return;
    }

    const storageKey = "hc-cols-" + id;
    // Nothing remembered yet: the columns the page marked as hidden by default.
    let hidden = [...table.querySelectorAll("thead th[data-hc-default-hidden]")].map(th => th.dataset.col);
    try {
        const saved = localStorage.getItem(storageKey);
        if (saved !== null) {
            hidden = JSON.parse(saved);
        }
    } catch {
        // Storage blocked or a broken value: keep the page's default.
    }

    const apply = () => {
        table.querySelectorAll("[data-col]").forEach(cell => {
            cell.hidden = hidden.includes(cell.dataset.col);
        });
    };

    const list = menu.querySelector(".hc-colmenu");
    table.querySelectorAll("thead th[data-col]").forEach(th => {
        const label = document.createElement("label");
        const box = document.createElement("input");
        box.type = "checkbox";
        box.className = "form-check-input";
        box.checked = !hidden.includes(th.dataset.col);
        box.addEventListener("change", () => {
            hidden = box.checked ? hidden.filter(c => c !== th.dataset.col) : [...hidden, th.dataset.col];
            try {
                localStorage.setItem(storageKey, JSON.stringify(hidden));
            } catch {
                // Not remembered, but the column still hides for this page view.
            }
            apply();
        });
        label.append(box, " ", th.dataset.label);
        list.append(label);
    });

    // Esc closes the menu and gives focus back to its button.
    menu.addEventListener("keydown", e => {
        if (e.key === "Escape" && menu.open) {
            menu.open = false;
            menu.querySelector("summary").focus();
        }
    });
    apply();
});
