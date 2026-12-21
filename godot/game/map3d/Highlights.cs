// The lit tiles of the 3D map: selection, where a unit can go, what it can attack, where a quarter can stand, the land a city works.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public partial class Map3DView
{
    MeshInstance3D hlNode = null!, hotNode = null!, routeNode = null!, tradeNode = null!;
    StandardMaterial3D hlMat = null!; ShaderMaterial hotMat = null!;
    /// What can be attacked beats: the beat is in the shader (from its clock), so nothing is sent from here frame after frame,
    /// and the shader is only in use while something is lit red.
    const string HOT = @"
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
void fragment() {
    float pulse = 0.5 + 0.5 * sin(TIME * 4.545);
    vec3 c = COLOR.rgb;
    c = mix(pow((c + vec3(0.055)) * (1.0 / 1.055), vec3(2.4)), c * (1.0 / 12.92), lessThan(c, vec3(0.04045)));
    ALBEDO = c * vec3(1.0, 1.0 - 0.25 * pulse, 1.0 - 0.25 * pulse);
    ALPHA = COLOR.a * (0.55 + 0.45 * pulse);
}";
    static Shader? hotShader;
    bool hlDirty = true; Vector3 hlBuiltAt;

    void BuildHighlightNodes()
    {
        StandardMaterial3D mat(int prio) => new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = prio, DisableFog = true,
        };
        hlMat = mat(2); hotMat = new ShaderMaterial { Shader = hotShader ??= new Shader { Code = HOT }, RenderPriority = 3 };
        hlNode = new MeshInstance3D { Name = "Lit", MaterialOverride = hlMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        hotNode = new MeshInstance3D { Name = "Targets", MaterialOverride = hotMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        routeNode = new MeshInstance3D { Name = "Route", MaterialOverride = mat(4), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        tradeNode = new MeshInstance3D { Name = "Trade", MaterialOverride = mat(1), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        world.AddChild(hlNode); world.AddChild(hotNode); world.AddChild(routeNode); world.AddChild(tradeNode);
    }

    /// How far above a tile's ground its highlight floats (over the mounds of hills and the feet of peaks).
    float LitY(int i)
    {
        var s = State!; var t = s.tiles[i];
        if (!ctx!.Known(i)) return Hex3.CloudY + 0.04f;
        return Hex3.TopY(t) + (t.terrain == "mountain" ? 0.34f : t.hills ? 0.26f : 0.045f);
    }
    Vector3 LitAt(int i) { var s = State!; var p = Near(Hex3.Centre(i % s.w, i / s.w)); p.Y = LitY(i); return p; }
    static void HexFill(MB m, Vector3 p, float k, Color col) { for (int n = 0; n < 6; n++) m.Tri(p, p + Hex3.Cnr[n] * k, p + Hex3.Cnr[(n + 1) % 6] * k, col, p - Vector3.Up); }
    static void HexRing(MB m, Vector3 p, float k0, float k1, Color col)
    {
        for (int n = 0; n < 6; n++) m.Quad(p + Hex3.Cnr[n] * k0, p + Hex3.Cnr[(n + 1) % 6] * k0, p + Hex3.Cnr[(n + 1) % 6] * k1, p + Hex3.Cnr[n] * k1, col, p - Vector3.Up);
    }
    static void Ring(MB m, Vector3 p, float r0, float r1, Color col, int seg = 20)
    {
        for (int n = 0; n < seg; n++)
        {
            float a0 = Mathf.Tau * n / seg, a1 = Mathf.Tau * (n + 1) / seg;
            Vector3 d0 = new(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            m.Quad(p + d0 * r0, p + d1 * r0, p + d1 * r1, p + d0 * r1, col, p - Vector3.Up);
        }
    }

    void RebuildHighlights()
    {
        hlDirty = false; hlBuiltAt = viewMid;
        var s = State; var v = View;
        if (s == null || ctx == null) return;
        var m = new MB { Jit = 0, NoGrade = true }; var hot = new MB { Jit = 0, NoGrade = true }; var md = Mood.Cur;
        Color ink = md.LitInk;
        // ui-map: the context lens's tint over each tile it marks
        if (v.tint != null)
        {
            var cols = new Dictionary<string, Color>();
            foreach (var (i, css) in v.tint)
            {
                if (!cols.TryGetValue(css, out var col)) cols[css] = col = Canvas2D.ParseColor(css);
                var p = LitAt(i);
                if (p.DistanceTo(viewMid) > 60) continue;
                HexFill(m, p - new Vector3(0, 0.004f, 0), 0.97f, col);
            }
        }
        if (v.worked != null) foreach (int i in v.worked)
        {
            var p = LitAt(i);
            m.Disc(p + new Vector3(0, 0.002f, 0), 0.19f, 12, new Color(0.07f, 0.1f, 0.09f, 0.6f)); m.Disc(p + new Vector3(0, 0.004f, 0), 0.15f, 12, new Color(1, 0.99f, 0.94f, 0.95f));
            HexRing(m, p, 0.9f, 0.84f, new Color(1, 0.99f, 0.94f, 0.4f));
        }
        if (v.moves != null) foreach (int i in v.moves.Keys)
        {
            var p = LitAt(i);
            HexFill(m, p, 0.88f, md.LitMove);
            HexRing(m, p + new Vector3(0, 0.002f, 0), 0.88f, 0.8f, md.LitMoveRing);
            m.Disc(p + new Vector3(0, 0.004f, 0), 0.13f, 10, md.LitMoveDot);
        }
        if (v.spots != null) foreach (int i in v.spots.Keys)
        {
            var p = LitAt(i);
            HexFill(m, p, 0.88f, md.LitSpot);
            HexRing(m, p + new Vector3(0, 0.002f, 0), 0.9f, 0.82f, ink);
        }
        // what can be attacked: a red ring that beats; the one chosen (tap again to strike) is darker and steady
        foreach (var a in actors.Values)
        {
            if (isCivilian(a.u) || !v.unitTargets.Contains(a.u.id)) continue;
            bool chosen = v.pending?.unit == a.u.id;
            var p = Near(a.home); p.Y = LitY(a.tile) + 0.01f;
            float r = 0.72f * a.scale;
            if (chosen) { Ring(m, p, r + 0.14f, r - 0.06f, md.LitChosen); Ring(m, p + new Vector3(0, 0.003f, 0), r + 0.2f, r + 0.14f, md.LitChosenRim); }
            else Ring(hot, p, r + 0.1f, r - 0.02f, md.LitTarget);
        }
        foreach (var ca in cityActors.Values)
        {
            if (!v.cityTargets.Contains(ca.c.id)) continue;
            bool chosen = v.pending?.city == ca.c.id;
            var p = LitAt(ca.tile) + new Vector3(0, 0.02f, 0);
            if (chosen) { HexRing(m, p, 0.99f, 0.8f, md.LitChosen); HexRing(m, p + new Vector3(0, 0.003f, 0), 1.04f, 0.99f, md.LitChosenRim); }
            else HexRing(hot, p, 0.98f, 0.84f, md.LitTarget);
        }
        if (v.selected is int sel && sel >= 0 && sel < s.tiles.Count)
        {
            var p = LitAt(sel) + new Vector3(0, 0.012f, 0);
            HexRing(m, p, 0.97f, 0.8f, ink);
            HexRing(m, p + new Vector3(0, 0.004f, 0), 0.94f, 0.84f, md.LitSelect);
        }
        hlNode.Mesh = m.V.Count > 0 ? m.Build() : null;
        hotNode.Mesh = hot.V.Count > 0 ? hot.Build() : null;
        // the way shown for the selected unit: its own mesh, made again only when the way changes or the view has slid far
        // enough that the nearest copy of the world could be another
        string sig = v.routeEnd == null ? "" : $"{v.routeEnd}|{v.routeUnderWay}|{(v.route != null ? string.Join(",", v.route) : "")}|{(v.routeStops != null ? string.Join(",", v.routeStops) : "")}";
        if (sig != routeSig || (sig != "" && viewMid.DistanceTo(routeAt) > 3)) BuildRoute(sig);
        // the viewer's trade routes: their way, and where the caravan is this turn
        string tsig = $"{s.turn}|" + string.Join(";", s.routes.Where((r) => r.owner == v.player).Select((r) => $"{r.from}>{r.to}:{r.path.Count}"));
        if (tsig != tradeSig || viewMid.DistanceTo(tradeAt) > 3) BuildTrade(tsig);
    }

    string tradeSig = ""; Vector3 tradeAt;
    /// The caravan of each of the viewer's trade routes, a ringed dot one tile further along each turn (there and back). The route
    /// itself shows as the road its caravans lay.
    void BuildTrade(string sig)
    {
        tradeSig = sig; tradeAt = viewMid;
        var s = State!; var v = View;
        var m = new MB { Jit = 0, NoGrade = true };
        Color amber = new Color(1f, 0.78f, 0.36f, 0.75f), dark = new Color(0.05f, 0.06f, 0.07f, 0.45f), cream = new Color(1f, 0.95f, 0.82f, 0.95f);
        foreach (var r in s.routes)
        {
            if (r.owner != v.player || r.path.Count < 2) continue;
            var pts = new List<Vector3>();
            foreach (int i in r.path)
            {
                var p = LitAt(i) + new Vector3(0, 0.02f, 0);
                if (pts.Count > 0) { var q = pts[^1]; p.X = q.X + Wrap(p.X - q.X, worldW); p.Z = q.Z + Wrap(p.Z - q.Z, worldH); }
                else p = Near(p);
                pts.Add(p);
            }
            int lap = 2 * (pts.Count - 1), at = s.turn % lap; if (at >= pts.Count) at = lap - at;
            var c = pts[Math.Clamp(at, 0, pts.Count - 1)] + new Vector3(0, 0.01f, 0);
            c += new Vector3(0, 0.05f, 0); // above the road the caravan travels
            m.Disc(c, 0.15f, 14, dark); m.Disc(c + new Vector3(0, 0.002f, 0), 0.11f, 14, amber); m.Disc(c + new Vector3(0, 0.004f, 0), 0.05f, 10, cream);
        }
        tradeNode.Mesh = m.V.Count > 0 ? m.Build() : null;
    }

    string routeSig = ""; Vector3 routeAt;
    /// A ribbon from tile to tile (gold under way, white for a preview), a dot where it ends each turn, a ring on the destination.
    void BuildRoute(string sig)
    {
        routeSig = sig; routeAt = viewMid;
        var s = State!; var v = View;
        if (sig == "" || v.routeEnd == null) { routeNode.Mesh = null; return; }
        var m = new MB { Jit = 0, NoGrade = true };
        Color ink = v.routeUnderWay ? new Color(1f, 0.85f, 0.4f, 0.95f) : new Color(1, 1, 1, 0.9f), dark = new Color(0.03f, 0.08f, 0.09f, 0.6f);
        var pts = new List<Vector3>();
        if (v.route != null)
            foreach (int i in v.route)
            {
                var p = LitAt(i) + new Vector3(0, 0.03f, 0);
                if (pts.Count > 0) { var q = pts[^1]; p.X = q.X + Wrap(p.X - q.X, worldW); p.Z = q.Z + Wrap(p.Z - q.Z, worldH); }
                pts.Add(p);
            }
        var end = pts.Count > 0 ? pts[^1] : LitAt(v.routeEnd.Value) + new Vector3(0, 0.03f, 0);
        void ribbon(float w, Color col, float lift, bool dashed)
        {
            for (int k = 1; k < pts.Count; k++)
            {
                Vector3 a = pts[k - 1] + new Vector3(0, lift, 0), b = pts[k] + new Vector3(0, lift, 0);
                var d = b - a; d.Y = 0;
                if (d.LengthSquared() < 1e-6f) continue;
                var n = new Vector3(-d.Z, 0, d.X).Normalized() * w;
                if (dashed)
                {
                    // three dashes to a step
                    for (int j = 0; j < 3; j++) { var a1 = a.Lerp(b, (j + 0.15f) / 3f); var b1 = a.Lerp(b, (j + 0.75f) / 3f); m.Quad(a1 + n, b1 + n, b1 - n, a1 - n, col, a1 - Vector3.Up); }
                }
                else { m.Quad(a + n, b + n, b - n, a - n, col, a - Vector3.Up); m.Disc(b, w, 8, col); }
            }
        }
        ribbon(0.1f, dark, 0, false);
        ribbon(0.055f, ink, 0.004f, !v.routeUnderWay);
        if (v.route != null && v.routeStops != null)
            foreach (int k in v.routeStops) if (k > 0 && k < pts.Count - 1) { m.Disc(pts[k] + new Vector3(0, 0.006f, 0), 0.16f, 12, dark); m.Disc(pts[k] + new Vector3(0, 0.008f, 0), 0.11f, 12, ink); }
        Ring(m, end + new Vector3(0, 0.006f, 0), 0.5f, 0.36f, dark);
        Ring(m, end + new Vector3(0, 0.008f, 0), 0.47f, 0.39f, ink);
        m.Disc(end + new Vector3(0, 0.008f, 0), 0.12f, 12, ink);
        routeNode.Mesh = m.V.Count > 0 ? m.Build() : null;
    }
}
