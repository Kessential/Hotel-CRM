// [TV1] frm105: the average score and "đã chấm n/5" of a pending survey, recomputed whenever a score is chosen
// (09-giao-dien.md 3.7, "tính ngay, không lưu"). Only display: the server computes the stored figures itself.
"use strict";

// The status buttons of the list filter at once, as a select would after a click on "Lọc": a chosen button
// that has not filtered yet looked as if it had.
// The page reloads on each change, arrow keys included: the chosen button gets the focus back, so the arrows keep
// moving through the group (review of PR #104).
const statusFocusKey = "frm105.statusFocus";
document.querySelectorAll(".hc-filter input[name='status']").forEach(radio =>
    radio.addEventListener("change", () => {
        sessionStorage.setItem(statusFocusKey, "1");
        radio.form.requestSubmit();
    }));
if (sessionStorage.getItem(statusFocusKey)) {
    sessionStorage.removeItem(statusFocusKey);
    document.querySelector(".hc-filter input[name='status']:checked")?.focus();
}

(() => {
    const form = document.getElementById("survey-form");
    if (!form) {
        return;
    }

    const average = document.getElementById("survey-average");
    const scored = document.getElementById("survey-scored");
    const format = new Intl.NumberFormat("vi-VN", { minimumFractionDigits: 1, maximumFractionDigits: 1 });

    function update() {
        const scores = [...form.querySelectorAll("input[data-hc-score]:checked")].map(input => Number(input.value));
        scored.textContent = scores.length;
        average.textContent = scores.length === 0
            ? "—"
            : format.format(scores.reduce((sum, score) => sum + score, 0) / scores.length);
    }

    form.addEventListener("change", update);
    update();
})();
