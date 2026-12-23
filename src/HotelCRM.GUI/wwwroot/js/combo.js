// Lists that can be searched by typing. A browser's own list only jumps to a first letter and is drawn in the browser's
// font, so this file puts a text box over each <select class="form-select"> and a list of its own below. The <select>
// stays in the form with its name, value and events: the server and the other scripts read and write it as before, and only
// one of its options can be chosen. Without this file the browser's own list still works.
(() => {
    // "Kỹ thuật" -> "ky thuat"
    const fold = text => text.normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/đ/gi, "d").toLowerCase();

    // Every word typed starts a word of the option: "an" finds "Nguyễn Văn An", not "đang giữ".
    function matches(option, typed) {
        const words = fold(option.textContent).split(/[^a-z0-9.]+/);
        return fold(typed).split(/\s+/).filter(Boolean).every(part => words.some(word => word.startsWith(part)));
    }

    function element(tag, className, text) {
        const e = document.createElement(tag);
        e.className = className;
        if (text !== undefined) {
            e.textContent = text;
        }
        return e;
    }

    const syncs = []; // one per list: shows the option its <select> holds now

    function build(select, number) {
        const wrap = element("div", "hc-combo");
        const text = element("input", "form-control");
        const icon = element("i", "bi bi-chevron-down");
        const list = element("div", "hc-pick-list");
        const id = select.id || `hc-combo-${number}`;
        text.type = "text";
        text.id = `${id}-text`;
        text.autocomplete = "off";
        text.setAttribute("role", "combobox");
        text.setAttribute("aria-autocomplete", "list");
        text.setAttribute("aria-expanded", "false");
        text.setAttribute("aria-controls", `${id}-list`);
        icon.setAttribute("aria-hidden", "true");
        list.id = `${id}-list`;
        list.setAttribute("role", "listbox");
        list.hidden = true;
        for (const label of Array.from(select.labels)) {
            label.htmlFor = text.id;
        }
        select.setAttribute("aria-hidden", "true");
        select.tabIndex = -1;
        select.before(wrap);
        wrap.append(text, icon, select, list);

        const rows = () => [...list.querySelectorAll("[role=option]:not([aria-disabled])")];
        const marked = () => rows().find(row => row.getAttribute("aria-selected") === "true");

        function mark(row) {
            marked()?.setAttribute("aria-selected", "false");
            row?.setAttribute("aria-selected", "true");
            row?.scrollIntoView({ block: "nearest" });
            text.setAttribute("aria-activedescendant", row?.id ?? "");
        }

        // The box shows the chosen option and the error marks of the <select>, whoever sets them: form.js, the script of
        // the page or the server. Not while the user is typing in it.
        function sync() {
            if (list.hidden) {
                text.value = select.selectedOptions[0]?.textContent.trim() ?? "";
            }
            text.disabled = select.disabled;
            const wrong = select.classList.contains("is-invalid");
            text.classList.toggle("is-invalid", wrong);
            wrap.classList.toggle("is-invalid", wrong); // the message after the wrapper shows (.is-invalid ~ .invalid-feedback)
            for (const name of ["aria-describedby", "aria-invalid"]) {
                if (select.hasAttribute(name)) {
                    text.setAttribute(name, select.getAttribute(name));
                } else {
                    text.removeAttribute(name);
                }
            }
        }

        function close() {
            list.hidden = true;
            list.replaceChildren();
            text.setAttribute("aria-expanded", "false");
            text.removeAttribute("aria-activedescendant");
            sync(); // a text that was not chosen gives way to the option still held
        }

        function choose(option) {
            const changed = option.value !== select.value;
            select.value = option.value;
            close();
            if (changed) {
                select.dispatchEvent(new Event("input", { bubbles: true }));
                select.dispatchEvent(new Event("change", { bubbles: true }));
            }
        }

        function open(typed) {
            list.replaceChildren();
            let group = null;
            [...select.options].forEach((option, i) => {
                // "Tất cả", "— Chọn phòng —" have no value: in the full list only.
                if (typed && (option.value === "" || !matches(option, typed))) {
                    return;
                }
                const parent = option.parentElement;
                if (parent !== group && parent.tagName === "OPTGROUP") {
                    list.append(element("div", "hc-combo-group", parent.label));
                }
                group = parent;
                const row = element("div", "hc-combo-row", option.textContent.trim());
                row.id = `${id}-option-${i}`;
                row.setAttribute("role", "option");
                row.setAttribute("aria-selected", "false");
                row.option = option;
                if (option.disabled) {
                    row.setAttribute("aria-disabled", "true");
                }
                list.append(row);
            });
            if (!list.hasChildNodes()) {
                list.append(element("p", "hc-note", "Không có lựa chọn nào khớp."));
            }
            list.hidden = false;
            text.setAttribute("aria-expanded", "true");
            // Upwards when the window has no room left below the box.
            const box = text.getBoundingClientRect();
            const below = window.innerHeight - box.bottom;
            list.classList.toggle("hc-combo-up", below < list.offsetHeight + 8 && box.top > below);
            // Enter takes the marked row: the chosen one, or after typing the one that starts with the text.
            mark(typed
                ? rows().find(row => fold(row.textContent).startsWith(fold(typed))) ?? rows()[0]
                : rows().find(row => row.option === select.selectedOptions[0]));
        }

        text.addEventListener("focus", () => text.select());
        // A click in a box that already has the cursor (the first one of a modal) would drop the selection after "click", and
        // the text typed next would go into the middle of the old one.
        text.addEventListener("mousedown", e => {
            if (list.hidden && document.activeElement === text) {
                e.preventDefault();
            }
        });
        text.addEventListener("click", () => {
            if (list.hidden) {
                text.select();
                open("");
            }
        });
        text.addEventListener("input", () => open(text.value.trim()));
        text.addEventListener("blur", close);
        text.addEventListener("keydown", e => {
            if (e.key === "ArrowDown" || e.key === "ArrowUp") {
                e.preventDefault();
                if (list.hidden) {
                    open("");
                } else if (rows().length > 0) {
                    const all = rows();
                    const step = e.key === "ArrowDown" ? 1 : -1;
                    const at = all.indexOf(marked());
                    mark(all[at < 0 && step < 0 ? all.length - 1 : (at + step + all.length) % all.length]);
                }
            } else if (e.key === "Enter") {
                e.preventDefault(); // never sends the form from here, as with the browser's own list
                if (list.hidden) {
                    open("");
                } else if (marked()) {
                    choose(marked().option);
                }
            } else if (e.key === "Escape" && !list.hidden) {
                e.stopPropagation(); // closes the list only, not the modal under it
                close();
                text.select();
            }
        });
        // Pressing the mouse in the list must not take the focus from the box: "blur" would close the list first.
        list.addEventListener("mousedown", e => e.preventDefault());
        list.addEventListener("click", e => {
            const row = e.target.closest("[role=option]:not([aria-disabled])");
            if (row) {
                choose(row.option);
            }
        });
        select.addEventListener("change", sync);
        // Other scripts also change the options (free rooms of the dates) and drop the error marks.
        new MutationObserver(sync).observe(select, {
            childList: true, subtree: true, attributes: true, attributeFilter: ["class", "disabled", "aria-invalid", "aria-describedby"],
        });
        syncs.push(sync);
        sync();
        if (document.activeElement === select) {
            text.focus(); // form.js had put the cursor on this field because of its error
        }
    }

    document.querySelectorAll("select.form-select").forEach(build);

    // form.js has just emptied and filled the fields of the modal being opened: show their new values.
    document.addEventListener("show.bs.modal", () => syncs.forEach(sync => sync()));
    document.addEventListener("reset", () => queueMicrotask(() => syncs.forEach(sync => sync())));
    // "Back" gives the fields the values they had when the page was left.
    window.addEventListener("pageshow", () => syncs.forEach(sync => sync()));
})();
