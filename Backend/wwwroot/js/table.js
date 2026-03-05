let autoScroll = true;
const MAX_TABLE_ROWS = 1000;
const LIVE_MAX_ROWS = 100;

function renderTable(data) {
    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    tbody.innerHTML = "";

    data.forEach(c => {
        const row = createRow(c);
        tbody.appendChild(row);
    });
}

function renderTableRow(c) {
    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    const row = createRow(c);

    tbody.prepend(row);

    const limit = autoScroll ? LIVE_MAX_ROWS : MAX_TABLE_ROWS;

    while (tbody.rows.length > limit) {
        tbody.deleteRow(tbody.rows.length - 1);
    }

    if (autoScroll) {
        scrollToTop();
    }
}

function createRow(c) {
    const row = document.createElement("tr");
    const riskClass = c.riskClass || "risk-normal";
    const riskLabel = c.riskLabel || "⚪ Brak zagrożenia";

    row.innerHTML = `
        <td>${new Date(c.ingestedAt).toLocaleString()}</td>
        <td>${c.origIP}</td>
        <td>${c.respIP}</td>
        <td>${c.port}</td>
        <td>${c.protocol}</td>
        <td>${Number(c.duration).toFixed(3)}</td>
        <td class="${getTrafficClass(c.trafficType)}">
            ${getTrafficLabel(c.trafficType)}
        </td>
        <td class="${riskClass}">
            ${riskLabel}
        </td>
    `;

    row.classList.add("fade-in");

    return row;
}

function scrollToTop() {
    const container = document.getElementById("tableContainer");
    if (!container) return;
    container.scrollTop = 0;
}

function initScrollListener() {
    const container = document.getElementById("tableContainer");
    const button = document.getElementById("liveToggle");

    if (!container) return;

    container.addEventListener("scroll", () => {
        const isAtTop = container.scrollTop < 5;
        const nearBottom = container.scrollTop + container.clientHeight >= container.scrollHeight - 50;

        if (!isAtTop && autoScroll) {
            autoScroll = false;

            if (button) {
                button.classList.add("off");
                button.textContent = "Wstrzymano";
            }
        }

        if (isAtTop && !autoScroll) {
            autoScroll = true;
            
            trimTableToLiveLimit();

            if (button) {
                button.classList.remove("off");
                button.textContent = "Tryb na żywo";
            }
        }

        if (nearBottom && typeof loadPage === "function") {
            loadPage(currentPage + 1);
        }
    });
}

function initLiveToggle() {
    const button = document.getElementById("liveToggle");
    if (!button) return;

    button.addEventListener("click", () => {
        autoScroll = !autoScroll;

        if (autoScroll) {
            button.classList.remove("off");
            button.textContent = "Tryb na żywo";
            scrollToTop();
            trimTableToLiveLimit();
        } else {
            button.classList.add("off");
            button.textContent = "Wstrzymano";
        }
    });
}

function getTrafficClass(type) {
    switch (type) {
        case "Inbound": return "traffic-in";
        case "Outbound": return "traffic-out";
        case "Internal": return "traffic-internal";
        default: return "traffic-external";
    }
}

function getTrafficLabel(type) {
    switch (type) {
        case "Inbound": return "⬅ Przychodzący";
        case "Outbound": return "➡ Wychodzący";
        case "Internal": return "↔ Wewnętrzny";
        default: return "🌍 Zewnętrzny";
    }
}

function appendTable(data) {
    if (!Array.isArray(data) || data.length === 0)
        return;

    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    data.forEach(c => {
        const row = createRow(c);
        tbody.appendChild(row);
    });
}

function trimTableToLiveLimit() {

    const tbody = document.querySelector("#connectionsTable tbody");
    if (!tbody) return;

    while (tbody.rows.length > LIVE_MAX_ROWS) {
        tbody.deleteRow(tbody.rows.length - 1);
    }
}