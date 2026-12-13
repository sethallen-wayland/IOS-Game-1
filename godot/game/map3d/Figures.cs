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
public sealed class UnitMesh { public ArrayMesh body = null!; public ArrayMesh? floaty; public float height = 1.3f; public bool ship; }

/// How a race's people are built, for the shared kit.
public sealed class RaceLook
{
    public Color skin = Pal.Skin, hair = new Color("#5a3a22");
    public float tall = 1, wide = 1;
    public bool beard, ears, tusks, snout, horns, eyes, barefoot;
    public Color? cloth;
}
/// A race's own set of figurines (phase 2): return false to leave a type to the shared kit.
public interface IFigureKit { bool Build(Kit k, string type, Color team, RaceLook look); }

public static class Figures
{
    public static readonly Dictionary<string, IFigureKit> Kits = new();
    public static readonly Dictionary<string, RaceLook> Looks = new()
    {
        ["humans"] = new(),
        ["elves"] = new() { skin = Pal.Fair, hair = new Color("#f2dc8a"), tall = 1.1f, wide = 0.86f, ears = true },
        ["dwarves"] = new() { hair = new Color("#d8642a"), tall = 0.74f, wide = 1.28f, beard = true },
        ["orcs"] = new() { skin = new Color("#7fa05a"), hair = new Color("#2a2b33"), tall = 1.0f, wide = 1.24f, tusks = true },
        ["darkelves"] = new() { skin = new Color("#b9a8cc"), hair = new Color("#f1eef6"), tall = 1.08f, wide = 0.88f, ears = true },
        ["lizardfolk"] = new() { skin = new Color("#4fae9a"), hair = new Color("#e8a020"), tall = 1.0f, wide = 1.05f, snout = true },
        ["halflings"] = new() { hair = new Color("#8a5a34"), tall = 0.68f, wide = 0.96f, barefoot = true },
        ["drakkull"] = new() { skin = new Color("#d8d2c4"), hair = new Color("#8c1c1c"), tall = 1.06f, wide = 1.06f, horns = true },
        ["raider"] = new() { skin = new Color("#c99a72"), hair = new Color("#2a2b33"), wide = 1.1f, cloth = new Color("#5a4a3a") },
        ["thrall"] = new() { skin = new Color("#6a6078"), hair = new Color("#1c1826"), wide = 1.05f, eyes = true, cloth = new Color("#2a2433") },
    };
    static readonly Dictionary<string, UnitMesh> cache = new();
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);
    /// The size figurines are built at (a tile is 2 across; a base is a little over 1).
    public const float U = 1.22f;

    /// The colour and people of a unit's side.
    public static (string colour, string look) Side(State s, Unit u)
    {
        if (u.owner != NEUTRAL) { string race = s.players[u.owner].race; return (RACES[race].color, race); }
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
        var k = new Kit(); k.S.Jit = 0.03f;
        Kit? fl = null;
        using (k.At(V(0, 0, 0), 0, U))
        {
            if (u.embarked) { Rowboat(k, team); using (k.At(V(0, 0.02f, -0.02f), 0, 0.7f)) Figure(k, u.type, team, look, lookName, false); um.ship = true; um.height = 1.0f; }
            else if (def.cls == "naval") { Ship(k, u.type, team); um.ship = true; um.height = u.type == "galley" ? 1.3f : 1.7f; }
            else if (def.flying)
            {
                Base(k, team, 0.5f, def.tier, false);
                k.S.Blob(V(0, 0.1f, 0), V(0.24f, 0.08f, 0.22f), Hex("#8a8d93"), 6, 3, 0.2f, 9, null, true);
                fl = new Kit();
                using (fl.At(V(0, 0, 0), 0, U)) Dragon(fl, team, look);
                um.height = 1.75f;
            }
            else
            {
                bool civ = def.cls == "civilian";
                Base(k, team, u.type == "settler" || def.cls == "cavalry" || def.cls == "siege" ? 0.52f : 0.46f, def.tier, civ, def.hero);
                if (!(Kits.TryGetValue(lookName, out var kit) && kit.Build(k, u.type, team, look))) Figure(k, u.type, team, look, lookName, true);
                um.height = def.hero ? 1.75f : def.cls == "cavalry" || def.cls == "siege" ? 1.6f : 1.15f + 0.35f * look.tall;
                if (def.hero) { using (k.At(V(0, um.height / U + 0.08f, 0))) Star(k.G, 0.1f); um.height += 0.3f; }
            }
        }
        um.body = k.S.Build();
        if (fl != null) um.floaty = fl.S.Build();
        cache[key] = um;
        return um;
    }

    // ---------- shared parts ----------
    static void Base(Kit k, Color team, float r, int tier, bool civilian, bool hero = false)
    {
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
    static void Pennant(Kit k, Vector3 top, Color team, float len = 0.22f, float h = 0.12f, float dx = 1) => k.S.Tri2(top, top + V(0, -h, 0), top + V(dx * len, -h / 2, 0.02f), team);

    sealed class Opt
    {
        public Color armour = Pal.DSteel, legs = Pal.DWood;
        public string helm = "none", weapon = "none", shield = "none";
        public bool cape, tabard = true, pauldrons, quiver, pack, apron;
        public float bulk = 1, size = 1;
    }

    /// Dispatches a unit type to its figure.
    static void Figure(Kit k, string type, Color team, RaceLook L, string lookName, bool withProps)
    {
        bool wild = lookName == "raider" || lookName == "thrall";
        Color cloth = L.cloth ?? Hex("#7a6a52");
        using var _ = k.At(V(0, 0.08f, 0));
        switch (type)
        {
            case "warrior": Humanoid(k, team, L, new Opt { armour = wild ? cloth : Pal.Leather, helm = wild ? "none" : "cap", weapon = "axe", shield = "round", tabard = !wild }); break;
            case "swordsman": Humanoid(k, team, L, new Opt { armour = Pal.DSteel, helm = "helm", weapon = "sword", shield = "kite", pauldrons = true }); break;
            case "champion": Humanoid(k, team, L, new Opt { armour = Pal.Steel, helm = "plume", weapon = "great", cape = true, pauldrons = true, bulk = 1.12f, size = 1.1f }); break;
            case "spearman": Humanoid(k, team, L, new Opt { armour = Pal.Leather, helm = "cap", weapon = "spear", shield = "round" }); break;
            case "pikeman": Humanoid(k, team, L, new Opt { armour = Pal.DSteel, helm = "kettle", weapon = "pike", pauldrons = true }); break;
            case "archer": Humanoid(k, team, L, new Opt { armour = Hex("#4f8f4a"), helm = "none", weapon = "bow", quiver = true, legs = Hex("#5b4a3a"), bulk = 0.9f }); break;
            case "crossbowman": Humanoid(k, team, L, new Opt { armour = Pal.DSteel, helm = "kettle", weapon = "xbow", shield = "pavise", quiver = true }); break;
            case "scout": Humanoid(k, team, L, new Opt { armour = Hex("#7a6a52"), helm = "hood", weapon = "staff", cape = true, pack = true, tabard = false, bulk = 0.9f }); break;
            case "ranger": Humanoid(k, team, L, new Opt { armour = Hex("#3f6a3f"), helm = "hood", weapon = "bow", cape = true, quiver = true, tabard = false, legs = Hex("#4a3a2a") }); break;
            case "builder": Builder(k, team, L); break;
            case "warlord": Humanoid(k, team, L, new Opt { armour = Pal.Steel, helm = "crown", weapon = "banner", shield = "kite", cape = true, pauldrons = true, bulk = 1.15f, size = 1.22f }); break;
            case "pathfinder": Humanoid(k, team, L, new Opt { armour = Hex("#3f6a3f"), helm = "hat", weapon = "bow", cape = true, quiver = true, pack = true, size = 1.18f, legs = Hex("#4a3a2a") }); break;
            case "mage": Robed(k, team, L, Hex("#5a3f94"), 1f, 1); break;
            case "archmage": Robed(k, team, L, Hex("#f1e7cd"), 1.12f, 2); break;
            case "sage": Robed(k, team, L, Hex("#2f5d8a"), 1.2f, 3); break;
            case "horseman": Rider(k, team, L, false); break;
            case "knight": Rider(k, team, L, true); break;
            case "catapult": Catapult(k, team); break;
            case "trebuchet": Trebuchet(k, team); break;
            case "settler": Wagon(k, team); break;
            default: Humanoid(k, team, L, new Opt { weapon = "sword" }); break;
        }
    }

    // ---------- people ----------
    static void Head(Kit k, RaceLook L, Vector3 c, float r, string helm, Color team)
    {
        var s = k.S;
        s.Blob(c, V(r, r * 1.08f, r), L.skin, 7, 4, 0, 3);
        if (L.snout) { s.Rod(c + V(0, -0.01f, r * 0.5f), c + V(0, -0.03f, r * 1.9f), r * 0.6f, r * 0.4f, L.skin, 5); s.Rod(c + V(0, r * 0.9f, -r * 0.2f), c + V(0, r * 1.5f, -r * 1.1f), r * 0.3f, 0, L.hair, 3); }
        else s.Blob(c + V(0, -0.01f, r * 0.95f), V(r * 0.3f, r * 0.26f, r * 0.3f), Pal.Dk(L.skin, 0.9f), 5, 3, 0, 4);
        if (L.eyes) foreach (float sx in new[] { -1f, 1f }) k.G.Blob(c + V(sx * r * 0.42f, r * 0.2f, r * 0.82f), V(r * 0.2f, r * 0.16f, r * 0.16f), Hex("#c45aff"), 4, 2, 0, 5);
        if (L.beard) { s.Blob(c + V(0, -r * 1.0f, r * 0.75f), V(r * 1.15f, r * 1.3f, r * 0.7f), L.hair, 7, 4, 0.08f, 5); s.Frustum(c + V(0, -r * 2.9f, r * 0.95f), 0, r * 0.6f, r * 1.2f, 5, L.hair); }
        if (L.tusks) foreach (float sx in new[] { -1f, 1f }) s.Rod(c + V(sx * r * 0.4f, -r * 0.45f, r * 0.8f), c + V(sx * r * 0.5f, -r * 0.05f, r * 1.05f), r * 0.16f, 0, Pal.Ivory, 4);
        if (L.ears) foreach (float sx in new[] { -1f, 1f }) s.Rod(c + V(sx * r * 0.9f, 0, 0), c + V(sx * r * 1.75f, r * 1.1f, -r * 0.3f), r * 0.26f, 0, L.skin, 4);
        if (L.horns) foreach (float sx in new[] { -1f, 1f }) { s.Rod(c + V(sx * r * 0.7f, r * 0.6f, 0), c + V(sx * r * 1.5f, r * 1.3f, -r * 0.2f), r * 0.26f, r * 0.2f, Hex("#8c1c1c"), 4); s.Rod(c + V(sx * r * 1.5f, r * 1.3f, -r * 0.2f), c + V(sx * r * 1.3f, r * 2.2f, -r * 0.1f), r * 0.2f, 0, Hex("#8c1c1c"), 4); }
        var top = c + V(0, r * 0.25f, 0);
        switch (helm)
        {
            case "cap":
                s.Blob(top, V(r * 1.1f, r * 0.95f, r * 1.1f), Pal.Leather, 7, 3, 0, 6, null, true); s.Frustum(top + V(0, -0.01f, 0), r * 1.14f, r * 1.14f, 0.025f, 8, Pal.DSteel, 0, null, 1, 0);
                break;
            case "helm":
                s.Blob(top, V(r * 1.12f, r * 1.05f, r * 1.12f), Pal.Steel, 7, 3, 0, 6, null, true); s.Box(c + V(0, 0, r * 0.98f), V(r * 0.3f, r * 1.1f, 0.02f), Pal.Steel);
                s.Frustum(top + V(0, -0.012f, 0), r * 1.16f, r * 1.16f, 0.025f, 8, Pal.Gold, 0, null, 1, 0);
                break;
            case "plume":
            case "crown":
                s.Blob(c, V(r * 1.14f, r * 1.2f, r * 1.14f), Pal.Steel, 7, 4, 0, 6); s.Box(c + V(0, r * 0.1f, r * 1.05f), V(r * 1.1f, r * 0.22f, 0.02f), Pal.Dark);
                if (helm == "plume") { s.Rod(c + V(0, r * 1.1f, -0.01f), c + V(0, r * 2.2f, -r * 0.9f), r * 0.4f, r * 0.25f, team, 5); s.Blob(c + V(0, r * 2.1f, -r * 1.1f), V(r * 0.45f, r * 0.7f, r * 0.8f), team, 5, 3, 0.1f, 3); }
                else { s.Frustum(c + V(0, r * 0.95f, 0), r * 0.85f, r * 1.0f, r * 0.5f, 8, Pal.Gold, 0, null, 1, 0); for (int q = 0; q < 4; q++) { float a = q * Mathf.Pi / 2 + 0.78f; s.Frustum(c + V(Mathf.Cos(a) * r * 0.9f, r * 1.4f, Mathf.Sin(a) * r * 0.9f), r * 0.2f, 0, r * 0.45f, 4, Pal.Gold); } }
                break;
            case "kettle":
                s.Blob(top, V(r * 1.1f, r * 0.9f, r * 1.1f), Pal.Steel, 7, 3, 0, 6, null, true); s.Frustum(top + V(0, -0.015f, 0), r * 1.75f, r * 1.2f, 0.03f, 9, Pal.DSteel);
                break;
            case "hood":
                s.Blob(c + V(0, r * 0.12f, -r * 0.2f), V(r * 1.22f, r * 1.22f, r * 1.2f), team, 7, 4, 0.04f, 6); s.Rod(c + V(0, r * 1.0f, -r * 0.5f), c + V(0, r * 1.25f, -r * 1.5f), r * 0.5f, 0, team, 5);
                break;
            case "hat":
                s.Frustum(c + V(0, r * 0.55f, 0), r * 1.9f, r * 1.8f, 0.02f, 9, Hex("#5a4a2a")); s.Frustum(c + V(0, r * 0.6f, 0), r * 1.0f, r * 0.7f, r * 0.9f, 7, Hex("#6a5a36"));
                s.Rod(c + V(r * 0.8f, r * 0.9f, 0), c + V(r * 1.5f, r * 2.6f, -r * 0.6f), r * 0.2f, 0, team, 4);
                break;
            default:
                if (!L.snout) s.Blob(c + V(0, r * 0.3f, -r * 0.25f), V(r * 1.1f, r * 0.95f, r * 1.05f), L.hair, 7, 4, 0.05f, 7);
                if (L.ears && !L.beard) s.Box(c + V(0, -r * 1.2f, -r * 0.85f), V(r * 1.7f, r * 2.4f, r * 0.5f), L.hair, 1.1f, 1);
                break;
        }
    }
    /// A standing figure with the weapons and dress the options ask for.
    static void Humanoid(Kit k, Color team, RaceLook L, Opt o)
    {
        using var _ = k.At(V(0, 0, 0), 0, o.size);
        var s = k.S; float H = L.tall, W = L.wide * o.bulk;
        float lh = 0.3f * H, th = 0.3f * H, tw = 0.25f * W, td = 0.15f * W, sy = lh + th - 0.03f;
        // legs and boots
        foreach (float sx in new[] { -1f, 1f })
        {
            s.BoxB(V(sx * tw * 0.26f, 0, 0), V(tw * 0.36f, lh + 0.02f, td * 0.62f), o.legs);
            s.BoxB(V(sx * tw * 0.26f, 0, 0.012f), V(tw * 0.42f, lh * 0.38f, td * 0.8f), L.barefoot ? L.skin : Pal.Leather);
        }
        // body
        s.BoxB(V(0, lh, 0), V(tw, th, td), o.armour, 1.1f, 1f);
        s.Box(V(0, lh + 0.03f, 0), V(tw * 1.06f, 0.04f, td * 1.08f), Pal.Leather);
        s.Box(V(0, lh + 0.03f, td * 0.56f), V(0.05f, 0.05f, 0.02f), Pal.Gold);
        if (o.tabard) s.Box(V(0, lh + th * 0.42f, td * 0.53f), V(tw * 0.5f, th * 0.9f, 0.02f), team);
        if (o.apron) s.Box(V(0, lh + th * 0.2f, td * 0.53f), V(tw * 0.7f, th * 1.1f, 0.02f), Pal.Leather);
        if (o.cape) s.Box(V(0, lh + th * 0.42f, -td * 0.62f), V(tw * 1.25f, th * 1.55f, 0.03f), team, 0.7f, 1);
        if (o.pauldrons) foreach (float sx in new[] { -1f, 1f }) s.Blob(V(sx * tw * 0.62f, sy + 0.02f, 0), V(0.085f * W, 0.06f, 0.1f * W), Pal.Steel, 6, 3, 0, 1);
        if (o.pack) { s.BoxB(V(0, lh + th * 0.25f, -td * 0.95f), V(tw * 0.7f, th * 0.6f, 0.09f), Pal.Leather); s.Rod(V(-tw * 0.4f, lh + th * 0.9f, -td * 0.95f), V(tw * 0.4f, lh + th * 0.9f, -td * 0.95f), 0.035f, Pal.Cream, 5); }
        if (o.quiver) { s.Rod(V(-tw * 0.4f, lh + 0.06f, -td * 0.85f), V(tw * 0.3f, sy + 0.08f, -td * 0.85f), 0.035f, Pal.Leather, 5); s.Rod(V(tw * 0.3f, sy + 0.08f, -td * 0.85f), V(tw * 0.42f, sy + 0.16f, -td * 0.85f), 0.026f, Pal.Ivory, 4); }
        // neck and head
        float hr = 0.092f; var hc = V(0, lh + th + hr * 0.95f, 0.01f);
        Head(k, L, hc, hr, o.helm, team);
        Color sleeve = o.armour; Color hand = L.skin;
        var shR = V(tw * 0.56f, sy, 0); var shL = V(-tw * 0.56f, sy, 0);
        void Arm(Vector3 sh, Vector3 hd) { s.Rod(sh, hd, 0.045f * W, 0.04f * W, sleeve); s.Blob(hd, V(0.042f, 0.042f, 0.042f), hand, 5, 3, 0, 6); }
        // weapon hand (+X)
        switch (o.weapon)
        {
            case "axe":
            {
                var hd = shR + V(0.11f, -0.1f, 0.1f); Arm(shR, hd);
                using (k.Rot(hd, 0, 0, -10))
                {
                    s.Rod(V(0, -0.18f, 0), V(0, 0.42f, 0), 0.02f, Pal.Wood);
                    foreach (float sx in new[] { 1f })
                    {
                        var oo = V(0, 0.32f, 0);
                        Vector3 a = V(sx * 0.02f, 0.24f, 0), b = V(sx * 0.02f, 0.4f, 0), c = V(sx * 0.2f, 0.47f, 0), d = V(sx * 0.2f, 0.17f, 0);
                        s.Quad(a + V(0, 0, 0.018f), b + V(0, 0, 0.018f), c, d, Pal.Lt(Pal.Steel, 0.3f), oo); s.Quad(a - V(0, 0, 0.018f), b - V(0, 0, 0.018f), c, d, Pal.Steel, oo);
                        s.Quad(b + V(0, 0, 0.018f), b - V(0, 0, 0.018f), c, c, Pal.Steel, oo); s.Quad(a + V(0, 0, 0.018f), a - V(0, 0, 0.018f), d, d, Pal.DSteel, oo);
                    }
                }
                break;
            }
            case "sword":
            {
                var hd = shR + V(0.11f, -0.1f, 0.1f); Arm(shR, hd);
                using (k.Rot(hd, 12, 0, -14)) Sword(s, 0.44f, 0.034f);
                break;
            }
            case "great":
            {
                var hd = V(0.04f, lh + th * 0.45f, td * 0.9f); Arm(shR, hd + V(0.03f, 0.03f, 0)); Arm(shL, hd + V(-0.03f, -0.03f, 0));
                using (k.Rot(hd, 8, 0, 24)) Sword(s, 0.72f, 0.05f);
                break;
            }
            case "spear":
            case "pike":
            {
                float len = o.weapon == "pike" ? 1.5f : 1.05f;
                var hd = shR + V(0.09f, -0.12f, 0.07f); Arm(shR, hd);
                var b0 = V(hd.X, 0, hd.Z); var b1 = V(hd.X, len, hd.Z);
                s.Rod(b0, b1, 0.016f, Pal.LWood, 5); s.Rod(b1, b1 + V(0, 0.13f, 0), 0.034f, 0, Pal.Steel, 4);
                if (o.weapon == "pike") { Pennant(k, b1 - V(0, 0.04f, 0), team, 0.2f, 0.1f, 1); Arm(shL, V(hd.X - 0.04f, hd.Y - 0.16f, hd.Z + 0.02f)); }
                break;
            }
            case "bow":
            {
                var hd = shR + V(0.22f, -0.02f, 0.04f); Arm(shR, hd);
                float R = 0.42f; Vector3 prev = default, tip0 = default, tip1 = default;
                for (int q = 0; q <= 6; q++)
                {
                    float t = Mathf.DegToRad(-66 + 132f * q / 6);
                    var p = hd + V(-R * (1 - Mathf.Cos(t)) * 1.1f, R * Mathf.Sin(t), 0);
                    if (q > 0) s.Rod(prev, p, 0.018f, Pal.DWood);
                    if (q == 0) tip0 = p; if (q == 6) tip1 = p; prev = p;
                }
                var nock = V(tw * 0.5f, hd.Y, 0.06f);
                s.Rod(tip0, nock, 0.005f, Pal.Ivory, 3); s.Rod(nock, tip1, 0.005f, Pal.Ivory, 3);
                s.Rod(nock, hd + V(0.1f, 0, 0), 0.01f, Pal.LWood, 3); s.Rod(hd + V(0.1f, 0, 0), hd + V(0.17f, 0, 0), 0.025f, 0, Pal.Steel, 4);
                s.Rod(shL, V(-tw * 0.4f, sy - 0.1f, 0.1f), 0.04f, sleeve); s.Rod(V(-tw * 0.4f, sy - 0.1f, 0.1f), nock, 0.036f, 0.03f, sleeve); s.Blob(nock, V(0.035f, 0.035f, 0.035f), hand, 5, 3, 0, 5);
                break;
            }
            case "xbow":
            {
                var hd = V(0.02f, lh + th * 0.6f, td + 0.1f); Arm(shR, hd + V(0.05f, 0, -0.02f)); Arm(shL, hd + V(-0.05f, 0, 0.08f));
                s.Box(hd + V(0, 0.01f, 0.06f), V(0.05f, 0.045f, 0.4f), Pal.Wood);
                s.Rod(hd + V(-0.2f, 0.02f, 0.2f), hd + V(0, 0.02f, 0.27f), 0.016f, Pal.DSteel); s.Rod(hd + V(0.2f, 0.02f, 0.2f), hd + V(0, 0.02f, 0.27f), 0.016f, Pal.DSteel);
                s.Rod(hd + V(-0.2f, 0.02f, 0.2f), hd + V(0, 0.03f, 0.04f), 0.005f, Pal.Ivory, 3); s.Rod(hd + V(0.2f, 0.02f, 0.2f), hd + V(0, 0.03f, 0.04f), 0.005f, Pal.Ivory, 3);
                s.Rod(hd + V(0, 0.04f, 0.04f), hd + V(0, 0.04f, 0.33f), 0.01f, 0, Pal.Steel, 3);
                break;
            }
            case "staff":
            {
                var hd = shR + V(0.1f, -0.1f, 0.08f); Arm(shR, hd);
                s.Rod(V(hd.X, 0, hd.Z), V(hd.X, 0.92f * (0.6f + 0.4f * H), hd.Z), 0.018f, Pal.Wood, 5); s.Blob(V(hd.X, 0.92f * (0.6f + 0.4f * H), hd.Z), V(0.035f, 0.035f, 0.035f), Pal.DWood, 4, 3, 0.2f, 1);
                break;
            }
            case "banner":
            {
                var hd = shR + V(0.1f, -0.1f, 0.06f); Arm(shR, hd);
                var b1 = V(hd.X, 1.25f, hd.Z);
                s.Rod(V(hd.X, 0, hd.Z), b1, 0.018f, Pal.DWood, 5); s.Blob(b1, V(0.035f, 0.035f, 0.035f), Pal.Gold, 4, 3, 0, 1);
                s.Quad2(b1 - V(0, 0.03f, 0), b1 + V(0.3f, -0.03f, 0.02f), b1 + V(0.3f, -0.36f, 0.02f), b1 - V(0, 0.36f, 0), team); s.Tri2(b1 + V(0.3f, -0.03f, 0.02f), b1 + V(0.42f, -0.2f, 0.03f), b1 + V(0.3f, -0.36f, 0.02f), team);
                s.Box(b1 + V(0.15f, -0.2f, 0.022f), V(0.1f, 0.1f, 0.012f), Pal.Gold);
                break;
            }
            default: Arm(shR, shR + V(0.06f, -0.2f, 0.04f)); break;
        }
        // shield hand (-X)
        switch (o.shield)
        {
            case "round":
                s.Rod(shL, shL + V(-0.05f, -0.12f, 0.11f), 0.045f * W, 0.04f * W, sleeve);
                using (k.Rot(shL + V(-0.06f, -0.13f, 0.16f), 90, 0, 0)) { s.Frustum(V(0, 0, 0), 0.17f, 0.17f, 0.03f, 10, Pal.Steel); s.Frustum(V(0, 0.03f, 0), 0.145f, 0.13f, 0.015f, 10, team); s.Blob(V(0, 0.05f, 0), V(0.045f, 0.035f, 0.045f), Pal.Gold, 6, 3, 0, 7); }
                break;
            case "kite":
                s.Rod(shL, shL + V(-0.05f, -0.12f, 0.11f), 0.045f * W, 0.04f * W, sleeve);
                using (k.Rot(shL + V(-0.07f, -0.15f, 0.16f), 90, 0, 0)) { s.Frustum(V(0, 0, 0), 0.15f, 0.15f, 0.028f, 6, Pal.Steel, Mathf.Pi / 6, null, 1.5f); s.Frustum(V(0, 0.028f, 0), 0.125f, 0.11f, 0.014f, 6, team, Mathf.Pi / 6, null, 1.5f); s.Box(V(0, 0.045f, 0), V(0.04f, 0.012f, 0.26f), Pal.Gold); }
                break;
            case "pavise":
                s.Box(V(0, lh + th * 0.5f, -td * 0.9f), V(tw * 1.1f, th * 1.5f, 0.035f), team, 0.85f, 1); s.Box(V(0, lh + th * 0.5f, -td * 0.9f - 0.02f), V(0.05f, th * 1.4f, 0.02f), Pal.Cream);
                break;
            default:
                if (o.weapon != "bow" && o.weapon != "xbow" && o.weapon != "great" && o.weapon != "pike") Arm(shL, shL + V(-0.06f, -0.2f, 0.04f));
                break;
        }
        if (L.snout) s.Rod(V(0, lh + 0.04f, -td * 0.5f), V(0, 0.04f, -td * 2.6f), 0.06f, 0.012f, L.skin, 5);
    }
    static void Sword(MB s, float len, float w)
    {
        s.Box(V(0, len * 0.56f, 0), V(w, len * 0.9f, 0.014f), Pal.Lt(Pal.Steel, 0.25f), 0.3f, 1);
        s.Box(V(0, 0.09f, 0), V(w * 3.6f, 0.028f, 0.03f), Pal.Gold);
        s.Rod(V(0, -0.02f, 0), V(0, 0.09f, 0), 0.016f, Pal.Leather); s.Blob(V(0, -0.03f, 0), V(0.024f, 0.024f, 0.024f), Pal.Gold, 4, 3, 0, 1);
    }
    static void Builder(Kit k, Color team, RaceLook L)
    {
        using (k.At(V(-0.12f, 0, 0.02f))) Humanoid(k, team, L, new Opt { armour = Hex("#c9b48a"), helm = "none", weapon = "none", tabard = false, apron = true, size = 0.92f, legs = Hex("#5b4a3a") });
        var s = k.S;
        // straw hat, hammer, and a load of timber and stone
        float H = L.tall * 0.92f; var hc = V(-0.12f, (0.6f * H + 0.092f * 0.95f * 0.92f), 0.01f);
        s.Frustum(hc + V(0, 0.05f, 0), 0.17f, 0.15f, 0.02f, 9, Hex("#e3c35c")); s.Frustum(hc + V(0, 0.065f, 0), 0.085f, 0.06f, 0.06f, 7, Hex("#d9b44c")); s.Frustum(hc + V(0, 0.07f, 0), 0.088f, 0.088f, 0.02f, 7, team, 0, null, 1, 0);
        var hd = V(0.06f, 0.42f * H, 0.1f);
        s.Rod(hd + V(0, -0.1f, 0), hd + V(0.02f, 0.26f, 0), 0.015f, Pal.Wood); s.Box(hd + V(0.02f, 0.27f, 0), V(0.13f, 0.065f, 0.065f), Pal.DSteel);
        s.BoxB(V(0.24f, 0, -0.05f), V(0.2f, 0.13f, 0.16f), Pal.Wood, 1, 1, Pal.LWood); s.BoxB(V(0.25f, 0.13f, -0.05f), V(0.14f, 0.07f, 0.12f), Hex("#dedbd2"));
        for (int q = 0; q < 3; q++) using (k.Rot(V(0.14f + q * 0.05f, 0.035f + (q == 1 ? 0.045f : 0), 0.22f), 0, 20, 90)) s.Frustum(V(0, -0.14f, 0), 0.028f, 0.028f, 0.28f, 5, Pal.LWood, 0, null, 1, 2);
    }
    /// Robed casters: 1 mage, 2 archmage, 3 sage.
    static void Robed(Kit k, Color team, RaceLook L, Color robe, float size, int rank)
    {
        using var _ = k.At(V(0, 0, 0), 0, size * (0.75f + 0.25f * L.tall));
        var s = k.S; var grey = Hex("#e4e2dc");
        s.Frustum(V(0, 0, 0), 0.2f * L.wide, 0.1f, 0.52f, 7, robe, 0, null, 1, 0);
        s.Frustum(V(0, 0, 0), 0.208f * L.wide, 0.19f * L.wide, 0.06f, 7, Pal.Gold, 0, null, 1, 0);
        s.Frustum(V(0, 0.27f, 0), 0.155f, 0.145f, 0.05f, 7, team, 0, null, 1, 0);
        s.Frustum(V(0, 0.44f, 0), 0.17f, 0.07f, 0.11f, 7, team);
        var hc = V(0, 0.62f, 0);
        Head(k, new RaceLook { skin = L.skin, hair = L.hair, ears = L.ears, tusks = L.tusks, snout = L.snout, horns = L.horns && rank != 1, eyes = L.eyes }, hc, 0.09f, "bald", team);
        if (!L.snout) s.Blob(V(0, 0.51f, 0.075f), V(0.065f, 0.13f, 0.045f), grey, 6, 4, 0.08f, 2);
        if (rank == 3)
        {
            // the sage: bare-headed under a circlet, with an open book
            s.Blob(hc + V(0, 0.03f, -0.03f), V(0.098f, 0.08f, 0.095f), grey, 7, 3, 0.05f, 8);
            s.Frustum(hc + V(0, 0.05f, 0), 0.096f, 0.096f, 0.02f, 8, Pal.Gold, 0, null, 1, 0);
            var bk = V(-0.24f, 0.5f, 0.16f);
            using (k.Rot(bk, 30, 0, 0)) { s.Box(V(-0.055f, 0, 0), V(0.1f, 0.02f, 0.14f), Pal.Cream); s.Box(V(0.055f, 0, 0), V(0.1f, 0.02f, 0.14f), Pal.Cream); s.Box(V(0, -0.012f, 0), V(0.23f, 0.012f, 0.16f), team); }
            s.Rod(V(-0.11f, 0.5f, 0), bk, 0.045f, 0.04f, robe);
        }
        else
        {
            s.Frustum(V(0, 0.67f, 0), 0.21f, 0.19f, 0.02f, 9, Pal.Dk(team, 0.8f));
            s.Frustum(V(0, 0.69f, 0), 0.11f, 0.06f, 0.17f, 7, team, 0, null, 1, 0);
            s.Frustum(V(0, 0.69f, 0), 0.115f, 0.108f, 0.035f, 7, Pal.Gold, 0, null, 1, 0);
            using (k.Rot(V(0, 0.85f, 0), -25, 0, 20)) s.Frustum(V(0, 0, 0), 0.06f, 0f, rank == 2 ? 0.26f : 0.17f, 7, team);
            s.Rod(V(-0.11f, 0.5f, 0), V(-0.26f, 0.6f, 0.12f), 0.045f, 0.04f, robe); s.Blob(V(-0.26f, 0.6f, 0.12f), V(0.04f, 0.04f, 0.04f), L.skin, 5, 3, 0, 5);
            k.G.Blob(V(-0.3f, 0.7f, 0.15f), V(0.045f, 0.06f, 0.045f), rank == 2 ? Hex("#7fe8ff") : Hex("#ffb347"), 5, 4, 0.2f, 6);
        }
        if (rank == 2) { s.Box(V(0, 0.3f, -0.13f), V(0.36f, 0.56f, 0.03f), team, 0.6f, 1); foreach (var (a, y) in new[] { (0.6f, 0.95f), (2.7f, 1.05f), (4.6f, 0.9f) }) k.G.Blob(V(Mathf.Cos(a) * 0.3f, y, Mathf.Sin(a) * 0.3f), V(0.04f, 0.04f, 0.04f), Hex("#9ff3ff"), 5, 3, 0, 9); }
        // staff
        var st = V(0.25f, 0, 0.06f); float top = rank == 1 ? 0.98f : 1.08f;
        s.Rod(st, st + V(0, top, 0), 0.02f, Pal.DWood, 5);
        s.Rod(st + V(0, top, 0), st + V(0.07f, top + 0.08f, 0), 0.016f, Pal.Gold); s.Rod(st + V(0, top, 0), st + V(-0.07f, top + 0.08f, 0), 0.016f, Pal.Gold);
        s.Rod(st + V(0.07f, top + 0.08f, 0), st + V(0.05f, top + 0.17f, 0), 0.014f, 0, Pal.Gold); s.Rod(st + V(-0.07f, top + 0.08f, 0), st + V(-0.05f, top + 0.17f, 0), 0.014f, 0, Pal.Gold);
        k.G.Blob(st + V(0, top + 0.1f, 0), V(0.055f, 0.055f, 0.055f) * (rank == 1 ? 1 : 1.3f), rank == 3 ? Hex("#ffe08a") : Hex("#9ff3ff"), 6, 4, 0, 3);
        s.Rod(V(0.11f, 0.5f, 0), st + V(0, 0.46f, 0), 0.045f, 0.04f, robe); s.Blob(st + V(0, 0.46f, 0), V(0.04f, 0.04f, 0.04f), L.skin, 5, 3, 0, 4);
    }

    // ---------- mounts and machines ----------
    static void Quadruped(Kit k, Color col, Color mane, bool horns = false)
    {
        var s = k.S;
        s.Blob(V(0, 0.42f, 0), V(0.125f, 0.135f, 0.29f), col, 7, 4, 0.03f, 1);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
        {
            s.Rod(V(sx * 0.08f, 0.38f, sz * 0.2f), V(sx * 0.085f, 0.04f, sz * 0.21f + 0.01f), 0.042f, 0.03f, col, 5);
            s.BoxB(V(sx * 0.085f, 0, sz * 0.21f + 0.015f), V(0.065f, 0.05f, 0.075f), Pal.Dark);
        }
        s.Rod(V(0, 0.45f, 0.2f), V(0, 0.68f, 0.36f), 0.085f, 0.06f, col, 5);
        s.Rod(V(0, 0.7f, 0.33f), V(0, 0.6f, 0.53f), 0.065f, 0.04f, col, 5);
        s.Rod(V(-0.04f, 0.73f, 0.33f), V(-0.05f, 0.81f, 0.31f), 0.02f, 0, col, 4); s.Rod(V(0.04f, 0.73f, 0.33f), V(0.05f, 0.81f, 0.31f), 0.02f, 0, col, 4);
        if (horns) { s.Rod(V(-0.05f, 0.72f, 0.36f), V(-0.17f, 0.8f, 0.4f), 0.022f, 0, Pal.Ivory, 4); s.Rod(V(0.05f, 0.72f, 0.36f), V(0.17f, 0.8f, 0.4f), 0.022f, 0, Pal.Ivory, 4); }
        else s.Rod(V(0, 0.5f, 0.16f), V(0, 0.76f, 0.31f), 0.035f, mane, 4);
        s.Rod(V(0, 0.47f, -0.27f), V(0, 0.2f, -0.37f), 0.045f, 0.015f, mane, 5);
    }
    /// Horseman (light: leather, spear, bare horse) and knight (plate, lance with pennon, horse in a caparison).
    static void Rider(Kit k, Color team, RaceLook L, bool knight)
    {
        using var _ = k.At(V(0, 0, 0), 0, 1.02f);
        var s = k.S;
        Quadruped(k, knight ? Hex("#ece7dd") : Hex("#8a5a34"), knight ? Hex("#4a4038") : Hex("#2a2b33"));
        if (knight) { s.BoxB(V(0, 0.3f, -0.04f), V(0.275f, 0.21f, 0.36f), team, 0.9f, 1f); s.BoxB(V(0, 0.3f, -0.04f), V(0.285f, 0.035f, 0.37f), Pal.Gold); s.Box(V(0, 0.66f, 0.42f), V(0.12f, 0.14f, 0.03f), Pal.Steel); }
        else s.Box(V(0, 0.55f, -0.02f), V(0.27f, 0.03f, 0.24f), team);
        Color arm = knight ? Pal.Steel : Pal.Leather;
        s.BoxB(V(0, 0.5f, -0.02f), V(0.2f * L.wide, 0.26f * (0.7f + 0.3f * L.tall), 0.14f), arm, 1.15f, 1f);
        s.Box(V(0, 0.6f, 0.055f), V(0.1f, 0.12f, 0.02f), team);
        foreach (float sx in new[] { -1f, 1f }) s.Rod(V(sx * 0.1f, 0.54f, 0), V(sx * 0.16f, 0.3f, 0.07f), 0.05f, 0.04f, knight ? Pal.DSteel : Pal.DWood);
        float hy = 0.5f + 0.26f * (0.7f + 0.3f * L.tall) + 0.08f;
        if (knight) { s.Blob(V(0, hy, -0.02f), V(0.08f, 0.085f, 0.08f), Pal.Steel, 7, 4, 0, 2); s.Box(V(0, hy, 0.06f), V(0.09f, 0.02f, 0.02f), Pal.Dark); s.Rod(V(0, hy + 0.08f, -0.03f), V(0, hy + 0.18f, -0.12f), 0.035f, 0.02f, team, 5); s.Blob(V(0, hy + 0.16f, -0.12f), V(0.04f, 0.06f, 0.07f), team, 5, 3, 0.1f, 3); s.Box(V(0, 0.55f, -0.1f), V(0.22f, 0.3f, 0.02f), team, 0.8f, 1); }
        else Head(k, L, V(0, hy, -0.01f), 0.08f, "cap", team);
        var a = V(0.2f, 0.42f, -0.25f); var b = knight ? V(0.2f, 1.3f, 0.2f) : V(0.2f, 1.12f, 0.12f);
        s.Rod(a, b, 0.016f, Pal.LWood, 5); s.Rod(b, b + (b - a).Normalized() * 0.1f, 0.03f, 0, Pal.Steel, 4);
        if (knight) { var pt = a.Lerp(b, 0.93f); s.Tri2(pt, a.Lerp(b, 0.78f), a.Lerp(b, 0.85f) + V(0, 0.02f, -0.28f), team); }
        s.Rod(V(0.12f, 0.72f, 0), V(0.2f, 0.62f, -0.1f), 0.04f, arm);
        s.Rod(V(-0.12f, 0.72f, 0), V(-0.18f, 0.6f, 0.06f), 0.04f, arm);
        using (k.Rot(V(-0.2f, 0.6f, 0.05f), 0, 0, 90))
        {
            if (knight) { s.Frustum(V(0, 0, 0), 0.14f, 0.14f, 0.025f, 6, team, Mathf.Pi / 6, null, 1.2f); s.Frustum(V(0, 0.025f, 0), 0.07f, 0.06f, 0.012f, 6, Pal.Gold, Mathf.Pi / 6); }
            else { s.Frustum(V(0, 0, 0), 0.12f, 0.12f, 0.022f, 9, Pal.Wood); s.Frustum(V(0, 0.022f, 0), 0.09f, 0.08f, 0.012f, 9, team); }
        }
    }
    static void Wheel(Kit k, Vector3 p, float r)
    {
        using var _ = k.Rot(p, 0, 0, 90);
        k.S.Frustum(V(0, -0.02f, 0), r, r, 0.04f, 10, Pal.DWood, 0, null, 1, 2); k.S.Frustum(V(0, -0.03f, 0), r * 0.3f, r * 0.3f, 0.06f, 6, Pal.Gold, 0, null, 1, 2);
    }
    static void Catapult(Kit k, Color team)
    {
        var s = k.S;
        foreach (float sx in new[] { -1f, 1f }) { s.Box(V(sx * 0.17f, 0.17f, 0), V(0.05f, 0.06f, 0.72f), Pal.Wood); Wheel(k, V(sx * 0.215f, 0.12f, -0.24f), 0.12f); Wheel(k, V(sx * 0.215f, 0.12f, 0.24f), 0.12f); s.Rod(V(sx * 0.17f, 0.2f, 0.1f), V(sx * 0.17f, 0.56f, -0.02f), 0.028f, Pal.DWood); s.Rod(V(sx * 0.17f, 0.2f, -0.26f), V(sx * 0.17f, 0.56f, -0.02f), 0.022f, Pal.DWood); }
        s.Box(V(0, 0.17f, 0.3f), V(0.36f, 0.05f, 0.05f), Pal.DWood); s.Box(V(0, 0.17f, -0.3f), V(0.36f, 0.05f, 0.05f), Pal.DWood);
        s.Rod(V(-0.2f, 0.56f, -0.02f), V(0.2f, 0.56f, -0.02f), 0.03f, Pal.DSteel, 5);
        // the throwing arm, drawn back, with a stone in its cup
        var a = V(0, 0.26f, 0.16f); var b = V(0, 0.84f, -0.42f);
        s.Rod(a, b, 0.028f, 0.022f, Pal.LWood, 5); s.Frustum(b + V(0, -0.02f, -0.03f), 0.05f, 0.085f, 0.05f, 7, Pal.DWood); s.Blob(b + V(0, 0.05f, -0.03f), V(0.06f, 0.055f, 0.06f), Pal.Rock, 5, 3, 0.2f, 4);
        s.Box(V(0, 0.3f, 0.34f), V(0.26f, 0.22f, 0.02f), team, 0.8f, 1); s.Box(V(0, 0.31f, 0.352f), V(0.08f, 0.08f, 0.01f), Pal.Gold);
        s.Blob(V(0.3f, 0.06f, 0.3f), V(0.055f, 0.05f, 0.055f), Pal.Rock, 5, 3, 0.2f, 5); s.Blob(V(0.36f, 0.05f, 0.2f), V(0.05f, 0.045f, 0.05f), Pal.RockD, 5, 3, 0.2f, 6);
    }
    static void Trebuchet(Kit k, Color team)
    {
        var s = k.S;
        foreach (float sx in new[] { -1f, 1f })
        {
            s.Box(V(sx * 0.2f, 0.1f, 0), V(0.05f, 0.06f, 0.84f), Pal.Wood); Wheel(k, V(sx * 0.25f, 0.09f, -0.3f), 0.09f); Wheel(k, V(sx * 0.25f, 0.09f, 0.3f), 0.09f);
            s.Rod(V(sx * 0.2f, 0.12f, 0.28f), V(sx * 0.09f, 1.0f, 0), 0.028f, Pal.DWood); s.Rod(V(sx * 0.2f, 0.12f, -0.28f), V(sx * 0.09f, 1.0f, 0), 0.028f, Pal.DWood);
        }
        s.Box(V(0, 0.1f, 0.38f), V(0.42f, 0.05f, 0.05f), Pal.DWood); s.Box(V(0, 0.1f, -0.38f), V(0.42f, 0.05f, 0.05f), Pal.DWood);
        s.Rod(V(-0.13f, 1.0f, 0), V(0.13f, 1.0f, 0), 0.03f, Pal.DSteel, 5);
        var a = V(0, 0.72f, 0.3f); var b = V(0, 1.52f, -0.56f);
        s.Rod(a, b, 0.03f, 0.018f, Pal.LWood, 5);
        s.Rod(a, a + V(0, -0.12f, 0), 0.012f, Pal.DSteel, 3); s.BoxB(a + V(0, -0.36f, 0), V(0.2f, 0.24f, 0.2f), Pal.DWood, 1, 1, Pal.Rock); s.Box(a + V(0, -0.24f, 0.102f), V(0.12f, 0.12f, 0.01f), team);
        s.Rod(b, b + V(0, -0.36f, -0.06f), 0.005f, Pal.Ivory, 3); s.Blob(b + V(0, -0.4f, -0.06f), V(0.055f, 0.05f, 0.055f), Pal.Rock, 5, 3, 0.2f, 4);
        Pennant(k, V(0.09f, 1.2f, 0), team, 0.24f, 0.13f, 1); s.Rod(V(0.09f, 1.0f, 0), V(0.09f, 1.2f, 0), 0.008f, Pal.DWood, 3);
    }
    static void Wagon(Kit k, Color team)
    {
        using var _ = k.At(V(0, 0, -0.1f), 0, 1.02f);
        var s = k.S;
        using (k.At(V(0, 0, 0.42f), 0, 0.72f)) Quadruped(k, Hex("#9a6a43"), Hex("#5a3a22"), true);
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
        if (type == "galley")
        {
            using var _ = k.At(V(0, 0, 0), 0, 0.98f);
            Hull(k, team, 1, 1, 1, false);
            s.Rod(V(0, 0.3f, 0.74f), V(0, 0.52f, 0.86f), 0.03f, 0.025f, Pal.DWood); s.Rod(V(0, 0.52f, 0.86f), V(0, 0.64f, 0.8f), 0.025f, 0.02f, Pal.DWood); s.Blob(V(0, 0.66f, 0.82f), V(0.035f, 0.04f, 0.06f), Pal.Gold, 5, 3, 0, 1);
            s.Rod(V(0, 0.3f, -0.7f), V(0, 0.5f, -0.82f), 0.03f, 0.025f, Pal.DWood);
            s.Rod(V(0, 0.05f, 0.72f), V(0, 0.02f, 0.9f), 0.03f, 0, Pal.DSteel, 4);
            Mast(k, team, 0.05f, 1.02f, 0.4f, 1, true);
            for (int i = 0; i < 5; i++)
            {
                float z = -0.36f + i * 0.18f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    s.Rod(V(sx * 0.2f, 0.12f, z), V(sx * 0.5f, -0.02f, z - 0.1f), 0.012f, Pal.LWood, 3);
                    using (k.Rot(V(sx * 0.225f, 0.14f, z + 0.09f), 0, 0, -sx * 90)) s.Frustum(V(0, 0, 0), 0.055f, 0.05f, 0.02f, 7, i % 2 == 0 ? team : Pal.Cream);
                }
            }
            s.BoxB(V(0, 0.12f, -0.5f), V(0.2f, 0.13f, 0.2f), team, 0.7f, 0.8f, Pal.Dk(team));
            return;
        }
        bool big = type == "manofwar";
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
        foreach (float sx in new[] { -1f, 1f }) { s.Rod(V(sx * 0.24f, 0.13f, 0.1f), V(sx * 0.56f, -0.02f, -0.06f), 0.012f, Pal.LWood, 3); s.Box(V(sx * 0.58f, -0.02f, -0.07f), V(0.08f, 0.012f, 0.045f), Pal.LWood); }
        s.Rod(V(0, 0.1f, -0.46f), V(0, 0.62f, -0.46f), 0.012f, Pal.DWood, 4); Pennant(k, V(0, 0.62f, -0.46f), team, 0.22f, 0.12f, 1);
    }

    // ---------- the drake rider (what hovers; its base is built by Get) ----------
    static void Dragon(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var body = Hex("#5b5478"); var belly = Hex("#ead9a0"); var bodyL = Hex("#7d75a0");
        using var _ = k.At(V(0, 0.08f, 0), 0, 1.0f);
        s.Blob(V(0, 0.8f, 0), V(0.16f, 0.15f, 0.28f), body, 8, 5, 0.04f, 1, bodyL);
        s.Blob(V(0, 0.73f, 0.03f), V(0.12f, 0.1f, 0.23f), belly, 7, 4, 0, 2);
        s.Rod(V(0, 0.84f, 0.2f), V(0, 1.0f, 0.36f), 0.105f, 0.08f, body, 6); s.Rod(V(0, 0.98f, 0.34f), V(0, 1.12f, 0.44f), 0.08f, 0.068f, body, 6);
        s.Rod(V(0, 1.12f, 0.4f), V(0, 1.05f, 0.7f), 0.085f, 0.04f, bodyL, 5);
        s.Rod(V(0, 1.05f, 0.45f), V(0, 0.98f, 0.66f), 0.055f, 0.028f, belly, 4);
        foreach (float sx in new[] { -1f, 1f })
        {
            s.Rod(V(sx * 0.05f, 1.17f, 0.44f), V(sx * 0.1f, 1.3f, 0.28f), 0.03f, 0, Pal.Ivory, 4);
            k.G.Blob(V(sx * 0.062f, 1.125f, 0.54f), V(0.02f, 0.02f, 0.025f), Hex("#ffe23a"), 4, 3, 0, 3);
            s.Rod(V(sx * 0.13f, 0.76f, -0.12f), V(sx * 0.21f, 0.6f, -0.04f), 0.065f, 0.04f, body, 5); s.Rod(V(sx * 0.21f, 0.6f, -0.04f), V(sx * 0.21f, 0.53f, 0.08f), 0.04f, 0.02f, body, 4);
            s.Rod(V(sx * 0.12f, 0.76f, 0.17f), V(sx * 0.18f, 0.62f, 0.24f), 0.05f, 0.03f, body, 5); s.Rod(V(sx * 0.18f, 0.62f, 0.24f), V(sx * 0.18f, 0.57f, 0.32f), 0.03f, 0.015f, body, 4);
            Vector3 P0 = V(sx * 0.1f, 0.9f, 0.08f), P1 = V(sx * 0.45f, 1.28f, 0.0f), P2 = V(sx * 0.78f, 1.16f, -0.04f);
            Vector3 F1 = V(sx * 1.08f, 0.95f, -0.1f), F2 = V(sx * 0.88f, 0.8f, -0.42f), F3 = V(sx * 0.52f, 0.76f, -0.55f), P4 = V(sx * 0.12f, 0.84f, -0.22f);
            s.Rod(P0, P1, 0.04f, 0.03f, body, 5); s.Rod(P1, P2, 0.03f, 0.022f, body, 5); s.Rod(P1, P1 + V(0, 0.09f, 0.03f), 0.02f, 0, Pal.Ivory, 4);
            s.Rod(P2, F1, 0.02f, 0.008f, body); s.Rod(P2, F2, 0.02f, 0.008f, body); s.Rod(P2, F3, 0.02f, 0.008f, body);
            var m1 = team; var m2 = Pal.Dk(team, 0.82f);
            s.Tri2(P2, F1, F2, m1); s.Tri2(P2, F2, F3, m2); s.Tri2(P1, P2, F3, m1); s.Tri2(P0, P1, F3, m2); s.Tri2(P0, F3, P4, m1);
        }
        k.G.Blob(V(0, 0.99f, 0.76f), V(0.035f, 0.035f, 0.07f), Hex("#ff9a2e"), 5, 3, 0.2f, 4);
        s.Rod(V(0, 0.8f, -0.22f), V(0, 0.74f, -0.48f), 0.1f, 0.065f, body, 6); s.Rod(V(0, 0.74f, -0.48f), V(0.07f, 0.64f, -0.68f), 0.065f, 0.04f, body, 5); s.Rod(V(0.07f, 0.64f, -0.68f), V(0.2f, 0.6f, -0.82f), 0.04f, 0.012f, body, 5);
        s.Tri2(V(0.2f, 0.6f, -0.82f), V(0.3f, 0.68f, -0.9f), V(0.3f, 0.54f, -0.92f), team);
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
