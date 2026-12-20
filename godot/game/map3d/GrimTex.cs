// Potential Graphic Change (a sample, not the game's look): real textures on the 3D map in every mood.
// Twelve materials made by a script (see art/grim/README.md), each an albedo with roughness in its alpha (_ar) and a normal map
// with metalness in its alpha (_nm). They are laid on the flat-shaded, vertex-coloured meshes by triplanar projection, so the
// meshes need no UVs: the ground by terrain (Terrain3D), and the Gorrakh's figures and towns by matching their colours.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game.Map3D;

public static partial class GrimTex
{
    public const int Hide = 1, Iron = 2, Leather = 3, Sackcloth = 4, Bone = 5, Timber = 6, Stonewall = 7, Mud = 8, Turf = 9, Rock = 10, Dirt = 11, Snow = 12,
        /// (the sackcloth again, keeping the realm's colour: banners, shields, the base a figure stands on)
        Dyed = 13,
        /// (the hide again, keeping the painted skin's colour: human and dwarf faces and hands)
        Flesh = 14,
        /// (the hide again, mostly the painted colour, deeper: the Drakkull's scales)
        Scales = 15,
        // each people's own building materials; a "Team" one is the same picture keeping the realm's colour (roofs painted in it)
        Daub = 16, Plaster = 17, Terracotta = 18, TerracottaTeam = 19, Cobbles = 20,
        Ashlar = 21, Slate = 22, SlateTeam = 23, Flagstone = 24,
        Froststone = 25, Iceroof = 26, IceroofTeam = 27,
        Basalt = 28, Scaletile = 29, ScaleTeam = 30, Ash = 31, LeatherTeam = 32,
        Whitestone = 33, Leafroof = 34, LeafroofTeam = 35, Mossflag = 36,
        Obsidian = 37, Blackiron = 38, BlackironTeam = 39, Duskpave = 40,
        Sandstone = 41, Palmthatch = 42, PalmthatchTeam = 43, Jungleearth = 44,
        Fieldstone = 45, Thatch = 46, ThatchTeam = 47, Gravel = 48,
        Seastone = 49, Bluetile = 50, BluetileTeam = 51, Sand = 52,
        Adobe = 53, Canvas = 54, CanvasTeam = 55, Brickpave = 56,
        Cryptstone = 57, Lead = 58, LeadTeam = 59, Blight = 60,
        // the land and what grows on it
        Steppe = 61, Tundra = 62, Ice = 63, Needles = 64, Bark = 65, Pinefoliage = 66, Leaves = 67, Cactusskin = 68,
        /// the Ardeni castle's dressed limestone
        Keepstone = 69,
        /// the Rimeborn's flagstones in packed snow
        Frostflag = 70,
        /// the iron again, keeping the painted colour (the Drakkull's bronze and gilt armour)
        Bronze = 71,
        /// the Drakkull's own red scale tiles, small, on their hides (their old Scales took the hide picture, olive, and read brown)
        Redscale = 72;
    public const int Count = 72;
    /// The size of the shader's arrays (room to add more).
    public const int Slots = 80;
    /// The peoples that wear the textures in this sample.
    public static bool Wears(string race) => race is "orcs" or "humans" or "dwarves" or "rimeborn" or "drakkull"
        or "elves" or "darkelves" or "lizardfolk" or "halflings" or "seaelves" or "ashari" or "barrowed";
    static readonly string[] Names = { "hide", "iron", "leather", "sackcloth", "bone", "timber", "stonewall", "mud", "turf", "rock", "dirt", "snow",
        "daub", "plaster", "terracotta", "cobbles", "ashlar", "slate", "flagstone", "froststone", "iceroof", "basalt", "scaletile", "ash",
        "whitestone", "leafroof", "mossflag", "obsidian", "blackiron", "duskpave", "sandstone", "palmthatch", "jungleearth", "fieldstone", "thatch", "gravel",
        "seastone", "bluetile", "sand", "adobe", "canvas", "brickpave", "cryptstone", "lead", "blight", "steppe", "tundra", "ice", "needles", "bark",
        "pinefoliage", "leaves", "cactusskin", "keepstone", "frostflag" };
    /// Each material: its picture, repeats per unit of the map, how much of the texture's own colour replaces the painted colour
    /// (0: the painted colour, with the texture's light and dark; above 1: all of it, and that much past 1 of its own brightness too),
    /// and how deep its normal map is.
    static readonly (int layer, float scale, float real, float depth)[] Defs =
    {
        // (hide, leather, sackcloth and bone keep more of the painted colour than they did: less mud-brown on the troops)
        (0, 2.6f, 0.45f, 1.2f), (1, 2.2f, 0.5f, 1.1f), (2, 2.4f, 0.5f, 1.1f), (3, 2.6f, 0.4f, 1.0f), (4, 2.4f, 0.5f, 1.0f), (5, 1.4f, 0.5f, 1.2f),
        (6, 1.1f, 0.45f, 1.4f), (7, 0.55f, 0.35f, 0.9f), (8, 0.5f, 0.3f, 0.8f), (9, 0.42f, 0.35f, 1.2f), (10, 0.5f, 0.3f, 0.8f), (11, 0.5f, 0.3f, 0.6f),
        (3, 2.0f, 0.12f, 0.8f), (0, 3.2f, 0.06f, 0.45f), (0, 3.4f, 0.18f, 1.4f),
        (12, 2.5f, 1.5f, 1.2f), (13, 3.3f, 1.6f, 1.0f), (14, 4.0f, 1.6f, 1.4f), (14, 4.0f, 0.15f, 1.4f), (15, 1.4f, 1.5f, 1.4f),
        (16, 4.0f, 1.6f, 1.3f), (17, 4.5f, 1.6f, 1.3f), (17, 4.5f, 0.15f, 1.3f), (18, 1.3f, 1.5f, 1.2f),
        (19, 2.2f, 1.35f, 1.5f), (20, 3.0f, 1.4f, 1.3f), (20, 3.0f, 0.6f, 1.3f),
        (21, 2.5f, 1.7f, 1.4f), (22, 3.3f, 1.6f, 1.4f), (22, 3.3f, 0.15f, 1.4f), (23, 1.0f, 1.5f, 1.0f), (2, 2.4f, 0.15f, 1.1f),
        // elves, dark elves, lizardfolk, halflings, sea elves, Ashari, the Barrowed: walls, roof, roof in the realm's colour, paving
        (24, 3.0f, 1.55f, 1.2f), (25, 4.0f, 1.6f, 1.3f), (25, 4.0f, 0.15f, 1.3f), (26, 1.6f, 1.5f, 1.1f),
        (27, 2.2f, 1.6f, 0.8f), (28, 3.5f, 1.6f, 1.2f), (28, 3.5f, 0.15f, 1.2f), (29, 1.8f, 1.5f, 1.0f),
        (30, 2.6f, 1.6f, 1.3f), (31, 3.5f, 1.6f, 1.2f), (31, 3.5f, 0.15f, 1.2f), (32, 1.0f, 1.5f, 1.0f),
        (33, 2.8f, 1.6f, 1.4f), (34, 3.2f, 1.6f, 1.3f), (34, 3.2f, 0.18f, 1.3f), (35, 1.4f, 1.5f, 1.0f),
        (36, 3.0f, 1.6f, 1.2f), (37, 4.0f, 1.6f, 1.3f), (37, 4.0f, 0.15f, 1.3f), (38, 0.9f, 1.5f, 0.8f),
        (39, 2.4f, 1.6f, 1.2f), (40, 3.0f, 1.55f, 0.8f), (40, 3.0f, 0.15f, 0.8f), (41, 1.6f, 1.5f, 1.1f),
        (42, 2.6f, 1.6f, 1.4f), (43, 3.0f, 1.6f, 1.1f), (43, 3.0f, 0.15f, 1.1f), (44, 1.0f, 1.5f, 1.0f),
        // the ground (painted colour kept, as with turf) and the trees
        (45, 0.5f, 0.35f, 0.9f), (46, 0.5f, 0.35f, 0.9f), (47, 0.45f, 0.35f, 0.8f), (48, 0.55f, 0.35f, 0.9f),
        (49, 3.0f, 0.45f, 1.4f), (50, 3.6f, 0.3f, 1.2f), (51, 3.2f, 0.3f, 1.2f), (52, 3.5f, 0.35f, 1.1f),
        (53, 3.4f, 1.12f, 1.4f), (54, 1.5f, 0.9f, 1.0f),
        (1, 2.2f, 0.12f, 1.1f), (22, 7.0f, 0.3f, 1.0f),
    };
    static float[] Col(Func<(int layer, float scale, float real, float depth), float> f)
    {
        var a = new float[Slots]; for (int i = 0; i < Count; i++) a[i] = f(Defs[i]);
        // the wonders' own materials sit at the top of the range (GrimWonders.cs), their pictures after the rest
        for (int i = 0; i < WonderDefs.Length; i++) a[WonderFirst - 1 + i] = f(WonderDefs[i] with { layer = Names.Length + i });
        return a;
    }
    public static readonly float[] Scale = Col((d) => d.scale), Real = Col((d) => d.real), Depth = Col((d) => d.depth), Layer = Col((d) => d.layer);
    /// 1 where a material lays only its picture's light and dark on the painted colour, not its hue: the flesh, whose hide picture
    /// has red-brown spots that showed as pink specks on pale skin and on the white fliers that match it.
    public static readonly float[] Grey = Grays();
    static float[] Grays() { var a = new float[Slots]; a[Flesh - 1] = 1; return a; }

