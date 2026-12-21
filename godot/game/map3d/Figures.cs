// The unit figurines of the 3D map: every unit type as a small model on a round base in its owner's colour.
// One shared kit builds all of them; a race changes build, skin and a few features (RaceLook). A race's own kit can take
// over any type later by registering an IFigureKit for the race (Figures.Kits).
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

/// A unit's model: what stands on the tile, and (for flyers) what hovers above it.
public sealed class UnitMesh
{
    public ArrayMesh body = null!; public ArrayMesh? floaty; public float height = 1.3f; public bool ship;
    /// How it strikes from afar, for the shader (2 looses a bow, 3 throws, 5 casts, 7 fires a machine; 0: it has nothing to shoot with),
    /// what flies ("arrow", "bolt", "stone", "javelin", "rock", "ball", "spell"), from where on the figure, and the colour of a spell.
    public int shoots; public string shot = ""; public Vector3 muzzle; public Color shotColor;
    /// Which way it looses, as a turn from its own front (an archer stands side-on to the target: its bow points along +X; the
    /// dwarves' bombard is built with its muzzle over its back).
    public float aim;
    /// How far it goes in one turn of its walk (the shader's legs, wheels and oars keep step with the ground by this).
    public float stride = 1.3f;
    /// What it is, for the moves that are not in the shader: 0 on foot, 1 mounted, 2 a ship, 3 a flyer, 4 a machine or wagon.
    public int kind;
    /// It fights with a spear or pike: its blow is a level thrust, not a chop.
    public bool thrusts;
}

/// How a race's people are built and dressed, for the shared kit.
public sealed class RaceLook
{
    public string id = "humans";
    public Color skin = Pal.Skin, hair = new Color("#5a3a22");
    public float tall = 1, wide = 1, legs = 1, torso = 1, head = 1;
    public bool beard, ears, tusks, snout, horns, eyes, barefoot, tail, wings, hunch;
    public Color? cloth;
    /// Bright and dark armour, straps and boots, an archer's tunic, the wood of machines.
    public Color metal = Pal.Steel, metalD = Pal.DSteel, leather = Pal.Leather, tunic = new Color("#4f8f4a");
    /// (a race without a wood of its own builds in the mood's timber)
    public Color wood { get => ownWood ?? Pal.Wood; set => ownWood = value; }
    Color? ownWood;
    /// What its riders sit on (light, heavy) and what pulls its wagons.
    public string mount = "horse", warMount = "horse", draught = "ox";
}
/// A race's own set of figurines (phase 2): return false to leave a type to the shared kit.
public interface IFigureKit { bool Build(Kit k, string type, Color team, RaceLook look); }

