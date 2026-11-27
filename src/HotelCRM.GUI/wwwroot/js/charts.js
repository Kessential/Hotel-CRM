// Shared bar chart of the report pages (B7). A page only writes <canvas data-hc-chart="{json}">; the JSON
// comes from ChartSpec on the server. One look for every chart: theme palette, Vietnamese numbers, light motion.
(() => {
    if (!window.Chart) {
        return;
    }

    const palette = ["#1f3a68", "#b08d57", "#5b7fb6", "#d9c29a", "#8a97ad", "#3d5a80"];
    const number = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 1 });
    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    Chart.defaults.font.family = '"Be Vietnam Pro", "Segoe UI", system-ui, sans-serif';
    Chart.defaults.color = "#5d687b";
    Chart.defaults.animation = reduceMotion ? false : { duration: 300 };

    document.querySelectorAll("canvas[data-hc-chart]").forEach(canvas => {
        const spec = JSON.parse(canvas.dataset.hcChart);
        const valueAxis = spec.horizontal ? "x" : "y";
        const categoryAxis = spec.horizontal ? "y" : "x";
        new Chart(canvas, {
            type: "bar",
            data: {
                labels: spec.labels,
                datasets: [{
                    label: spec.seriesName,
                    data: spec.values,
                    backgroundColor: spec.horizontal ? palette[1] : spec.values.map((_, i) => palette[i % palette.length]),
                    borderRadius: 6,
                    maxBarThickness: spec.horizontal ? 30 : 56,
                }],
            },
            options: {
                indexAxis: categoryAxis,
                maintainAspectRatio: false,
                layout: { padding: { left: 6 } },
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: c => ` ${spec.seriesName}: ${number.format(c.parsed[valueAxis])}${spec.unit}` } },
                },
                scales: {
                    [valueAxis]: {
                        beginAtZero: true,
                        max: spec.max ?? undefined,
                        grid: { color: "#eef1f5" },
                        ticks: { callback: v => number.format(v) + spec.unit },
                    },
                    [categoryAxis]: { grid: { display: false } },
                },
            },
        });
    });
})();