    static Texture2DArray? ar, nm;
    static Image Load(string file)
    {
        // through the importer (lossless), so it works in an exported build too: the raw .png is not packed, only its import
        var img = GD.Load<Texture2D>("res://art/grim/" + file).GetImage();
        if (img.IsCompressed()) img.Decompress();
        img.Convert(Image.Format.Rgba8); img.GenerateMipmaps();
        return img;
    }
    static void Ensure()
    {
        if (ar != null) return;
        var a = new Godot.Collections.Array<Image>(); var n = new Godot.Collections.Array<Image>();
        foreach (var name in Names) { a.Add(Load(name + "_ar.png")); n.Add(Load(name + "_nm.png")); }
        foreach (var name in WonderNames) { a.Add(Load(name + "_ar.png")); n.Add(Load(name + "_nm.png")); }
        ar = new Texture2DArray(); ar.CreateFromImages(a);
        nm = new Texture2DArray(); nm.CreateFromImages(n);
    }
    /// Hands the texture set to a material made from the map's solid or figure shader.
    public static void Bind(ShaderMaterial m)
    {
        if (!Mood.Cur.Textured) return;
        Ensure();
        m.SetShaderParameter("grim_ar", ar); m.SetShaderParameter("grim_nm", nm);
        m.SetShaderParameter("grim_scale", Scale); m.SetShaderParameter("grim_real", Real); m.SetShaderParameter("grim_depth", Depth); m.SetShaderParameter("grim_layer", Layer); m.SetShaderParameter("grim_grey", Grey);
    }

