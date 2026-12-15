namespace ETS2Dashboard.Navigation;

/// <summary>Turns a route into spoken-style instructions ("Sving til høyre om 400 m").</summary>
public static class Guidance
{
    public static void BuildManeuvers(MapGraph g, Router.Route r)
    {
        // Walk the route; every junction (prefab with 3+ connections) is a decision point.
        float along = 0;
        var poly = r.Polyline;
        int pIndex = 0;
        for (int k = 0; k < r.Edges.Count; k++)
        {
            var pe = r.Edges[k]; var e = pe >= 0 ? pe : ~pe;
            var startAlong = along;
            along += g.EdgeLength[e];
            if (g.Kind[e] == MapGraph.EdgeKind.Ferry)
            {
                r.Maneuvers.Add(new Router.Maneuver { At = startAlong, Type = "ferry", Text = "Kjør om bord på fergen" });
                continue;
            }
            if (g.Kind[e] != MapGraph.EdgeKind.Prefab) continue;
            var connections = g.Junction[e] & 0x7F;
            var roundabout = (g.Junction[e] & 0x80) != 0;
            if (connections < 3 && !roundabout) continue;

            // Headings ~40 m before entering and ~40 m after leaving the junction.
            var entry = AlongToIndex(r, startAlong, ref pIndex);
            var exit = AlongToIndex(r, along, ref pIndex);
            var hin = Heading(poly, IndexAt(r, startAlong - 40), entry);
            var hout = Heading(poly, exit, IndexAt(r, along + 40));
            var turn = Normalize(hout - hin);
            string type, text;
            if (roundabout)
            {
                type = turn > 45 ? "roundabout-right" : turn < -45 ? "roundabout-left" : "roundabout-straight";
                text = turn > 45 ? "I rundkjøringen: ta av til høyre" : turn < -45 ? "I rundkjøringen: ta av til venstre" : "I rundkjøringen: kjør rett frem";
                if (Math.Abs(turn) > 150) { type = "uturn"; text = "I rundkjøringen: snu"; }
            }
            else if (Math.Abs(turn) < 12) continue; // going straight through a junction needs no instruction
            else if (turn >= 12 && turn < 35) { type = "slight-right"; text = "Hold til høyre"; }
            else if (turn <= -12 && turn > -35) { type = "slight-left"; text = "Hold til venstre"; }
            else if (turn >= 35 && turn < 150) { type = "right"; text = "Sving til høyre"; }
            else if (turn <= -35 && turn > -150) { type = "left"; text = "Sving til venstre"; }
            else { type = "uturn"; text = "Snu"; }
            var p = poly[Math.Clamp(entry, 0, poly.Count - 1)];
            r.Maneuvers.Add(new Router.Maneuver { At = startAlong, Type = type, Text = text, X = p.x, Z = p.z });
        }
        if (poly.Count > 0)
            r.Maneuvers.Add(new Router.Maneuver { At = r.Length, Type = "arrive", Text = "Du er fremme", X = poly[^1].x, Z = poly[^1].z });
    }

    private static int AlongToIndex(Router.Route r, float along, ref int hint)
    {
        while (hint < r.Along.Count - 1 && r.Along[hint] < along) hint++;
        return hint;
    }

    private static int IndexAt(Router.Route r, float along)
    {
        int lo = 0, hi = r.Along.Count - 1;
        if (hi < 0) return 0;
        along = Math.Clamp(along, 0, r.Along[hi]);
        while (lo < hi) { int mid = (lo + hi) / 2; if (r.Along[mid] < along) lo = mid + 1; else hi = mid; }
        return lo;
    }

    /// <summary>Compass heading in degrees, 0 = north (−z), clockwise.</summary>
    private static float Heading(List<(float x, float z)> poly, int a, int b)
    {
        a = Math.Clamp(a, 0, poly.Count - 1); b = Math.Clamp(b, 0, poly.Count - 1);
        if (a == b) { if (b < poly.Count - 1) b++; else if (a > 0) a--; }
        var dx = poly[b].x - poly[a].x; var dz = poly[b].z - poly[a].z;
        return MathF.Atan2(dx, -dz) * 180f / MathF.PI;
    }

    private static float Normalize(float a) { while (a > 180) a -= 360; while (a < -180) a += 360; return a; }
}
