// frm102 (09-giao-dien.md 3.4): finds the customer while the employee types, and keeps the rooms and the deadline card up
// to date, through the page's JSON handlers. The server computes everything.
(() => {
const form = document.getElementById("ticket-form");
const field = name => form.elements.namedItem(`Input.${name}`);
const customer = field("CustomerId"); // hidden: the Id of the chosen customer
const room = field("RoomId");
const box = document.getElementById("customer-box");
const search = document.getElementById("customer-search");
const list = document.getElementById("customer-list");
const picked = document.getElementById("customer-picked");
const stay = document.getElementById("picked-stay");
const preview = document.getElementById("sla-preview");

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

function element(tag, className, text) {
    const e = document.createElement(tag);
    e.className = className;
    e.textContent = text; // textContent, never innerHTML: names come from users
    return e;
}

// One line of the deadline card, the same markup as in the .cshtml.
function pair(name, value) {
    const row = element("div", "", "");
    row.append(element("dt", "", name), element("dd", "", value));
    return row;
}

const tierBadge = tier => element("span", `hc-tier hc-tier-${tier.toLowerCase()}`, tier);

// A field the user has just changed loses the error the server put next to it, so a fixed field stops saying
// it is wrong (the server checks again on "Lập phiếu").
function clearError(field) {
    field.classList.remove("is-invalid");
    field.removeAttribute("aria-invalid");
    document.getElementById(`${field.id}-error`)?.remove();
}

for (const f of [room, field("Title"), field("Description")]) {
    f.addEventListener(f.tagName === "SELECT" ? "change" : "input", () => clearError(f));
}

// "(bắt buộc)" next to Phòng and Nội dung follows the chosen kind (data-needs-* from its factory).
form.querySelectorAll("input[name='Input.TypeKey']").forEach(radio => radio.addEventListener("change", () => {
    document.getElementById("description-required").hidden = radio.dataset.needsDescription !== "true";
    document.getElementById("room-required").hidden = radio.dataset.needsRoom !== "true";
    form.querySelector("fieldset .invalid-feedback")?.remove();
    // An error of the kind chosen before ("phải chọn phòng", "phải mô tả") may not hold for this one (review of PR #104).
    clearError(room);
    clearError(field("Description"));
}));

// Answers can come back out of order when the user types or changes quickly: each request takes a number, and an answer
// is shown only if no later request of the same kind has started (review of PR #84). One counter per kind: a new
// priority asks for a new deadline, and must not discard the rooms that are still loading.
let searchTimer;
let searchAsk = 0;
let roomsAsk = 0;
let previewAsk = 0;

// Closing also drops the search that is waiting or on its way, so its answer cannot open the list again.
function closeList() {
    clearTimeout(searchTimer);
    searchAsk++;
    list.hidden = true;
    list.replaceChildren();
    search.setAttribute("aria-expanded", "false");
    search.removeAttribute("aria-activedescendant");
}

function openList(...rows) {
    list.replaceChildren(...rows);
    list.hidden = false;
    search.setAttribute("aria-expanded", "true");
}

async function find() {
    clearTimeout(searchTimer);
    const asked = ++searchAsk;
    const keyword = search.value.trim();
    if (keyword.length < 2) {
        closeList();
        return;
    }
    let customers;
    try {
        customers = await getJson("Customers", { keyword });
    } catch (e) {
        if (asked === searchAsk) {
            openList(element("p", "hc-note", e.message));
        }
        return;
    }
    if (asked !== searchAsk) {
        return;
    }
    if (customers.length === 0) {
        openList(element("p", "hc-note", "Không có khách nào khớp từ khóa."));
        return;
    }
    openList(...customers.map((c, i) => {
        const row = element("div", "hc-pick-row", "");
        row.id = `customer-${i}`;
        row.setAttribute("role", "option");
        row.setAttribute("aria-selected", "false");
        row.append(element("b", "", c.name), element("span", "", c.phone), tierBadge(c.tier));
        row.addEventListener("click", () => choose(c));
        return row;
    }));
}

search.addEventListener("input", () => {
    closeList(); // at once, not after the 300 ms: Enter must not take a customer found with the previous keyword
    searchTimer = setTimeout(find, 300);
});

// Arrows move in the list and Enter takes the marked customer. Enter never files the ticket from here (review of PR #84);
// with nothing marked it searches at once.
search.addEventListener("keydown", e => {
    const rows = [...list.querySelectorAll("[role=option]")];
    const at = rows.findIndex(row => row.getAttribute("aria-selected") === "true");
    if (e.key === "Enter") {
        e.preventDefault();
        if (at >= 0) {
            rows[at].click();
        } else {
            find();
        }
    } else if (e.key === "Escape") {
        closeList();
    } else if ((e.key === "ArrowDown" || e.key === "ArrowUp") && rows.length > 0) {
        e.preventDefault();
        const next = (at + (e.key === "ArrowDown" ? 1 : -1) + rows.length) % rows.length;
        rows.forEach((row, i) => row.setAttribute("aria-selected", String(i === next)));
        rows[next].scrollIntoView({ block: "nearest" });
        search.setAttribute("aria-activedescendant", rows[next].id);
    }
});

document.addEventListener("click", e => {
    if (!box.contains(e.target)) {
        closeList();
    }
});

function choose(c) {
    customer.value = c.id;
    document.getElementById("picked-name").textContent = c.name;
    document.getElementById("picked-phone").textContent = c.phone;
    document.getElementById("picked-tier").replaceChildren(tierBadge(c.tier));
    stay.textContent = "";
    search.classList.remove("is-invalid");
    document.getElementById(`${customer.id}-error`)?.remove();
    closeList();
    box.hidden = true;
    picked.hidden = false;
    document.getElementById("customer-change").focus();
    refreshRooms();
    refreshPreview();
}

document.getElementById("customer-change").addEventListener("click", () => {
    customer.value = "";
    search.value = "";
    picked.hidden = true;
    box.hidden = false;
    search.focus();
    refreshRooms();
    refreshPreview();
});

form.querySelectorAll("[data-hc-preview]").forEach(f => f.addEventListener("change", refreshPreview));

async function refreshRooms() {
    const asked = ++roomsAsk;
    room.length = 1; // keeps "Không gắn phòng"
    if (!customer.value) {
        return;
    }
    let rooms;
    try {
        rooms = await getJson("ActiveRooms", { customerId: customer.value });
    } catch (e) {
        if (asked === roomsAsk) {
            stay.textContent = `, ${e.message}`;
        }
        return;
    }
    if (asked !== roomsAsk) {
        return;
    }
    rooms.forEach(r => room.add(new Option(r.number, r.id)));
    stay.textContent = rooms.length === 0 ? ", không lưu trú" : `, đang ở phòng ${rooms.map(r => r.number).join(", ")}`;
    if (rooms.length === 1) {
        // A customer in one room: the ticket is about that room.
        room.value = rooms[0].id;
        clearError(room);
    }
}

async function refreshPreview() {
    const asked = ++previewAsk;
    const type = form.querySelector("input[name='Input.TypeKey']:checked");
    if (!customer.value || !type) {
        preview.replaceChildren(element("p", "hc-note", "Chọn loại phiếu và khách để xem hạn xử lý."));
        return;
    }
    try {
        const words = await getJson("Preview", { type: type.value, customerId: customer.value, priority: field("Priority").value });
        if (asked === previewAsk) {
            const facts = element("dl", "hc-pairs border-top pt-3 mt-3", "");
            facts.append(
                pair("Giờ chuẩn", words.baseHours), pair("Ưu tiên", words.priority), pair("Hệ số hạng", words.tierFactor));
            preview.replaceChildren(element("b", "hc-big", words.hours), element("p", "mb-0", words.due), facts);
        }
    } catch (e) {
        if (asked === previewAsk) {
            preview.replaceChildren(element("p", "hc-note", e.message));
        }
    }
}
})();
