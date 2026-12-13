// The lit tiles of the 3D map: selection, where a unit can go, what it can attack, where a quarter can stand, the land a city works.
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public partial class Map3DView
{
    MeshInstance3D hlNode = null!, hotNode = null!;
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
        world.AddChild(hlNode); world.AddChild(hotNode);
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
        var m = new MB { Jit = 0 }; var hot = new MB { Jit = 0 };
        Color ink = new Color(0.07f, 0.1f, 0.09f, 0.85f);
        if (v.worked != null) foreach (int i in v.worked)
        {
            var p = LitAt(i);
            m.Disc(p + new Vector3(0, 0.002f, 0), 0.19f, 12, new Color(0.07f, 0.1f, 0.09f, 0.6f)); m.Disc(p + new Vector3(0, 0.004f, 0), 0.15f, 12, new Color(1, 0.99f, 0.94f, 0.95f));
            HexRing(m, p, 0.9f, 0.84f, new Color(1, 0.99f, 0.94f, 0.4f));
        }
        if (v.moves != null) foreach (int i in v.moves.Keys)
        {
            var p = LitAt(i);
            HexFill(m, p, 0.88f, new Color(1, 1, 1, 0.18f));
            HexRing(m, p + new Vector3(0, 0.002f, 0), 0.88f, 0.8f, new Color(1, 1, 1, 0.5f));
            m.Disc(p + new Vector3(0, 0.004f, 0), 0.13f, 10, new Color(1, 1, 1, 0.95f));
        }
        if (v.spots != null) foreach (int i in v.spots.Keys)
        {
            var p = LitAt(i);
            HexFill(m, p, 0.88f, new Color(0.94f, 0.78f, 0.37f, 0.6f));
            HexRing(m, p + new Vector3(0, 0.002f, 0), 0.9f, 0.82f, ink);
        }
        // what can be attacked: a red ring that beats; the one chosen (tap again to strike) is darker and steady
        foreach (var a in actors.Values)
        {
            if (isCivilian(a.u) || !v.unitTargets.Contains(a.u.id)) continue;
            bool chosen = v.pending?.unit == a.u.id;
            var p = Near(a.home); p.Y = LitY(a.tile) + 0.01f;
            float r = 0.72f * a.scale;
            if (chosen) { Ring(m, p, r + 0.14f, r - 0.06f, new Color(0.55f, 0.11f, 0.11f, 0.98f)); Ring(m, p + new Vector3(0, 0.003f, 0), r + 0.2f, r + 0.14f, new Color(1, 0.85f, 0.8f, 0.9f)); }
            else Ring(hot, p, r + 0.1f, r - 0.02f, new Color(0.86f, 0.2f, 0.14f, 1));
        }
        foreach (var ca in cityActors.Values)
        {
            if (!v.cityTargets.Contains(ca.c.id)) continue;
            bool chosen = v.pending?.city == ca.c.id;
            var p = LitAt(ca.tile) + new Vector3(0, 0.02f, 0);
            if (chosen) { HexRing(m, p, 0.99f, 0.8f, new Color(0.55f, 0.11f, 0.11f, 0.98f)); HexRing(m, p + new Vector3(0, 0.003f, 0), 1.04f, 0.99f, new Color(1, 0.85f, 0.8f, 0.9f)); }
            else HexRing(hot, p, 0.98f, 0.84f, new Color(0.86f, 0.2f, 0.14f, 1));
        }
        if (v.selected is int sel && sel >= 0 && sel < s.tiles.Count)
        {
            var p = LitAt(sel) + new Vector3(0, 0.012f, 0);
            HexRing(m, p, 0.97f, 0.8f, ink);
            HexRing(m, p + new Vector3(0, 0.004f, 0), 0.94f, 0.84f, new Color(1, 0.85f, 0.4f, 1));
        }
        hlNode.Mesh = m.V.Count > 0 ? m.Build() : null;
        hotNode.Mesh = hot.V.Count > 0 ? hot.Build() : null;
    }
}
