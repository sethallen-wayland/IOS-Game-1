// Potential Graphic Change (a sample, not the game's look): real textures on the 3D map in the "Grim (textured)" mood.
// Twelve materials made by a script (see art/grim/README.md), each an albedo with roughness in its alpha (_ar) and a normal map
// with metalness in its alpha (_nm). They are laid on the flat-shaded, vertex-coloured meshes by triplanar projection, so the
// meshes need no UVs: the ground by terrain (Terrain3D), and the Gorrakh's figures and towns by matching their colours.
using System.Collections.Generic;
using Godot;

namespace Meridian.Game.Map3D;

public static class GrimTex
{
    public const int Hide = 1, Iron = 2, Leather = 3, Sackcloth = 4, Bone = 5, Timber = 6, Stonewall = 7, Mud = 8, Turf = 9, Rock = 10, Dirt = 11, Snow = 12,
        /// (the sackcloth again, keeping the realm's colour: banners, shields, the base a figure stands on)
        Dyed = 13,
        /// (the hide again, keeping the painted skin's colour: human and dwarf faces and hands)
        Flesh = 14,
        /// (the hide again, mostly the painted colour, deeper: the Drakkull's scales)
        Scales = 15;
    public const int Count = 15;
    /// The peoples that wear the textures in this sample.
    public static bool Wears(string race) => race is "orcs" or "humans" or "dwarves" or "rimeborn" or "drakkull";
    static readonly string[] Names = { "hide", "iron", "leather", "sackcloth", "bone", "timber", "stonewall", "mud", "turf", "rock", "dirt", "snow" };
    /// Repeats per unit of the map, how much of the texture's own colour replaces the painted colour (0: the painted colour, with
    /// the texture's light and dark), and how deep its normal map is.
    public static readonly float[] Scale = { 2.6f, 2.2f, 2.4f, 2.6f, 2.4f, 1.4f, 1.1f, 0.55f, 0.5f, 0.42f, 0.5f, 0.5f, 2.0f, 3.2f, 3.4f };
    public static readonly float[] Real = { 0.65f, 0.5f, 0.65f, 0.6f, 0.6f, 0.5f, 0.45f, 0.35f, 0.3f, 0.35f, 0.3f, 0.3f, 0.12f, 0.06f, 0.18f };
    public static readonly float[] Depth = { 1.2f, 1.1f, 1.1f, 1.0f, 1.0f, 1.2f, 1.4f, 0.9f, 0.8f, 1.2f, 0.8f, 0.6f, 0.8f, 0.45f, 1.4f };
    /// Which picture of the set each material uses.
    public static readonly float[] Layer = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 3, 0, 0 };

    static Texture2DArray? ar, nm;
    static Image Load(string file)
    {
        var bytes = FileAccess.GetFileAsBytes("res://art/grim/" + file);
        var img = new Image(); img.LoadPngFromBuffer(bytes);
        img.Convert(Image.Format.Rgba8); img.GenerateMipmaps();
        return img;
    }
    static void Ensure()
    {
        if (ar != null) return;
        var a = new Godot.Collections.Array<Image>(); var n = new Godot.Collections.Array<Image>();
        foreach (var name in Names) { a.Add(Load(name + "_ar.png")); n.Add(Load(name + "_nm.png")); }
        ar = new Texture2DArray(); ar.CreateFromImages(a);
        nm = new Texture2DArray(); nm.CreateFromImages(n);
    }
    /// Hands the texture set to a material made from the map's solid or figure shader.
    public static void Bind(ShaderMaterial m)
    {
        if (!Mood.Cur.Textured) return;
        Ensure();
        m.SetShaderParameter("grim_ar", ar); m.SetShaderParameter("grim_nm", nm);
        m.SetShaderParameter("grim_scale", Scale); m.SetShaderParameter("grim_real", Real); m.SetShaderParameter("grim_depth", Depth); m.SetShaderParameter("grim_layer", Layer);
    }

    /// The Gorrakh's figures: what each of their colours is made of.
    public static (Color, int)[] Figures(RaceLook L, Color team) => new[]
    {
        (team, Dyed), (Pal.Dk(team, 0.8f), Dyed),
        (L.skin, L.id == "orcs" ? Hide : L.id == "drakkull" ? Scales : Flesh), (L.metal, Iron), (L.metalD, Iron), (L.leather, Leather), (L.tunic, Sackcloth), (L.wood, Timber), (Pal.Ivory, Bone),
        (L.id == "orcs" ? L.hair : L.leather, Leather), (L.cloth ?? L.tunic, Sackcloth), (Pal.Steel, Iron), (Pal.DSteel, Iron), (Pal.Leather, Leather), (Pal.Wood, Timber), (Pal.DWood, Timber),
    };
    /// The Gorrakh's towns.
    public static (Color, int)[] Town(string race, Color stone, Color wall, Color roof, Color ground, Color yard, Color team) => new[]
    {
        (team, Dyed),
        (stone, Stonewall), (wall, race == "orcs" ? Timber : Stonewall), (roof, race == "orcs" ? Leather : race == "humans" ? Timber : Rock), (ground, Mud), (yard, Mud),
        (Pal.RoofT, Timber), (Pal.Wall, Stonewall),
        (Pal.Wood, Timber), (Pal.DWood, Timber), (Pal.LWood, Timber), (Pal.Ivory, Bone), (Pal.Stone, Stonewall), (Pal.StoneD, Stonewall),
    };
    /// Farms, mines, quarters and wonders out on the land (whoever built them): timber and stone where they are; the rest earthy.
    public static (Color, int)[] Works() => new[]
    {
        (Pal.Wood, Timber), (Pal.DWood, Timber), (Pal.LWood, Timber), (Pal.Stone, Stonewall), (Pal.StoneD, Stonewall), (Pal.Wall, Stonewall),
        (Pal.RoofT, Leather), (Pal.Ivory, Bone),
    };
    /// The ground of a tile, by what it is.
    public static int Ground(Meridian.Core.Tile t)
    {
        if (t.terrain == "mountain") return Rock;
        if (t.feature == "marsh" || t.feature == "blightmoor" || t.feature == "ashfield") return Mud;
        if (t.terrain == "tundra" || t.terrain == "glacier") return Snow;
        if (t.terrain == "desert") return Dirt;
        return Turf;
    }

    // ---------- the shader ----------
    public const string Head = @"
