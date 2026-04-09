const MAX_ALERTS = 500;
const rowMap = new Map();
let unreadCount = 0;

function renderAlert(alert) {
    const tbody = document.querySelector("#alertsTable tbody");
    if (!tbody) return;

    let row = rowMap.get(alert.id);

    if (!row) {
        row = document.createElement("tr");
        row.classList.add("alert-row");
        row.dataset.id = alert.id;

        row.innerHTML = `
            <td class="time"></td>
            <td class="type"></td>
            <td class="ip"></td>
            <td class="desc"></td>
        `;

        tbody.prepend(row);
        rowMap.set(alert.id, row);
    }

    row.querySelector(".time").textContent = formatDate(alert.timestamp);
    row.querySelector(".type").textContent = alert.type;
    row.querySelector(".ip").textContent = alert.sourceIP;
    row.querySelector(".desc").textContent = `${alert.description} (${alert.count})`;

    if (alert.isRead) {
        row.classList.add("read");
    } else {
        row.classList.remove("read");
    }

    while (tbody.rows.length > MAX_ALERTS) {
        const lastRow = tbody.rows[tbody.rows.length - 1];
        rowMap.delete(lastRow.dataset.id);
        tbody.deleteRow(tbody.rows.length - 1);
    }

    updateAlertCounter();
}

function updateAlertCounter() {
    const el = document.getElementById("statCritical");
    if (!el) return;

    const unread = document.querySelectorAll(".alert-row:not(.read)").length;
    el.textContent = unread;
}

function registerAlertHub(connection) {
    connection.on("ReceiveAlerts", function (alerts) { alerts.forEach(alert => renderAlert(alert)); });
    connection.on("ReceiveAlert", function (alert) { renderAlert(alert); });
}

function formatDate(date) { return new Date(date).toLocaleString(); }