    /// The Gorrakh's figures: what each of their colours is made of.
    public static (Color, int)[] Figures(RaceLook L, Color team) => new[]
    {
        (team, Dyed), (Pal.Dk(team, 0.8f), Dyed),
        (L.skin, L.id == "orcs" ? Hide : L.id == "drakkull" ? Redscale : L.id == "lizardfolk" ? Scales : L.id == "barrowed" ? Bone : Flesh), (L.metal, L.id == "drakkull" ? Bronze : Iron), (L.metalD, L.id == "drakkull" ? Bronze : Iron), (L.leather, L.id == "drakkull" ? LeatherTeam : Leather), (L.tunic, L.id == "drakkull" ? Dyed : Sackcloth), (L.wood, Timber), (Pal.Ivory, Bone),
        (L.id == "orcs" ? L.hair : L.leather, Leather), (L.cloth ?? L.tunic, L.id == "drakkull" ? Dyed : Sackcloth), (Pal.Steel, Iron), (Pal.DSteel, Iron), (Pal.Leather, Leather), (Pal.Wood, Timber), (Pal.DWood, Timber),
    };
    /// The Gorrakh's towns.
    /// A people's walls, roofs, roofs in its realm's colour, paving and stonework.
    public static (int w, int r, int rt, int y, int st) RaceMats(string race) => race switch
    {
        "orcs" => (Timber, Leather, LeatherTeam, Mud, Daub),
        "humans" => (Plaster, Terracotta, TerracottaTeam, Cobbles, Keepstone),
        "dwarves" => (Ashlar, Slate, SlateTeam, Flagstone, Ashlar),
        "rimeborn" => (Froststone, Iceroof, IceroofTeam, Frostflag, Froststone),
        "drakkull" => (Basalt, Scaletile, ScaleTeam, Ash, Basalt),
        "elves" => (Whitestone, Leafroof, LeafroofTeam, Mossflag, Whitestone),
        "darkelves" => (Obsidian, Blackiron, BlackironTeam, Duskpave, Obsidian),
        "lizardfolk" => (Sandstone, Palmthatch, PalmthatchTeam, Jungleearth, Sandstone),
        "halflings" => (Fieldstone, Thatch, ThatchTeam, Gravel, Fieldstone),
        "seaelves" => (Seastone, Bluetile, BluetileTeam, Sand, Seastone),
        "ashari" => (Adobe, Canvas, CanvasTeam, Brickpave, Adobe),
        "barrowed" => (Cryptstone, Lead, LeadTeam, Blight, Cryptstone),
        _ => (Stonewall, Timber, Dyed, Mud, Stonewall),
    };
    public static (Color, int)[] Town(string race, Color stone, Color wall, Color roof, Color ground, Color yard, Color team)
    {
        var (w, r, rt, y, st) = RaceMats(race);
        return new[]
        {
            (team, rt), (Pal.Dk(team, 0.85f), rt), (stone, st), (wall, w), (roof, r), (ground, y), (yard, y),
            (Pal.RoofT, r), (Pal.Wall, w), (new Color("#e6d3ae"), w), (new Color("#e3ddd0"), st), (new Color("#b5552f"), r),
            (Pal.Wood, Timber), (Pal.DWood, Timber), (Pal.LWood, Timber), (Pal.Ivory, Bone), (Pal.Stone, st), (Pal.StoneD, st),
        };
    }
    /// Farms, mines, quarters and wonders out on the land (whoever built them): timber and stone where they are; the rest earthy.
    public static (Color, int)[] Works(string? race, Color team)
    {
        if (race == null || !Wears(race)) return new[]
        {
            (Pal.Wood, Timber), (Pal.DWood, Timber), (Pal.LWood, Timber), (Pal.Stone, Stonewall), (Pal.StoneD, Stonewall), (Pal.Wall, Stonewall),
            (Pal.RoofT, Leather), (Pal.Ivory, Bone),
        };
        // on a people's own land, its quarters, towers and houses are built in its own way
        var (w, r, rt, y, st) = RaceMats(race);
        return new[]
        {
            (Pal.Wood, Timber), (Pal.DWood, Timber), (Pal.LWood, Timber), (Pal.Stone, st), (Pal.StoneD, st), (Pal.Lt(Pal.Stone, 0.15f), st),
            (Pal.Wall, w), (Pal.Cream, w), (new Color("#e6d3ae"), w), (new Color("#e3ddd0"), st),
            (Pal.RoofT, r), (new Color("#b5552f"), r), (Pal.Ivory, Bone),
            // (the Drakkull's colour is a pale grey, too near stone to tell apart: their works are basalt and scale throughout)
            (team, race == "drakkull" ? st : rt), (Pal.Dk(team, 0.85f), race == "drakkull" ? st : rt),
        };
    }
    /// For a people's own works: what faces up is paving, in its own way.
    public static Dictionary<int, int>? Floors(string? race, bool paved = false)
    {
        if (race == null || !Wears(race)) return null;
        var (w, r, rt, y, st) = RaceMats(race);
        var d = new Dictionary<int, int> { [Stonewall] = y };
        if (paved) d[Dirt] = y;
        if (st != Keepstone) d[st] = y;   // (the Ardeni castle's wall-walks and tops stay dressed stone)
        d[w] = y;
        return d;
    }
    /// The trees, rocks and plants scattered over the land.
    public static (Color, int)[] Props() => new[]
    {
        (Pal.DWood, Bark), (Pal.Trunk, Bark), (Pal.DeadWood, Bark), (Pal.Lt(Pal.DeadWood, 0.1f), Bark), (Pal.Wood, Bark),
        (Pal.Conifer, Pinefoliage), (Pal.Lt(Pal.Conifer, 0.08f), Pinefoliage), (Pal.Lt(Pal.Conifer, 0.16f), Pinefoliage), (Pal.ConiferSnowy, Pinefoliage),
        (Pal.Lt(Pal.Conifer, 0.5f), Snow), (Pal.Snow, Snow),
        (Pal.Broadleaf, Leaves), (Pal.Lt(Pal.Broadleaf, 0.14f), Leaves), (Pal.Dk(Pal.Broadleaf, 0.86f), Leaves), (Pal.Dk(Pal.Broadleaf, 0.9f), Leaves),
        (Pal.Cactus, Cactusskin), (Pal.Rock, Rock), (Pal.RockD, Rock), (Pal.Rock.Lerp(Pal.RockD, 0.4f), Rock), (Pal.Reed, Leaves), (Pal.ReedHead, Bark),
    };
    /// The ground of a tile, by what it is.
    public static int Ground(Meridian.Core.Tile t)
    {
        if (t.terrain == "mountain") return Rock;
        if (t.feature == "marsh") return Mud;
        if (t.feature == "blightmoor") return Blight;
        if (t.feature == "ashfield") return Ash;
        if (t.feature == "jungle") return Jungleearth;
        if (t.terrain == "glacier" || t.terrain == "packice") return Ice;
        if (t.terrain == "snow") return Snow;
        if (t.terrain == "tundra") return Tundra;
        if (t.terrain == "desert") return t.feature == "oasis" ? Turf : Sand;
        if (t.feature == "forest") return Needles;
        if (t.terrain == "plains") return Steppe;
        return Turf;
    }