public static partial class Figures
{
    public static readonly Dictionary<string, IFigureKit> Kits = new();
    public static readonly Dictionary<string, RaceLook> Looks = new()
    {
        ["humans"] = new(),
        ["elves"] = new() { id = "elves", skin = Pal.Fair, hair = new Color("#f2dc8a"), tall = 1.13f, wide = 0.84f, ears = true, metal = new Color("#e3e8cf"), metalD = new Color("#a9b88c"), leather = new Color("#7a6038"), tunic = new Color("#3f7a46"), wood = new Color("#c9b48a"), mount = "elk", warMount = "elk", draught = "elk" },
        ["dwarves"] = new() { id = "dwarves", hair = new Color("#d8642a"), tall = 0.8f, wide = 1.34f, legs = 0.72f, torso = 1.08f, head = 1.1f, beard = true, metal = new Color("#b9b2a4"), metalD = new Color("#6e6a68"), leather = new Color("#5a3a22"), tunic = new Color("#7a5a3a"), wood = new Color("#6e4a2c"), mount = "ram", warMount = "ram", draught = "ram" },
        ["orcs"] = new() { id = "orcs", skin = new Color("#9cc862"), hair = new Color("#2a2b33"), tall = 1.02f, wide = 1.3f, legs = 0.9f, torso = 1.14f, head = 1.06f, tusks = true, hunch = true, metal = new Color("#8f867a"), metalD = new Color("#5c554d"), leather = new Color("#6e4c2e"), tunic = new Color("#a8824e"), wood = new Color("#5a4030"), mount = "wolf", warMount = "boar", draught = "boar" },
        ["darkelves"] = new() { id = "darkelves", skin = new Color("#b9a8cc"), hair = new Color("#f1eef6"), tall = 1.1f, wide = 0.86f, ears = true, metal = new Color("#54486a"), metalD = new Color("#2e2838"), leather = new Color("#2a2030"), tunic = new Color("#3a2f4a"), wood = new Color("#3a3038"), mount = "panther", warMount = "panther", draught = "horse" },
        ["lizardfolk"] = new() { id = "lizardfolk", skin = new Color("#4fae9a"), hair = new Color("#e8a020"), tall = 1.0f, wide = 1.06f, snout = true, tail = true, barefoot = true, metal = new Color("#e0d6b0"), metalD = new Color("#a89a70"), leather = new Color("#7a5a30"), tunic = new Color("#c9a35a"), wood = new Color("#9a7a4a"), mount = "lizard", warMount = "lizard", draught = "lizard" },
        ["halflings"] = new() { id = "halflings", hair = new Color("#8a5a34"), tall = 0.66f, wide = 1.0f, head = 1.16f, barefoot = true, metal = new Color("#c08552"), metalD = new Color("#8a6a4a"), leather = new Color("#6e4527"), tunic = new Color("#7a9a4a"), wood = new Color("#a87a48"), mount = "pony", warMount = "pony", draught = "pony" },
        ["drakkull"] = new() { id = "drakkull", skin = new Color("#d4402a"), hair = new Color("#f0e4c4"), tall = 1.07f, wide = 1.08f, snout = true, horns = true, tail = true, wings = true, barefoot = true, metal = new Color("#c0903a"), metalD = new Color("#7a5222"), leather = new Color("#235058"), tunic = new Color("#e8782a"), wood = new Color("#5a4038"), mount = "drake", warMount = "drake", draught = "drake" },
        // the later races
        ["seaelves"] = new() { id = "seaelves", skin = Pal.Fair, hair = new Color("#cfe4ef"), tall = 1.12f, wide = 0.85f, ears = true, metal = new Color("#e6eef2"), metalD = new Color("#8fa9bd"), leather = new Color("#5a6a7a"), tunic = new Color("#2f6f9f"), wood = new Color("#d9c9a0"), mount = "horse", warMount = "horse", draught = "horse" },
        ["ashari"] = new() { id = "ashari", skin = new Color("#c48e66"), hair = new Color("#2a2028"), tall = 1.04f, wide = 0.94f, metal = new Color("#e6c38a"), metalD = new Color("#a6824e"), leather = new Color("#7a4a3a"), tunic = new Color("#b0447a"), wood = new Color("#c9a070"), cloth = new Color("#e6d2b0"), mount = "horse", warMount = "horse", draught = "ox" },
        ["rimeborn"] = new() { id = "rimeborn", skin = new Color("#c4d6e2"), hair = new Color("#f2f6f8"), tall = 1.26f, wide = 1.36f, legs = 1.05f, torso = 1.12f, head = 0.96f, beard = true, metal = new Color("#cdd6dc"), metalD = new Color("#7d8a94"), leather = new Color("#6a5a4a"), tunic = new Color("#4f7a96"), wood = new Color("#8a7a68"), mount = "ram", warMount = "ram", draught = "ram" },
        ["barrowed"] = new() { id = "barrowed", skin = new Color("#c9c4b0"), hair = new Color("#3a3a40"), tall = 1.0f, wide = 0.84f, eyes = true, hunch = true, metal = new Color("#8a8a7a"), metalD = new Color("#4a4a48"), leather = new Color("#3a342e"), tunic = new Color("#3d3d4a"), wood = new Color("#4a4238"), cloth = new Color("#2e2e36"), mount = "wolf", warMount = "wolf", draught = "ox" },
        ["raider"] = new() { id = "raider", skin = new Color("#c99a72"), hair = new Color("#2a2b33"), wide = 1.1f, cloth = new Color("#5a4a3a") },
        ["thrall"] = new() { id = "thrall", skin = new Color("#6a6078"), hair = new Color("#1c1826"), wide = 1.05f, eyes = true, cloth = new Color("#2a2433") },
    };
    static readonly Dictionary<string, UnitMesh> cache = new();
    /// The figure being built (its builders say how it shoots).
    static UnitMesh? cur;
    static void Shoots(Kit k, int how, string shot, Vector3 muzzle, bool sideways, Color? col = null, float aim = 0)
    {
        if (cur == null || k.S.R == null || k.S.R.locked != 0 || cur.shoots != 0) return;
        cur.shoots = how; cur.shot = shot; cur.muzzle = k.World(muzzle); cur.aim = sideways ? -Mathf.Pi / 2 : aim; cur.shotColor = col ?? Colors.White;
    }
    public static void Forget() => cache.Clear();
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);
    /// The size figurines are built at (a tile is 2 across; a base is a little over 1).
    public const float U = 1.22f;

    /// The colour and people of a unit's side.
    public static (string colour, string look) Side(State s, Unit u)
    {
        if (u.owner != NEUTRAL) { string race = s.players[u.owner].race; return (Palette.Player(race), race); }
        return u.roams == "thrall" ? (MapRender.DARK_COLOR, "thrall") : !string.IsNullOrEmpty(u.roams) ? (MapRender.RAIDER_COLOR, "raider") : (MapRender.NEUTRAL_COLOR, "raider");
    }
    public static string Key(State s, Unit u) { var (col, look) = Side(s, u); return $"{u.type}|{col}|{look}|{(u.embarked ? 1 : 0)}"; }
    public static int CacheCount => cache.Count;

    public static UnitMesh Get(State s, Unit u)
    {
        string key = Key(s, u);
        if (cache.TryGetValue(key, out var have)) return have;
        var (col, lookName) = Side(s, u);
        var look = Looks.TryGetValue(lookName, out var l) ? l : Looks["humans"];
        var team = lookName == "thrall" ? Hex("#4a2a66") : lookName == "raider" ? Hex("#8a4a2a") : Pal.Team(col);
        var def = UNITS[u.type];
        var um = new UnitMesh();
        var k = new Kit(); k.S.Jit = 0.03f; k.Rigged();
        MB.MatMap = GrimTex.Wears(lookName) && Mood.Cur.Textured ? GrimTex.Figures(look, team) : null;
        GrimFig = Mood.Cur.Models;
        Kit? fl = null;
        cur = um;
        using (k.At(V(0, 0, 0), 0, U))
        {
            if (u.embarked)
            {
                um.ship = true; um.height = 1.0f; um.kind = 2; um.stride = 1.6f;
                using (k.Group(Rg.Ship, V(0, 0, 0), 1)) { Rowboat(k, team); using (k.Locked(Rg.Ship, V(0, 0, 0), 1)) using (k.At(V(0, 0.02f, -0.02f), 0, 0.7f)) Figure(k, u.type, team, look, lookName, false); }
            }
            else if (def.cls == "naval") { using (k.Group(Rg.Ship, V(0, 0, 0), 1)) Ship(k, u.type, team); um.ship = true; um.height = u.type is "galley" or "trireme" or "longship" or "tideserpent" ? 1.3f : 1.7f; um.kind = 2; um.stride = 1.6f; }
            else if (def.flying)
            {
                Base(k, team, 0.5f, def.tier, false);
                k.S.Blob(V(0, 0.1f, 0), V(0.24f, 0.08f, 0.22f), Hex("#8a8d93"), 6, 3, 0.2f, 9, null, true);
                fl = new Kit(); fl.Rigged();
                using (fl.At(V(0, 0, 0), 0, U)) { if (u.type == "djinn") Djinn(fl, team, look); else if (u.type == "skyrider") Skyrider(fl, team, look); else Dragon(fl, team, look); }
                um.height = 1.75f; um.kind = 3;
            }
            else
            {
                bool civ = def.cls == "civilian";
                um.kind = def.cls == "cavalry" ? 1 : def.cls == "siege" || u.type == "settler" ? 4 : 0;
                um.stride = um.kind == 1 ? 2.0f : um.kind == 4 ? 1.5f : 1.1f + 0.35f * look.tall * look.legs;
                Base(k, team, u.type == "settler" || def.cls == "cavalry" || def.cls == "siege" ? 0.52f : 0.46f, def.tier, civ, def.hero);
                if (!(Kits.TryGetValue(lookName, out var kit) && kit.Build(k, u.type, team, look))) Figure(k, u.type, team, look, lookName, true);
                um.height = def.hero ? 1.75f : def.cls == "cavalry" || def.cls == "siege" ? 1.6f : 1.15f + 0.35f * look.tall;
                if (def.hero) { using (k.At(V(0, um.height / U + 0.08f, 0))) Star(k.G, 0.1f); um.height += 0.3f; }
            }
        }
        cur = null; MB.MatMap = null; GrimFig = false;
        um.body = k.S.Build();
        if (fl != null) um.floaty = fl.S.Build();
        cache[key] = um;
        return um;
    }

    // ---------- shared parts ----------
    static void Base(Kit k, Color team, float r, int tier, bool civilian, bool hero = false)
    {
        if (GrimFig) { GBase(k, team, r, tier, civilian, hero); return; }
        int n = civilian ? 6 : 18; float rot = civilian ? Mathf.Pi / 6 : 0;
        k.S.Frustum(V(0, 0, 0), r, r * 0.95f, 0.05f, n, Pal.Dark, rot);
        k.S.Frustum(V(0, 0.05f, 0), r * 0.9f, r * 0.86f, 0.03f, n, team, rot);
        if (hero) k.S.Frustum(V(0, 0, 0), r * 1.12f, r * 1.08f, 0.035f, 18, Pal.Gold);
        // rank: studs on the front of the base
        if (!civilian && tier > 1) for (int q = 0; q < tier; q++) k.S.Blob(V((q - (tier - 1) / 2f) * 0.09f, 0.06f, r * 0.92f), V(0.03f, 0.03f, 0.03f), Pal.Gold, 4, 3, 0, 1);
    }
    static void Star(MB m, float r)
    {
        var gold = Hex("#ffd45a");
        for (int q = 0; q < 5; q++)
        {
            float a0 = -Mathf.Pi / 2 + q * Mathf.Tau / 5, a1 = a0 + Mathf.Tau / 10, a2 = a0 - Mathf.Tau / 10;
            var tip = V(Mathf.Cos(a0) * r, -Mathf.Sin(a0) * r, 0); var l = V(Mathf.Cos(a1) * r * 0.45f, -Mathf.Sin(a1) * r * 0.45f, 0); var rr = V(Mathf.Cos(a2) * r * 0.45f, -Mathf.Sin(a2) * r * 0.45f, 0);
            m.Tri2(tip, l, V(0, 0, 0.03f), gold); m.Tri2(tip, rr, V(0, 0, 0.03f), gold); m.Tri2(tip, l, V(0, 0, -0.03f), gold); m.Tri2(tip, rr, V(0, 0, -0.03f), gold);
        }
    }
    static void Pennant(Kit k, Vector3 top, Color team, float len = 0.22f, float h = 0.12f, float dx = 1) => k.S.Pennant(top, top + V(0, -h, 0), top + V(dx * len, -h / 2, 0.02f), team);

    // (people, mounts and the dispatch by unit type are in RaceKits.cs)
    static void Wheel(Kit k, Vector3 p, float r)
    {
        using var wh = k.Part(Rg.Wheel, p);
        using var _ = k.Rot(p, 0, 0, 90);
        k.S.Frustum(V(0, -0.02f, 0), r, r, 0.04f, 10, Pal.DWood, 0, null, 1, 2); k.S.Frustum(V(0, -0.03f, 0), r * 0.3f, r * 0.3f, 0.06f, 6, Pal.Gold, 0, null, 1, 2);
    }
    static void Catapult(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GCatapult(k, team, L); return; }
        var s = k.S; Crew(k, team, L, V(-0.36f, 0, 0.3f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in new[] { -1f, 1f }) { s.Box(V(sx * 0.17f, 0.17f, 0), V(0.05f, 0.06f, 0.72f), Pal.Wood); Wheel(k, V(sx * 0.215f, 0.12f, -0.24f), 0.12f); Wheel(k, V(sx * 0.215f, 0.12f, 0.24f), 0.12f); s.Rod(V(sx * 0.17f, 0.2f, 0.1f), V(sx * 0.17f, 0.56f, -0.02f), 0.028f, Pal.DWood); s.Rod(V(sx * 0.17f, 0.2f, -0.26f), V(sx * 0.17f, 0.56f, -0.02f), 0.022f, Pal.DWood); }
        s.Box(V(0, 0.17f, 0.3f), V(0.36f, 0.05f, 0.05f), Pal.DWood); s.Box(V(0, 0.17f, -0.3f), V(0.36f, 0.05f, 0.05f), Pal.DWood);
        s.Rod(V(-0.2f, 0.56f, -0.02f), V(0.2f, 0.56f, -0.02f), 0.03f, Pal.DSteel, 5);
        // the throwing arm, drawn back, with a stone in its cup
        var a = V(0, 0.26f, 0.16f); var b = V(0, 0.84f, -0.42f);
        // (the arm turns where it is footed; the stone leaves it at the top of its swing)
        using (k.Part(Rg.Sling, a)) { s.Rod(a, b, 0.028f, 0.022f, Pal.LWood, 5); s.Frustum(b + V(0, -0.02f, -0.03f), 0.05f, 0.085f, 0.05f, 7, Pal.DWood); }
        using (k.Part(Rg.SlingAmmo, a)) s.Blob(b + V(0, 0.05f, -0.03f), V(0.06f, 0.055f, 0.06f), Pal.Rock, 5, 3, 0.2f, 4);
        Shoots(k, 7, "rock", a + V(0, 0.82f, 0.12f), false);
        s.Box(V(0, 0.3f, 0.34f), V(0.26f, 0.22f, 0.02f), team, 0.8f, 1); s.Box(V(0, 0.31f, 0.352f), V(0.08f, 0.08f, 0.01f), Pal.Gold);
        s.Blob(V(0.3f, 0.06f, 0.3f), V(0.055f, 0.05f, 0.055f), Pal.Rock, 5, 3, 0.2f, 5); s.Blob(V(0.36f, 0.05f, 0.2f), V(0.05f, 0.045f, 0.05f), Pal.RockD, 5, 3, 0.2f, 6);
    }
    /// A battering ram: an iron-headed log slung under a roofed frame on four wheels.
    static void Ram(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GRam(k, team, L); return; }
        var s = k.S; Crew(k, team, L, V(-0.36f, 0, -0.3f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides) { Wheel(k, V(sx * 0.24f, 0.12f, -0.26f), 0.12f); Wheel(k, V(sx * 0.24f, 0.12f, 0.24f), 0.12f); s.Box(V(sx * 0.19f, 0.36f, 0), V(0.04f, 0.42f, 0.04f), Pal.DWood); s.Box(V(sx * 0.19f, 0.36f, -0.3f), V(0.04f, 0.42f, 0.04f), Pal.DWood); s.Box(V(sx * 0.19f, 0.36f, 0.3f), V(0.04f, 0.42f, 0.04f), Pal.DWood); }
        s.Box(V(0, 0.16f, 0), V(0.42f, 0.05f, 0.7f), Pal.Wood);
        // the roof of hides, in the owner's colour along its ridge
        foreach (float sx in Sides) s.Quad2(V(sx * 0.26f, 0.56f, -0.38f), V(sx * 0.26f, 0.56f, 0.38f), V(0, 0.74f, 0.38f), V(0, 0.74f, -0.38f), sx < 0 ? Pal.Leather : Pal.Dk(Pal.Leather, 0.85f));
        s.Box(V(0, 0.745f, 0), V(0.05f, 0.03f, 0.78f), team);
        // the log and its iron head, hung on two chains
        s.Rod(V(0, 0.34f, -0.42f), V(0, 0.34f, 0.5f), 0.07f, 0.06f, Pal.LWood, 6);
        s.Frustum(V(0, 0.34f, 0.5f), 0.08f, 0.04f, 0.12f, 6, Pal.DSteel, 0, null, 1, 2);
        foreach (float z in new[] { -0.2f, 0.2f }) s.Rod(V(0, 0.56f, z), V(0, 0.38f, z), 0.008f, Pal.DSteel, 3);
    }
    /// A siege tower: a tall timber tower on wheels, hides on its face, a drawbridge at the top and the owner's banner.
    static void Tower(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GTower(k, team, L); return; }
        var s = k.S; Crew(k, team, L, V(-0.36f, 0, 0.3f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides) foreach (float z in new[] { -0.22f, 0.22f }) Wheel(k, V(sx * 0.25f, 0.1f, z), 0.1f);
        s.BoxB(V(0, 0.14f, 0), V(0.44f, 1.2f, 0.46f), Pal.Wood, 0.82f, 0.82f, Pal.LWood);
        for (int q = 1; q <= 3; q++) s.Box(V(0, 0.14f + q * 0.3f, 0.235f), V(0.46f, 0.03f, 0.02f), Pal.DWood);
        s.Box(V(0, 0.6f, 0.24f), V(0.3f, 0.5f, 0.012f), Pal.Leather);
        // the drawbridge, raised
        s.Box(V(0, 1.2f, 0.25f), V(0.3f, 0.26f, 0.025f), Pal.LWood);
        s.Rod(V(0.12f, 1.34f, 0), V(0.12f, 1.62f, 0), 0.01f, Pal.DWood, 3); s.Flag(V(0.12f, 1.62f, 0), V(0.22f, 0, 0.02f), 0.13f, team, false);
    }
    /// A ballista (or, heavier and iron-armed, the scorpion): a great crossbow on a tripod, loosing bolts.
    static void Ballista(Kit k, Color team, RaceLook L, bool heavy)
    {
        if (GrimFig) { GBallista(k, team, L, heavy); return; }
        var s = k.S; Crew(k, team, L, V(-0.34f, 0, -0.24f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        float sc = heavy ? 1.15f : 1f; Color arm = heavy ? Pal.DSteel : Pal.LWood;
        foreach (var (x, z) in new[] { (-0.2f, -0.2f), (0.2f, -0.2f), (0f, 0.22f) }) s.Rod(V(x, 0.02f, z), V(0, 0.42f, 0), 0.022f, Pal.DWood, 4);
        using (k.Rot(V(0, 0.46f, 0), -12, 0, 0))
        {
            s.Box(V(0, 0, -0.08f), V(0.07f, 0.06f, 0.7f * sc), Pal.Wood);
            foreach (float sx in Sides) s.Rod(V(0, 0.02f, 0.2f), V(sx * 0.34f * sc, 0.02f, 0.08f), 0.02f, 0.014f, arm, 4);
            foreach (float sx in Sides) s.Rod(V(sx * 0.34f * sc, 0.02f, 0.08f), V(0, 0.03f, -0.22f), 0.004f, Pal.Ivory, 3);
            s.Rod(V(0, 0.05f, -0.2f), V(0, 0.05f, 0.34f), 0.012f, Pal.DSteel, 4);
            s.Box(V(0, 0.02f, -0.34f), V(0.12f, 0.08f, 0.06f), team);
            Shoots(k, 7, "bolt", V(0, 0.06f, 0.4f), false);
        }
    }
    static void Trebuchet(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GTrebuchet(k, team, L); return; }
        var s = k.S; Crew(k, team, L, V(-0.4f, 0, 0.34f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in new[] { -1f, 1f })
        {
            s.Box(V(sx * 0.2f, 0.1f, 0), V(0.05f, 0.06f, 0.84f), Pal.Wood); Wheel(k, V(sx * 0.25f, 0.09f, -0.3f), 0.09f); Wheel(k, V(sx * 0.25f, 0.09f, 0.3f), 0.09f);
            s.Rod(V(sx * 0.2f, 0.12f, 0.28f), V(sx * 0.09f, 1.0f, 0), 0.028f, Pal.DWood); s.Rod(V(sx * 0.2f, 0.12f, -0.28f), V(sx * 0.09f, 1.0f, 0), 0.028f, Pal.DWood);
        }
        s.Box(V(0, 0.1f, 0.38f), V(0.42f, 0.05f, 0.05f), Pal.DWood); s.Box(V(0, 0.1f, -0.38f), V(0.42f, 0.05f, 0.05f), Pal.DWood);
        s.Rod(V(-0.13f, 1.0f, 0), V(0.13f, 1.0f, 0), 0.03f, Pal.DSteel, 5);
        var a = V(0, 0.72f, 0.3f); var b = V(0, 1.52f, -0.56f);
        // (the beam turns on its axle; the stone leaves the sling as the long end comes over)
        var axle = V(0, 1.0f, 0);
        using (k.Part(Rg.Sling, axle))
        {
            s.Rod(a, b, 0.03f, 0.018f, Pal.LWood, 5);
            s.Rod(a, a + V(0, -0.12f, 0), 0.012f, Pal.DSteel, 3); s.BoxB(a + V(0, -0.36f, 0), V(0.2f, 0.24f, 0.2f), Pal.DWood, 1, 1, Pal.Rock); s.Box(a + V(0, -0.24f, 0.102f), V(0.12f, 0.12f, 0.01f), team);
            s.Rod(b, b + V(0, -0.36f, -0.06f), 0.005f, Pal.Ivory, 3);
        }
        using (k.Part(Rg.SlingAmmo, axle)) s.Blob(b + V(0, -0.4f, -0.06f), V(0.055f, 0.05f, 0.055f), Pal.Rock, 5, 3, 0.2f, 4);
        Shoots(k, 7, "rock", V(0, 1.95f, 0.25f), false);
        Pennant(k, V(0.09f, 1.2f, 0), team, 0.24f, 0.13f, 1); s.Rod(V(0.09f, 1.0f, 0), V(0.09f, 1.2f, 0), 0.008f, Pal.DWood, 3);
    }
    static void Wagon(Kit k, Color team, RaceLook L)
    {
        using var _ = k.At(V(0, 0, -0.1f), 0, 1.02f);
        var s = k.S;
        using (k.At(V(0, 0, 0.42f), 0, 0.72f)) Beast(k, L.draught, team, false, L);
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        s.Box(V(0, 0.24f, -0.14f), V(0.36f, 0.06f, 0.6f), Pal.Wood);
        s.Box(V(-0.18f, 0.31f, -0.14f), V(0.03f, 0.12f, 0.6f), Pal.DWood); s.Box(V(0.18f, 0.31f, -0.14f), V(0.03f, 0.12f, 0.6f), Pal.DWood);
        s.Box(V(0, 0.31f, -0.43f), V(0.36f, 0.12f, 0.03f), Pal.DWood);
        foreach (float sx in new[] { -1f, 1f }) foreach (float z in new[] { -0.33f, 0.05f }) Wheel(k, V(sx * 0.215f, 0.14f, z), 0.14f);
        float z0 = -0.44f, z1 = 0.14f; int n = 6; var o = V(0, 0.3f, -0.15f);
        Vector3 Arc(int i, float z, float r) { float a = Mathf.Pi * i / n; return V(Mathf.Cos(a) * r, 0.36f + Mathf.Sin(a) * r * 1.15f, z); }
        for (int i = 0; i < n; i++)
        {
            s.Quad(Arc(i, z0, 0.2f), Arc(i + 1, z0, 0.2f), Arc(i + 1, z1, 0.2f), Arc(i, z1, 0.2f), Pal.Cream, o);
            s.Quad(Arc(i, -0.2f, 0.207f), Arc(i + 1, -0.2f, 0.207f), Arc(i + 1, -0.1f, 0.207f), Arc(i, -0.1f, 0.207f), team, o);
            s.Tri(V(0, 0.36f, z0), Arc(i, z0, 0.2f), Arc(i + 1, z0, 0.2f), Pal.Dk(Pal.Cream, 0.9f), o);
            s.Tri(V(0, 0.36f, z1 - 0.02f), Arc(i, z1 - 0.02f, 0.19f), Arc(i + 1, z1 - 0.02f, 0.19f), Pal.Dk(Pal.Wood, 0.6f), V(0, 0.36f, -1));
        }
        s.Rod(V(0, 0.22f, 0.16f), V(0, 0.3f, 0.5f), 0.015f, Pal.DWood);
        s.Rod(V(0.18f, 0.3f, -0.42f), V(0.18f, 0.95f, -0.42f), 0.012f, Pal.DWood); Pennant(k, V(0.18f, 0.95f, -0.42f), team, 0.25f, 0.13f, -1);
        s.Frustum(V(-0.26f, 0.08f, -0.5f), 0.06f, 0.06f, 0.13f, 7, Pal.Wood);
    }

    // ---------- ships (the waterline is at y = 0, the bow toward +Z) ----------
    static void Hull(Kit k, Color team, float len, float beam, float high, bool ports)
    {
        var s = k.S;
        float[] zs = { -0.72f, -0.56f, -0.38f, -0.18f, 0.02f, 0.22f, 0.42f, 0.6f, 0.76f };
        float[] w = { 0.02f, 0.12f, 0.18f, 0.21f, 0.22f, 0.21f, 0.17f, 0.1f, 0.02f };
        float[] gy = { 0.34f, 0.22f, 0.16f, 0.14f, 0.13f, 0.14f, 0.16f, 0.22f, 0.34f };
        float[] ky = { 0.14f, -0.02f, -0.06f, -0.08f, -0.08f, -0.08f, -0.06f, -0.02f, 0.16f };
        for (int i = 0; i < 8; i++)
        {
            var o = V(0, 0.08f, (zs[i] + zs[i + 1]) / 2 * len);
            foreach (float sx in new[] { -1f, 1f })
            {
                Vector3 G(int j) => V(sx * w[j] * beam, gy[j] * high, zs[j] * len); Vector3 S2(int j) => V(sx * w[j] * 0.97f * beam, gy[j] * high - 0.06f, zs[j] * len);
                Vector3 Ch(int j) => V(sx * w[j] * 0.7f * beam, ky[j] + 0.05f, zs[j] * len); Vector3 K(int j) => V(0, ky[j], zs[j] * len);
                s.Quad(G(i), G(i + 1), S2(i + 1), S2(i), team, o);
                s.Quad(S2(i), S2(i + 1), Ch(i + 1), Ch(i), Pal.Wood, o);
                s.Quad(Ch(i), Ch(i + 1), K(i + 1), K(i), Pal.DWood, o);
                s.Quad(V(sx * w[i] * 0.95f * beam, gy[i] * high - 0.045f, zs[i] * len), V(sx * w[i + 1] * 0.95f * beam, gy[i + 1] * high - 0.045f, zs[i + 1] * len), V(0, gy[i + 1] * high - 0.045f, zs[i + 1] * len), V(0, gy[i] * high - 0.045f, zs[i] * len), Pal.LWood, V(0, -1, 0));
                if (ports && i >= 2 && i <= 5) s.Box((S2(i) + S2(i + 1) + Ch(i) + Ch(i + 1)) / 4 + V(sx * 0.012f, 0.01f, 0), V(0.02f, 0.045f, 0.05f), Pal.Dark);
            }
        }
    }
    static void Mast(Kit k, Color team, float z, float h, float yard, int sails, bool stripes)
    {
        var s = k.S;
        s.Rod(V(0, 0.08f, z), V(0, h, z), 0.024f, 0.016f, Pal.Wood, 5);
        float y1 = h - 0.1f;
        for (int n = 0; n < sails; n++)
        {
            float sh = (h - 0.4f) / sails * 0.86f, yw = yard * (1 - 0.22f * n);
            s.Rod(V(-yw, y1, z + 0.01f), V(yw, y1, z + 0.01f), 0.014f, Pal.Wood);
            int cols = 4, rows = 2;
            Vector3 SP(int i, int j) { float u = i / (float)cols, v = j / (float)rows; return V(-yw * 0.95f + yw * 1.9f * u, y1 - sh * v, z + 0.02f + 0.11f * Mathf.Sin(Mathf.Pi * u) * Mathf.Sin(Mathf.Pi * (0.15f + 0.85f * v))); }
            for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++) s.Quad2(SP(i, j), SP(i + 1, j), SP(i + 1, j + 1), SP(i, j + 1), stripes && i % 2 == 1 ? team : Pal.Cream);
            y1 -= sh + 0.05f;
        }
        Pennant(k, V(0, h + 0.1f, z), team, 0.22f, 0.09f, -1); s.Rod(V(0, h - 0.02f, z), V(0, h + 0.1f, z), 0.008f, Pal.Wood, 3);
    }
    static void Ship(Kit k, string type, Color team)
    {
        var s = k.S;
        if (GrimFig) { GShip(k, type, team); return; }
        if (type == "tideserpent") { TideSerpent(k, team); return; }
        if (type is "galley" or "trireme" or "longship")
        {
            using var _ = k.At(V(0, 0, 0), 0, type == "longship" ? 1.06f : 0.98f);
            Hull(k, team, 1, 1, 1, false);
            if (type == "longship")
            {
                // a dragon at the prow, and shields along the rail
                s.Rod(V(0, 0.3f, 0.74f), V(0, 0.7f, 0.9f), 0.03f, 0.02f, Pal.DWood); s.Blob(V(0, 0.72f, 0.94f), V(0.05f, 0.05f, 0.09f), Pal.Gold, 5, 3, 0, 2);
                for (int i = 0; i < 4; i++) foreach (float sx in Sides) using (k.Rot(V(sx * 0.23f, 0.17f, -0.3f + i * 0.2f), 0, 0, -sx * 90)) s.Frustum(V(0, 0, 0), 0.07f, 0.065f, 0.02f, 8, i % 2 == 0 ? team : Pal.Cream);
                Mast(k, team, 0.05f, 1.1f, 0.44f, 1, true);
                return;
            }
            if (type == "trireme") { s.Box(V(0, 0.2f, 0.3f), V(0.26f, 0.08f, 0.26f), Pal.Wood); Shoots(k, 2, "arrow", V(0, 0.4f, 0.4f), false); }
            s.Rod(V(0, 0.3f, 0.74f), V(0, 0.52f, 0.86f), 0.03f, 0.025f, Pal.DWood); s.Rod(V(0, 0.52f, 0.86f), V(0, 0.64f, 0.8f), 0.025f, 0.02f, Pal.DWood); s.Blob(V(0, 0.66f, 0.82f), V(0.035f, 0.04f, 0.06f), Pal.Gold, 5, 3, 0, 1);
            s.Rod(V(0, 0.3f, -0.7f), V(0, 0.5f, -0.82f), 0.03f, 0.025f, Pal.DWood);
            s.Rod(V(0, 0.05f, 0.72f), V(0, 0.02f, 0.9f), 0.03f, 0, Pal.DSteel, 4);
            Mast(k, team, 0.05f, 1.02f, 0.4f, 1, true);
            for (int i = 0; i < 5; i++)
            {
                float z = -0.36f + i * 0.18f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    using (k.Part(sx < 0 ? Rg.OarL : Rg.OarR, V(sx * 0.2f, 0.12f, z))) s.Rod(V(sx * 0.2f, 0.12f, z), V(sx * 0.5f, -0.02f, z - 0.1f), 0.012f, Pal.LWood, 3);
                    using (k.Rot(V(sx * 0.225f, 0.14f, z + 0.09f), 0, 0, -sx * 90)) s.Frustum(V(0, 0, 0), 0.055f, 0.05f, 0.02f, 7, i % 2 == 0 ? team : Pal.Cream);
                }
            }
            s.BoxB(V(0, 0.12f, -0.5f), V(0.2f, 0.13f, 0.2f), team, 0.7f, 0.8f, Pal.Dk(team));
            return;
        }
        bool big = type == "manofwar";
        if (type == "ironprow")
        {
            // a heavy oared warship plated in iron, with a long iron ram
            Hull(k, team, 1.15f, 1.25f, 1.25f, false);
            foreach (float sx in Sides) for (int i = 0; i < 5; i++) s.Box(V(sx * 0.25f, 0.12f, -0.4f + i * 0.2f), V(0.02f, 0.08f, 0.17f), Pal.DSteel);
            s.Rod(V(0, 0.04f, 0.8f), V(0, 0.0f, 1.12f), 0.06f, 0, Pal.DSteel, 5);
            s.BoxB(V(0, 0.16f, -0.5f), V(0.26f, 0.2f, 0.26f), Pal.DSteel, 0.9f, 0.9f, team);
            Mast(k, team, 0.1f, 1.2f, 0.42f, 1, true);
            return;
        }
        float len = big ? 1.22f : 1.08f, beam = big ? 1.4f : 1.2f, high = big ? 1.75f : 1.35f;
        Hull(k, team, len, beam, high, true);
        float deck = 0.14f * high;
        // castles fore and aft
        s.BoxB(V(0, deck - 0.02f, -0.52f * len), V(0.3f * beam, big ? 0.26f : 0.18f, 0.3f), Pal.Wood, 1.08f, 1.05f, Pal.LWood); s.Box(V(0, deck + (big ? 0.2f : 0.12f), -0.52f * len - 0.152f), V(0.22f * beam, 0.08f, 0.01f), team);
        for (int q = 0; q < 3; q++) s.Box(V((q - 1) * 0.07f * beam, deck + (big ? 0.12f : 0.07f), -0.52f * len - 0.156f), V(0.035f, 0.045f, 0.01f), Hex("#ffe08a"));
        if (big) s.BoxB(V(0, deck - 0.02f, 0.5f * len), V(0.24f * beam, 0.12f, 0.22f), Pal.Wood, 1.05f, 1.05f, Pal.LWood);
        s.Rod(V(0, deck + 0.1f, 0.7f * len), V(0, deck + 0.3f, 1.02f * len), 0.02f, 0.012f, Pal.Wood, 4);
        s.Tri2(V(0, deck + 0.28f, 0.98f * len), V(0, deck + (big ? 1.1f : 0.9f), 0.36f * len), V(0, deck + 0.2f, 0.42f * len), Pal.Cream);
        if (big) { Mast(k, team, 0.34f * len, 1.5f, 0.36f, 2, false); Mast(k, team, -0.04f * len, 1.78f, 0.44f, 3, true); Mast(k, team, -0.42f * len, 1.36f, 0.3f, 2, false); }
        else { Mast(k, team, 0.3f * len, 1.28f, 0.36f, 2, true); Mast(k, team, -0.2f * len, 1.42f, 0.4f, 2, false); }
        s.Rod(V(0, 0.04f, 0.72f * len), V(0, 0.0f, 0.92f * len), 0.03f, 0, Pal.Gold, 4);
        Shoots(k, 7, "ball", V(0, deck + 0.02f, 0.1f * len), false);
    }
    /// The boat a land unit crosses water in.
    static void Rowboat(Kit k, Color team)
    {
        var s = k.S;
        float[] zs = { -0.52f, -0.34f, -0.1f, 0.16f, 0.4f, 0.58f }; float[] w = { 0.05f, 0.22f, 0.27f, 0.25f, 0.15f, 0.02f }; float[] gy = { 0.2f, 0.14f, 0.12f, 0.12f, 0.15f, 0.24f };
        for (int q = 0; q < 5; q++)
        {
            var o = V(0, 0.05f, (zs[q] + zs[q + 1]) / 2);
            foreach (float sx in new[] { -1f, 1f })
            {
                s.Quad(V(sx * w[q], gy[q], zs[q]), V(sx * w[q + 1], gy[q + 1], zs[q + 1]), V(sx * w[q + 1] * 0.94f, gy[q + 1] - 0.05f, zs[q + 1]), V(sx * w[q] * 0.94f, gy[q] - 0.05f, zs[q]), team, o);
                s.Quad(V(sx * w[q] * 0.94f, gy[q] - 0.05f, zs[q]), V(sx * w[q + 1] * 0.94f, gy[q + 1] - 0.05f, zs[q + 1]), V(sx * w[q + 1] * 0.5f, -0.06f, zs[q + 1]), V(sx * w[q] * 0.5f, -0.06f, zs[q]), Pal.Wood, o);
                s.Quad(V(sx * w[q] * 0.9f, 0.03f, zs[q]), V(sx * w[q + 1] * 0.9f, 0.03f, zs[q + 1]), V(0, 0.03f, zs[q + 1]), V(0, 0.03f, zs[q]), Pal.LWood, V(0, -1, 0));
            }
        }
        foreach (float sx in new[] { -1f, 1f }) using (k.Part(sx < 0 ? Rg.OarL : Rg.OarR, V(sx * 0.24f, 0.13f, 0.1f))) { s.Rod(V(sx * 0.24f, 0.13f, 0.1f), V(sx * 0.56f, -0.02f, -0.06f), 0.012f, Pal.LWood, 3); s.Box(V(sx * 0.58f, -0.02f, -0.07f), V(0.08f, 0.012f, 0.045f), Pal.LWood); }
        s.Rod(V(0, 0.1f, -0.46f), V(0, 0.62f, -0.46f), 0.012f, Pal.DWood, 4); Pennant(k, V(0, 0.62f, -0.46f), team, 0.22f, 0.12f, 1);
    }

    // ---------- the drake rider (what hovers; its base is built by Get) ----------
    static void Dragon(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GDragon(k, team, L); return; }
        var s = k.S; var body = Hex("#5b5478"); var belly = Hex("#ead9a0"); var bodyL = Hex("#7d75a0");
        using var _ = k.At(V(0, 0.08f, 0), 0, 1.0f);
        // (for the shader: the whole of it hovers and banks about its middle; wings beat at the shoulder, neck and tail turn at their roots)
        using var flyer = k.Group(Rg.Flyer, V(0, 0.8f, 0), 0.8f);
        var neckAt = V(0, 0.84f, 0.2f);
        s.Blob(V(0, 0.8f, 0), V(0.16f, 0.15f, 0.28f), body, 8, 5, 0.04f, 1, bodyL);
        s.Blob(V(0, 0.73f, 0.03f), V(0.12f, 0.1f, 0.23f), belly, 7, 4, 0, 2);
        using (k.Part(Rg.Neck, neckAt))
        {
            s.Rod(V(0, 0.84f, 0.2f), V(0, 1.0f, 0.36f), 0.105f, 0.08f, body, 6); s.Rod(V(0, 0.98f, 0.34f), V(0, 1.12f, 0.44f), 0.08f, 0.068f, body, 6);
            s.Rod(V(0, 1.12f, 0.4f), V(0, 1.05f, 0.7f), 0.085f, 0.04f, bodyL, 5);
            s.Rod(V(0, 1.05f, 0.45f), V(0, 0.98f, 0.66f), 0.055f, 0.028f, belly, 4);
            foreach (float sx in new[] { -1f, 1f })
            {
                s.Rod(V(sx * 0.05f, 1.17f, 0.44f), V(sx * 0.1f, 1.3f, 0.28f), 0.03f, 0, Pal.Ivory, 4);
                k.G.Blob(V(sx * 0.062f, 1.125f, 0.54f), V(0.02f, 0.02f, 0.025f), Hex("#ffe23a"), 4, 3, 0, 3);
            }
            k.G.Blob(V(0, 0.99f, 0.76f), V(0.035f, 0.035f, 0.07f), Hex("#ff9a2e"), 5, 3, 0.2f, 4);
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            s.Rod(V(sx * 0.13f, 0.76f, -0.12f), V(sx * 0.21f, 0.6f, -0.04f), 0.065f, 0.04f, body, 5); s.Rod(V(sx * 0.21f, 0.6f, -0.04f), V(sx * 0.21f, 0.53f, 0.08f), 0.04f, 0.02f, body, 4);
            s.Rod(V(sx * 0.12f, 0.76f, 0.17f), V(sx * 0.18f, 0.62f, 0.24f), 0.05f, 0.03f, body, 5); s.Rod(V(sx * 0.18f, 0.62f, 0.24f), V(sx * 0.18f, 0.57f, 0.32f), 0.03f, 0.015f, body, 4);
            Vector3 P0 = V(sx * 0.1f, 0.9f, 0.08f), P1 = V(sx * 0.45f, 1.28f, 0.0f), P2 = V(sx * 0.78f, 1.16f, -0.04f);
            Vector3 F1 = V(sx * 1.08f, 0.95f, -0.1f), F2 = V(sx * 0.88f, 0.8f, -0.42f), F3 = V(sx * 0.52f, 0.76f, -0.55f), P4 = V(sx * 0.12f, 0.84f, -0.22f);
            using var wing = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, V(sx * 0.1f, 0.88f, 0));
            s.Rod(P0, P1, 0.04f, 0.03f, body, 5); s.Rod(P1, P2, 0.03f, 0.022f, body, 5); s.Rod(P1, P1 + V(0, 0.09f, 0.03f), 0.02f, 0, Pal.Ivory, 4);
            s.Rod(P2, F1, 0.02f, 0.008f, body); s.Rod(P2, F2, 0.02f, 0.008f, body); s.Rod(P2, F3, 0.02f, 0.008f, body);
            var m1 = team; var m2 = Pal.Dk(team, 0.82f);
            s.Tri2(P2, F1, F2, m1); s.Tri2(P2, F2, F3, m2); s.Tri2(P1, P2, F3, m1); s.Tri2(P0, P1, F3, m2); s.Tri2(P0, F3, P4, m1);
        }
        using (k.Part(Rg.Tail, V(0, 0.8f, -0.22f))) {
        s.Rod(V(0, 0.8f, -0.22f), V(0, 0.74f, -0.48f), 0.1f, 0.065f, body, 6); s.Rod(V(0, 0.74f, -0.48f), V(0.07f, 0.64f, -0.68f), 0.065f, 0.04f, body, 5); s.Rod(V(0.07f, 0.64f, -0.68f), V(0.2f, 0.6f, -0.82f), 0.04f, 0.012f, body, 5);
        s.Tri2(V(0.2f, 0.6f, -0.82f), V(0.3f, 0.68f, -0.9f), V(0.3f, 0.54f, -0.92f), team); }
        for (int i = 0; i < 4; i++) { float z = -0.42f + i * 0.09f; s.Frustum(V(0, 0.93f - Mathf.Abs(z) * 0.25f, z), 0.025f, 0, 0.07f, 4, Pal.Ivory); }
        s.Box(V(0, 0.95f, 0.02f), V(0.24f, 0.04f, 0.2f), team);
        using (k.At(V(0, 0.95f, 0.02f), 0, 0.62f))
        {
            s.BoxB(V(0, 0.02f, 0), V(0.2f, 0.26f, 0.14f), Pal.Steel, 1.15f, 1);
            s.Blob(V(0, 0.37f, 0), V(0.085f, 0.09f, 0.085f), Pal.Steel, 6, 4, 0, 5); s.Rod(V(0, 0.44f, 0), V(0, 0.58f, -0.08f), 0.03f, 0.0f, team, 4);
            s.Box(V(0, 0.14f, -0.09f), V(0.22f, 0.3f, 0.02f), team, 0.8f, 1);
            foreach (float sx in new[] { -1f, 1f }) s.Rod(V(sx * 0.1f, 0.05f, 0), V(sx * 0.2f, -0.15f, 0.08f), 0.05f, 0.04f, Pal.DSteel);
            var a = V(0.18f, 0.05f, -0.1f); var b = V(0.24f, 1.0f, 0.1f);
            s.Rod(a, b, 0.016f, Pal.LWood); s.Tri2(b, a.Lerp(b, 0.8f), a.Lerp(b, 0.9f) + V(0, 0, -0.32f), team);
            s.Rod(V(0.12f, 0.24f, 0), V(0.2f, 0.2f, -0.04f), 0.04f, Pal.Steel);
        }
    }
}
