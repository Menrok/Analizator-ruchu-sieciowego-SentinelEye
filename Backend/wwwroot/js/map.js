let map;
let clusterGroup;
let ipMarkers = {};

function initMap() {
    map = L.map('map').setView([20, 0], 2);

    L.tileLayer(
        'https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png',
        {
            attribution: '&copy; OpenStreetMap &copy; CARTO',
            subdomains: 'abcd',
            maxZoom: 19
        }
    ).addTo(map);
}

function renderMap(data) {
    if (!map) return;

    if (clusterGroup) {
        map.removeLayer(clusterGroup);
    }

    clusterGroup = L.markerClusterGroup({
        showCoverageOnHover: false,
        maxClusterRadius: 40
    });

    ipMarkers = {};

    data.forEach(conn => {
        addConnectionToMap(conn);
    });

    map.addLayer(clusterGroup);
}

function addConnectionToMap(conn) {
    if (conn.latitude == null || conn.longitude == null)
        return;

    const ip = conn.respIP;

    if (ipMarkers[ip]) {
        ipMarkers[ip].count++;
        ipMarkers[ip].marker.setPopupContent(getPopupContent(ip));
        return;
    }

    const color = conn.isThreat ? conn.severityColor : "#38bdf8";

    const marker = L.circleMarker([conn.latitude, conn.longitude], {
        radius: 6,
        color: color,
        fillColor: color,
        fillOpacity: 0.9,
        weight: 1,
        className: "glow-marker"
    });

    marker.bindPopup(getPopupContent(ip, conn));

    clusterGroup.addLayer(marker);

    ipMarkers[ip] = {
        marker: marker,
        count: 1,
        connection: conn
    };
}

function getPopupContent(ip, conn = null) {

    const entry = ipMarkers[ip];
    const count = entry?.count || 1;

    const riskInfo = conn?.isThreat ? `<b>Ryzyko:</b> ${conn.riskLabel}<br>` : "";

    return `
        <b>IP:</b> ${ip}<br>
        <b>Liczba połączeń:</b> ${count}<br>
        ${riskInfo}
    `;
}