    // ---------- the shader ----------
    public const string Head = @"
uniform sampler2DArray grim_ar : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray grim_nm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float grim_scale[80];
uniform float grim_real[80];
uniform float grim_depth[80];
uniform float grim_layer[80];
uniform float grim_grey[80];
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
    if (mi > 0 && mi <= 80) {
        float layer = grim_layer[mi - 1];
        vec3 w = pow(abs(normalize(tnrm)), vec3(4.0)); w /= (w.x + w.y + w.z);
        vec3 p = tp * grim_scale[mi - 1];
        vec4 ax = texture(grim_ar, vec3(p.zy, layer)), ay = texture(grim_ar, vec3(p.xz, layer)), az = texture(grim_ar, vec3(p.xy, layer));
        vec4 ta = ax * w.x + ay * w.y + az * w.z;
        vec3 mean = textureLod(grim_ar, vec3(0.5, 0.5, layer), 12.0).rgb;
        float lc = dot(c, vec3(0.3, 0.59, 0.11)), lm = max(dot(mean, vec3(0.3, 0.59, 0.11)), 0.02);
        vec3 painted = c * mix(ta.rgb / max(mean, vec3(0.02)), vec3(dot(ta.rgb, vec3(0.3, 0.59, 0.11)) / lm), grim_grey[mi - 1]);
        float gr = grim_real[mi - 1];
        vec3 own = mix(ta.rgb * (lc / lm), ta.rgb * 1.5, clamp(gr - 1.0, 0.0, 1.0));
        c = clamp(mix(painted, own, min(gr, 1.0)), 0.0, 1.0);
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
