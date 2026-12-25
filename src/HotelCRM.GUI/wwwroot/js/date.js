// Date boxes in dd/mm/yyyy. A browser draws <input type="date"> in its own language (mm/dd/yyyy on an English
// browser), so this file puts a text box and a small calendar in its place. The original field stays in the form, hidden,
// with its name and its yyyy-MM-dd value: the server and the other scripts read and write it as before. Without this
// file the browser's own date box still works.
(() => {
    const WEEKDAYS = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];
    const boxes = []; // one per date field: { field, text, sync }
    const pad = n => String(n).padStart(2, "0");
    const iso = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    const shown = value => value ? value.split("-").reverse().join("/") : "";

    // Trả về value dạng ISO nếu hợp lệ, hoặc error mô tả nguyên nhân.
    function parse(text) {
        const parts = text.trim().match(/^(\d{1,2})[/.\- ](\d{1,2})[/.\- ](\d{4})$/) ?? text.trim().match(/^(\d{2})(\d{2})(\d{4})$/);
        if (!parts) {
            return { error: "Gõ ngày theo dạng dd/mm/yyyy." };
        }
        const [day, month, year] = parts.slice(1).map(Number);
        const date = new Date(year, month - 1, day);
        return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day ? { value: iso(date) } : { error: "Ngày không tồn tại. Vui lòng kiểm tra lại ngày, tháng và năm." };
    }

    function element(tag, className, text) {
        const e = document.createElement(tag);
        if (className) {
            e.className = className;
        }
        if (text !== undefined) {
            e.textContent = text;
        }
        return e;
    }

    let open = null; // the calendar on screen: { panel, box }

    function closeCalendar() {
        open?.panel.remove();
        open?.box.button.setAttribute("aria-expanded", "false");
        open = null;
    }

    function openCalendar(box) {
        closeCalendar();
        const chosen = box.field.value;
        const start = chosen ? new Date(`${chosen}T00:00`) : new Date();
        let year = start.getFullYear();
        let month = start.getMonth();
        const panel = element("div", "hc-cal");
        panel.setAttribute("role", "dialog");
        panel.setAttribute("aria-label", "Chọn ngày");

        function draw() {
            const head = element("div", "hc-cal-head");
            const step = (text, label, change) => {
                const b = element("button", "hc-cal-step", text);
                b.type = "button";
                b.setAttribute("aria-label", label);
                b.addEventListener("click", () => {
                    const d = new Date(year, month + change, 1);
                    year = d.getFullYear();
                    month = d.getMonth();
                    draw();
                });
                return b;
            };
            const list = (label, values, current, name, set) => {
                const s = element("select", "form-select form-select-sm");
                s.setAttribute("aria-label", label);
                for (const v of values) {
                    s.add(new Option(name(v), v, false, v === current));
                }
                s.addEventListener("change", () => {
                    set(Number(s.value));
                    draw();
                });
                return s;
            };
            const months = Array.from({ length: 12 }, (_, i) => i);
            const thisYear = new Date().getFullYear();
            const first = Math.min(year, thisYear - 100);
            const last = Math.max(year, thisYear + 5);
            const years = Array.from({ length: last - first + 1 }, (_, i) => last - i);
            head.append(
                step("‹", "Tháng trước", -1),
                list("Tháng", months, month, m => `Tháng ${m + 1}`, m => { month = m; }),
                list("Năm", years, year, y => y, y => { year = y; }),
                step("›", "Tháng sau", 1));

            const grid = element("div", "hc-cal-grid");
            WEEKDAYS.forEach(day => grid.append(element("span", "hc-cal-day", day)));
            const offset = (new Date(year, month, 1).getDay() + 6) % 7; // the week starts on Monday
            for (let i = 0; i < offset; i++) {
                grid.append(element("span"));
            }
            const days = new Date(year, month + 1, 0).getDate();
            for (let day = 1; day <= days; day++) {
                const value = iso(new Date(year, month, day));
                const b = element("button", null, day);
                b.type = "button";
                b.setAttribute("aria-label", shown(value));
                if (value === iso(new Date())) {
                    b.classList.add("hc-cal-today");
                }
                if (value === box.field.value) {
                    b.setAttribute("aria-pressed", "true");
                }
                b.addEventListener("click", () => {
                    box.set(value);
                    closeCalendar();
                    box.text.focus();
                });
                grid.append(b);
            }
            panel.replaceChildren(head, grid);
        }

        draw();
        box.wrap.append(panel);
        box.button.setAttribute("aria-expanded", "true");
        open = { panel, box };
    }

    function build(field) {
        const wrap = element("div", "hc-date");
        const text = element("input", field.className);
        const button = element("button", "hc-date-btn");
        const icon = element("i", "bi bi-calendar3");
        icon.setAttribute("aria-hidden", "true");
        button.type = "button";
        button.setAttribute("aria-label", "Mở lịch");
        button.setAttribute("aria-expanded", "false");
        button.append(icon);
        text.type = "text";
        text.inputMode = "numeric";
        text.placeholder = "dd/mm/yyyy";
        text.autocomplete = "off";
        text.maxLength = 10;
        // The label, the error message and the focus after an error belong to the box the user sees.
        for (const name of ["id", "aria-describedby", "aria-invalid"]) {
            if (field.hasAttribute(name)) {
                text.setAttribute(name, field.getAttribute(name));
                field.removeAttribute(name);
            }
        }
        if (field.classList.contains("is-invalid")) {
            wrap.classList.add("is-invalid"); // the message next to the wrapper shows (Bootstrap: .is-invalid ~ .invalid-feedback)
        }
        field.before(wrap);
        field.className = "";
        field.type = "hidden";
        wrap.append(text, button, field);

        const box = {
            field, text, wrap, button,
            sync() { text.value = shown(field.value); },
            set(value) {
                const changed = field.value !== value;
                field.value = value;
                box.sync();
                box.mark(null);
                if (changed) field.dispatchEvent(new Event("change", { bubbles: true }));
            },
            // Client feedback only. The server still validates submitted values.
            mark(message) {
                wrap.querySelector(".hc-date-error")?.remove();
                text.classList.toggle("is-invalid", message !== null);
                if (message !== null) {
                    const error = element("div", "hc-date-error", message);
                    error.setAttribute("role", "alert");
                    wrap.append(error);
                }
            },
            // Reads what was typed into the hidden field. False when it is not a date.
            read() {
                const typed = text.value.trim();
                const { value, error } = typed === "" ? { value: "" } : parse(typed);
                if (error) {
                    box.mark(error);
                    return false;
                }
                if (value !== field.value) {
                    box.set(value);
                } else {
                    box.sync();
                    if (wrap.querySelector(".hc-date-error")) box.mark(null);
                }
                return true;
            },
        };
        // Clear stale feedback while typing. Removing it on blur can move a wrapped
        // submit button between pointerdown and click.
        text.addEventListener("input", () => {
            if (wrap.querySelector(".hc-date-error")) box.mark(null);
        });
        text.addEventListener("change", () => box.read());
        button.addEventListener("click", () => open?.box === box ? closeCalendar() : openCalendar(box));
        box.sync();
        boxes.push(box);
    }

    document.querySelectorAll("input[type=date]").forEach(build);

    // form.js has just emptied and filled the fields of the modal being opened: show their new values.
    document.addEventListener("show.bs.modal", e => {
        for (const box of boxes) {
            if (e.target.contains(box.field) && e.relatedTarget) {
                box.wrap.classList.remove("is-invalid");
                box.mark(null);
                box.sync();
            }
        }
    });

    // A text that is no date stops the form here: sent as it is, it would count as an empty box. In the capture phase, so
    // form.js does not mark the form as busy.
    document.addEventListener("submit", e => {
        const fields = boxes.filter(box => box.field.form === e.target && !box.field.disabled);
        const wrong = fields.filter(box => !box.read());
        if (!wrong.length && e.target.matches(".hc-filter")) {
            // Compare normalized yyyy-MM-dd strings only after both inputs parse.
            const start = fields.find(box => box.field.name === "from")?.field.value;
            const end = fields.find(box => box.field.name === "to");
            if (start && end?.field.value && start > end.field.value) {
                end.mark("Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
                wrong.push(end);
            }
        }
        if (wrong.length > 0) {
            e.preventDefault();
            wrong[0].text.focus();
        }
    }, true);

    document.addEventListener("hidden.bs.modal", e => {
        if (open && e.target.contains(open.box.field)) closeCalendar();
    });
    document.addEventListener("click", e => {
        if (open && !open.box.wrap.contains(e.target) && document.contains(e.target)) {
            closeCalendar();
        }
    });
    // Esc closes the calendar only, not the modal under it.
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && open) {
            const box = open.box;
            e.stopPropagation();
            closeCalendar();
            box.text.focus();
        }
    }, true);
})();
