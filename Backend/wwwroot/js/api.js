let mode = "agg";

document.addEventListener("DOMContentLoaded", () => {
    initTabs();
    initUI();
    initScrollListener();
    initTopology();
});

const connection = new signalR.HubConnectionBuilder().withUrl("/connectionHub").withAutomaticReconnect().build();

registerAlertHub(connection);

connection.on("ReceiveConnections", function (batch) {
    if (!batch || batch.length === 0) return;
    if (mode !== "raw") return;

    window.lastData = batch;

    if (batch.length > 50) {
        renderTable(batch);
    } else {
        batch.forEach(conn => renderTableRow(conn));
    }
});

connection.on("ReceiveConnectionsAggregated", function (data) {
    if (!data || data.length === 0) return;
    if (mode !== "agg") return;

    window.lastData = data;

    renderTable(data);
});

connection.on("ReceiveTopology", function (graph) {
    renderGraph(graph);
});

connection.on("ReceiveAlert", function (alert) {
    if (!alert) return;
    markSuspicious?.(alert.sourceIP);
});

connection.on("ReceiveKpi", function (kpi) {
    if (!kpi) return;

    document.getElementById("statEps").textContent = kpi.eps;
    document.getElementById("statActiveHosts").textContent = kpi.activeHosts;
    document.getElementById("statCritical").textContent = kpi.alertsCount;
    document.getElementById("statTopTalker").textContent = kpi.topAttacker;
});

connection.start().then(() => {
    console.log("SignalR connected");

    setTimeout(() => {
        if (window.lastData) {
            renderTable(window.lastData);
        }
    }, 500);
});

function initTabs() {
    const tabs = document.querySelectorAll(".menu-item");

    tabs.forEach(btn => {
        btn.addEventListener("click", () => {
            tabs.forEach(b => b.classList.remove("active"));
            btn.classList.add("active");

            document.querySelectorAll(".tab-view").forEach(v => v.classList.remove("active"));

            const tab = btn.dataset.tab;
            document.getElementById(tab + "Tab").classList.add("active");

            if (tab === "topology") {
                setTimeout(() => {
                    if (network) {
                        network.redraw();
                        network.fit();
                    }
                }, 100);
            }
        });
    });
}