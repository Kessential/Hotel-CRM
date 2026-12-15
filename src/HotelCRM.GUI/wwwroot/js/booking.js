// Booking modal of frm203 (09-giao-dien.md 4.5): suggests customers while a name or phone is typed, lists the
// free rooms once both dates are set, and shows the price line of the chosen room. The server searches,
// calculates and checks; this file only shows its answers, always with textContent (guest names are user input).
// Loaded after form.js, so on opening it runs after form.js has emptied the fields.
(() => {
    const modal = document.getElementById("m-book");
    if (!modal) {
        return; // the stay detail page has no booking modal
    }
    const form = modal.querySelector("form");
    const part = name => form.querySelector(`[data-booking="${name}"]`);
    const field = name => form.elements.namedItem(`Input.${name}`);
    const keyword = field("CustomerKeyword");
    const checkIn = field("CheckInDate");
    const checkOut = field("CheckOutDate");
    const room = field("RoomId");
    const suggestions = part("suggestions");
    const note = part("rooms-note");
    const summary = part("summary");
    const askForDates = "Chọn ngày nhận và ngày trả để xem phòng trống.";

    // Answers can come back out of order; only the answer to the last question is shown.
    let customerAsk = 0;
    let roomAsk = 0;

    async function ask(url, values) {
        const address = new URL(url, location.origin);
        for (const [name, value] of Object.entries(values)) {
            address.searchParams.set(name, value);
        }
        try {
            const response = await fetch(address);
            const answer = await response.json();
            return response.ok ? answer : { error: answer.error };
        } catch {
            // No connection, or a page instead of JSON (the login has expired).
            return { error: "Không tải được dữ liệu. Tải lại trang rồi thử lại." };
        }
    }

    function line(text, tag = "div") {
        const element = document.createElement(tag);
        element.className = "list-group-item";
        element.textContent = text;
        return element;
    }

    function showCustomer(id, label) {
        field("CustomerId").value = id;
        field("CustomerLabel").value = label;
        part("picked-name").textContent = label;
        part("picked").classList.toggle("d-none", !id);
        part("search").classList.toggle("d-none", Boolean(id));
        suggestions.replaceChildren();
        suggestions.removeAttribute("aria-busy");
        suggestions.classList.add("d-none");
    }

    keyword.addEventListener("input", async () => {
        const text = keyword.value.trim();
        const asked = ++customerAsk;
        if (text.length < 2) {
            suggestions.removeAttribute("aria-busy"); // a search still on its way is dropped
            suggestions.classList.add("d-none");
            return;
        }
        // Shown while the server searches, so an empty list is not read as "no customer".
        suggestions.replaceChildren(line("Đang tìm…"));
        suggestions.classList.remove("d-none");
        suggestions.setAttribute("aria-busy", "true");
        const answer = await ask(form.dataset.customersUrl, { keyword: text });
        if (asked !== customerAsk) {
            return;
        }
        suggestions.removeAttribute("aria-busy");
        suggestions.replaceChildren();
        suggestions.classList.remove("d-none");
        if (answer.error) {
            suggestions.append(line(answer.error));
            return;
        }
        for (const customer of answer.items) {
            const choice = line(customer.label, "button");
            choice.type = "button";
            choice.classList.add("list-group-item-action");
            choice.addEventListener("click", () => {
                showCustomer(customer.id, customer.label);
                keyword.classList.remove("is-invalid");
                checkIn.focus();
            });
            suggestions.append(choice);
        }
        if (answer.total === 0) {
            const empty = line(`Không tìm thấy khách "${text}". `);
            const link = document.createElement("a");
            link.href = "/frm201_dm_customer";
            link.textContent = "Thêm khách mới ở Hồ sơ khách";
            empty.append(link);
            suggestions.append(empty);
        } else if (answer.total > answer.items.length) {
            suggestions.append(line(`Hiện ${answer.items.length} trong ${answer.total} khách; gõ rõ hơn.`));
        }
    });

    // Enter in the search box must not send the form ("Thực hiện").
    keyword.addEventListener("keydown", e => {
        if (e.key === "Enter") {
            e.preventDefault();
        }
    });

    part("change").addEventListener("click", () => {
        showCustomer("", "");
        keyword.value = "";
        keyword.focus();
    });

    function showSummary() {
        const text = room.selectedOptions[0]?.dataset.summary ?? "";
        summary.textContent = text;
        summary.classList.toggle("d-none", !text);
    }

    function setRooms(rooms) {
        const chosen = room.value;
        room.length = 1; // keep "— Chọn phòng —"
        for (const item of rooms) {
            const option = new Option(item.label, item.id);
            option.dataset.summary = item.summary;
            room.add(option);
        }
        // The chosen room stays chosen when it is still free for the new dates.
        room.value = rooms.some(item => String(item.id) === chosen) ? chosen : "";
        showSummary();
    }

    async function loadRooms() {
        const asked = ++roomAsk;
        if (!checkIn.value || !checkOut.value) {
            setRooms([]);
            note.textContent = askForDates;
            return;
        }
        note.textContent = "Đang tìm phòng trống…";
        const answer = await ask(form.dataset.roomsUrl, { checkIn: checkIn.value, checkOut: checkOut.value });
        if (asked !== roomAsk) {
            return;
        }
        setRooms(answer.rooms ?? []);
        if (answer.error) {
            note.textContent = answer.error;
        } else {
            note.textContent = answer.rooms.length > 0
                ? `${answer.rooms.length} phòng trống.`
                : "Không còn phòng trống trong khoảng ngày này.";
        }
    }

    checkIn.addEventListener("change", loadRooms);
    checkOut.addEventListener("change", loadRooms);
    room.addEventListener("change", showSummary);

    // Opened by the button: also empty what this file drew. Listening on document, as form.js does, makes this run
    // after form.js has emptied the fields; a listener on the modal itself would run before.
    document.addEventListener("show.bs.modal", e => {
        if (e.target === modal && e.relatedTarget) {
            customerAsk++;
            showCustomer("", "");
            loadRooms();
        }
    });

    // Opened again after a refused POST: the server has rendered the rooms and the chosen one.
    showSummary();
})();
