using TsMap;
using TsMap.Common;
using TsMap.TsItem;

namespace ETS2Dashboard.Navigation;

/// <summary>
/// Compact road network built from the game's own map files (via ts-map), cached on disk.
/// Edges are roads (with direction from lane counts), connections through prefabs (junctions) and ferries.
/// </summary>
public sealed class MapGraph
{
    public const int FileVersion = 3;
    public enum EdgeKind : byte { MinorRoad = 0, MajorRoad = 1, Prefab = 2, Ferry = 3 }

    public float[] NodeX = Array.Empty<float>();
    public float[] NodeZ = Array.Empty<float>();
    public int EdgeCount;
    public int[] EdgeA = Array.Empty<int>(), EdgeB = Array.Empty<int>();
    public float[] EdgeLength = Array.Empty<float>();
    public EdgeKind[] Kind = Array.Empty<EdgeKind>();
    /// <summary>1 = A→B allowed, 2 = B→A allowed, 3 = both.</summary>
    public byte[] Dir = Array.Empty<byte>();
    /// <summary>For prefab edges: how many road connections the junction has; 0x80 bit = roundabout.</summary>
    public byte[] Junction = Array.Empty<byte>();
    public int[] PointStart = Array.Empty<int>();
    public int[] PointCount = Array.Empty<int>();
    public float[] Points = Array.Empty<float>(); // x,z pairs
    public List<(string Name, ulong Token, float X, float Z)> Cities = new();
    public List<(ulong Token, ulong CityToken, float X, float Z)> Companies = new();

    // Built after load
    public int[] AdjStart = Array.Empty<int>();
    public int[] AdjEdge = Array.Empty<int>(); // edge id, negative (~id) = traversed B→A
    private Dictionary<long, List<int>> _grid = new();
    private const float Cell = 500f;

    public int NodeCount => NodeX.Length;

    #region Build from game files
    public static MapGraph Build(TsMapper m, Action<string> progress)
    {
        var g = new MapGraph();
        var index = new Dictionary<ulong, int>();
        var xs = new List<float>(); var zs = new List<float>();
        int Node(TsNode n)
        {
            if (index.TryGetValue(n.Uid, out var i)) return i;
            i = xs.Count; index[n.Uid] = i; xs.Add(n.X); zs.Add(n.Z); return i;
        }
        var ea = new List<int>(); var eb = new List<int>(); var len = new List<float>(); var kind = new List<EdgeKind>();
        var dir = new List<byte>(); var junc = new List<byte>(); var ps = new List<int>(); var pc = new List<int>(); var pts = new List<float>();

        void AddEdge(int a, int b, EdgeKind k, byte d, byte j, List<(float x, float z)> poly)
        {
            if (a == b) return;
            float L = 0;
            for (int i = 1; i < poly.Count; i++) L += MathF.Sqrt(Sq(poly[i].x - poly[i - 1].x) + Sq(poly[i].z - poly[i - 1].z));
            ea.Add(a); eb.Add(b); len.Add(Math.Max(L, 0.5f)); kind.Add(k); dir.Add(d); junc.Add(j);
            ps.Add(pts.Count / 2); pc.Add(poly.Count);
            foreach (var p in poly) { pts.Add(p.x); pts.Add(p.z); }
        }

        progress("Bygger veinett …");
        foreach (var road in m.Roads)
        {
            if (road.Hidden || road.IsSecret || road.RoadLook == null) continue;
            var s = road.GetStartNode(); var e = road.GetEndNode();
            if (s == null || e == null) continue;
            var poly = RoadCurve(s, e);
            int right = road.RoadLook.LanesRight?.Count ?? 0, left = road.RoadLook.LanesLeft?.Count ?? 0;
            byte d = (byte)((right > 0 ? 1 : 0) | (left > 0 ? 2 : 0));
            if (d == 0) d = 3;
            var major = Math.Max(right, left) >= 2;
            AddEdge(Node(s), Node(e), major ? EdgeKind.MajorRoad : EdgeKind.MinorRoad, d, 0, poly);
        }

        foreach (var pf in m.Prefabs)
        {
            if (pf.Hidden || pf.IsSecret || pf.Nodes == null || pf.Nodes.Count < 2) continue;
            var nodes = pf.Nodes.Select(u => m.GetNodeByUid(u)).Where(n => n != null).ToList();
            if (nodes.Count < 2) continue;
            var roundabout = (pf.Prefab?.FilePath ?? "").Contains("roundabout", StringComparison.OrdinalIgnoreCase);
            byte j = (byte)(Math.Min(nodes.Count, 0x7F) | (roundabout ? 0x80 : 0));
            for (int a = 0; a < nodes.Count; a++)
                for (int b = a + 1; b < nodes.Count; b++)
                {
                    var na = nodes[a]!; var nb = nodes[b]!;
                    var poly = nodes.Count == 2 ? RoadCurve(na, nb) : new List<(float, float)> { (na.X, na.Z), (pf.X, pf.Z), (nb.X, nb.Z) };
                    AddEdge(Node(na), Node(nb), EdgeKind.Prefab, 3, j, poly);
                }
        }

        progress("Legger til byer og firmaer …");
        foreach (var c in m.Cities)
            if (c.City != null) g.Cities.Add((c.City.Name ?? "", c.City.Token, c.X, c.Z));
        foreach (var c in TsCompanyItem.All)
        {
            var n = m.GetNodeByUid(c.CompanyNodeUid);
            if (n != null) g.Companies.Add((c.CompanyToken, 0, n.X, n.Z));
        }

        g.NodeX = xs.ToArray(); g.NodeZ = zs.ToArray();
        g.EdgeCount = ea.Count; g.EdgeA = ea.ToArray(); g.EdgeB = eb.ToArray(); g.EdgeLength = len.ToArray();
        g.Kind = kind.ToArray(); g.Dir = dir.ToArray(); g.Junction = junc.ToArray();
        g.PointStart = ps.ToArray(); g.PointCount = pc.ToArray(); g.Points = pts.ToArray();
        g.Finish();

        // Ferries: connect the graph nodes nearest to each port.
        progress("Legger til ferger …");
        var extra = new List<(int a, int b, List<(float, float)> poly)>();
        foreach (var f in m.FerryConnectionList)
        {
            var a = g.NearestNode(f.StartPortLocation.X, f.StartPortLocation.Y, 600);
            var b = g.NearestNode(f.EndPortLocation.X, f.EndPortLocation.Y, 600);
            if (a < 0 || b < 0) continue;
            var poly = new List<(float, float)> { (g.NodeX[a], g.NodeZ[a]) };
            poly.AddRange(f.Connections.Select(p => (p.X, p.Z)));
            poly.Add((g.NodeX[b], g.NodeZ[b]));
            extra.Add((a, b, poly));
        }
        foreach (var (a, b, poly) in extra) AddEdge(a, b, EdgeKind.Ferry, 3, 0, poly);
        if (extra.Count > 0)
        {
            g.EdgeCount = ea.Count; g.EdgeA = ea.ToArray(); g.EdgeB = eb.ToArray(); g.EdgeLength = len.ToArray();
            g.Kind = kind.ToArray(); g.Dir = dir.ToArray(); g.Junction = junc.ToArray();
            g.PointStart = ps.ToArray(); g.PointCount = pc.ToArray(); g.Points = pts.ToArray();
            g.Finish();
        }
        return g;
    }

