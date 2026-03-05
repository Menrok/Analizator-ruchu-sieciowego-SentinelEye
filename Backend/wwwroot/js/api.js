let currentPage = 1;
let pageSize = 100;
let totalPages = 1;
let isLoading = false;

function debounce(func, delay) {
    let timeout;

    return function (...args) {
        clearTimeout(timeout);

        timeout = setTimeout(() => {
            func.apply(this, args);
        }, delay);
    };
}

document.addEventListener("DOMContentLoaded", async function () {
    initMap();
    initTabs();
    initScrollListener();
    initLiveToggle();

    await loadPage(1);

    document.getElementById("filterIP").addEventListener("input", debounce(resetAndReload, 300));
    document.getElementById("filterPort").addEventListener("input", debounce(resetAndReload, 300));
    document.getElementById("filterProtocol").addEventListener("change", resetAndReload);
});

async function loadPage(page) {
    if (isLoading) return;
    if (page > totalPages) return;

    isLoading = true;

    const params = new URLSearchParams();
    params.append("page", page);
    params.append("pageSize", pageSize);

    const ip = document.getElementById("filterIP").value;
    const port = document.getElementById("filterPort").value;
    const protocol = document.getElementById("filterProtocol").value;

    if (ip) params.append("ip", ip);
    if (port) params.append("port", port);
    if (protocol) params.append("protocol", protocol);

    const response = await fetch("/api/connections?" + params.toString());

    if (!response.ok) {
        console.error("API error:", response.status);
        isLoading = false;
        return;
    }

    const result = await response.json();

    if (!result || !Array.isArray(result.items)) {
        console.error("Invalid API response:", result);
        isLoading = false;
        return;
    }

    if (page === 1) {
        renderTable(result.items);
        renderMap(result.items);
    } else {
        appendTable(result.items);
    }

    currentPage = result.page;
    totalPages = result.totalPages;

    isLoading = false;
}

function resetAndReload() {
    currentPage = 1;
    totalPages = 1;
    loadPage(1);
}

const connection = new signalR.HubConnectionBuilder().withUrl("/connectionHub").withAutomaticReconnect().build();
registerAlertHub(connection);

connection.on("ReceiveConnectionBatch", function (batch) {
    batch.forEach(conn => {
        renderTableRow(conn);
        addConnectionToMap(conn);
    });
});

connection.on("ReceiveKpiUpdate", function (kpi) {
    document.getElementById("statEps").textContent = kpi.eps.toFixed(1);
    document.getElementById("statActiveHosts").textContent = kpi.activeHosts;
    document.getElementById("statInbound").textContent = kpi.inboundConnections;
    document.getElementById("statOutbound").textContent = kpi.outboundConnections;
    document.getElementById("statExternal").textContent = kpi.externalTrafficPercent + "%";
    document.getElementById("statCritical").textContent = kpi.alertsCritical;
    document.getElementById("statTopTalker").textContent = kpi.topTalker;
    document.getElementById("statTopPort").textContent = kpi.topPort;
});

connection.start().then(() => console.log("SignalR connected")).catch(err => console.error("SignalR error:", err));
    function initTabs() {

    const buttons = document.querySelectorAll(".tab-button");

    buttons.forEach(button => {
        button.addEventListener("click", () => {

            const tabId = button.getAttribute("data-tab");

            document.querySelectorAll(".tab-content").forEach(tab => tab.classList.remove("active"));
            document.querySelectorAll(".tab-button").forEach(btn => btn.classList.remove("active"));

            const activeTab = document.getElementById(tabId);
            if (activeTab) {
                activeTab.classList.add("active");
            }

            button.classList.add("active");

            if (tabId === "mapTab" && typeof map !== "undefined") {
                setTimeout(() => {
                    map.invalidateSize();
                }, 200);
            }
        });
    });
}