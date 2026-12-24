// frm102 (09-giao-dien.md 3.4): keeps the customer list, the room list and the SLA card up to date while the
// employee types, through the page's JSON handlers. The server computes everything; without this file the
// "Tìm" button gives the same result with a round trip.
const form = document.getElementById("ticket-form");
const keyword = form.elements.namedItem("Input.CustomerKeyword");
const customer = form.elements.namedItem("Input.CustomerId");
const room = form.elements.namedItem("Input.RoomId");
const roomHint = document.getElementById("room-hint");
const customerHint = document.getElementById("customer-hint");
const preview = document.getElementById("sla-preview");
const defaultRoomHint = "Chỉ gồm phòng khách đang ở.";
const slaLive = document.getElementById("sla-live");
const defaultCustomerHint = "Tìm khách ở ô bên trái rồi chọn trong danh sách.";

async function getJson(handler, params) {
    const url = `${location.pathname}?handler=${handler}&${new URLSearchParams(params)}`;
    let response;
    let body;
    try {
        response = await fetch(url, { headers: { Accept: "application/json" } });
        body = await response.json();
    } catch {
        // No connection, or a page instead of JSON (the login has expired): no English browser message on screen.
        throw new Error("Không tải được dữ liệu. Tải lại trang rồi thử lại.");
    }
    if (!response.ok) {
        throw new Error(body.error ?? "Không đọc được dữ liệu.");
    }
    return body;
}

function option(value, text) {
    const o = document.createElement("option");
    o.value = value;
    o.textContent = text; // textContent, never innerHTML: names come from users
    return o;
}

// A field the user has just changed loses the error the server put next to it, so a fixed field stops saying
// it is wrong (the server checks again on "Lập phiếu").
function clearError(field) {
    field.classList.remove("is-invalid");
    field.removeAttribute("aria-invalid");
    document.getElementById(`${field.id}-error`)?.remove();
}

for (const field of [customer, room, form.elements.namedItem("Input.Title"), form.elements.namedItem("Input.Description")]) {
    field.addEventListener(field.tagName === "SELECT" ? "change" : "input", () => clearError(field));
}

// "(bắt buộc)" next to Phòng and Nội dung follows the chosen kind (data-needs-* from its factory).
form.querySelectorAll("input[name='Input.TypeKey']").forEach(radio => radio.addEventListener("change", () => {
    document.getElementById("description-required").hidden = radio.dataset.needsDescription !== "true";
    document.getElementById("room-required").hidden = radio.dataset.needsRoom !== "true";
    form.querySelector("fieldset .invalid-feedback")?.remove();
    // An error of the kind chosen before ("phải chọn phòng", "phải mô tả") may not hold for this one (review of PR #104).
    clearError(room);
    clearError(form.elements.namedItem("Input.Description"));
}));

function showMessage(text) {
    const p = document.createElement("p");
    p.className = "text-body-secondary mb-0";
    p.textContent = text;
    preview.replaceChildren(p);
}

// Answers can come back out of order when the customer changes quickly: each request takes a number, and an
// answer is shown only if no later request of the same kind has started (review of PR #84). One counter per
// kind: a new priority asks for a new SLA card, and must not discard the rooms that are still loading.
let searchTimer;
let searchAsk = 0;
let roomsAsk = 0;
let previewAsk = 0;

// The option the user chose last. A search replaces the list and may drop it; emptying the box brings it back.
let chosen = customer.selectedOptions[0];

async function search() {
    clearTimeout(searchTimer);
    const asked = ++searchAsk;
    if (keyword.value.trim().length < 2) {
        // An empty box keeps the chosen customer (as the server does); one letter is too little to search.
        if (keyword.value.trim().length === 1) {
            customerHint.textContent = "Gõ ít nhất 2 ký tự để tìm.";
        } else {
            if (chosen && !customer.value) {
                customer.replaceChildren(chosen);
                customer.value = chosen.value;
                refresh();
            }
            // The line of the last search ("no match", "one letter") is no longer true (review of PR #100).
            customerHint.textContent = customer.value ? "Giữ khách đã chọn." : defaultCustomerHint;
        }
        return;
    }
    try {
        const customers = await getJson("Customers", { keyword: keyword.value });
        if (asked !== searchAsk) {
            return;
        }
        customer.replaceChildren(...customers.map(c => option(c.id, c.text)));
        customerHint.textContent = customers.length > 0
            ? `${customers.length} khách; chọn một dòng.`
            : "Không có khách nào khớp từ khóa.";
        await refresh();
    } catch (e) {
        if (asked === searchAsk) {
            showMessage(e.message);
        }
    }
}

keyword.addEventListener("input", () => {
    clearTimeout(searchTimer);
    searchAsk++; // at once, not after the 300 ms: an answer to the previous keyword is already out of date
    searchTimer = setTimeout(search, 300);
});

// Enter in the search box searches at once. Left alone it would press the form's default button, "Lập phiếu",
// and file the ticket for the customer chosen before the new search (review of PR #84).
keyword.addEventListener("keydown", e => {
    if (e.key === "Enter") {
        e.preventDefault();
        search();
    }
});

// The rooms belong to the customer, the card to the kind, customer and priority.
customer.addEventListener("change", () => {
    chosen = customer.selectedOptions[0];
    refresh();
});
form.querySelectorAll("[data-hc-preview]:not(select[name='Input.CustomerId'])")
    .forEach(f => f.addEventListener("change", refreshPreview));

async function refresh() {
    await Promise.all([refreshRooms(), refreshPreview()]);
}

async function refreshRooms() {
    const asked = ++roomsAsk;
    room.replaceChildren(option("", "— Không chọn phòng —"));
    roomHint.textContent = defaultRoomHint;
    if (!customer.value) {
        return;
    }
    let rooms;
    try {
        rooms = await getJson("ActiveRooms", { customerId: customer.value });
    } catch (e) {
        if (asked === roomsAsk) {
            roomHint.textContent = e.message;
        }
        return;
    }
    if (asked !== roomsAsk) {
        return;
    }
    room.append(...rooms.map(r => option(r.id, r.number)));
    if (rooms.length === 1) {
        // A customer in one room: the ticket is about that room.
        room.value = rooms[0].id;
        clearError(room);
    }
    if (rooms.length === 0) {
        roomHint.textContent = "Khách hiện không lưu trú.";
    }
}

async function refreshPreview() {
    const asked = ++previewAsk;
    const type = form.querySelector("input[name='Input.TypeKey']:checked");
    if (!customer.value || !type) {
        showMessage("Chọn loại phiếu và khách để xem hạn xử lý.");
        return;
    }
    try {
        const lines = await getJson("Preview", {
            type: type.value,
            customerId: customer.value,
            priority: form.elements.namedItem("Input.Priority").value,
        });
        if (asked !== previewAsk) {
            return;
        }
        const dl = document.createElement("dl");
        dl.className = "row mb-0";
        for (const line of lines) {
            const dt = document.createElement("dt");
            dt.className = "col-6 fw-normal text-body-secondary";
            dt.textContent = line.key;
            const dd = document.createElement("dd");
            dd.className = "col-6 fw-semibold";
            dd.textContent = line.value;
            dl.append(dt, dd);
        }
        preview.replaceChildren(dl);
        const due = lines.find(line => line.key === "Hạn SLA");
        slaLive.textContent = due ? `Hạn SLA ${due.value}` : "";
    } catch (e) {
        if (asked === previewAsk) {
            showMessage(e.message);
        }
    }
}
