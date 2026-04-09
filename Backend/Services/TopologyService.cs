using Backend.Models;

namespace Backend.Services;

public class TopologyService
{
    private const string INTERNET_NODE = "__internet__";

    public TopologyGraph Build(List<ConnectionAggregated> data)
    {
        var graph = new TopologyGraph();
        var nodes = new Dictionary<string, TopologyNode>();
        var edges = new Dictionary<string, TopologyEdge>();

        foreach (var conn in data)
        {
            if (string.IsNullOrEmpty(conn.OrigIP) || string.IsNullOrEmpty(conn.RespIP))
                continue;

            var src = conn.OrigIP;
            var dstType = GetIPType(conn.RespIP);
            var dst = dstType == "internet" ? INTERNET_NODE : conn.RespIP;

            AddNode(nodes, src);
            AddNode(nodes, dst);

            var edgeId = $"{src}-{dst}";

            if (!edges.TryGetValue(edgeId, out var edge))
            {
                edge = new TopologyEdge
                {
                    Id = edgeId,
                    From = src,
                    To = dst,
                    Label = "",
                    Width = 1
                };

                edges[edgeId] = edge;
            }

            edge.Label = $"{conn.Protocol} ({conn.Count})";
            edge.Width = Math.Min(1 + conn.Count * 0.3, 6);
        }

        graph.Nodes = nodes.Values.ToList();
        graph.Edges = edges.Values.ToList();

        return graph;
    }

    private void AddNode(Dictionary<string, TopologyNode> nodes, string id)
    {
        if (nodes.ContainsKey(id))
            return;

        var type = GetIPType(id);

        nodes[id] = new TopologyNode
        {
            Id = id,
            Label = id == INTERNET_NODE ? "INTERNET" : id,
            Color = GetColor(type)
        };
    }

    private string GetIPType(string ip)
    {
        if (string.IsNullOrEmpty(ip))
            return "unknown";

        if (ip.Contains(":"))
        {
            if (ip == "::1") return "loopback";
            if (ip.StartsWith("fe80")) return "lan";
            if (ip.StartsWith("fc") || ip.StartsWith("fd")) return "lan";
            if (ip.StartsWith("ff")) return "multicast";
            return "internet";
        }

        var parts = ip.Split('.');
        if (parts.Length != 4) return "unknown";

        int first = int.Parse(parts[0]);
        int second = int.Parse(parts[1]);

        if (first == 10 || (first == 192 && second == 168) || (first == 172 && second >= 16 && second <= 31)) return "lan";
        if (first == 127) return "loopback";
        if (first >= 224 && first <= 239) return "multicast";
        if (first == 255) return "broadcast";

        return "internet";
    }

    private object GetColor(string type)
    {
        return type switch
        {
            "lan" => new { background = "#22c55e", border = "#166534" },
            "multicast" => new { background = "#a855f7", border = "#6b21a8" },
            "broadcast" => new { background = "#ef4444", border = "#7f1d1d" },
            "loopback" => new { background = "#6b7280", border = "#111827" },
            "internet" => new { background = "#f59e0b", border = "#78350f" },
            _ => new { background = "#38bdf8", border = "#1d4ed8" }
        };
    }
}