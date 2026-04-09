const nodes = new vis.DataSet();
const edges = new vis.DataSet();
const BOUNDS = 2000;

let network;

function initTopology() {
    const container = document.getElementById("topology");
    if (!container) return;

    network = new vis.Network(container, { nodes, edges }, {
        nodes: {
            shape: "dot",
            size: 10,
            font: { color: "#e6edf3", size: 11 },
            borderWidth: 1
        },
        edges: {
            smooth: true,
            width: 1.2,
            arrows: {
                to: {
                    enabled: true,
                    scaleFactor: 1.2
                }
            }
        },
        interaction: {
            zoomView: true,
            dragView: true
        },
        physics: {
            enabled: true,
            solver: "barnesHut",
            barnesHut: {
                gravitationalConstant: -4000,
                centralGravity: 0.3,
                springLength: 200,
                springConstant: 0.03,
                damping: 0.95
            },
            stabilization: {
                iterations: 50
            },
            minVelocity: 0.75
        }
    });

    network.on("zoom", function () {
        const scale = network.getScale();

        let newScale = scale;

        if (scale < 0.4) newScale = 0.4;
        if (scale > 2) newScale = 2;

        const pos = network.getViewPosition();

        let x = pos.x;
        let y = pos.y;

        if (x > BOUNDS) x = BOUNDS;
        if (x < -BOUNDS) x = -BOUNDS;
        if (y > BOUNDS) y = BOUNDS;
        if (y < -BOUNDS) y = -BOUNDS;

        network.moveTo({
            scale: newScale,
            position: { x, y }
        });
    });

    network.on("dragEnd", function () {
        const pos = network.getViewPosition();

        let x = pos.x;
        let y = pos.y;

        if (x > BOUNDS) x = BOUNDS;
        if (x < -BOUNDS) x = -BOUNDS;
        if (y > BOUNDS) y = BOUNDS;
        if (y < -BOUNDS) y = -BOUNDS;

        network.moveTo({
            position: { x, y }
        });
    });
}

function renderGraph(graph) {
    if (!graph) return;

    nodes.update(graph.nodes);
    edges.update(graph.edges);

    const currentNodeIds = new Set(graph.nodes.map(n => n.id));
    const existingNodes = nodes.getIds();
    const toRemoveNodes = existingNodes.filter(id => !currentNodeIds.has(id));
    nodes.remove(toRemoveNodes);

    const currentEdgeIds = new Set(graph.edges.map(e => e.id));
    const existingEdges = edges.getIds();
    const toRemoveEdges = existingEdges.filter(id => !currentEdgeIds.has(id));
    edges.remove(toRemoveEdges);
}