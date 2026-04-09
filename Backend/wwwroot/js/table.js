let autoScroll = true;
let searchTimeout;

const MAX_TABLE_ROWS = 1000;
const LIVE_MAX_ROWS = 100;

function initUI() {
    const globalFilter = document.getElementById("globalFilter");
    if (globalFilter) {
        globalFilter.addEventListener("input", () => {
            clearTimeout(searchTimeout);

            searchTimeout = setTimeout(() => {
                renderTable(window.lastData || []);
            }, 200);
        });
    }
}

function renderTable(data) {
    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    tbody.innerHTML = "";

    const filtered = applyFilters(data);
    const finalData = filtered;

    finalData.forEach(c => {
        tbody.appendChild(createRow(c));
    });
}

function renderTableRow(c) {
    const filtered = applyFilters([c]);
    if (filtered.length === 0) return;

    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    tbody.prepend(createRow(c));

    const limit = autoScroll ? LIVE_MAX_ROWS : MAX_TABLE_ROWS;

    while (tbody.rows.length > limit) {
        tbody.deleteRow(tbody.rows.length - 1);
    }

    if (autoScroll) scrollToTop();
}

function createRow(c) {
    const row = document.createElement("tr");

    row.innerHTML = `
        <td>${formatDate(c.lastSeen)}</td>
        <td>${c.origIP}</td>
        <td>${c.respIP}</td>
        <td>${c.port}</td>
        <td>${c.protocol}</td>
        <td>${c.count ?? 1}</td>
    `;

    row.classList.add("fade-in");
    return row;
}

function scrollToTop() {
    const container = document.getElementById("tableContainer");
    if (container) container.scrollTop = 0;
}

function initScrollListener() {
    const container = document.getElementById("tableContainer");
    if (!container) return;

    container.addEventListener("scroll", () => {
        const isAtTop = container.scrollTop <= 5;

        if (isAtTop && !autoScroll) {
            autoScroll = true;
            trimTableToLiveLimit();
        }

        if (!isAtTop && autoScroll) {
            autoScroll = false;
        }
    });
}

function trimTableToLiveLimit() {
    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    while (tbody.rows.length > LIVE_MAX_ROWS) {
        tbody.deleteRow(tbody.rows.length - 1);
    }
}

function applyFilters(data) {
    const search = document.getElementById("globalFilter")?.value.toLowerCase();

    if (!search) return data;

    return data.filter(c => {
        return (
            c.origIP?.toLowerCase().includes(search) ||
            c.respIP?.toLowerCase().includes(search) ||
            String(c.port)?.includes(search) ||
            c.protocol?.toLowerCase().includes(search) ||
            new Date(c.ingestedAt).toLocaleString().toLowerCase().includes(search)
        );
    });
}