    private static float Sq(float v) => v * v;

    /// <summary>Same curve ts-map uses to draw roads: a Hermite spline between the two node directions.</summary>
    private static List<(float x, float z)> RoadCurve(TsNode s, TsNode e)
    {
        var list = new List<(float, float)>(8);
        double radius = Math.Sqrt(Math.Pow(s.X - e.X, 2) + Math.Pow(s.Z - e.Z, 2));
        double tanSx = Math.Cos(-(Math.PI * 0.5 - s.Rotation)) * radius, tanEx = Math.Cos(-(Math.PI * 0.5 - e.Rotation)) * radius;
        double tanSz = Math.Sin(-(Math.PI * 0.5 - s.Rotation)) * radius, tanEz = Math.Sin(-(Math.PI * 0.5 - e.Rotation)) * radius;
        int n = radius < 20 ? 2 : radius < 100 ? 4 : 8;
        for (int i = 0; i < n; i++)
        {
            var t = i / (float)(n - 1);
            list.Add(((float)TsRoadLook.Hermite(t, s.X, e.X, tanSx, tanEx), (float)TsRoadLook.Hermite(t, s.Z, e.Z, tanSz, tanEz)));
        }
        return list;
    }
    #endregion

    #region Index
    public void Finish()
    {
        var count = new int[NodeCount + 1];
        for (int e = 0; e < EdgeCount; e++) { count[EdgeA[e]]++; count[EdgeB[e]]++; }
        AdjStart = new int[NodeCount + 1];
        for (int i = 0; i < NodeCount; i++) AdjStart[i + 1] = AdjStart[i] + count[i];
        AdjEdge = new int[AdjStart[NodeCount]];
        var fill = (int[])AdjStart.Clone();
        for (int e = 0; e < EdgeCount; e++) { AdjEdge[fill[EdgeA[e]]++] = e; AdjEdge[fill[EdgeB[e]]++] = ~e; }

        _grid = new Dictionary<long, List<int>>();
        for (int e = 0; e < EdgeCount; e++)
        {
            if (Kind[e] == EdgeKind.Ferry) continue;
            var seen = new HashSet<long>();
            for (int i = 0; i < PointCount[e]; i++)
            {
                var k = Key(Points[(PointStart[e] + i) * 2], Points[(PointStart[e] + i) * 2 + 1]);
                if (seen.Add(k)) { if (!_grid.TryGetValue(k, out var l)) _grid[k] = l = new List<int>(); l.Add(e); }
            }
        }
    }

