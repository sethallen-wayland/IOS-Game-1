// For measuring only: how tall the things on the map stand, as the map shows them (tiles are 2 across).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public partial class Map3DView
{
    public string SizeReport()
    {
        var sb = new StringBuilder(); var s = State!;
        string Row(string name, List<float> v) { v.Sort(); return $"{name,-28} n={v.Count,4} min {v[0]:F2} med {v[v.Count / 2]:F2} max {v[^1]:F2}"; }
        var props = new Dictionary<string, List<float>>();
        foreach (var c in chunks)
        {
            if (c.lists == null) continue;
            for (int p = 0; p < c.lists.Length; p++)
            {
                if (c.lists[p].Count == 0) continue;
                var aabb = PropMeshes.Get((Prop)p).GetAabb(); string n = ((Prop)p).ToString();
                if (!props.TryGetValue(n, out var l)) props[n] = l = new();
                foreach (var it in c.lists[p]) l.Add((aabb.Position.Y + aabb.Size.Y) * it.at.Basis.Y.Length());
            }
        }
        sb.AppendLine("PROPS (top height)"); foreach (var kv in props.OrderBy((k) => k.Key)) sb.AppendLine(Row(kv.Key, kv.Value));
        sb.AppendLine("CITIES (top height, width)");
        foreach (var ca in cityActors.Values.OrderBy((c) => c.c.size))
        {
            var a = ((ArrayMesh)ca.node.Mesh).GetAabb(); var c = ca.c;
            string race = c.owner >= 0 && c.owner < s.players.Count ? s.players[c.owner].race : "free";
            sb.AppendLine($"{race,-10} at {c.x},{c.y} size {c.size,2} tier {Cities.Tier(c.size)} {(c.capital ? "CAPITAL" : "city   ")} h {(a.Position.Y + a.Size.Y) * ca.node.Scale.Y:F2} w {a.Size.X * ca.node.Scale.X:F2}");
        }
        sb.AppendLine("UNITS (top height at the scale shown)");
        var units = new Dictionary<string, List<float>>();
        foreach (var a in actors.Values)
        {
            var bb = a.mesh.body.GetAabb(); string n = $"{UNITS[a.u.type].cls}/{a.u.type}";
            if (!units.TryGetValue(n, out var l)) units[n] = l = new();
            l.Add((bb.Position.Y + bb.Size.Y) * a.scale);
        }
        foreach (var kv in units.OrderBy((k) => k.Key)) sb.AppendLine(Row(kv.Key, kv.Value));
        return sb.ToString();
    }
}
