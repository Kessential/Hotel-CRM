// [TV1] frm105: the average score and "đã chấm n/5" of a pending survey, recomputed whenever a score is chosen
// (09-giao-dien.md 3.7, "tính ngay, không lưu"). Only display: the server computes the stored figures itself.
"use strict";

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