    private static long Key(float x, float z) => ((long)Math.Floor(x / Cell) << 32) ^ (uint)(int)Math.Floor(z / Cell);

    /// <summary>Edges with a point within roughly <paramref name="radius"/> metres.</summary>
    public IEnumerable<int> EdgesNear(float x, float z, float radius)
    {
        var seen = new HashSet<int>();
        int r = (int)Math.Ceiling(radius / Cell);
        int cx = (int)Math.Floor(x / Cell), cz = (int)Math.Floor(z / Cell);
        for (int i = -r; i <= r; i++)
            for (int j = -r; j <= r; j++)
                if (_grid.TryGetValue(((long)(cx + i) << 32) ^ (uint)(cz + j), out var l))
                    foreach (var e in l) if (seen.Add(e)) yield return e;
    }

    public int NearestNode(float x, float z, float maxDist)
    {
        int best = -1; float bd = maxDist * maxDist;
        foreach (var e in EdgesNear(x, z, maxDist))
            foreach (var n in new[] { EdgeA[e], EdgeB[e] })
            {
                var d = Sq(NodeX[n] - x) + Sq(NodeZ[n] - z);
                if (d < bd) { bd = d; best = n; }
            }
        return best;
    }

    public (float x, float z) Point(int edge, int i) => (Points[(PointStart[edge] + i) * 2], Points[(PointStart[edge] + i) * 2 + 1]);
    #endregion

    #region Cache
    public void Save(string path)
    {
        using var fs = File.Create(path);
        using var w = new BinaryWriter(fs);
        w.Write(FileVersion);
        w.Write(NodeCount); foreach (var v in NodeX) w.Write(v); foreach (var v in NodeZ) w.Write(v);
        w.Write(EdgeCount);
        for (int e = 0; e < EdgeCount; e++)
        {
            w.Write(EdgeA[e]); w.Write(EdgeB[e]); w.Write(EdgeLength[e]); w.Write((byte)Kind[e]); w.Write(Dir[e]); w.Write(Junction[e]);
            w.Write(PointStart[e]); w.Write(PointCount[e]);
        }
        w.Write(Points.Length); foreach (var v in Points) w.Write(v);
        w.Write(Cities.Count); foreach (var c in Cities) { w.Write(c.Name); w.Write(c.Token); w.Write(c.X); w.Write(c.Z); }
        w.Write(Companies.Count); foreach (var c in Companies) { w.Write(c.Token); w.Write(c.CityToken); w.Write(c.X); w.Write(c.Z); }
    }

    public static MapGraph? Load(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            using var r = new BinaryReader(fs);
            if (r.ReadInt32() != FileVersion) return null;
            var g = new MapGraph();
            var n = r.ReadInt32(); g.NodeX = new float[n]; g.NodeZ = new float[n];
            for (int i = 0; i < n; i++) g.NodeX[i] = r.ReadSingle();
            for (int i = 0; i < n; i++) g.NodeZ[i] = r.ReadSingle();
            var ec = r.ReadInt32(); g.EdgeCount = ec;
            g.EdgeA = new int[ec]; g.EdgeB = new int[ec]; g.EdgeLength = new float[ec]; g.Kind = new EdgeKind[ec]; g.Dir = new byte[ec]; g.Junction = new byte[ec];
            g.PointStart = new int[ec]; g.PointCount = new int[ec];
            for (int e = 0; e < ec; e++)
            {
                g.EdgeA[e] = r.ReadInt32(); g.EdgeB[e] = r.ReadInt32(); g.EdgeLength[e] = r.ReadSingle(); g.Kind[e] = (EdgeKind)r.ReadByte(); g.Dir[e] = r.ReadByte(); g.Junction[e] = r.ReadByte();
                g.PointStart[e] = r.ReadInt32(); g.PointCount[e] = r.ReadInt32();
            }
            var pn = r.ReadInt32(); g.Points = new float[pn]; for (int i = 0; i < pn; i++) g.Points[i] = r.ReadSingle();
            var cc = r.ReadInt32(); for (int i = 0; i < cc; i++) g.Cities.Add((r.ReadString(), r.ReadUInt64(), r.ReadSingle(), r.ReadSingle()));
            var co = r.ReadInt32(); for (int i = 0; i < co; i++) g.Companies.Add((r.ReadUInt64(), r.ReadUInt64(), r.ReadSingle(), r.ReadSingle()));
            g.Finish();
            return g;
        }
        catch (Exception ex) { Log.Warn($"Map cache unreadable: {ex.Message}"); return null; }
    }
    #endregion

    public static ulong Token(string s) => string.IsNullOrEmpty(s) ? 0 : ScsToken.StringToToken(s);
}
