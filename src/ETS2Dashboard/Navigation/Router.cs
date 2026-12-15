namespace ETS2Dashboard.Navigation;

/// <summary>A* route search on the road network.</summary>
public static class Router
{
    public sealed class Route
    {
        /// <summary>Edges in travel order; negative value (~id) means the edge is driven B→A.</summary>
        public List<int> Edges { get; } = new();
        public List<(float x, float z)> Polyline { get; } = new();
        public List<float> Along { get; } = new(); // distance from start at each polyline point
        public List<Maneuver> Maneuvers { get; } = new();
        public float Length => Along.Count > 0 ? Along[^1] : 0;
    }

    public sealed class Maneuver
    {
        public float At { get; set; }         // metres from route start
        public string Type { get; set; } = ""; // left, right, slight-left, slight-right, straight, roundabout-*, ferry, arrive, uturn
        public string Text { get; set; } = "";
        public float X { get; set; }
        public float Z { get; set; }
    }

    private static float Cost(MapGraph g, int e) => g.Kind[e] switch
    {
        MapGraph.EdgeKind.MajorRoad => g.EdgeLength[e] * 0.9f,   // trucks prefer big roads
        MapGraph.EdgeKind.MinorRoad => g.EdgeLength[e] * 1.15f,
        MapGraph.EdgeKind.Prefab => g.EdgeLength[e] * 1.1f + 5f,
        MapGraph.EdgeKind.Ferry => g.EdgeLength[e] * 1.5f + 8000f,
        _ => g.EdgeLength[e],
    };

    /// <summary>
    /// Finds a route from a start edge (the one the truck is on, driven in the given direction) to a target node.
    /// </summary>
    public static Route? Find(MapGraph g, int startEdge, bool forward, float startOffsetFromEnd, int target)
    {
        int n = g.NodeCount;
        var dist = new float[n]; Array.Fill(dist, float.PositiveInfinity);
        var prevEdge = new int[n]; Array.Fill(prevEdge, int.MinValue);
        var open = new PriorityQueue<int, float>();
        int first = forward ? g.EdgeB[startEdge] : g.EdgeA[startEdge];
        float tx = g.NodeX[target], tz = g.NodeZ[target];
        float H(int v) => MathF.Sqrt((g.NodeX[v] - tx) * (g.NodeX[v] - tx) + (g.NodeZ[v] - tz) * (g.NodeZ[v] - tz)) * 0.9f;
        dist[first] = startOffsetFromEnd;
        prevEdge[first] = forward ? startEdge : ~startEdge;
        open.Enqueue(first, dist[first] + H(first));
        int settled = 0;
        while (open.TryDequeue(out var u, out var pri))
        {
            if (u == target) break;
            if (pri - H(u) > dist[u] + 0.01f) continue;
            if (++settled > 3_000_000) return null;
            int cameBy = prevEdge[u];
            for (int i = g.AdjStart[u]; i < g.AdjStart[u + 1]; i++)
            {
                var a = g.AdjEdge[i];
                var e = a >= 0 ? a : ~a;
                bool fwd = a >= 0; // traversing A→B when u is A
                if (fwd && (g.Dir[e] & 1) == 0) continue;
                if (!fwd && (g.Dir[e] & 2) == 0) continue;
                // no immediate U-turn back along the same edge
                if (cameBy != int.MinValue && (cameBy >= 0 ? cameBy : ~cameBy) == e) continue;
                int v = fwd ? g.EdgeB[e] : g.EdgeA[e];
                var nd = dist[u] + Cost(g, e);
                if (nd < dist[v]) { dist[v] = nd; prevEdge[v] = fwd ? e : ~e; open.Enqueue(v, nd + H(v)); }
            }
        }
        if (float.IsPositiveInfinity(dist[target])) return null;

        var route = new Route();
        var stack = new List<int>();
        int cur = target, guard = 0;
        while (cur != first && guard++ < 1_000_000)
        {
            var pe = prevEdge[cur]; stack.Add(pe);
            var e = pe >= 0 ? pe : ~pe;
            cur = pe >= 0 ? g.EdgeA[e] : g.EdgeB[e];
        }
        stack.Reverse();
        route.Edges.Add(forward ? startEdge : ~startEdge);
        route.Edges.AddRange(stack);
        BuildGeometry(g, route);
        Guidance.BuildManeuvers(g, route);
        return route;
    }

    private static void BuildGeometry(MapGraph g, Route r)
    {
        float along = 0;
        foreach (var pe in r.Edges)
        {
            var e = pe >= 0 ? pe : ~pe;
            int cnt = g.PointCount[e];
            for (int k = 0; k < cnt; k++)
            {
                int i = pe >= 0 ? k : cnt - 1 - k;
                var p = g.Point(e, i);
                if (r.Polyline.Count > 0)
                {
                    var q = r.Polyline[^1];
                    var d = MathF.Sqrt((p.x - q.x) * (p.x - q.x) + (p.z - q.z) * (p.z - q.z));
                    if (d < 0.5f) continue;
                    along += d;
                }
                r.Polyline.Add(p); r.Along.Add(along);
            }
        }
    }
}