uniform sampler2DArray grim_ar : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray grim_nm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float grim_scale[15];
uniform float grim_real[15];
uniform float grim_depth[15];
uniform float grim_layer[15];
varying float matv; varying vec3 tp; varying vec3 tnrm;
";
    /// For the solid shader's vertex(): the material and the place it is projected from (the world; UV.y -7 marks a material).
    public const string SolidVertex = @"
    matv = abs(UV.y + 7.0) < 0.01 ? UV.x : 0.0; tp = wp; tnrm = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
";
    /// For the figures': taken before the figure moves, so that the texture stays on the body (the figure's own space).
    public const string FigureVertex = @"
    matv = floor((UV2.y + 0.5) / 1024.0); tp = VERTEX * 1.6; tnrm = NORMAL;
";
    /// For fragment(), after `c` (the painted colour) is known; sets rough and metal, and bends NORMAL.
    public static string Fragment(bool figure) => @"
    float rough = 0.85, metal = 0.0;
    int mi = int(matv + 0.5);
    if (mi > 0 && mi <= 15) {
        float layer = grim_layer[mi - 1];
        vec3 w = pow(abs(normalize(tnrm)), vec3(4.0)); w /= (w.x + w.y + w.z);
        vec3 p = tp * grim_scale[mi - 1];
        vec4 ax = texture(grim_ar, vec3(p.zy, layer)), ay = texture(grim_ar, vec3(p.xz, layer)), az = texture(grim_ar, vec3(p.xy, layer));
        vec4 ta = ax * w.x + ay * w.y + az * w.z;
        vec3 mean = textureLod(grim_ar, vec3(0.5, 0.5, layer), 12.0).rgb;
        float lc = dot(c, vec3(0.3, 0.59, 0.11)), lm = max(dot(mean, vec3(0.3, 0.59, 0.11)), 0.02);
        vec3 painted = c * (ta.rgb / max(mean, vec3(0.02)));
        vec3 own = ta.rgb * (lc / lm);
        c = clamp(mix(painted, own, grim_real[mi - 1]), 0.0, 1.0);
        rough = ta.a;
        vec4 nx = texture(grim_nm, vec3(p.zy, layer)), ny = texture(grim_nm, vec3(p.xz, layer)), nz = texture(grim_nm, vec3(p.xy, layer));
        vec2 tx = nx.xy * 2.0 - 1.0, ty = ny.xy * 2.0 - 1.0, tz = nz.xy * 2.0 - 1.0;
        metal = (nx.a * w.x + ny.a * w.y + nz.a * w.z) * 0.55;
        vec3 d = vec3(0.0, tx.y, tx.x) * w.x + vec3(ty.x, 0.0, ty.y) * w.y + vec3(tz.x, tz.y, 0.0) * w.z;
        vec3 dv = (VIEW_MATRIX * " + (figure ? "(MODEL_MATRIX * vec4(d, 0.0))" : "vec4(d, 0.0)") + @").xyz;
        NORMAL = normalize(NORMAL + dv * grim_depth[mi - 1]);
    }
";
}
