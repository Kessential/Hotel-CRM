(function () {

    // Chuẩn hóa tiếng Việt để hỗ trợ tìm kiếm không dấu
    function fold(text) {
        return text.normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/gi, "d")
            .toLowerCase();
    }

    // Mỗi từ khóa phải khớp với phần đầu của một từ trong option
    function matches(option, typed) {
        const words = fold(option.textContent).split(/[^a-z0-9.]+/);
        const parts = fold(typed).split(/\s+/).filter(Boolean);
        return parts.every(function (part) {
            return words.some(function (word) {
                return word.startsWith(part);
            });
        });
    }

    // Tạo phần tử HTML với class và nội dung nếu có
    function element(tag, className, text) {
        const e = document.createElement(tag);
        e.className = className;
        if (text !== undefined) {
            e.textContent = text;
        }
        return e;
    }

    // Lưu hàm đồng bộ của từng combobox trên trang
    const syncs = [];

    function build(select, number) {

        // Tạo giao diện combobox
        const wrap = element("div", "hc-combo");
        const text = element("input", "form-control");
        const icon = element("i", "bi bi-chevron-down");
        const list = element("div", "hc-pick-list");
        const id = select.id || `hc-combo-${number}`;
        let filter = "";

        // Thiết lập ô nhập tìm kiếm
        text.type = "text";
        text.id = `${id}-text`;
        text.autocomplete = "off";
        text.setAttribute("role", "combobox");
        text.setAttribute("aria-autocomplete", "list");
        text.setAttribute("aria-expanded", "false");
        text.setAttribute("aria-controls", `${id}-list`);
        icon.setAttribute("aria-hidden", "true");

        // Thiết lập danh sách lựa chọn
        list.id = `${id}-list`;
        list.setAttribute("role", "listbox");
        list.hidden = true;

        // Chuyển các label sang ô nhập mới
        for (const label of Array.from(select.labels)) {
            label.htmlFor = text.id;
        }

        // Giữ select gốc để bảo toàn dữ liệu và các sự kiện của form
        const hadFocus = document.activeElement === select;
        select.setAttribute("aria-hidden", "true");
        select.tabIndex = -1;
        select.before(wrap);
        wrap.append(text, icon, select, list);

        // Lấy các dòng có thể chọn, bỏ qua dòng bị vô hiệu hóa
        function rows() {
            return Array.from(list.querySelectorAll("[role=option]:not([aria-disabled])"));
        }

        // Tìm dòng đang được đánh dấu
        function marked() {
            return rows().find(function (row) {
                return row.getAttribute("aria-selected") === "true";
            });
        }

        // Đánh dấu dòng trên giao diện, chưa thay đổi giá trị select
        function mark(row) {
            const current = marked();
            if (current) {
                current.setAttribute("aria-selected", "false");
            }
            if (row) {
                row.setAttribute("aria-selected", "true");
                row.scrollIntoView({ block: "nearest" });
                text.setAttribute("aria-activedescendant", row.id);
            } else {
                text.setAttribute("aria-activedescendant", "");
            }
        }

        // Đồng bộ dữ liệu và trạng thái validation từ select gốc
        function sync() {

            // Giữ từ khóa người dùng đang nhập khi danh sách mở
            if (list.hidden) {
                const selected = select.selectedOptions[0];
                text.value = selected ? selected.textContent.trim() : "";
            }
            text.disabled = select.disabled;
            const wrong = select.classList.contains("is-invalid");
            text.classList.toggle("is-invalid", wrong);
            wrap.classList.toggle("is-invalid", wrong);

            // Đồng bộ thông tin mô tả và trạng thái lỗi
            for (const name of ["aria-describedby", "aria-invalid"]) {
                if (select.hasAttribute(name)) {
                    text.setAttribute(name, select.getAttribute(name));
                } else {
                    text.removeAttribute(name);
                }
            }
        }

        // Đóng danh sách và khôi phục nội dung của lựa chọn hiện tại
        function close() {
            list.hidden = true;
            list.replaceChildren();
            text.setAttribute("aria-expanded", "false");
            text.removeAttribute("aria-activedescendant");
            sync();
        }

        // Xác nhận lựa chọn và cập nhật select gốc
        function choose(option) {
            const changed = option.value !== select.value;
            select.value = option.value;
            close();

            // Thông báo cho các script khác khi giá trị thực sự thay đổi
            if (changed) {
                select.dispatchEvent(new Event("input", { bubbles: true }));
                select.dispatchEvent(new Event("change", { bubbles: true }));
            }
        }

        // Xây dựng và hiển thị danh sách theo từ khóa
        function open(typed) {
            filter = typed;
            list.replaceChildren();
            let group = null;
            const options = Array.from(select.options);
            for (let i = 0; i < options.length; i++) {
                const option = options[i];

                // Khi tìm kiếm, bỏ qua mục rỗng và mục không khớp
                if (typed) {
                    if (option.value === "") {
                        continue;
                    }
                    if (!matches(option, typed)) {
                        continue;
                    }
                }

                // Thêm tiêu đề khi chuyển sang nhóm mới
                const parent = option.parentElement;
                if (parent !== group && parent.tagName === "OPTGROUP") {
                    const title = element("div", "hc-combo-group", parent.label);
                    list.append(title);
                }
                group = parent;

                // Tạo dòng hiển thị cho option
                const content = option.textContent.trim();
                const row = element("div", "hc-combo-row", content);
                row.id = `${id}-option-${i}`;
                row.setAttribute("role", "option");
                row.setAttribute("aria-selected", "false");

                // Liên kết dòng hiển thị với option gốc
                row.option = option;

                // Vẫn hiển thị lựa chọn bị vô hiệu hóa
                if (option.disabled) {
                    row.setAttribute("aria-disabled", "true");
                }
                list.append(row);
            }

            // Hiển thị thông báo nếu không có kết quả
            if (!list.hasChildNodes()) {
                const message = element("p", "hc-note", "Không có lựa chọn nào khớp.");
                list.append(message);
            }

            // Mở danh sách trước khi đo chiều cao
            list.hidden = false;
            text.setAttribute("aria-expanded", "true");

            // Tính khoảng trống phía trên và phía dưới ô nhập
            const box = text.getBoundingClientRect();
            const below = window.innerHeight - box.bottom;
            const above = box.top;
            const listHeight = list.offsetHeight;

            // Mở lên khi phía dưới thiếu chỗ và phía trên rộng hơn
            const notEnoughBelow = below < listHeight + 8;
            const moreSpaceAbove = above > below;
            const openUp = notEnoughBelow && moreSpaceAbove;
            list.classList.toggle("hc-combo-up", openUp);

            // Xác định dòng được đánh dấu mặc định
            const all = rows();
            let defaultRow = undefined;
            if (typed) {
                const keyword = fold(typed);

                // Ưu tiên dòng bắt đầu bằng toàn bộ từ khóa
                for (const row of all) {
                    const content = fold(row.textContent);
                    if (content.startsWith(keyword)) {
                        defaultRow = row;
                        break;
                    }
                }

                // Nếu không có dòng bắt đầu bằng từ khóa, lấy dòng có thể chọn đầu tiên
                if (!defaultRow) {
                    defaultRow = all[0];
                }
            } else {

                // Khi chưa tìm kiếm, đánh dấu lựa chọn hiện tại
                const selectedOption = select.selectedOptions[0];
                for (const row of all) {
                    if (row.option === selectedOption) {
                        defaultRow = row;
                        break;
                    }
                }
            }
            mark(defaultRow);
        }

        // Bôi đen nội dung khi ô nhập nhận focus
        text.addEventListener("focus", function () {
            text.select();
        });

        // Giữ vùng văn bản đã bôi đen khi ô nhập đang có focus
        text.addEventListener("mousedown", function (e) {
            if (list.hidden && document.activeElement === text) {
                e.preventDefault();
            }
        });

        // Chặn trình duyệt thu gọn vùng chọn khi nhả chuột trên ô đang đóng
        text.addEventListener("mouseup", function (e) {
            if (list.hidden && document.activeElement === text) {
                e.preventDefault();
            }
        });

        // Mở toàn bộ danh sách khi nhấn vào ô đang đóng
        text.addEventListener("click", function () {
            if (list.hidden) {
                text.select();
                open("");
            }
        });

        // Lọc danh sách theo nội dung người dùng nhập
        text.addEventListener("input", function () {
            const typed = text.value.trim();
            open(typed);
        });

        // Đóng danh sách khi ô nhập mất focus
        text.addEventListener("blur", close);

        // Xử lý các phím điều hướng trong combobox
        text.addEventListener("keydown", function (e) {
            if (e.key === "ArrowDown" || e.key === "ArrowUp") {
                e.preventDefault();
                if (list.hidden) {
                    open("");
                } else {
                    const all = rows();
                    if (all.length > 0) {

                        // Xác định hướng di chuyển
                        let step;
                        if (e.key === "ArrowDown") {
                            step = 1;
                        } else {
                            step = -1;
                        }

                        // Tìm vị trí dòng đang được đánh dấu
                        const current = marked();
                        const at = all.indexOf(current);

                        // Tính vị trí tiếp theo
                        let next = at + step;

                        // Di chuyển vòng tròn trong danh sách
                        if (next < 0) {
                            next = all.length - 1;
                        } else if (next >= all.length) {
                            next = 0;
                        }
                        mark(all[next]);
                    }
                }
            } else if (e.key === "Enter") {
                // Ngăn Enter gửi form khi đang thao tác với combobox
                e.preventDefault();
                if (list.hidden) {
                    open("");
                } else {
                    const row = marked();
                    if (row) {
                        choose(row.option);
                    }
                }
            } else if (e.key === "Escape" && !list.hidden) {

                // Chỉ đóng danh sách, tránh đóng cả modal
                e.stopPropagation();
                close();
                text.select();
            }
        });

        // Giữ focus để blur không đóng danh sách trước click
        list.addEventListener("mousedown", function (e) {
            e.preventDefault();
        });

        // Chọn dòng hợp lệ khi người dùng nhấn chuột
        list.addEventListener("click", function (e) {
            const row = e.target.closest("[role=option]:not([aria-disabled])");
            if (row) {
                choose(row.option);
            }
        });

        // Đồng bộ khi lựa chọn của select thay đổi
        select.addEventListener("change", sync);

        // Theo dõi thay đổi option và trạng thái validation
        const observer = new MutationObserver(function (records) {
            const optionsChanged = records.some(record => record.type === "childList");
            if (optionsChanged && !list.hidden &&
                rows().some(row => !select.contains(row.option))) {
                close();
                return;
            }
            if (optionsChanged && !list.hidden) {
                if (filter === "") {
                    const selected = select.selectedOptions[0];
                    text.value = selected ? selected.textContent.trim() : "";
                }
                open(filter);
            }
            sync();
        });
        observer.observe(select, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ["class", "disabled", "aria-invalid", "aria-describedby"]
        });

        // Lưu hàm đồng bộ của combobox hiện tại
        syncs.push(sync);

        // Hiển thị dữ liệu ban đầu từ select gốc
        sync();

        // Chuyển focus từ select gốc sang ô nhập sau khi khởi tạo
        if (hadFocus) {
            text.focus();
        }
    }

    // Khởi tạo tất cả select sử dụng class form-select
    const selects = document.querySelectorAll("select.form-select");
    selects.forEach(build);

    // Đồng bộ sau khi form.js điền dữ liệu modal
    document.addEventListener("show.bs.modal", function () {
        for (const sync of syncs) {
            sync();
        }
    });

    // Đồng bộ khi trình duyệt hiển thị lại trang
    window.addEventListener("pageshow", function () {
        for (const sync of syncs) {
            sync();
        }
    });
})();
