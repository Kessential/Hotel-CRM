// Column chooser of the shared table (B11). Every <th>/<td> of a chooser table carries data-col;
// the menu is built from the headers and the hidden columns are remembered per table in localStorage.
document.querySelectorAll("[data-hc-colmenu]").forEach(menu => {
    const id = menu.dataset.hcColmenu;
    const table = document.querySelector(`[data-hc-table="${id}"]`);
    if (!table) {
        return;
    }

    const storageKey = "hc-cols-" + id;
    let hidden = [];
    try {
        hidden = JSON.parse(localStorage.getItem(storageKey) || "[]");
    } catch {
        // Storage blocked or corrupt value: start with every column shown.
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

    // Esc closes the menu and returns focus to its button.
    menu.addEventListener("keydown", e => {
        if (e.key === "Escape" && menu.open) {
            menu.open = false;
            menu.querySelector("summary").focus();
        }
    });
    apply();
});
