// Draws every <canvas data-hc-chart> written by the partial _Chart (09-giao-dien.md 1, "Biểu đồ"). The page
// model gives the numbers and the colour keys (Ui/Chart.cs); this file only turns them into a Chart.js chart
// in the colours of the theme. The legend is text in the page, so Chart.js draws none.
(() => {
    const canvases = document.querySelectorAll("canvas[data-hc-chart]");
    if (canvases.length === 0) {
        return;
    }

    const theme = getComputedStyle(document.documentElement);
    const token = name => theme.getPropertyValue(name).trim();
    const fill = key => token(`--hc-chart-${key}`);
    const surface = token("--hc-card");
    const number = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 2 });
    // Axis labels only: "350 Tr" instead of "350.000.000", so long money axes stay short. The tooltip and the
    // table under the chart keep the full number.
    const axisNumber = new Intl.NumberFormat("vi-VN", { notation: "compact", maximumFractionDigits: 1 });

    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.font.size = 12;
    Chart.defaults.color = token("--hc-mut");
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) {
        Chart.defaults.animation = false;
    }

    const tooltip = label => ({
        callbacks: { label: context => `${label(context)}: ${number.format(context.parsed.y ?? context.parsed)}` },
    });

    // Bars rise from zero; rounded only at the data end. In a stack, a 2px line of the card colour separates
    // the parts and only the top part is rounded.
    function bar(data) {
        const stacked = data.kind === "stackedbar";
        const last = data.series.length - 1;
        return {
            type: "bar",
            data: {
                labels: data.labels,
                datasets: data.series.map((series, i) => ({
                    label: series.name,
                    data: series.values,
                    backgroundColor: fill(series.colour),
                    borderColor: surface,
                    borderWidth: stacked && i > 0 ? { bottom: 2 } : 0,
                    borderSkipped: false,
                    borderRadius: stacked && i < last ? 0 : { topLeft: 4, topRight: 4 },
                    maxBarThickness: 44,
                })),
            },
            options: {
                maintainAspectRatio: false,
                plugins: { legend: { display: false }, tooltip: tooltip(c => c.dataset.label) },
                scales: {
                    x: { stacked, grid: { display: false }, border: { color: token("--hc-line") } },
                    y: {
                        stacked,
                        beginAtZero: true,
                        border: { display: false },
                        grid: { color: token("--hc-line") },
                        ticks: { callback: value => axisNumber.format(value) },
                    },
                },
            },
        };
    }

    // One ring, a 2px line of the card colour between the slices.
    function doughnut(data) {
        return {
            type: "doughnut",
            data: {
                labels: data.labels,
                datasets: [{
                    label: data.series[0].name,
                    data: data.series[0].values,
                    backgroundColor: data.slices.map(fill),
                    borderColor: surface,
                    borderWidth: 2,
                }],
            },
            options: {
                maintainAspectRatio: false,
                cutout: "62%",
                plugins: { legend: { display: false }, tooltip: tooltip(c => c.label) },
            },
        };
    }

    // Wait for the page font: Chart.js measures the axis labels when it draws, and a measure taken with the
    // fallback font is too narrow, which cuts the left of long numbers such as 350.000.000.
    document.fonts.ready.then(() => {
        for (const canvas of canvases) {
            const data = JSON.parse(canvas.dataset.hcChart);
            new Chart(canvas, data.kind === "doughnut" ? doughnut(data) : bar(data));
        }
    });
})();
