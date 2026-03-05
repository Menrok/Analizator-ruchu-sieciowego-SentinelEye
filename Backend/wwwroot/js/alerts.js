const MAX_ALERTS = 500;

function renderAlert(alert) {

    const tbody = document.querySelector("#alertsTable tbody");
    if (!tbody) return;

    let row = document.querySelector(`tr[data-id='${alert.id}']`);

    if (!row) {
        row = document.createElement("tr");
        row.classList.add("alert-row");
        row.dataset.id = alert.id;
        tbody.prepend(row);
    }

    if (alert.isRead) {
        row.classList.add("read");
    } else {
        row.classList.remove("read");
    }

    row.innerHTML = `
        <td>${formatDate(alert.timestamp)}</td>
        <td class="${alert.severityCssClass}">
            ${alert.type}
        </td>
        <td>${alert.sourceIP}</td>
        <td>${alert.description} (${alert.count})</td>
    `;

    while (tbody.rows.length > MAX_ALERTS) {
        tbody.deleteRow(tbody.rows.length - 1);
    }
}

function registerAlertHub(connection) {

    connection.on("ReceiveAlertUpdate", function (payload) {

        const alert = payload.alert;
        const unreadCount = payload.unreadCount;

        renderAlert(alert);

        const badge = document.getElementById("alertBadge");
        if (badge)
            badge.textContent = unreadCount;
    });
}

function formatDate(date) {
    return new Date(date).toLocaleString();
}