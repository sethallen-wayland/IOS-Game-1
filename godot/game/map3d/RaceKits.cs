// The race kits of the figurines: one body plan dressed eight ways. A race changes the build (RaceLook), the headgear, the shape
// of blades, spear tips and shields, what its riders sit on, and its own units (the Brute, the Saurian, the Slinger and so on)
// are shown as what they are. The unit type is still told by what the figure carries; the race by how it is made.
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    sealed class Opt
    {
        public Color armour = Pal.DSteel, legs = Pal.DWood;
        public string helm = "none", weapon = "none", shield = "none";
        public bool cape, tabard = true, pauldrons, quiver, pack, apron, bare, leafcloak, lantern;
        public float bulk = 1, size = 1;
    }
    static readonly float[] Sides = { -1f, 1f };

    /// The headgear a race wears where the shared kit says cap, helm, plume, crown, kettle, hood, hat or none.
    static string HelmFor(RaceLook L, string g) => L.id switch
    {
        "elves" => g switch { "cap" or "hat" or "none" => "circlet", "helm" or "kettle" => "leaf", "plume" => "leafplume", "crown" => "antlers", _ => g },
        "dwarves" => g switch { "cap" => "hornedcap", "helm" or "kettle" => "horned", "plume" => "winged", "crown" => "crownhelm", _ => g },
        "orcs" => g switch { "cap" or "none" or "hat" => "topknot", "helm" or "kettle" => "spike", "plume" => "bullhorns", "crown" => "skull", _ => g },
        "darkelves" => g switch { "cap" or "none" => "tiara", "helm" or "kettle" => "spire", "plume" => "spireplume", "crown" => "spirecrown", "hat" => "hood", _ => g },
        "lizardfolk" => g switch { "cap" or "none" or "hood" => "fin", "helm" or "kettle" => "bone", "plume" or "hat" => "feathers", "crown" => "sun", _ => g },
        "halflings" => g switch { "cap" => "feathercap", "helm" => "pot", "plume" => "potplume", "crown" => "potcrown", _ => g },
        "drakkull" => g switch { "cap" or "none" or "hat" => "band", "helm" or "kettle" => "crest", "plume" => "crestplume", "crown" => "crestcrown", _ => g },
        "seaelves" => g switch { "cap" or "none" or "hat" => "circlet", "helm" or "kettle" => "fin", "plume" => "spireplume", "crown" => "sun", _ => g },
        "ashari" => g switch { "cap" or "none" or "hat" => "hood", "helm" or "kettle" => "spire", "plume" => "spireplume", "crown" => "tiara", _ => g },
        "rimeborn" => g switch { "cap" => "hornedcap", "helm" or "kettle" => "horned", "plume" => "winged", "crown" => "crownhelm", _ => g },
        "barrowed" => g switch { "cap" or "none" or "hat" => "hood", "helm" or "kettle" => "bone", "plume" => "skull", "crown" => "spirecrown", _ => g },
        _ => g,
    };
    static string ShieldFor(RaceLook L, string g) => g == "pavise" || g == "none" ? g : L.id switch
    {
        "elves" => "leaf", "dwarves" => "tower", "orcs" => "jagged", "darkelves" => "crescent", "lizardfolk" => "shell", "halflings" => "lid", "drakkull" => "scale",
        "seaelves" => "shell", "ashari" => "crescent", "rimeborn" => "tower", "barrowed" => "jagged", _ => g,
    };

    /// Dispatches a unit type to its figure, in its race's dress.
    static void Figure(Kit k, string type, Color team, RaceLook L, string lookName, bool withProps)
    {
        bool wild = lookName == "raider" || lookName == "thrall";
        Color cloth = L.cloth ?? Hex("#7a6a52");
        string id = L.id;
        using var _ = k.At(V(0, 0.08f, 0));
        Opt? o = null;
        switch (type)
        {
            case "warrior":
                o = new Opt { armour = wild ? cloth : L.leather, helm = wild ? "none" : "cap", weapon = "axe", shield = "round", tabard = !wild };
                if (id == "orcs") { o.bare = true; o.shield = "none"; o.weapon = "club"; o.bulk = 1.14f; o.size = 1.1f; }            // the Brute
                else if (id == "halflings") o.weapon = "pan";
                else if (id == "lizardfolk") o.weapon = "stoneclub";
                else if (id == "rimeborn") { o.weapon = "club"; o.shield = "none"; o.bulk = 1.16f; o.size = 1.08f; }               // the Rimehand
                else if (id == "barrowed") { o.bare = true; o.tabard = false; o.armour = Hex("#c9c4b0"); o.bulk = 0.86f; }            // the Risen
                break;
            case "swordsman":
                o = new Opt { armour = L.metalD, helm = "helm", weapon = "sword", shield = "kite", pauldrons = true };
                if (id == "lizardfolk") { o.bare = true; o.bulk = 1.26f; o.size = 1.14f; o.pauldrons = false; o.helm = "helm"; }         // the Saurian
                break;
            case "champion": o = new Opt { armour = L.metal, helm = "plume", weapon = id == "dwarves" ? "hammer" : "great", cape = true, pauldrons = true, bulk = 1.12f, size = 1.1f }; break;
            case "spearman":
                o = new Opt { armour = L.leather, helm = "cap", weapon = "spear", shield = "round" };
                if (id == "dwarves") { o.armour = L.metalD; o.helm = "helm"; o.pauldrons = true; o.bulk = 1.1f; }                     // the Ironbreaker
                else if (id == "halflings") { o.cape = true; o.lantern = true; }                                                      // the Bounder
                break;
            case "pikeman": o = new Opt { armour = L.metalD, helm = "kettle", weapon = "pike", pauldrons = true }; break;
            case "archer":
                o = new Opt { armour = L.tunic, helm = "none", weapon = "bow", quiver = true, legs = Hex("#5b4a3a"), bulk = 0.9f };
                if (id == "halflings") { o.weapon = "sling"; o.quiver = false; o.helm = "cap"; }                                      // the Slinger
                else if (id == "lizardfolk") { o.weapon = "javelin"; o.quiver = false; o.size = 0.86f; o.bulk = 0.78f; }               // the Skink skirmisher
                else if (id == "humans") o.helm = "cap";                                                                             // the Yeoman
                break;
            case "crossbowman":
                o = new Opt { armour = L.metalD, helm = "kettle", weapon = "xbow", shield = "pavise", quiver = true };
                if (id == "elves") { o.weapon = "bow"; o.shield = "none"; o.helm = "hood"; o.cape = true; o.leafcloak = true; o.armour = Hex("#3f6a3f"); }   // the Greenbow
                break;
            case "scout":
                o = new Opt { armour = Hex("#7a6a52"), helm = "hood", weapon = "staff", cape = true, pack = true, tabard = false, bulk = 0.9f };
                if (id == "elves") { o.weapon = "twin"; o.pack = false; o.armour = Hex("#4a7a4a"); o.bulk = 1f; }                    // the Warden
                else if (id == "darkelves") { o.weapon = "twin"; o.pack = false; o.armour = Hex("#2a2433"); }                        // the Shade
                else if (id == "drakkull") { o.weapon = "spyglass"; o.helm = "cap"; }                                                 // the Skywatcher
                break;
            case "ranger": o = new Opt { armour = Hex("#3f6a3f"), helm = "hood", weapon = "bow", cape = true, quiver = true, tabard = false, legs = Hex("#4a3a2a") }; break;
            case "builder": Builder(k, team, L); break;
            case "warlord": o = new Opt { armour = L.metal, helm = "crown", weapon = "banner", shield = "kite", cape = true, pauldrons = true, bulk = 1.15f, size = 1.22f + (1 - L.tall) * 0.35f }; break;
            case "pathfinder": o = new Opt { armour = Hex("#3f6a3f"), helm = "hat", weapon = "bow", cape = true, quiver = true, pack = true, size = 1.18f + (1 - L.tall) * 0.35f, legs = Hex("#4a3a2a") }; break;
            case "mage": Robed(k, team, L, 1f, 1, "flame"); break;
            case "pyromancer": Robed(k, team, L, 1.12f, 2, "flame"); break;
            case "cleric": Robed(k, team, L, 1f, 1, "life"); break;
            case "highpriest": Robed(k, team, L, 1.12f, 2, "life"); break;
            case "seer": Robed(k, team, L, 1f, 1, "sight"); break;
            case "oracle": Robed(k, team, L, 1.12f, 2, "sight"); break;
            case "warlock": Robed(k, team, L, 1f, 1, "shadow"); break;
            case "necromancer": Robed(k, team, L, 1.12f, 2, "shadow"); break;
            case "mirage": Mirage(k, L); break;
            // the races' own great units
            case "warbear": Warbear(k, team, L); break;
            case "bannerguard": BannerGuard(k, team, L); break;
            case "treant": Treant(k, team, L); break;
            case "runegolem": RuneGolem(k, team, L); break;
            case "wartroll": WarTroll(k, team, L); break;
            case "cavespider": Rider(k, team, L, false, "", () => CaveSpider(k, team)); break;
            case "boghydra": BogHydra(k, team, L); break;
            case "badgerriders": Rider(k, team, L, false, "outrider", () => Badger(k, team)); break;
            case "emberwyrmling": EmberWyrmling(k, team, L); break;
            case "bonecolossus": BoneColossus(k, team, L); break;
            case "archmage": Robed(k, team, L, 1.12f, 2); break;
            case "sage": Robed(k, team, L, 1.2f, 3); break;
            case "horseman": Rider(k, team, L, false); break;
            case "knight": Rider(k, team, L, true); break;
            case "outrider": Rider(k, team, L, false, "outrider"); break;
            case "horsearcher": Rider(k, team, L, false, "archer"); break;
            case "cataphract": Rider(k, team, L, true, "cataphract"); break;
            case "paladin": Rider(k, team, L, true, "paladin"); break;
            case "batteringram": Ram(k, team, L); break;
            case "siegetower": Tower(k, team, L); break;
            case "ballista": Ballista(k, team, L, false); break;
            case "scorpion": Ballista(k, team, L, true); break;
            case "bombard": ThunderRam(k, team, L); break;
            case "catapult": if (id == "dwarves") ThunderRam(k, team, L); else Catapult(k, team, L); break;
            case "trebuchet": Trebuchet(k, team, L); break;
            case "settler": Wagon(k, team, L); break;
            default: o = new Opt { weapon = "sword" }; break;
        }
        if (o != null) Humanoid(k, team, L, o);
    }
    /// The one who works a machine: a small figure of the owner's people beside it.
    static void Crew(Kit k, Color team, RaceLook L, Vector3 at)
    {
        using var _ = k.At(at, 25, 0.6f);
        Humanoid(k, team, L, new Opt { armour = L.leather, helm = "cap", weapon = "none", apron = true });
    }

    // ---------- heads and what is worn on them ----------
    static void Head(Kit k, RaceLook L, Vector3 c, float r, string helm, Color team)
    {
        var s = k.S; helm = HelmFor(L, helm);
        Color metal = L.metal, dark = L.metalD;
        if (GrimFig) GSkull(k, L, c, r); else s.Blob(c, V(r, r * 1.08f, r), L.skin, 7, 4, 0, 3);
        if (L.snout)
        {
            float sl = L.id == "drakkull" ? 1.6f : 1.95f;
            s.Rod(c + V(0, -0.01f, r * 0.5f), c + V(0, -0.035f, r * sl), r * 0.64f, r * 0.4f, L.skin, 5);
            s.Rod(c + V(0, -r * 0.3f, r * 0.5f), c + V(0, -r * 0.42f, r * sl * 0.92f), r * 0.4f, r * 0.26f, Pal.Lt(L.skin, 0.3f), 4);
            foreach (float sx in Sides) s.Blob(c + V(sx * r * 0.6f, r * 0.42f, r * 0.45f), V(r * 0.24f, r * 0.24f, r * 0.22f), Hex("#ffd84a"), 4, 2, 0, 5);
        }
        else if (!GrimFig) s.Blob(c + V(0, -0.01f, r * 0.95f), V(r * 0.3f, r * 0.26f, r * 0.3f), Pal.Dk(L.skin, 0.9f), 5, 3, 0, 4);
        if (L.eyes) foreach (float sx in Sides) k.G.Blob(c + V(sx * r * 0.42f, r * 0.2f, r * 0.82f), V(r * 0.2f, r * 0.16f, r * 0.16f), Hex("#c45aff"), 4, 2, 0, 5);
        if (L.id == "darkelves") foreach (float sx in Sides) k.G.Blob(c + V(sx * r * 0.4f, r * 0.18f, r * 0.86f), V(r * 0.14f, r * 0.1f, r * 0.1f), Hex("#ff5a8a"), 4, 2, 0, 5);
        if (L.id == "orcs" && !GrimFig) s.Box(c + V(0, -r * 0.62f, r * 0.3f), V(r * 1.5f, r * 0.62f, r * 1.4f), Pal.Dk(L.skin, 0.9f), 0.86f, 0.92f);
        if (L.beard) { s.Blob(c + V(0, -r * 1.0f, r * 0.75f), V(r * 1.2f, r * 1.35f, r * 0.72f), L.hair, 7, 4, 0.08f, 5); s.Frustum(c + V(0, -r * 3.1f, r * 0.98f), 0, r * 0.62f, r * 1.4f, 5, L.hair); foreach (float sx in Sides) s.Rod(c + V(sx * r * 0.8f, -r * 0.8f, r * 0.7f), c + V(sx * r * 0.95f, -r * 2.5f, r * 0.8f), r * 0.26f, r * 0.12f, Pal.Dk(L.hair, 0.85f), 4); }
        if (L.tusks) foreach (float sx in Sides) s.Rod(c + V(sx * r * 0.5f, -r * 0.6f, r * 0.95f), c + V(sx * r * 0.62f, r * 0.05f, r * 1.2f), r * 0.2f, 0, Pal.Ivory, 4);
        if (L.ears) foreach (float sx in Sides) s.Rod(c + V(sx * r * 0.9f, 0, 0), c + V(sx * r * 1.85f, r * 1.15f, -r * 0.35f), r * 0.26f, 0, L.skin, 4);
        if (L.id == "orcs") foreach (float sx in Sides) s.Rod(c + V(sx * r * 0.9f, r * 0.1f, 0), c + V(sx * r * 1.6f, r * 0.5f, -r * 0.2f), r * 0.24f, 0, L.skin, 4);
        if (L.horns) foreach (float sx in Sides) { s.Rod(c + V(sx * r * 0.6f, r * 0.7f, -r * 0.1f), c + V(sx * r * 1.1f, r * 1.5f, -r * 0.9f), r * 0.27f, r * 0.2f, L.hair, 4); s.Rod(c + V(sx * r * 1.1f, r * 1.5f, -r * 0.9f), c + V(sx * r * 1.0f, r * 2.3f, -r * 1.9f), r * 0.2f, 0, L.hair, 4); }
        var top = c + V(0, r * 0.25f, 0);
        void Rim(Color col, float w = 1.16f) => s.Frustum(top + V(0, -0.012f, 0), r * w, r * w, 0.025f, 8, col, 0, null, 1, 0);
        void Dome(Color col, float f = 1.12f) => s.Blob(top, V(r * f, r * 1.02f, r * f), col, 7, 3, 0, 6, null, true);
        void LongHair(float len = 2.4f) { s.Blob(c + V(0, r * 0.3f, -r * 0.25f), V(r * 1.1f, r * 0.95f, r * 1.05f), L.hair, 7, 4, 0.05f, 7); s.Box(c + V(0, -r * len * 0.5f, -r * 0.85f), V(r * 1.7f, r * len, r * 0.5f), L.hair, 1.1f, 1); }
        void HornPair(float w, float up, Color col, float th = 0.24f) { foreach (float sx in Sides) { s.Rod(c + V(sx * r * 0.9f, r * 0.5f, 0), c + V(sx * r * w, r * (0.5f + up * 0.45f), 0), r * th, r * th * 0.8f, col, 4); s.Rod(c + V(sx * r * w, r * (0.5f + up * 0.45f), 0), c + V(sx * r * (w + 0.25f), r * (0.5f + up), r * 0.15f), r * th * 0.8f, 0, col, 4); } }
        void Fin(Color col, float h, float len) { for (int q = 0; q < 3; q++) { float z0 = r * (0.7f - q * len / 3), z1 = r * (0.7f - (q + 1) * len / 3); s.Tri2(c + V(0, r * 0.9f, z0), c + V(0, r * (1.0f + h * (0.7f + 0.15f * q)), (z0 + z1) / 2 - r * 0.2f), c + V(0, r * (0.85f - 0.2f * q), z1), col); } }
        void CrownPoints(float y) { s.Frustum(c + V(0, y, 0), r * 0.9f, r * 1.02f, r * 0.45f, 8, Pal.Gold, 0, null, 1, 0); for (int q = 0; q < 5; q++) { float a = q * Mathf.Tau / 5 + 0.3f; s.Frustum(c + V(Mathf.Cos(a) * r * 0.95f, y + r * 0.4f, Mathf.Sin(a) * r * 0.95f), r * 0.2f, 0, r * 0.5f, 4, Pal.Gold); } }
        switch (helm)
        {
            case "cap": Dome(L.leather, 1.1f); Rim(dark, 1.14f); break;
            case "helm": Dome(metal); s.Box(c + V(0, 0, r * 0.98f), V(r * 0.3f, r * 1.1f, 0.02f), metal); Rim(Pal.Gold); break;
            case "plume":
            case "crown":
                s.Blob(c, V(r * 1.14f, r * 1.2f, r * 1.14f), metal, 7, 4, 0, 6); s.Box(c + V(0, r * 0.1f, r * 1.05f), V(r * 1.1f, r * 0.22f, 0.02f), Pal.Dark);
                if (helm == "plume") { s.Rod(c + V(0, r * 1.1f, -0.01f), c + V(0, r * 2.2f, -r * 0.9f), r * 0.4f, r * 0.25f, team, 5); s.Blob(c + V(0, r * 2.1f, -r * 1.1f), V(r * 0.45f, r * 0.7f, r * 0.8f), team, 5, 3, 0.1f, 3); }
                else CrownPoints(r * 0.95f);
                break;
            case "kettle": Dome(metal, 1.1f); s.Frustum(top + V(0, -0.015f, 0), r * 1.75f, r * 1.2f, 0.03f, 9, dark); break;
            case "hood":
                s.Blob(c + V(0, r * 0.12f, -r * 0.2f), V(r * 1.22f, r * 1.22f, r * 1.2f), team, 7, 4, 0.04f, 6); s.Rod(c + V(0, r * 1.0f, -r * 0.5f), c + V(0, r * 1.25f, -r * 1.5f), r * 0.5f, 0, team, 5);
                if (L.id == "darkelves") s.Box(c + V(0, -r * 0.35f, r * 0.8f), V(r * 1.3f, r * 0.7f, r * 0.5f), Pal.Dark);
                break;
            case "hat":
                s.Frustum(c + V(0, r * 0.55f, 0), r * 1.9f, r * 1.8f, 0.02f, 9, Hex("#5a4a2a")); s.Frustum(c + V(0, r * 0.6f, 0), r * 1.0f, r * 0.7f, r * 0.9f, 7, Hex("#6a5a36"));
                s.Rod(c + V(r * 0.8f, r * 0.9f, 0), c + V(r * 1.5f, r * 2.6f, -r * 0.6f), r * 0.2f, 0, team, 4);
                break;
            // elves
            case "circlet": LongHair(); s.Frustum(c + V(0, r * 0.42f, 0), r * 1.08f, r * 1.08f, 0.022f, 8, team, 0, null, 1, 0); s.Blob(c + V(0, r * 0.5f, r * 1.02f), V(r * 0.16f, r * 0.2f, r * 0.1f), Pal.Gold, 4, 3, 0, 2); break;
            case "leaf":
            case "leafplume":
                Dome(metal, 1.1f); s.Rod(c + V(0, r * 0.9f, r * 0.1f), c + V(0, r * 2.5f, -r * 1.1f), r * 0.62f, 0, metal, 5); Rim(Pal.Gold, 1.14f);
                foreach (float sx in Sides) s.Box(c + V(sx * r * 0.95f, -r * 0.3f, r * 0.3f), V(0.016f, r * 1.0f, r * 0.7f), metal);
                s.Box(c + V(0, -r * 0.8f, -r * 0.85f), V(r * 1.4f, r * 1.4f, r * 0.4f), L.hair, 1.1f, 1);
                if (helm == "leafplume") { s.Rod(c + V(0, r * 2.4f, -r * 1.0f), c + V(0, r * 0.4f, -r * 2.5f), r * 0.34f, r * 0.08f, team, 5); }
                break;
            case "antlers":
                LongHair(2.8f); s.Frustum(c + V(0, r * 0.45f, 0), r * 1.1f, r * 1.12f, r * 0.3f, 8, Pal.Gold, 0, null, 1, 0); k.G.Blob(c + V(0, r * 0.62f, r * 1.05f), V(r * 0.18f, r * 0.2f, r * 0.1f), Hex("#7fe8a0"), 4, 3, 0, 2);
                foreach (float sx in Sides)
                {
                    var a = c + V(sx * r * 0.7f, r * 0.7f, 0); var b = c + V(sx * r * 1.6f, r * 2.0f, -r * 0.2f); var d = c + V(sx * r * 1.5f, r * 3.1f, -r * 0.1f);
                    s.Rod(a, b, r * 0.2f, r * 0.15f, Pal.Ivory, 4); s.Rod(b, d, r * 0.15f, 0, Pal.Ivory, 4); s.Rod(b, b + V(sx * r * 0.9f, r * 0.7f, r * 0.2f), r * 0.13f, 0, Pal.Ivory, 3); s.Rod(a.Lerp(b, 0.5f), a.Lerp(b, 0.5f) + V(sx * r * 0.3f, r * 0.9f, r * 0.5f), r * 0.12f, 0, Pal.Ivory, 3);
                }
                break;
            // dwarves
            case "hornedcap": Dome(L.leather, 1.12f); Rim(dark, 1.16f); HornPair(1.5f, 1.3f, Pal.Ivory); break;
            case "horned": Dome(metal, 1.14f); Rim(Pal.Gold, 1.18f); s.Box(c + V(0, -r * 0.05f, r * 1.0f), V(r * 0.3f, r * 1.2f, 0.024f), metal); HornPair(1.6f, 1.5f, Pal.Ivory, 0.28f); break;
            case "winged":
                s.Blob(c, V(r * 1.14f, r * 1.2f, r * 1.14f), metal, 7, 4, 0, 6); s.Box(c + V(0, r * 0.1f, r * 1.05f), V(r * 1.1f, r * 0.2f, 0.02f), Pal.Dark); Rim(Pal.Gold, 1.2f);
                foreach (float sx in Sides) for (int q = 0; q < 3; q++) s.Tri2(c + V(sx * r * 1.0f, r * 0.3f, 0), c + V(sx * r * 1.1f, r * 0.9f, -r * 0.2f), c + V(sx * r * (1.5f + 0.25f * q), r * (2.3f - 0.5f * q), -r * (0.5f + 0.4f * q)), q == 1 ? Pal.Lt(Pal.Gold, 0.3f) : Pal.Gold);
                s.Blob(c + V(0, r * 1.4f, -r * 0.2f), V(r * 0.35f, r * 0.5f, r * 0.5f), team, 5, 3, 0.1f, 3);
                break;
            case "crownhelm": s.Blob(c, V(r * 1.14f, r * 1.2f, r * 1.14f), metal, 7, 4, 0, 6); s.Box(c + V(0, r * 0.1f, r * 1.05f), V(r * 1.1f, r * 0.2f, 0.02f), Pal.Dark); CrownPoints(r * 0.9f); HornPair(1.7f, 1.6f, Pal.Gold, 0.26f); break;
            // orcs
            case "topknot": s.Frustum(c + V(0, r * 0.75f, -r * 0.1f), r * 0.5f, r * 0.42f, r * 0.3f, 6, team, 0, null, 1, 0); s.Rod(c + V(0, r * 1.0f, -r * 0.1f), c + V(0, r * 2.2f, -r * 0.7f), r * 0.36f, r * 0.16f, L.hair, 5); s.Blob(c + V(0, r * 2.1f, -r * 1.0f), V(r * 0.3f, r * 0.5f, r * 0.55f), L.hair, 5, 3, 0.15f, 3); break;
            case "spike": Dome(dark, 1.14f); Rim(metal, 1.2f); s.Rod(c + V(0, r * 1.1f, 0), c + V(0, r * 2.5f, 0), r * 0.26f, 0, metal, 4); foreach (float sx in Sides) s.Box(c + V(sx * r * 0.98f, -r * 0.3f, r * 0.25f), V(0.02f, r * 0.9f, r * 0.8f), dark); break;
            case "bullhorns":
                s.Blob(c, V(r * 1.16f, r * 1.2f, r * 1.16f), dark, 7, 4, 0, 6); s.Box(c + V(0, r * 0.1f, r * 1.07f), V(r * 1.1f, r * 0.22f, 0.02f), Pal.Dark);
                foreach (float sx in Sides) { s.Rod(c + V(sx * r * 0.9f, r * 0.6f, 0), c + V(sx * r * 2.1f, r * 0.8f, r * 0.2f), r * 0.34f, r * 0.26f, Pal.Ivory, 5); s.Rod(c + V(sx * r * 2.1f, r * 0.8f, r * 0.2f), c + V(sx * r * 2.5f, r * 2.1f, r * 0.5f), r * 0.26f, 0, Pal.Ivory, 5); }
                s.Box(c + V(0, r * 1.5f, -r * 0.2f), V(r * 0.2f, r * 0.9f, r * 1.9f), team, 1, 0.7f);
                break;
            case "skull":
                s.Blob(c + V(0, r * 0.35f, r * 0.1f), V(r * 1.2f, r * 1.0f, r * 1.25f), Pal.Ivory, 7, 3, 0.05f, 6, null, true); s.Rod(c + V(0, r * 0.6f, r * 0.8f), c + V(0, r * 0.15f, r * 2.0f), r * 0.6f, r * 0.34f, Pal.Ivory, 5);
                foreach (float sx in Sides) { s.Rod(c + V(sx * r * 0.9f, r * 0.9f, 0), c + V(sx * r * 2.0f, r * 1.5f, -r * 0.2f), r * 0.32f, r * 0.24f, Pal.Dk(Pal.Ivory, 0.8f), 5); s.Rod(c + V(sx * r * 2.0f, r * 1.5f, -r * 0.2f), c + V(sx * r * 1.7f, r * 2.9f, 0), r * 0.24f, 0, Pal.Dk(Pal.Ivory, 0.8f), 5); s.Box(c + V(sx * r * 0.45f, r * 0.75f, r * 1.2f), V(r * 0.3f, r * 0.26f, 0.02f), Pal.Dark); }
                s.Frustum(c + V(0, r * 0.25f, 0), r * 1.2f, r * 1.2f, r * 0.2f, 8, Pal.Gold, 0, null, 1, 0); s.Box(c + V(0, r * 1.5f, -r * 0.5f), V(r * 0.2f, r * 0.9f, r * 1.4f), team, 1, 0.6f);
                break;
            // dark elves
            case "tiara": LongHair(2.8f); s.Frustum(c + V(0, r * 0.45f, 0), r * 1.08f, r * 1.08f, 0.022f, 8, Hex("#cfc8e0"), 0, null, 1, 0); k.G.Blob(c + V(0, r * 0.55f, r * 1.02f), V(r * 0.16f, r * 0.2f, r * 0.1f), Hex("#c45aff"), 4, 3, 0, 2); break;
            case "spire":
            case "spireplume":
            case "spirecrown":
                Dome(dark, 1.12f); s.Frustum(c + V(0, r * 0.9f, 0), r * 0.8f, 0, r * (helm == "spirecrown" ? 1.8f : 2.4f), 6, dark);
                s.Tri2(c + V(0, r * 0.6f, r * 1.1f), c + V(0, r * 2.6f, r * 0.3f), c + V(0, r * 0.9f, -r * 1.2f), Hex("#cfc8e0"));
                foreach (float sx in Sides) s.Tri2(c + V(sx * r * 1.0f, r * 0.2f, r * 0.7f), c + V(sx * r * 1.0f, -r * 0.9f, r * 0.5f), c + V(sx * r * 1.0f, r * 0.2f, -r * 0.4f), dark);
                s.Box(c + V(0, -r * 0.9f, -r * 0.85f), V(r * 1.4f, r * 1.6f, r * 0.4f), L.hair, 1.1f, 1);
                if (helm == "spireplume") s.Rod(c + V(0, r * 3.0f, 0), c + V(0, r * 0.2f, -r * 2.3f), r * 0.34f, r * 0.08f, team, 5);
                if (helm == "spirecrown") { for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6; s.Frustum(c + V(Mathf.Cos(a) * r * 1.0f, r * 0.7f, Mathf.Sin(a) * r * 1.0f), r * 0.2f, 0, r * 1.5f, 4, q % 2 == 0 ? Pal.Gold : dark); } k.G.Blob(c + V(0, r * 3.0f, 0), V(r * 0.3f, r * 0.4f, r * 0.3f), Hex("#c45aff"), 5, 3, 0, 2); }
                break;
            // lizardfolk
            case "fin": Fin(L.hair, 1.1f, 2.0f); s.Frustum(c + V(0, -r * 0.95f, 0), r * 0.75f, r * 0.9f, r * 0.3f, 7, team, 0, null, 1, 0); break;
            case "bone":
                s.Blob(top + V(0, 0, r * 0.1f), V(r * 1.18f, r * 1.0f, r * 1.22f), Pal.Ivory, 7, 3, 0.05f, 6, null, true); s.Box(c + V(0, r * 0.55f, r * 1.2f), V(r * 1.3f, r * 0.3f, r * 0.5f), Pal.Ivory);
                foreach (float sx in Sides) s.Rod(c + V(sx * r * 0.8f, r * 0.9f, -r * 0.2f), c + V(sx * r * 1.3f, r * 1.9f, -r * 0.8f), r * 0.24f, 0, Pal.Ivory, 4);
                Fin(L.hair, 1.3f, 1.6f);
                break;
            case "feathers":
            case "sun":
            {
                bool sun = helm == "sun"; int n = sun ? 9 : 7; float len = sun ? 3.0f : 2.4f;
                s.Frustum(c + V(0, r * 0.4f, 0), r * 1.1f, r * 1.12f, r * 0.3f, 8, Pal.Gold, 0, null, 1, 0);
                if (sun) using (k.Rot(c + V(0, r * 1.2f, -r * 1.0f), 90, 0, 0)) s.Frustum(V(0, 0, 0), r * 1.5f, r * 1.5f, 0.02f, 10, Pal.Gold);
                for (int q = 0; q < n; q++)
                {
                    float a = Mathf.Pi * (0.08f + 0.84f * q / (n - 1)); var d = V(Mathf.Cos(a), Mathf.Sin(a), -0.35f);
                    var b = c + V(d.X * r * 0.9f, r * 0.5f + d.Y * r * 0.3f, -r * 0.5f);
                    s.Tri2(b + V(-d.Y * r * 0.25f, d.X * r * 0.25f, 0), b + V(d.Y * r * 0.25f, -d.X * r * 0.25f, 0), b + d * r * len, q % 2 == 0 ? team : L.hair);
                }
                break;
            }
            // halflings
            case "feathercap": s.Blob(c + V(0, r * 0.4f, -r * 0.15f), V(r * 1.2f, r * 0.75f, r * 1.25f), team, 7, 3, 0.05f, 6, null, true); s.Blob(c + V(0, r * 0.1f, -r * 0.3f), V(r * 1.12f, r * 0.9f, r * 1.0f), L.hair, 7, 3, 0.12f, 7); s.Rod(c + V(r * 0.7f, r * 0.7f, 0), c + V(r * 1.0f, r * 2.3f, -r * 0.9f), r * 0.2f, 0, Pal.Ivory, 4); break;
            case "pot":
            case "potplume":
            case "potcrown":
                s.Frustum(c + V(0, r * 0.2f, 0), r * 1.2f, r * 1.12f, r * 1.0f, 8, metal, 0, Pal.Lt(metal, 0.2f)); s.Frustum(c + V(0, r * 0.2f, 0), r * 1.3f, r * 1.3f, 0.02f, 8, Pal.Dk(metal, 0.8f), 0, null, 1, 0);
                s.Rod(c + V(-r * 1.1f, r * 0.9f, 0), c + V(-r * 2.3f, r * 1.0f, 0), r * 0.16f, Pal.DWood, 4); s.Blob(c + V(0, -r * 0.1f, -r * 0.3f), V(r * 1.1f, r * 0.7f, r * 1.0f), L.hair, 7, 3, 0.12f, 7);
                if (helm == "potplume") s.Blob(c + V(0, r * 1.5f, 0), V(r * 0.4f, r * 0.6f, r * 0.4f), team, 5, 3, 0.15f, 3);
                if (helm == "potcrown") { CrownPoints(r * 1.2f); s.Rod(c + V(r * 0.5f, r * 1.4f, 0), c + V(r * 1.0f, r * 3.2f, -r * 0.8f), r * 0.24f, 0, team, 4); }
                break;
            // drakkull
            case "band": s.Frustum(c + V(0, r * 0.42f, 0), r * 1.06f, r * 1.06f, 0.03f, 8, team, 0, null, 1, 0); Fin(Hex("#c2361c"), 0.7f, 1.6f); break;
            case "crest":
            case "crestplume":
            case "crestcrown":
                Dome(helm == "crestcrown" ? Pal.Gold : dark, 1.14f); Rim(helm == "crest" ? metal : Pal.Gold, 1.2f); s.Box(c + V(0, r * 0.2f, r * 1.0f), V(r * 0.3f, r * 0.8f, 0.024f), dark);
                Fin(helm == "crest" ? Hex("#b8402a") : team, helm == "crest" ? 1.3f : 2.0f, 2.2f);
                break;
            default:
                if (!L.snout) s.Blob(c + V(0, r * 0.3f, -r * 0.25f), V(r * 1.1f, r * 0.95f, r * 1.05f), L.hair, 7, 4, L.id == "halflings" ? 0.14f : 0.05f, 7);
                if (L.ears && !L.beard) s.Box(c + V(0, -r * 1.2f, -r * 0.85f), V(r * 1.7f, r * 2.4f, r * 0.5f), L.hair, 1.1f, 1);
                break;
        }
    }

    // ---------- weapons and shields ----------
    /// A blade along +Y from the hand, in the race's make.
    static void Blade(Kit k, RaceLook L, float len, float w, bool great = false)
    {
        var s = k.S; var steel = Pal.Lt(Pal.Steel, 0.25f);
        void Hilt(Color col, float span = 3.6f) { s.Box(V(0, 0.09f, 0), V(w * span, 0.028f, 0.03f), col); s.Rod(V(0, -0.02f - (great ? 0.08f : 0), 0), V(0, 0.09f, 0), 0.016f, L.leather); s.Blob(V(0, -0.03f - (great ? 0.08f : 0), 0), V(0.024f, 0.024f, 0.024f), col, 4, 3, 0, 1); }
        switch (L.id)
        {
            case "elves":
            {
                // a long curved blade, pale
                Hilt(Pal.Gold, 2.4f); var c0 = Hex("#eef3e2"); Vector3 p = V(0, 0.1f, 0);
                for (int q = 0; q < 4; q++) { float t1 = (q + 1) / 4f; var n = V(-0.16f * len * t1 * t1, 0.1f + len * 0.92f * t1, 0); float ww = w * (1.15f - 0.28f * q); s.Quad2(p + V(-ww / 2, 0, 0), p + V(ww / 2, 0, 0), n + V(ww * 0.36f, 0, 0), n + V(-ww * 0.36f, 0, 0), c0); p = n; }
                break;
            }
            case "dwarves": s.Box(V(0, len * 0.46f, 0), V(w * 1.7f, len * 0.72f, 0.018f), steel, 0.7f, 1); Hilt(Pal.Gold, 4.4f); break;
            case "orcs":
                // a cleaver: a slab of dark iron with a notched back
                Hilt(L.metalD, 2.0f); s.Box(V(w * 0.9f, len * 0.5f, 0), V(w * 3.0f, len * 0.78f, 0.02f), L.metal, 1.25f, 1); s.Box(V(w * 2.5f, len * 0.5f, 0), V(w * 0.5f, len * 0.74f, 0.012f), Pal.Lt(L.metal, 0.4f), 1.3f, 1);
                s.Tri2(V(-w * 0.6f, len * 0.6f, 0), V(-w * 1.6f, len * 0.75f, 0), V(-w * 0.6f, len * 0.86f, 0), L.metalD);
                break;
            case "darkelves":
                Hilt(Hex("#cfc8e0"), 3.0f); s.Box(V(0, len * 0.58f, 0), V(w * 0.8f, len * 0.94f, 0.014f), Hex("#3a3048"), 0.15f, 1); k.G.Box(V(0, len * 0.5f, 0.009f), V(w * 0.16f, len * 0.7f, 0.004f), Hex("#c45aff")); k.G.Box(V(0, len * 0.5f, -0.009f), V(w * 0.16f, len * 0.7f, 0.004f), Hex("#c45aff"));
                foreach (float sx in Sides) s.Tri2(V(sx * w * 0.4f, len * 0.3f, 0), V(sx * w * 1.5f, len * 0.42f, 0), V(sx * w * 0.4f, len * 0.5f, 0), Hex("#3a3048"));
                break;
            case "lizardfolk":
                // a toothed war club: a wooden paddle edged with black glass
                s.Rod(V(0, -0.03f, 0), V(0, 0.14f, 0), 0.018f, L.leather); s.Box(V(0, len * 0.56f, 0), V(w * 2.0f, len * 0.84f, 0.024f), Pal.LWood, 1.15f, 1);
                for (int q = 0; q < 4; q++) foreach (float sx in Sides) s.Tri2(V(sx * w * 1.0f, len * (0.24f + 0.19f * q), 0), V(sx * w * 2.0f, len * (0.31f + 0.19f * q), 0), V(sx * w * 1.05f, len * (0.4f + 0.19f * q), 0), Hex("#23252e"));
                break;
            case "halflings": s.Box(V(0, len * 0.42f, 0), V(w * 1.2f, len * 0.64f, 0.014f), steel, 0.3f, 1); Hilt(L.metal, 3.2f); break;
            case "drakkull":
            {
                // a flame blade: it wavers from side to side
                Hilt(Hex("#b8402a"), 3.4f); Vector3 p = V(0, 0.1f, 0);
                for (int q = 0; q < 5; q++) { var n = V((q % 2 == 0 ? 1 : -1) * w * 0.55f * (q == 4 ? 0 : 1), 0.1f + len * 0.92f * (q + 1) / 5f, 0); float w0 = w * (1.2f - 0.2f * q), w1 = q == 4 ? 0 : w * (1.0f - 0.2f * q); s.Quad2(p + V(-w0 / 2, 0, 0), p + V(w0 / 2, 0, 0), n + V(w1 / 2, 0, 0), n + V(-w1 / 2, 0, 0), q % 2 == 0 ? steel : Pal.Steel); p = n; }
                if (great) { k.G.Box(V(0, len * 0.45f, 0.012f), V(w * 0.2f, len * 0.6f, 0.004f), Hex("#ff8a2a")); k.G.Box(V(0, len * 0.45f, -0.012f), V(w * 0.2f, len * 0.6f, 0.004f), Hex("#ff8a2a")); }
                break;
            }
            default: s.Box(V(0, len * 0.56f, 0), V(w, len * 0.9f, 0.014f), steel, 0.3f, 1); Hilt(Pal.Gold); break;
        }
    }
    /// The head of a spear or pike, at the top of its shaft.
    static void Tip(Kit k, RaceLook L, Vector3 b, bool pike, Color team)
    {
        var s = k.S;
        switch (L.id)
        {
            case "elves": s.Tri2(b + V(-0.035f, 0.02f, 0), b + V(0.035f, 0.02f, 0), b + V(0, 0.24f, 0), Hex("#eef3e2")); s.Tri2(b + V(0, 0.02f, -0.02f), b + V(0, 0.02f, 0.02f), b + V(0, 0.24f, 0), L.metal); s.Tri2(b, b + V(0.02f, -0.1f, 0), b + V(0.16f, -0.16f, 0.02f), team); break;
            case "dwarves":
                // a halberd: an axe blade under the point
                s.Rod(b, b + V(0, 0.16f, 0), 0.03f, 0, Pal.Steel, 4);
                s.Quad2(b + V(0.012f, -0.02f, 0), b + V(0.012f, -0.2f, 0), b + V(0.16f, -0.26f, 0), b + V(0.16f, 0.04f, 0), Pal.Lt(Pal.Steel, 0.2f)); s.Tri2(b + V(-0.012f, -0.06f, 0), b + V(-0.1f, -0.11f, 0), b + V(-0.012f, -0.16f, 0), Pal.Steel);
                break;
            case "orcs": s.Rod(b, b + V(0, 0.17f, 0), 0.04f, 0, L.metal, 4); foreach (float sx in Sides) s.Rod(b + V(0, 0.02f, 0), b + V(sx * 0.09f, -0.06f, 0), 0.02f, 0, L.metal, 3); s.Rod(b + V(-0.06f, -0.09f, 0), b + V(0.06f, -0.09f, 0), 0.014f, Pal.Ivory, 3); break;
            case "darkelves": s.Quad2(b + V(-0.01f, -0.04f, 0), b + V(0.07f, 0.0f, 0), b + V(0.045f, 0.2f, 0), b + V(-0.02f, 0.3f, 0), Hex("#3a3048")); s.Tri2(b + V(0.07f, 0, 0), b + V(0.13f, 0.06f, 0), b + V(0.05f, 0.1f, 0), Hex("#cfc8e0")); break;
            case "lizardfolk": s.Tri2(b + V(-0.04f, 0, 0), b + V(0.04f, 0, 0), b + V(0, 0.2f, 0), Hex("#23252e")); s.Tri2(b + V(0, 0, -0.03f), b + V(0, 0, 0.03f), b + V(0, 0.2f, 0), Hex("#3a3d4a")); foreach (float sx in Sides) s.Tri2(b + V(0, -0.02f, 0), b + V(sx * 0.1f, -0.1f, 0), b + V(0, -0.14f, 0), sx > 0 ? team : L.hair); break;
            case "halflings":
                if (pike) { s.Rod(b + V(-0.07f, 0, 0), b + V(0.07f, 0, 0), 0.012f, Pal.DSteel, 3); foreach (float x in new[] { -0.07f, 0f, 0.07f }) s.Rod(b + V(x, 0, 0), b + V(x, 0.18f, 0), 0.012f, 0, Pal.DSteel, 3); }
                else s.Rod(b, b + V(0, 0.12f, 0), 0.03f, 0, Pal.Steel, 4);
                break;
            case "drakkull": s.Rod(b, b + V(0, 0.2f, 0), 0.03f, 0, Pal.Steel, 4); foreach (float sx in Sides) { s.Rod(b + V(0, 0.0f, 0), b + V(sx * 0.07f, 0.06f, 0), 0.014f, L.metal, 3); s.Rod(b + V(sx * 0.07f, 0.06f, 0), b + V(sx * 0.06f, 0.17f, 0), 0.016f, 0, Pal.Steel, 3); } s.Tri2(b + V(0, -0.02f, 0), b + V(0.14f, -0.07f, 0.01f), b + V(0, -0.14f, 0), Hex("#b8402a")); break;
            default: s.Rod(b, b + V(0, 0.13f, 0), 0.034f, 0, Pal.Steel, 4); break;
        }
    }
    /// A shield lying in its own frame (its face toward +Y), of the race's shape.
    static void Shield(Kit k, RaceLook L, string kind, Color team, float sz = 1)
    {
        var s = k.S; kind = ShieldFor(L, kind);
        using var _ = k.At(V(0, 0, 0), 0, sz);
        switch (kind)
        {
            case "round": s.Frustum(V(0, 0, 0), 0.17f, 0.17f, 0.03f, 10, Pal.Steel); s.Frustum(V(0, 0.03f, 0), 0.145f, 0.13f, 0.015f, 10, team); s.Blob(V(0, 0.05f, 0), V(0.045f, 0.035f, 0.045f), Pal.Gold, 6, 3, 0, 7); break;
            case "kite": s.Frustum(V(0, 0, 0), 0.15f, 0.15f, 0.028f, 6, Pal.Steel, Mathf.Pi / 6, null, 1.5f); s.Frustum(V(0, 0.028f, 0), 0.125f, 0.11f, 0.014f, 6, team, Mathf.Pi / 6, null, 1.5f); s.Box(V(0, 0.045f, 0), V(0.04f, 0.012f, 0.26f), Pal.Gold); break;
            case "leaf": s.Frustum(V(0, 0, 0), 0.13f, 0.13f, 0.024f, 4, Pal.Gold, 0, null, 2.0f); s.Frustum(V(0, 0.024f, 0), 0.105f, 0.09f, 0.014f, 4, team, 0, null, 2.0f); s.Box(V(0, 0.04f, 0), V(0.016f, 0.012f, 0.36f), Pal.Gold); break;
            case "tower": s.Box(V(0, 0.015f, 0), V(0.27f, 0.03f, 0.38f), L.metalD); s.Box(V(0, 0.035f, 0), V(0.22f, 0.014f, 0.33f), team); s.Frustum(V(0, 0.04f, 0), 0.07f, 0.06f, 0.016f, 4, Pal.Gold); foreach (float sx in Sides) foreach (float sz2 in Sides) s.Blob(V(sx * 0.095f, 0.04f, sz2 * 0.15f), V(0.018f, 0.014f, 0.018f), Pal.Gold, 4, 2, 0, 1); break;
            case "jagged":
                s.Frustum(V(0, 0, 0), 0.18f, 0.18f, 0.03f, 7, L.wood, 0.3f); s.Frustum(V(0, 0.03f, 0), 0.13f, 0.12f, 0.012f, 7, team, 0.3f);
                for (int q = 0; q < 7; q++) { float a = 0.3f + Mathf.Tau * (q + 0.5f) / 7; s.Frustum(V(Mathf.Cos(a) * 0.15f, 0.03f, Mathf.Sin(a) * 0.15f), 0.022f, 0, 0.07f, 4, L.metal); }
                s.Frustum(V(0, 0.04f, 0), 0.04f, 0, 0.09f, 5, L.metal);
                break;
            case "crescent": s.Frustum(V(0, 0, 0), 0.17f, 0.17f, 0.024f, 3, Hex("#cfc8e0"), Mathf.Pi / 2, null, 1.5f); s.Frustum(V(0, 0.024f, 0), 0.135f, 0.12f, 0.014f, 3, team, Mathf.Pi / 2, null, 1.5f); k.G.Blob(V(0, 0.045f, -0.03f), V(0.03f, 0.02f, 0.03f), Hex("#c45aff"), 5, 2, 0, 2); break;
            case "shell": s.Blob(V(0, 0.0f, 0), V(0.17f, 0.085f, 0.2f), Hex("#6a7a3a"), 7, 3, 0.04f, 4, Hex("#8a9a4a"), true); s.Frustum(V(0, 0, 0), 0.185f, 0.185f, 0.022f, 8, team, 0, null, 1.18f); s.Blob(V(0, 0.07f, 0), V(0.05f, 0.03f, 0.06f), Pal.Gold, 5, 2, 0, 5, null, true); break;
            case "lid": s.Frustum(V(0, 0, 0), 0.14f, 0.14f, 0.02f, 10, L.metal); s.Frustum(V(0, 0.02f, 0), 0.115f, 0.07f, 0.03f, 10, team); s.Frustum(V(0, 0.05f, 0), 0.03f, 0.035f, 0.035f, 6, Pal.DWood); break;
            case "scale": s.Frustum(V(0, 0, 0), 0.165f, 0.165f, 0.026f, 6, Hex("#b8402a"), 0, null, 1.25f); s.Frustum(V(0, 0.026f, 0), 0.13f, 0.11f, 0.016f, 6, team, 0, null, 1.25f); s.Frustum(V(0, 0.04f, 0), 0.035f, 0, 0.1f, 4, L.hair); break;
        }
    }

    // ---------- people ----------
    /// A standing figure with the weapons and dress the options ask for.
    static void Humanoid(Kit k, Color team, RaceLook L, Opt o)
    {
        using var _ = k.At(V(0, 0, 0), 0, o.size);
        var s = k.S; float H = L.tall, W = L.wide * o.bulk;
        float lh = (GrimFig ? 0.37f : 0.3f) * H * L.legs, th = (GrimFig ? 0.32f : 0.3f) * H * L.torso, tw = (GrimFig ? 0.235f : 0.25f) * W, td = 0.15f * W, sy = lh + th - 0.03f;
        Color armour = o.bare ? L.skin : o.armour;
        // (for the shader that moves the figure: the legs swing at the hip, everything above leans and bobs about it)
        var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        bool metal = IsMetal(L, armour) && !o.bare;
        if (GrimFig) { GLegs(k, L, o, hip, lh, tw, td, metal); GTorso(k, L, o, armour, team, lh, th, tw, td, sy, metal); }
        else
        {
        // legs and boots
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * tw * 0.26f, lh, 0));
            s.BoxB(V(sx * tw * 0.26f, 0, 0), V(tw * 0.36f, lh + 0.02f, td * 0.62f), L.snout ? L.skin : o.legs);
            s.BoxB(V(sx * tw * 0.26f, 0, 0.012f), V(tw * 0.42f, lh * 0.38f, td * (L.barefoot ? 1.0f : 0.8f)), L.barefoot ? L.skin : L.leather);
        }
        // body
        s.BoxB(V(0, lh, 0), V(tw, th, td), armour, 1.1f + (L.hunch ? 0.12f : 0), 1f);
        if (o.bare) { s.Box(V(0, lh + th * 0.5f, td * 0.5f), V(tw * 0.7f, th * 0.7f, 0.02f), Pal.Lt(L.skin, 0.22f)); foreach (float sx in Sides) s.Rod(V(sx * tw * 0.5f, sy + 0.03f, td * 0.3f), V(-sx * tw * 0.4f, lh + 0.05f, td * 0.56f), 0.014f, L.leather, 3); }
        s.Box(V(0, lh + 0.03f, 0), V(tw * 1.06f, 0.04f, td * 1.08f), L.leather);
        s.Box(V(0, lh + 0.03f, td * 0.56f), V(0.05f, 0.05f, 0.02f), Pal.Gold);
        if (o.bare) s.Box(V(0, lh - 0.03f, td * 0.54f), V(tw * 0.55f, lh * 0.55f, 0.02f), team);
        else if (o.tabard) s.Box(V(0, lh + th * 0.42f, td * 0.53f), V(tw * 0.5f, th * 0.9f, 0.02f), team);
        if (o.apron) s.Box(V(0, lh + th * 0.2f, td * 0.53f), V(tw * 0.7f, th * 1.1f, 0.02f), L.leather);
        }
        using (k.Part(Rg.Cape, V(0, sy - 0.02f, -td * 0.6f)))
        if (L.wings)
        {
            // folded wings in place of a cloak (spread wider on those who would wear one)
            float sp = o.cape ? 1.5f : 1f; var mem = o.cape ? team : Hex("#c2361c");
            foreach (float sx in Sides)
            {
                Vector3 a = V(sx * tw * 0.25f, sy - 0.02f, -td * 0.55f), b = V(sx * tw * (0.9f + 0.7f * sp), sy + 0.26f * H * sp, -td * 1.5f), c2 = V(sx * tw * (0.7f + 0.5f * sp), lh * 0.5f, -td * 1.6f), d = V(sx * tw * 0.2f, lh + 0.04f, -td * 0.7f);
                s.Rod(a, b, 0.016f, 0.01f, L.skin, 3); s.Tri2(a, b, c2, mem); s.Tri2(a, c2, d, Pal.Dk(mem, 0.82f));
            }
        }
        else if (o.cape && GrimFig)
        {
            GCape(k, lh, th, tw, td, sy, o.leafcloak ? Hex("#3f6a3f") : team, o.helm != "hood");
            if (o.leafcloak) for (int q = 0; q < 9; q++) s.Blob(V((MB.Hash(q, 1, 3) - 0.5f) * tw * 1.5f, lh * 0.4f + (sy - lh * 0.4f) * MB.Hash(q, 2, 3), -td * 0.95f), V(0.05f, 0.045f, 0.03f), q % 2 == 0 ? Hex("#4a7a3a") : Hex("#5e8a42"), 4, 2, 0.2f, q);
        }
        else if (o.cape)
        {
            s.Box(V(0, lh + th * 0.42f, -td * 0.62f), V(tw * 1.25f, th * 1.55f, 0.03f), o.leafcloak ? Hex("#3f6a3f") : team, 0.7f, 1);
            if (o.leafcloak) { for (int q = 0; q < 7; q++) s.Blob(V((MB.Hash(q, 1, 3) - 0.5f) * tw * 1.3f, lh + th * (0.1f + 0.9f * MB.Hash(q, 2, 3)) - 0.1f, -td * 0.72f), V(0.05f, 0.045f, 0.03f), q % 2 == 0 ? Hex("#5a9a4a") : Hex("#7ab04e"), 4, 2, 0.2f, q); s.Box(V(0, sy - 0.02f, -td * 0.66f), V(tw * 0.9f, 0.035f, 0.02f), team); }
        }
        if (o.pauldrons && GrimFig) GPauldrons(k, L, tw, sy, W);
        else if (o.pauldrons) foreach (float sx in Sides) { s.Blob(V(sx * tw * 0.62f, sy + 0.02f, 0), V(0.085f * W, 0.06f, 0.1f * W), L.metal, 6, 3, 0, 1); if (L.id == "orcs" || L.id == "darkelves") s.Rod(V(sx * tw * 0.7f, sy + 0.05f, 0), V(sx * tw * 1.0f, sy + 0.17f, 0), 0.025f, 0, L.metal, 4); }
        if (o.pack) { s.BoxB(V(0, lh + th * 0.25f, -td * 0.95f), V(tw * 0.7f, th * 0.6f, 0.09f), L.leather); s.Rod(V(-tw * 0.4f, lh + th * 0.9f, -td * 0.95f), V(tw * 0.4f, lh + th * 0.9f, -td * 0.95f), 0.035f, Pal.Cream, 5); }
        if (o.quiver) { s.Rod(V(-tw * 0.4f, lh + 0.06f, -td * 0.85f), V(tw * 0.3f, sy + 0.08f, -td * 0.85f), 0.035f, L.leather, 5); s.Rod(V(tw * 0.3f, sy + 0.08f, -td * 0.85f), V(tw * 0.42f, sy + 0.16f, -td * 0.85f), 0.026f, Pal.Ivory, 4); }
        if (L.tail) using (k.Part(Rg.Tail, V(0, lh + 0.04f, -td * 0.5f))) s.Rod(V(0, lh + 0.04f, -td * 0.5f), V(0, 0.04f, -td * 2.8f), 0.065f * W, 0.012f, L.skin, 5);
        // neck and head
        float hr = 0.092f * L.head * (GrimFig ? 0.8f : 1); var hc = V(0, lh + th + hr * (GrimFig ? 1.25f : 0.95f) - (L.hunch ? 0.035f : 0), 0.01f + (L.hunch ? 0.055f : 0));
        using (k.Part(Rg.Head, V(0, lh + th, hc.Z))) Head(k, L, hc, hr, o.helm, team);
        Color sleeve = armour; Color hand = L.skin;
        var shR = V(tw * 0.56f, sy, 0); var shL = V(-tw * 0.56f, sy, 0);
        Color cuff = metal ? L.metal : Pal.Dk(L.leather, 0.85f); if (GrimFig && metal) sleeve = L.metalD;
        void Arm(Vector3 sh, Vector3 hd) { if (GrimFig) { GArm(k, sh, hd, W, sleeve, cuff, metal ? L.metalD : hand); return; } s.Rod(sh, hd, 0.045f * W, 0.04f * W, sleeve); s.Blob(hd, V(0.042f, 0.042f, 0.042f), hand, 5, 3, 0, 6); }
        // weapon hand (+X): it and what it holds turn at the shoulders (both of them lie on the one line a two-handed weapon turns about)
        using (k.Part(Rg.ArmR, shR))
        switch (o.weapon)
        {
            case "axe":
            {
                var hd = shR + V(0.11f, -0.1f, 0.1f); Arm(shR, hd);
                bool two = L.id == "dwarves"; Color bl = L.id == "humans" || L.id == "raider" || L.id == "thrall" ? Pal.Steel : L.metal;
                using (k.Rot(hd, 0, 0, -10))
                {
                    s.Rod(V(0, -0.18f, 0), V(0, 0.42f, 0), 0.02f, L.wood);
                    foreach (float sx in Sides)
                    {
                        if (sx < 0 && !two) continue;
                        var oo = V(0, 0.32f, 0);
                        Vector3 a = V(sx * 0.02f, 0.24f, 0), b = V(sx * 0.02f, 0.4f, 0), c = V(sx * 0.2f, 0.47f, 0), d = V(sx * 0.2f, 0.17f, 0);
                        s.Quad(a + V(0, 0, 0.018f), b + V(0, 0, 0.018f), c, d, Pal.Lt(bl, 0.3f), oo); s.Quad(a - V(0, 0, 0.018f), b - V(0, 0, 0.018f), c, d, bl, oo);
                        s.Quad(b + V(0, 0, 0.018f), b - V(0, 0, 0.018f), c, c, bl, oo); s.Quad(a + V(0, 0, 0.018f), a - V(0, 0, 0.018f), d, d, Pal.Dk(bl, 0.8f), oo);
                    }
                    if (L.id == "drakkull") s.Tri2(V(0.02f, 0.2f, 0), V(0.14f, 0.1f, 0), V(0.02f, 0.06f, 0), Hex("#b8402a"));
                }
                break;
            }
            case "club":
            {
                // the Brute's: a tree limb studded with iron, held in both fists
                var hd = V(0.06f, lh + th * 0.5f, td * 1.0f); Arm(shR, hd + V(0.03f, 0.04f, 0)); Arm(shL, hd + V(-0.03f, -0.04f, 0));
                using (k.Rot(hd, 10, 0, 30))
                {
                    s.Rod(V(0, -0.14f, 0), V(0, 0.3f, 0), 0.026f, 0.04f, L.wood, 5); s.Rod(V(0, 0.3f, 0), V(0, 0.66f, 0), 0.05f, 0.085f, Pal.Dk(L.wood, 0.85f), 6);
                    for (int q = 0; q < 6; q++) { float a = q * 2.3f, y = 0.4f + 0.045f * q; s.Rod(V(Mathf.Cos(a) * 0.05f, y, Mathf.Sin(a) * 0.05f), V(Mathf.Cos(a) * 0.14f, y + 0.02f, Mathf.Sin(a) * 0.14f), 0.022f, 0, L.metal, 4); }
                }
                break;
            }
            case "stoneclub":
            {
                var hd = shR + V(0.11f, -0.1f, 0.1f); Arm(shR, hd);
                using (k.Rot(hd, 0, 0, -12)) { s.Rod(V(0, -0.16f, 0), V(0, 0.36f, 0), 0.022f, L.wood); s.Blob(V(0, 0.4f, 0), V(0.085f, 0.1f, 0.07f), Hex("#6e7480"), 5, 3, 0.2f, 4); s.Rod(V(-0.05f, 0.33f, 0), V(0.05f, 0.33f, 0), 0.02f, L.hair, 4); s.Tri2(V(0, 0.3f, 0), V(0.09f, 0.2f, 0), V(0, 0.18f, 0), team); }
                break;
            }
            case "pan":
            {
                var hd = shR + V(0.11f, -0.08f, 0.1f); Arm(shR, hd);
                using (k.Rot(hd, 20, 0, -14)) { s.Rod(V(0, -0.1f, 0), V(0, 0.2f, 0), 0.016f, Pal.DWood); using (k.Rot(V(0, 0.32f, 0), 90, 0, 0)) { s.Frustum(V(0, -0.015f, 0), 0.12f, 0.13f, 0.03f, 9, Hex("#3a3a44"), 0, Hex("#55555f"), 1, 2); } }
                break;
            }
            case "sword":
            {
                var hd = shR + V(0.11f, -0.1f, 0.1f); Arm(shR, hd);
                using (k.Rot(hd, 12, 0, -14)) Blade(k, L, 0.44f * (o.bare ? 1.2f : 1), 0.034f * (o.bare ? 1.3f : 1));
                break;
            }
            case "great":
            {
                var hd = V(0.04f, lh + th * 0.45f, td * 0.9f); Arm(shR, hd + V(0.03f, 0.03f, 0)); Arm(shL, hd + V(-0.03f, -0.03f, 0));
                using (k.Rot(hd, 8, 0, 24)) Blade(k, L, 0.72f, 0.05f, true);
                break;
            }
            case "hammer":
            {
                var hd = V(0.04f, lh + th * 0.45f, td * 0.9f); Arm(shR, hd + V(0.03f, 0.03f, 0)); Arm(shL, hd + V(-0.03f, -0.03f, 0));
                using (k.Rot(hd, 8, 0, 28)) { s.Rod(V(0, -0.14f, 0), V(0, 0.6f, 0), 0.022f, L.wood, 5); s.Box(V(0, 0.62f, 0), V(0.3f, 0.15f, 0.15f), L.metal); foreach (float sx in Sides) s.Box(V(sx * 0.13f, 0.62f, 0), V(0.045f, 0.17f, 0.17f), Pal.Gold); k.G.Box(V(0, 0.62f, 0.077f), V(0.06f, 0.06f, 0.006f), Hex("#7fe8ff")); }
                break;
            }
            case "spear":
            case "pike":
            {
                if (cur != null) cur.thrusts = true;
                bool pike = o.weapon == "pike"; float len = (pike ? 1.5f : 1.05f) * (0.55f + 0.45f * H);
                var hd = shR + V(0.09f, -0.12f, 0.07f); Arm(shR, hd);
                var b0 = V(hd.X, 0, hd.Z); var b1 = V(hd.X, len, hd.Z);
                s.Rod(b0, b1, 0.016f, L.id == "darkelves" ? Pal.Dark : Pal.LWood, 5); Tip(k, L, b1, pike, team);
                if (pike) { Pennant(k, b1 - V(0, 0.04f, 0), team, 0.2f, 0.1f, -1); Arm(shL, V(hd.X - 0.04f, hd.Y - 0.16f, hd.Z + 0.02f)); }
                break;
            }
            case "bow":
            {
                // (the bow is held still against the body: what is pulled on it has no shoulder of its own to turn about)
                using var steady = k.Part(Rg.None, hip);
                var hd = shR + V(0.22f, -0.02f, 0.04f); Arm(shR, hd);
                bool longbow = L.id == "elves" || L.id == "humans";
                float R = (longbow ? 0.5f : L.id == "orcs" ? 0.34f : 0.42f) * (0.6f + 0.4f * H); Color wood = L.id == "elves" ? Hex("#efe6cf") : L.id == "darkelves" ? Hex("#2a2433") : L.id == "orcs" ? Pal.Ivory : Pal.DWood;
                Vector3 prev = default, tip0 = default, tip1 = default;
                for (int q = 0; q <= 6; q++)
                {
                    float t = Mathf.DegToRad(-66 + 132f * q / 6);
                    var p = hd + V(-R * (1 - Mathf.Cos(t)) * 1.1f, R * Mathf.Sin(t), 0);
                    if (q > 0) s.Rod(prev, p, L.id == "orcs" ? 0.026f : 0.018f, wood);
                    if (q == 0) tip0 = p; if (q == 6) tip1 = p; prev = p;
                }
                var nock = V(tw * 0.5f, hd.Y, 0.06f);
                // the string, the arrow and the hand that draws them are pulled back from the bow: each corner by how near the nock it is
                var draw = V(-(0.1f + R * 0.22f), 0, 0); var nockW = k.World(nock); float reach = (k.World(tip0) - nockW).Length();
                using (k.Pulled(Rg.Pull, draw, (at) => Mathf.Clamp(1 - (at - nockW).Length() / reach, 0, 1))) { s.Rod(tip0, nock, 0.005f, Pal.Ivory, 3); s.Rod(nock, tip1, 0.005f, Pal.Ivory, 3); }
                using (k.Pulled(Rg.Arrow, draw)) { s.Rod(nock, hd + V(0.1f, 0, 0), 0.01f, Pal.LWood, 3); s.Rod(hd + V(0.1f, 0, 0), hd + V(0.17f, 0, 0), 0.025f, 0, Pal.Steel, 4); }
                var elbow = V(-tw * 0.4f, sy - 0.1f, 0.1f); var elbowW = k.World(elbow); float fore = (elbowW - nockW).Length();
                s.Rod(shL, elbow, 0.04f, sleeve);
                using (k.Pulled(Rg.Pull, draw, (at) => Mathf.Clamp(1 - (at - nockW).Length() / fore, 0, 1))) s.Rod(elbow, nock, 0.036f, 0.03f, sleeve);
                using (k.Pulled(Rg.Pull, draw)) s.Blob(nock, V(0.035f, 0.035f, 0.035f), hand, 5, 3, 0, 5);
                Shoots(k, 2, "arrow", hd + V(0.17f, 0, 0), true);
                break;
            }
            case "sling":
            {
                // whirled overhead, with a bag of stones at the belt
                var hd = shR + V(0.1f, 0.2f, 0.04f); Arm(shR, hd);
                var st = hd + V(-0.2f, 0.26f, 0.05f);
                s.Rod(hd, st, 0.006f, Pal.Ivory, 3); s.Rod(hd + V(0.01f, 0, 0.02f), st + V(0.02f, 0, 0.02f), 0.006f, Pal.Ivory, 3); s.Blob(st, V(0.05f, 0.04f, 0.05f), L.leather, 5, 3, 0, 2); using (k.Part(Rg.ArmAmmo, shR)) s.Blob(st + V(0, 0.01f, 0), V(0.036f, 0.036f, 0.036f), Pal.Rock, 5, 3, 0.2f, 3);
                for (int q = 0; q < 5; q++) { float a = q * 1.25f; s.Box(st + V(Mathf.Cos(a) * 0.17f, -0.02f, Mathf.Sin(a) * 0.17f), V(0.05f, 0.006f, 0.014f), new Color(1, 1, 1)); }
                using (k.Part(Rg.ArmL, shL)) Arm(shL, shL + V(-0.05f, -0.17f, 0.08f));
                using (k.Part(Rg.None, hip)) { s.Blob(V(-tw * 0.55f, lh + 0.02f, td * 0.5f), V(0.06f, 0.07f, 0.05f), L.leather, 5, 3, 0.1f, 4); s.Blob(V(-tw * 0.55f, lh + 0.08f, td * 0.5f), V(0.03f, 0.025f, 0.03f), Pal.Rock, 4, 2, 0, 5); }
                Shoots(k, 3, "stone", hd + V(0, 0.2f, 0.3f), false);
                break;
            }
            case "javelin":
            {
                // one poised to throw, more on the back
                var hd = shR + V(0.08f, 0.14f, 0.0f); Arm(shR, hd);
                var a = hd + V(0, -0.06f, -0.4f); var b = hd + V(0, 0.1f, 0.42f);
                using (k.Part(Rg.ArmAmmo, shR)) { s.Rod(a, b, 0.012f, Pal.LWood, 4); s.Rod(b, b + (b - a).Normalized() * 0.12f, 0.026f, 0, Hex("#23252e"), 4); s.Tri2(a, a + V(0, 0.07f, 0.1f), a + V(0, 0, 0.12f), team); }
                using (k.Part(Rg.None, hip)) for (int q = 0; q < 3; q++) { var j0 = V(-tw * 0.3f + q * 0.04f, lh, -td * 0.9f); var j1 = V(-tw * 0.1f + q * 0.05f, sy + 0.34f, -td * 0.9f); s.Rod(j0, j1, 0.01f, Pal.LWood, 3); s.Rod(j1, j1 + V(0, 0.08f, 0), 0.02f, 0, Hex("#23252e"), 3); }
                using (k.Part(Rg.ArmL, shL)) { Arm(shL, shL + V(-0.06f, -0.12f, 0.12f)); using (k.Rot(shL + V(-0.07f, -0.13f, 0.17f), 90, 0, 0)) Shield(k, L, "round", team, 0.62f); }
                Shoots(k, 3, "javelin", hd + V(0, 0.2f, 0.35f), false);
                break;
            }
            case "twin":
            {
                // a blade in each hand
                var hd = shR + V(0.12f, -0.12f, 0.1f); Arm(shR, hd); using (k.Rot(hd, 20, 0, -30)) Blade(k, L, 0.34f, 0.028f);
                var h2 = shL + V(-0.12f, -0.12f, 0.1f); using (k.Part(Rg.ArmL, shL)) { Arm(shL, h2); using (k.Rot(h2, 20, 0, 30)) Blade(k, L, 0.34f, 0.028f); }
                break;
            }
            case "spyglass":
            {
                // the Skywatcher: a glass to the eye, and wings half spread
                var hd = hc + V(0.08f, -0.01f, 0.13f);
                using (k.Part(Rg.None, hip)) { Arm(shR, hd); s.Rod(hc + V(0.05f, 0.0f, 0.08f), hc + V(0.07f, 0.02f, 0.3f), 0.022f, 0.03f, Pal.Gold, 5); k.G.Disc(hc + V(0.07f, 0.02f, 0.302f), 0.02f, 5, Hex("#9ff3ff")); }
                using (k.Part(Rg.ArmL, shL)) Arm(shL, shL + V(-0.07f, -0.18f, 0.06f));
                break;
            }
            case "xbow":
            {
                var hd = V(0.02f, lh + th * 0.6f, td + 0.1f); Arm(shR, hd + V(0.05f, 0, -0.02f)); Arm(shL, hd + V(-0.05f, 0, 0.08f));
                s.Box(hd + V(0, 0.01f, 0.06f), V(0.05f, 0.045f, 0.4f), L.wood);
                s.Rod(hd + V(-0.2f, 0.02f, 0.2f), hd + V(0, 0.02f, 0.27f), 0.016f, L.metalD); s.Rod(hd + V(0.2f, 0.02f, 0.2f), hd + V(0, 0.02f, 0.27f), 0.016f, L.metalD);
                s.Rod(hd + V(-0.2f, 0.02f, 0.2f), hd + V(0, 0.03f, 0.04f), 0.005f, Pal.Ivory, 3); s.Rod(hd + V(0.2f, 0.02f, 0.2f), hd + V(0, 0.03f, 0.04f), 0.005f, Pal.Ivory, 3);
                using (k.Part(Rg.ArmAmmo, shR)) s.Rod(hd + V(0, 0.04f, 0.04f), hd + V(0, 0.04f, 0.33f), 0.01f, 0, Pal.Steel, 3);
                Shoots(k, 2, "bolt", hd + V(0, 0.04f, 0.33f), false);
                break;
            }
            case "staff":
            {
                var hd = shR + V(0.1f, -0.1f, 0.08f); Arm(shR, hd);
                s.Rod(V(hd.X, 0, hd.Z), V(hd.X, 0.92f * (0.6f + 0.4f * H), hd.Z), 0.018f, L.wood, 5); s.Blob(V(hd.X, 0.92f * (0.6f + 0.4f * H), hd.Z), V(0.035f, 0.035f, 0.035f), Pal.DWood, 4, 3, 0.2f, 1);
                break;
            }
            case "banner":
            {
                var hd = shR + V(0.1f, -0.1f, 0.06f); Arm(shR, hd);
                var b1 = V(hd.X, 1.0f + 0.25f * H, hd.Z);
                s.Rod(V(hd.X, 0, hd.Z), b1, 0.018f, Pal.DWood, 5); s.Blob(b1, V(0.035f, 0.035f, 0.035f), Pal.Gold, 4, 3, 0, 1);
                s.Flag(b1 - V(0, 0.03f, 0), V(0.34f, 0, 0.02f), 0.33f, team, true);
                s.Box(b1 + V(0.15f, -0.2f, 0.024f), V(0.1f, 0.1f, 0.012f), Pal.Gold);
                break;
            }
            case "warbanner":
            {
                // the Banner Guard's great standard: a tall pole, a crossbar, a broad cloth with a gold device, a spearhead atop
                var hd = shR + V(0.1f, -0.1f, 0.06f); Arm(shR, hd);
                var b1 = V(hd.X, 1.32f + 0.25f * H, hd.Z);
                s.Rod(V(hd.X, 0, hd.Z), b1, 0.02f, Pal.DWood, 5); s.Rod(b1, b1 + V(0, 0.12f, 0), 0.03f, 0, Pal.Gold, 4); s.Blob(b1, V(0.035f, 0.03f, 0.035f), Pal.Gold, 4, 3, 0, 1);
                s.Rod(b1 - V(0, 0.04f, 0), b1 + V(0.46f, -0.04f, 0.02f), 0.012f, Pal.DWood, 4);
                s.Flag(b1 - V(0, 0.05f, 0), V(0.44f, 0, 0.02f), 0.5f, team, true);
                s.Box(b1 + V(0.18f, -0.24f, 0.026f), V(0.13f, 0.13f, 0.012f), Pal.Gold); s.Box(b1 + V(0.18f, -0.24f, 0.034f), V(0.07f, 0.07f, 0.012f), team);
                foreach (float t in new[] { 0.04f, 0.4f }) s.Rod(b1 + V(t, -0.04f, 0.02f), b1 + V(t, -0.16f, 0.03f), 0.006f, Pal.Gold, 3);
                break;
            }
            default: Arm(shR, shR + V(0.06f, -0.2f, 0.04f)); break;
        }
        // shield hand (-X)
        using (k.Part(o.shield == "pavise" ? Rg.None : Rg.ArmL, o.shield == "pavise" ? hip : shL))
        switch (o.shield)
        {
            case "round":
                Arm(shL, shL + V(-0.05f, -0.12f, 0.11f));
                using (k.Rot(shL + V(-0.06f, -0.13f, 0.16f), 90, 0, 0)) Shield(k, L, "round", team);
                break;
            case "kite":
                Arm(shL, shL + V(-0.05f, -0.12f, 0.11f));
                using (k.Rot(shL + V(-0.07f, -0.15f, 0.16f), 90, 0, 0)) Shield(k, L, "kite", team, L.id == "humans" || L.id == "raider" || L.id == "thrall" ? 1 : 1.12f);
                break;
            case "pavise":
                s.Box(V(0, lh + th * 0.5f, -td * 0.9f), V(tw * 1.1f, th * 1.5f, 0.035f), team, 0.85f, 1); s.Box(V(0, lh + th * 0.5f, -td * 0.9f - 0.02f), V(0.05f, th * 1.4f, 0.02f), Pal.Cream);
                break;
            default:
                if (o.lantern) { var hd = shL + V(-0.09f, -0.1f, 0.1f); Arm(shL, hd); s.Rod(hd, hd + V(0, -0.06f, 0), 0.006f, Pal.Dark, 3); s.BoxB(hd + V(0, -0.15f, 0), V(0.06f, 0.09f, 0.06f), Pal.Dark); k.G.Box(hd + V(0, -0.105f, 0), V(0.066f, 0.05f, 0.066f), Hex("#ffd45a")); }
                else if (o.weapon is "none" or "axe" or "sword" or "staff" or "banner" or "stoneclub" or "pan") Arm(shL, shL + V(-0.06f, -0.2f, 0.04f));
                break;
        }
    }
    static void Builder(Kit k, Color team, RaceLook L)
    {
        using (k.At(V(-0.12f, 0, 0.02f))) Humanoid(k, team, L, new Opt { armour = Hex("#c9b48a"), helm = "bald", weapon = "none", tabard = false, apron = true, size = 0.92f, legs = Hex("#5b4a3a") });
        var s = k.S;
        // straw hat, hammer, and a load of timber and stone
        float H = L.tall * 0.92f; float hr = 0.092f * L.head * 0.92f * (GrimFig ? 0.8f : 1); var hc = V(-0.12f, ((GrimFig ? 0.37f : 0.3f) * H * L.legs + (GrimFig ? 0.32f : 0.3f) * H * L.torso + hr * (GrimFig ? 1.25f : 0.95f)) - (L.hunch ? 0.03f : 0), 0.01f + (L.hunch ? 0.05f : 0));
        // (the hat and the hammer move with the figure they belong to: the same hip, neck and shoulder as in Humanoid)
        float lhB = (GrimFig ? 0.37f : 0.3f) * H * L.legs, thB = (GrimFig ? 0.32f : 0.3f) * H * L.torso; var hipB = V(-0.12f, lhB, 0.02f);
        using (k.Group(Rg.Upper, hipB, lhB))
        {
            using (k.Part(Rg.Head, V(hc.X, lhB + thB, hc.Z)))
            { s.Frustum(hc + V(0, hr * 0.55f, 0), hr * 1.9f, hr * 1.7f, 0.02f, 9, Hex("#e3c35c")); s.Frustum(hc + V(0, hr * 0.7f, 0), hr * 0.95f, hr * 0.65f, hr * 0.7f, 7, Hex("#d9b44c")); s.Frustum(hc + V(0, hr * 0.75f, 0), hr * 0.98f, hr * 0.98f, 0.02f, 7, team, 0, null, 1, 0); }
            var hd = V(0.06f, 0.42f * H, 0.1f);
            using (k.Part(Rg.ArmR, V(-0.12f + 0.92f * 0.25f * L.wide * 0.56f, lhB + thB - 0.03f * 0.92f, 0.02f)))
            { s.Rod(hd + V(0, -0.1f, 0), hd + V(0.02f, 0.26f, 0), 0.015f, Pal.Wood); s.Box(hd + V(0.02f, 0.27f, 0), V(0.13f, 0.065f, 0.065f), Pal.DSteel); }
        }
        s.BoxB(V(0.24f, 0, -0.05f), V(0.2f, 0.13f, 0.16f), Pal.Wood, 1, 1, Pal.LWood); s.BoxB(V(0.25f, 0.13f, -0.05f), V(0.14f, 0.07f, 0.12f), Hex("#dedbd2"));
        for (int q = 0; q < 3; q++) using (k.Rot(V(0.14f + q * 0.05f, 0.035f + (q == 1 ? 0.045f : 0), 0.22f), 0, 20, 90)) s.Frustum(V(0, -0.14f, 0), 0.028f, 0.028f, 0.28f, 5, Pal.LWood, 0, null, 1, 2);
    }
    /// Robed casters: 1 a lesser caster, 2 a greater one (the archmage), 3 the sage. The robe's cut is the same for all; the head is the
    /// race's. A caster of a school ("life", "flame", "sight", "shadow") wears its colours and carries its sign on the staff; the
    /// archmage and the sage wear the race's.
    static void Robed(Kit k, Color team, RaceLook L, float size, int rank, string school = "")
    {
        string id = L.id; bool great = rank == 2;
        Color robe = school != "" ? SchoolRobe(school, great) : rank == 2 ? Hex("#f1e7cd") : rank == 3 ? Hex("#2f5d8a") : id switch { "elves" => Hex("#3f8f6a"), "dwarves" => Hex("#6e4a3a"), "orcs" => Hex("#6a4a30"), "darkelves" => Hex("#8a1f3a"), "lizardfolk" => Hex("#c9a35a"), "halflings" => Hex("#7a5a9a"), "drakkull" => Hex("#5a2a30"), _ => Hex("#5a3f94") };
        Color orb = school != "" ? SchoolGlow(school) : rank == 3 ? Hex("#ffe08a") : id switch { "darkelves" => Hex("#ff3a5a"), "orcs" => Hex("#8aff5a"), "elves" => Hex("#8affc0"), "drakkull" => Hex("#ff8a2a"), "lizardfolk" => Hex("#ffd84a"), _ => Hex("#9ff3ff") };
        using var _ = k.At(V(0, 0, 0), 0, size * (0.72f + 0.28f * L.tall));
        using var tall = k.Stretch(V(0, 0, 0), GrimFig ? V(0.94f, 1.12f, 0.94f) : V(1, 1, 1));
        using var robed = k.Group(Rg.Robed, V(0, 0, 0), 0.5f);
        var s = k.S; var grey = Hex("#e4e2dc");
        Color trim = school switch { "flame" => Hex("#ffb347"), "sight" => Hex("#dfe9f2"), "shadow" => Hex("#8a3ac0"), _ => Pal.Gold };
        if (GrimFig) GRobe(k, L, robe, trim, team, school != "", great);
        else
        {
        s.Frustum(V(0, 0, 0), 0.2f * L.wide, 0.1f, 0.52f, 7, robe, 0, null, 1, 0);
        s.Frustum(V(0, 0, 0), 0.208f * L.wide, 0.19f * L.wide, 0.06f, 7, trim, 0, null, 1, 0);
        if (school != "") { s.Box(V(0, 0.26f, 0.1f), V(0.05f, 0.5f, 0.02f), trim, 0.7f, 1); if (great) s.Frustum(V(0, 0.06f, 0), 0.19f * L.wide, 0.175f * L.wide, 0.03f, 7, Pal.Dk(robe, 0.7f), 0, null, 1, 0); }
        s.Frustum(V(0, 0.27f, 0), 0.155f, 0.145f, 0.05f, 7, team, 0, null, 1, 0);
        s.Frustum(V(0, 0.44f, 0), 0.17f, 0.07f, 0.11f, 7, team);
        }
        if (L.tail) using (k.Part(Rg.Tail, V(0, 0.2f, -0.12f))) s.Rod(V(0, 0.2f, -0.12f), V(0, 0.03f, -0.4f), 0.06f, 0.012f, L.skin, 5);
        if (L.wings) using (k.Part(Rg.Cape, V(0, 0.5f, -0.1f))) foreach (float sx in Sides) { Vector3 a = V(sx * 0.05f, 0.48f, -0.08f), b = V(sx * 0.3f, 0.82f, -0.22f), c2 = V(sx * 0.24f, 0.2f, -0.24f); s.Rod(a, b, 0.016f, 0.01f, L.skin, 3); s.Tri2(a, b, c2, rank == 1 ? Hex("#c2361c") : team); }
        float hr = 0.09f * L.head * (GrimFig ? 0.82f : 1); var hc = V(0, GrimFig ? 0.615f : 0.62f, L.hunch ? 0.03f : 0);
        // the head, bare of the race's helmets; a hat or headdress follows
        bool hat = id == "humans" || id == "halflings" || id == "raider" || id == "thrall";
        string under = rank == 3 ? "none" : id switch { "elves" => "antlers", "dwarves" => "hood", "orcs" => "skull", "darkelves" => "spirecrown", "lizardfolk" => rank == 2 ? "sun" : "feathers", "drakkull" => "crestcrown", _ => "bald" };
        var bare = new RaceLook { id = "bare", skin = L.skin, hair = rank == 3 && !L.snout && id != "elves" && id != "darkelves" ? grey : L.hair, ears = L.ears, tusks = L.tusks, snout = L.snout, horns = L.horns, eyes = L.eyes, beard = L.beard, metal = L.metal, metalD = L.metalD, leather = L.leather };
        using var headPart = k.Part(Rg.Head, V(0, 0.55f, 0));
        if (under is "none" or "bald" or "hood") Head(k, bare, hc, hr, under, team);
        else { var dressed = new RaceLook { id = id, skin = L.skin, hair = L.hair, ears = L.ears, tusks = L.tusks, snout = L.snout, horns = L.horns, eyes = L.eyes, beard = L.beard, metal = L.metal, metalD = L.metalD, leather = L.leather }; Head(k, dressed, hc, hr, under switch { "antlers" => "crown", "skull" => "crown", "spirecrown" => "crown", "sun" => "crown", "feathers" => "plume", "crestcrown" => "crown", _ => "bald" }, team); }
        if (!L.snout && !L.beard && id != "elves" && id != "darkelves" && id != "halflings") s.Blob(V(0, 0.51f, 0.075f), V(0.065f, 0.13f, 0.045f), id == "orcs" ? L.hair : grey, 6, 4, 0.08f, 2);
        if (rank == 3)
        {
            // the sage: bare-headed under a circlet, with an open book
            s.Frustum(hc + V(0, hr * 0.55f, 0), hr * 1.07f, hr * 1.07f, 0.022f, 8, Pal.Gold, 0, null, 1, 0); k.G.Blob(hc + V(0, hr * 0.7f, hr * 1.0f), V(0.018f, 0.022f, 0.012f), Hex("#ffe08a"), 4, 3, 0, 2);
            headPart.Dispose();
            var bk = V(-0.24f, 0.5f, 0.16f);
            using (k.Part(Rg.ArmL, V(-0.11f, 0.5f, 0)))
            {
                using (k.Rot(bk, 30, 0, 0)) { s.Box(V(-0.055f, 0, 0), V(0.1f, 0.02f, 0.14f), Pal.Cream); s.Box(V(0.055f, 0, 0), V(0.1f, 0.02f, 0.14f), Pal.Cream); s.Box(V(0, -0.012f, 0), V(0.23f, 0.012f, 0.16f), team); }
                RobeArm(k, V(-0.11f, 0.5f, 0), bk, robe, L.skin);
            }
            using (k.Part(Rg.Cape, V(0, 0.52f, -0.13f))) s.Box(V(0, 0.3f, -0.13f), V(0.34f, 0.5f, 0.03f), team, 0.6f, 1);
        }
        else
        {
            if (hat && school is "life" or "shadow")
            {
                float hs = id == "halflings" ? 1.2f : 1f;
                if (school == "life")
                {
                    // a mitre, tall on the high priest
                    float mh = (great ? 0.22f : 0.14f) * hs;
                    s.Box(hc + V(0, hr * 0.5f + mh / 2, 0), V(0.14f * hs, mh, 0.11f * hs), Hex("#f6f2e6"), 0.45f, 0.8f);
                    s.Box(hc + V(0, hr * 0.5f + mh / 2, 0.052f * hs), V(0.03f, mh * 0.9f, 0.01f), Pal.Gold, 0.5f, 1);
                    s.Box(hc + V(0, hr * 0.5f + mh * 0.55f, 0.054f * hs), V(0.08f * hs, 0.022f, 0.01f), team);
                    s.Frustum(hc + V(0, hr * 0.45f, 0), hr * 1.12f, hr * 1.12f, 0.025f, 8, Pal.Gold, 0, null, 1, 0);
                }
                else
                {
                    // a deep hood, the face in shadow
                    s.Blob(hc + V(0, hr * 0.2f, -hr * 0.15f), V(hr * 1.35f, hr * 1.35f, hr * 1.3f), robe, 7, 4, 0.04f, 6);
                    s.Rod(hc + V(0, hr * 1.1f, -hr * 0.4f), hc + V(0, hr * (great ? 1.9f : 1.5f), -hr * 1.7f), hr * 0.55f, 0, robe, 5);
                    s.Box(hc + V(0, -hr * 0.1f, hr * 0.82f), V(hr * 1.4f, hr * 1.3f, hr * 0.3f), Hex("#141018"));
                    foreach (float sx in Sides) k.G.Blob(hc + V(sx * hr * 0.38f, hr * 0.1f, hr * 1.0f), V(hr * 0.16f, hr * 0.12f, hr * 0.1f), orb, 4, 2, 0, 5);
                }
            }
            else if (hat)
            {
                float hs = id == "halflings" ? 1.25f : 1f;
                // (a caster of a school wears its colour on the hat, the owner's in the band)
                Color hatC = school != "" ? Pal.Lt(robe, great ? 0.0f : 0.1f) : team;
                s.Frustum(hc + V(0, hr * 0.55f, 0), 0.21f * hs, 0.19f * hs, 0.02f, 9, Pal.Dk(hatC, 0.8f));
                s.Frustum(hc + V(0, hr * 0.75f, 0), 0.11f * hs, 0.06f, 0.17f, 7, hatC, 0, null, 1, 0);
                s.Frustum(hc + V(0, hr * 0.75f, 0), 0.115f * hs, 0.108f * hs, 0.035f, 7, school != "" ? team : Pal.Gold, 0, null, 1, 0);
                using (k.Rot(hc + V(0, hr * 0.75f + 0.16f, 0), -25, 0, 20)) s.Frustum(V(0, 0, 0), 0.06f, 0f, rank == 2 ? 0.26f : 0.17f, 7, hatC);
                if (school == "sight") { s.Blob(hc + V(0, hr * 0.75f + 0.05f, 0.1f * hs), V(0.03f, 0.022f, 0.012f), Pal.Ivory, 5, 3, 0, 3); k.G.Blob(hc + V(0, hr * 0.75f + 0.05f, 0.108f * hs), V(0.012f, 0.012f, 0.008f), orb, 4, 2, 0, 4); }
                if (school == "flame") s.Frustum(hc + V(0, hr * 0.75f + 0.035f, 0), 0.112f * hs, 0.1f * hs, 0.02f, 7, Hex("#ffb347"), 0, null, 1, 0);
            }
            headPart.Dispose();
            using (k.Part(Rg.ArmL, V(-0.11f, 0.5f, 0)))
            {
                RobeArm(k, V(-0.11f, 0.5f, 0), V(-0.26f, 0.6f, 0.12f), robe, L.skin); s.Blob(V(-0.26f, 0.6f, 0.12f), V(0.04f, 0.04f, 0.04f), L.skin, 5, 3, 0, 5);
                if (school == "flame" && great)
                {
                    // the pyromancer's fireball, flames licking up from it
                    k.G.Blob(V(-0.3f, 0.72f, 0.15f), V(0.075f, 0.075f, 0.075f), Hex("#ff6a1a"), 6, 4, 0.15f, 6);
                    k.G.Blob(V(-0.3f, 0.73f, 0.15f), V(0.045f, 0.045f, 0.045f), Hex("#ffe08a"), 5, 3, 0, 7);
                    for (int q = 0; q < 4; q++) { float a = q * 1.6f; k.G.Frustum(V(-0.3f + Mathf.Cos(a) * 0.035f, 0.76f, 0.15f + Mathf.Sin(a) * 0.035f), 0.028f, 0, 0.11f + 0.02f * (q % 2), 4, Hex("#ffa030")); }
                }
                else if (school == "shadow" && great)
                {
                    // the necromancer holds up a skull
                    s.Blob(V(-0.3f, 0.7f, 0.15f), V(0.05f, 0.05f, 0.055f), Pal.Ivory, 6, 3, 0, 6); s.Box(V(-0.3f, 0.66f, 0.17f), V(0.05f, 0.03f, 0.05f), Pal.Dk(Pal.Ivory, 0.85f));
                    foreach (float sx in Sides) k.G.Blob(V(-0.3f + sx * 0.02f, 0.71f, 0.2f), V(0.012f, 0.012f, 0.008f), orb, 4, 2, 0, 7);
                }
                else k.G.Blob(V(-0.3f, 0.7f, 0.15f), V(0.045f, 0.06f, 0.045f) * (id == "darkelves" ? 1.3f : 1), school != "" ? orb : rank == 2 ? Hex("#7fe8ff") : id == "darkelves" ? Hex("#ff2a4a") : Hex("#ffb347"), 5, 4, 0.2f, 6);
            }
        }
        if (rank == 2) { using (k.Part(Rg.Cape, V(0, 0.56f, -0.13f))) s.Box(V(0, 0.3f, -0.13f), V(0.36f, 0.56f, 0.03f), team, 0.6f, 1); foreach (var (a, y) in new[] { (0.6f, 0.95f), (2.7f, 1.05f), (4.6f, 0.9f) }) k.G.Blob(V(Mathf.Cos(a) * 0.3f, y, Mathf.Sin(a) * 0.3f), V(0.04f, 0.04f, 0.04f), orb, 5, 3, 0, 9); }
        // the staff, topped the race's way (it and the arm that holds it turn at the shoulder)
        using var staff = k.Part(Rg.ArmR, V(0.11f, 0.5f, 0));
        Shoots(k, 5, "spell", V(0.25f, rank == 1 ? 1.1f : 1.2f, 0.2f), false, orb);
        var st = V(0.25f, 0, 0.06f); float top = rank == 1 ? 0.98f : 1.08f; var tp = st + V(0, top, 0);
        s.Rod(st, tp, 0.02f, school == "life" ? Pal.Gold : school == "shadow" ? Hex("#1e1a24") : id == "elves" ? Hex("#efe6cf") : id == "darkelves" ? Pal.Dark : Pal.DWood, 5);
        if (school != "") SchoolStaff(k, school, great, tp, orb, team);
        else
        switch (id)
        {
            case "elves": foreach (float sx in Sides) { s.Rod(tp, tp + V(sx * 0.09f, 0.12f, 0), 0.014f, Pal.Ivory); s.Rod(tp + V(sx * 0.09f, 0.12f, 0), tp + V(sx * 0.05f, 0.24f, 0), 0.012f, 0, Pal.Ivory); s.Rod(tp + V(sx * 0.06f, 0.08f, 0), tp + V(sx * 0.15f, 0.13f, 0), 0.01f, 0, Pal.Ivory, 3); } break;
            case "dwarves": s.Box(tp + V(0, 0.04f, 0), V(0.16f, 0.09f, 0.09f), L.metal); foreach (float sx in Sides) s.Box(tp + V(sx * 0.07f, 0.04f, 0), V(0.03f, 0.1f, 0.1f), Pal.Gold); break;
            case "orcs": s.Blob(tp + V(0, 0.05f, 0), V(0.055f, 0.06f, 0.06f), Pal.Ivory, 5, 3, 0, 3); foreach (float sx in Sides) s.Rod(tp + V(sx * 0.04f, 0.08f, 0), tp + V(sx * 0.11f, 0.17f, 0), 0.014f, 0, Pal.Ivory, 3); s.Tri2(tp + V(0, -0.02f, 0), tp + V(0.1f, -0.1f, 0.01f), tp + V(0, -0.16f, 0), team); break;
            case "darkelves": foreach (float sx in Sides) { s.Rod(tp, tp + V(sx * 0.08f, 0.05f, 0), 0.014f, Hex("#cfc8e0")); s.Rod(tp + V(sx * 0.08f, 0.05f, 0), tp + V(sx * 0.03f, 0.22f, 0), 0.014f, 0, Hex("#cfc8e0")); } break;
            case "lizardfolk": s.Rod(tp, tp + V(0.06f, 0.07f, 0), 0.022f, Hex("#3f8a4a"), 4); s.Rod(tp + V(0.06f, 0.07f, 0), tp + V(-0.03f, 0.15f, 0.02f), 0.022f, Hex("#3f8a4a"), 4); s.Rod(tp + V(-0.03f, 0.15f, 0.02f), tp + V(0.03f, 0.21f, 0.06f), 0.026f, 0.018f, Hex("#4f9a5a"), 4); break;
            case "drakkull": foreach (float sx in Sides) s.Rod(tp, tp + V(sx * 0.07f, 0.16f, -0.02f), 0.018f, 0, L.hair, 4); break;
            default: s.Rod(tp, tp + V(0.07f, 0.08f, 0), 0.016f, Pal.Gold); s.Rod(tp, tp + V(-0.07f, 0.08f, 0), 0.016f, Pal.Gold); s.Rod(tp + V(0.07f, 0.08f, 0), tp + V(0.05f, 0.17f, 0), 0.014f, 0, Pal.Gold); s.Rod(tp + V(-0.07f, 0.08f, 0), tp + V(-0.05f, 0.17f, 0), 0.014f, 0, Pal.Gold); break;
        }
        if (school == "") k.G.Blob(tp + V(0, id == "dwarves" ? 0.14f : 0.1f, 0), V(0.055f, 0.055f, 0.055f) * (rank == 1 ? 1 : 1.3f), orb, 6, 4, 0, 3);
        RobeArm(k, V(0.11f, 0.5f, 0), st + V(0, 0.46f, 0), robe, L.skin); s.Blob(st + V(0, 0.46f, 0), V(0.04f, 0.04f, 0.04f), L.skin, 5, 3, 0, 4);
    }

    static Color SchoolRobe(string school, bool great) => school switch
    {
        "life" => great ? Hex("#f6f2e6") : Hex("#e4dcc6"),
        "flame" => great ? Hex("#6a1a14") : Hex("#c0442a"),
        "sight" => great ? Hex("#1f3f7a") : Hex("#3a6ab8"),
        "shadow" => great ? Hex("#141018") : Hex("#2a2230"),
        _ => Hex("#5a3f94"),
    };
    static Color SchoolGlow(string school) => school switch { "life" => Hex("#ffe9a0"), "flame" => Hex("#ff8a2a"), "sight" => Hex("#8fe8ff"), "shadow" => Hex("#b05aff"), _ => Hex("#9ff3ff") };
    /// The sign of a school atop a caster's staff: a sun, a brazier, an eye, a skull.
    static void SchoolStaff(Kit k, string school, bool great, Vector3 tp, Color glow, Color team)
    {
        var s = k.S; float g = great ? 1.3f : 1f;
        switch (school)
        {
            case "life":
            {
                var c = tp + V(0, 0.09f * g, 0);
                Ring(s, c, V(1, 0, 0), V(0, 1, 0), 0.075f * g, 0.012f, Pal.Gold, 10);
                for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); s.Rod(c + d * 0.085f * g, c + d * 0.13f * g, 0.012f, 0, Pal.Gold, 3); }
                k.G.Blob(c, V(0.045f, 0.045f, 0.03f) * g, glow, 6, 3, 0, 3);
                break;
            }
            case "flame":
                s.Frustum(tp - V(0, 0.01f, 0), 0.025f, 0.075f * g, 0.07f * g, 7, Hex("#3a3036"), 0, Hex("#1e1a1e"));
                k.G.Frustum(tp + V(0, 0.055f * g, 0), 0.06f * g, 0, 0.2f * g, 6, Hex("#ff7a1a"));
                k.G.Frustum(tp + V(0, 0.06f * g, 0.01f), 0.035f * g, 0, 0.13f * g, 5, Hex("#ffe08a"));
                break;
            case "sight":
            {
                var c = tp + V(0, 0.09f * g, 0);
                Ring(s, c, V(1, 0, 0), V(0, 1, 0), 0.07f * g, 0.013f, Hex("#dfe9f2"), 10);
                s.Blob(c, V(0.06f, 0.04f, 0.02f) * g, Pal.Ivory, 7, 3, 0, 4);
                k.G.Blob(c + V(0, 0, 0.016f * g), V(0.024f, 0.024f, 0.01f) * g, glow, 5, 3, 0, 5);
                k.G.Blob(c + V(0, 0, -0.016f * g), V(0.024f, 0.024f, 0.01f) * g, glow, 5, 3, 0, 6);
                if (great) foreach (float sx in Sides) s.Tri2(c + V(sx * 0.08f, 0.0f, 0), c + V(sx * 0.17f, 0.07f, 0), c + V(sx * 0.1f, -0.06f, 0), Hex("#dfe9f2"));
                break;
            }
            case "shadow":
            {
                var c = tp + V(0, 0.07f * g, 0.0f);
                s.Blob(c, V(0.05f, 0.05f, 0.055f) * g, Pal.Ivory, 6, 3, 0, 4); s.Box(c + V(0, -0.045f * g, 0.015f), V(0.05f * g, 0.03f * g, 0.05f * g), Pal.Dk(Pal.Ivory, 0.85f));
                foreach (float sx in Sides)
                {
                    k.G.Blob(c + V(sx * 0.02f * g, 0.005f, 0.048f * g), V(0.013f, 0.012f, 0.008f) * g, glow, 4, 2, 0, 5);
                    if (great) { s.Rod(c + V(sx * 0.04f, 0.03f, 0), c + V(sx * 0.11f, 0.1f, -0.02f), 0.016f, 0.012f, Hex("#2a2230"), 4); s.Rod(c + V(sx * 0.11f, 0.1f, -0.02f), c + V(sx * 0.08f, 0.2f, 0), 0.012f, 0, Hex("#2a2230"), 4); }
                }
                s.Tri2(tp + V(0, 0.0f, 0), tp + V(0.11f, -0.08f, 0.01f), tp + V(0, -0.15f, 0), team);
                break;
            }
        }
    }

    // ---------- mounts ----------
    static void Curl(MB s, Vector3 c, float sx, float r, Color col)
    {
        Vector3 prev = default;
        for (int q = 0; q <= 5; q++)
        {
            float a = -0.6f + q * 0.95f; float rr = r * (1 - 0.1f * q);
            var p = c + new Vector3(sx * (0.02f + 0.022f * q), Mathf.Sin(a) * rr, -Mathf.Cos(a) * rr);
            if (q > 0) s.Rod(prev, p, 0.034f * (1 - 0.14f * q) + 0.004f, 0.034f * (1 - 0.14f * (q + 1)) + 0.004f, col, 4);
            prev = p;
        }
    }
    /// A beast to ride or to pull a wagon, facing +Z; returns how high its back is.
    static float Beast(Kit k, string kind, Color team, bool barded, RaceLook L)
    {
        var s = k.S;
        Color col = Hex("#8a5a34"), mane = Hex("#2a2b33"); float y = 0.42f, len = 0.29f, gir = 0.125f, lr = 0.042f;
        switch (kind)
        {
            case "horse": if (barded) { col = Hex("#ece7dd"); mane = Hex("#4a4038"); } if (L.id == "darkelves" || L.id == "thrall") { col = Hex("#2e2a36"); mane = Hex("#6b3fa0"); } break;
            case "ox": col = Hex("#9a6a43"); mane = Hex("#5a3a22"); break;
            case "elk": col = Hex("#b08a5a"); mane = Hex("#efe6cf"); y = 0.48f; len = 0.28f; gir = 0.115f; lr = 0.036f; break;
            case "ram": col = Hex("#ddd6c6"); mane = Hex("#8a8478"); y = 0.36f; len = 0.25f; gir = 0.155f; lr = 0.05f; break;
            case "boar": col = Hex("#5e4838"); mane = Hex("#2a2420"); y = 0.36f; len = 0.31f; gir = 0.165f; lr = 0.052f; break;
            case "wolf": col = Hex("#85828a"); mane = Hex("#55525a"); y = 0.38f; len = 0.3f; gir = 0.115f; lr = 0.036f; break;
            case "pony": col = Hex("#c9a877"); mane = Hex("#6a4a2a"); y = 0.31f; len = 0.23f; gir = 0.13f; break;
            case "lizard": col = Hex("#5a9a4a"); mane = Hex("#e8a020"); y = 0.25f; len = 0.33f; gir = 0.125f; lr = 0.046f; break;
            case "panther": col = Hex("#2e2838"); mane = Hex("#8a5ac0"); y = 0.37f; len = 0.31f; gir = 0.105f; lr = 0.036f; break;
            case "drake": col = Hex("#b83a2a"); mane = Hex("#e8dcc0"); y = 0.4f; len = 0.29f; gir = 0.125f; lr = 0.046f; break;
        }
        bool low = kind == "lizard";
        // (for the shader: the body rocks about its middle, each leg swings where it joins it, neck and tail at their roots)
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        if (GrimFig && !low) GBeastBody(k, kind, col, y, len, gir, lr, mid);
        else
        {
        s.Blob(V(0, y, 0), V(gir, gir * 1.08f, len), col, 7, 4, kind == "ram" ? 0.1f : 0.03f, 1, kind == "drake" || low ? Pal.Dk(col, 0.86f) : (Color?)null);
        if (low || kind == "drake") s.Blob(V(0, y - gir * 0.35f, 0.02f), V(gir * 0.8f, gir * 0.8f, len * 0.9f), Hex("#e6d9a0"), 6, 3, 0, 2);
        foreach (float sx in Sides) foreach (float sz in Sides)
        {
            using var lg = k.Group(Rg.BeastLeg, mid, y);
            using var lp = k.Part(sz > 0 ? (sx < 0 ? Rg.LegFL : Rg.LegFR) : (sx < 0 ? Rg.LegHL : Rg.LegHR), low ? V(sx * gir * 0.6f, y, sz * len * 0.62f) : V(sx * gir * 0.65f, y - 0.04f, sz * len * 0.7f));
            if (low)
            {
                var knee = V(sx * (gir + 0.1f), y * 0.9f, sz * len * 0.62f); var foot = V(sx * (gir + 0.14f), 0.03f, sz * len * 0.62f + 0.05f);
                s.Rod(V(sx * gir * 0.6f, y, sz * len * 0.62f), knee, lr, lr * 0.85f, col, 4); s.Rod(knee, foot, lr * 0.85f, lr * 0.6f, col, 4); s.BoxB(foot + V(0, -0.03f, 0.03f), V(0.07f, 0.03f, 0.1f), Pal.Dk(col, 0.7f));
            }
            else
            {
                s.Rod(V(sx * gir * 0.65f, y - 0.04f, sz * len * 0.7f), V(sx * gir * 0.68f, 0.04f, sz * len * 0.72f + 0.01f), lr, lr * 0.72f, col, 5);
                s.BoxB(V(sx * gir * 0.68f, 0, sz * len * 0.72f + 0.015f), V(lr * 1.55f, 0.05f, lr * 1.8f), kind is "wolf" or "panther" or "drake" ? Pal.Dk(col, 0.8f) : Pal.Dark);
            }
        }
        }
        var chest = V(0, y + 0.03f, len * 0.7f); var rump = V(0, y + 0.04f, -len * 0.9f);
        Kit.RigScope neck() => k.Part(Rg.Neck, chest); Kit.RigScope tail() => k.Part(Rg.Tail, rump);
        switch (kind)
        {
            case "ram":
            {
                var hd = V(0, y + 0.2f, len + 0.12f);
                using (neck()) { s.Rod(chest, hd, 0.09f, 0.07f, col, 5); s.Rod(hd, hd + V(0, -0.1f, 0.14f), 0.065f, 0.04f, Hex("#4a4038"), 5);
                foreach (float sx in Sides) Curl(s, hd + V(sx * 0.05f, 0.02f, -0.02f), sx, 0.09f, Hex("#c9b48a")); }
                s.Blob(V(0, y + 0.12f, -len * 0.2f), V(gir * 0.9f, gir * 0.6f, len * 0.8f), Pal.Lt(col, 0.3f), 6, 3, 0.14f, 4);
                using (tail()) s.Rod(V(0, y + 0.04f, -len), V(0, y - 0.02f, -len - 0.08f), 0.035f, 0.02f, col, 4);
                break;
            }
            case "boar":
            {
                var hd = V(0, y - 0.06f, len + 0.3f);
                using var nk = neck();
                s.Rod(V(0, y + 0.02f, len * 0.6f), hd, gir * 0.82f, 0.055f, col, 6); s.Frustum(hd + V(0, -0.02f, 0.0f), 0.05f, 0.05f, 0.02f, 5, Hex("#c98a7a"));
                foreach (float sx in Sides) { s.Rod(hd + V(sx * 0.05f, -0.02f, -0.07f), hd + V(sx * 0.1f, 0.1f, -0.02f), 0.02f, 0, Pal.Ivory, 4); s.Rod(V(sx * 0.08f, y + 0.12f, len + 0.02f), V(sx * 0.13f, y + 0.22f, len - 0.02f), 0.035f, 0, col, 4); k.G.Blob(V(sx * 0.06f, y + 0.06f, len + 0.13f), V(0.014f, 0.014f, 0.012f), Hex("#ff5a2a"), 4, 2, 0, 5); }
                nk.Dispose();
                for (int q = 0; q < 6; q++) s.Frustum(V(0, y + gir * 0.95f, len * (0.8f - 0.3f * q)), 0.03f, 0, 0.1f - 0.008f * q, 4, mane);
                using (tail()) s.Rod(V(0, y + 0.04f, -len), V(0.03f, y + 0.1f, -len - 0.09f), 0.014f, 0.006f, col, 3);
                break;
            }
            case "wolf":
            case "panther":
            {
                var hd = V(0, y + 0.13f, len + 0.2f);
                using var nk = neck();
                s.Rod(chest + V(0, -0.02f, 0), hd, 0.085f, 0.07f, col, 5); s.Blob(hd, V(0.075f, 0.07f, 0.085f), col, 6, 3, 0, 3);
                s.Rod(hd + V(0, -0.02f, 0.04f), hd + V(0, -0.05f, 0.19f), 0.045f, 0.028f, kind == "wolf" ? Pal.Lt(col, 0.3f) : col, 5);
                foreach (float sx in Sides) { s.Rod(hd + V(sx * 0.045f, 0.04f, -0.02f), hd + V(sx * 0.06f, 0.14f, -0.04f), 0.028f, 0, col, 4); k.G.Blob(hd + V(sx * 0.04f, 0.02f, 0.07f), V(0.014f, 0.012f, 0.01f), kind == "wolf" ? Hex("#ffd84a") : Hex("#c45aff"), 4, 2, 0, 5); }
                nk.Dispose();
                if (kind == "wolf") { using (tail()) s.Rod(V(0, y + 0.05f, -len * 0.9f), V(0, y - 0.1f, -len - 0.22f), 0.06f, 0.02f, mane, 5); s.Blob(V(0, y + gir * 0.8f, len * 0.5f), V(gir * 0.8f, gir * 0.5f, len * 0.4f), mane, 5, 3, 0.2f, 6); }
                else using (tail()) { var t1 = V(0, y - 0.04f, -len - 0.2f); s.Rod(V(0, y + 0.04f, -len * 0.9f), t1, 0.03f, 0.022f, col, 4); s.Rod(t1, t1 + V(0, 0.16f, -0.1f), 0.022f, 0.012f, col, 4); }
                break;
            }
            case "lizard":
            {
                var hd = V(0, y + 0.06f, len + 0.16f);
                using (neck()) {
                s.Rod(V(0, y + 0.02f, len * 0.6f), hd, gir * 0.75f, 0.07f, col, 6); s.Rod(hd, hd + V(0, -0.02f, 0.2f), 0.075f, 0.045f, col, 5); s.Rod(hd + V(0, -0.05f, 0), hd + V(0, -0.06f, 0.18f), 0.05f, 0.035f, Hex("#e6d9a0"), 4);
                foreach (float sx in Sides) s.Blob(hd + V(sx * 0.055f, 0.05f, 0.02f), V(0.022f, 0.022f, 0.022f), Hex("#ffd84a"), 4, 2, 0, 5); }
                for (int q = 0; q < 6; q++) s.Tri2(V(0, y + gir, len * (0.9f - 0.32f * q)), V(0, y + gir + 0.1f - 0.01f * q, len * (0.74f - 0.32f * q)), V(0, y + gir - 0.01f, len * (0.58f - 0.32f * q)), mane);
                using var tl = tail();
                var t1 = V(0, y * 0.6f, -len - 0.28f); s.Rod(V(0, y, -len * 0.8f), t1, gir * 0.7f, 0.05f, col, 5); s.Rod(t1, t1 + V(0.1f, -y * 0.4f, -0.22f), 0.05f, 0.01f, col, 4);
                break;
            }
            case "drake":
            {
                var n1 = V(0, y + 0.24f, len + 0.08f); var hd = V(0, y + 0.36f, len + 0.2f);
                using (neck()) {
                s.Rod(chest, n1, 0.085f, 0.065f, col, 5); s.Rod(n1, hd, 0.065f, 0.055f, col, 5); s.Rod(hd, hd + V(0, -0.06f, 0.2f), 0.065f, 0.035f, col, 5);
                foreach (float sx in Sides) { s.Rod(hd + V(sx * 0.04f, 0.04f, -0.02f), hd + V(sx * 0.08f, 0.16f, -0.16f), 0.024f, 0, mane, 4); k.G.Blob(hd + V(sx * 0.045f, 0.02f, 0.08f), V(0.016f, 0.016f, 0.014f), Hex("#ffe23a"), 4, 2, 0, 3); } }
                foreach (float sx in Sides) { using var wg = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, V(sx * gir * 0.6f, y + gir * 0.8f, 0)); Vector3 a = V(sx * gir * 0.6f, y + gir * 0.8f, len * 0.3f), b = V(sx * (gir + 0.16f), y + gir + 0.2f, -len * 0.2f), c2 = V(sx * (gir + 0.06f), y + 0.02f, -len * 0.9f); s.Rod(a, b, 0.02f, 0.012f, col, 3); s.Tri2(a, b, c2, Pal.Dk(team, 0.9f)); }
                using (tail()) {
                var t1 = V(0, y - 0.06f, -len - 0.26f); s.Rod(V(0, y + 0.02f, -len * 0.8f), t1, gir * 0.6f, 0.04f, col, 5); s.Rod(t1, t1 + V(0.08f, -0.08f, -0.2f), 0.04f, 0.01f, col, 4); s.Tri2(t1 + V(0.08f, -0.08f, -0.2f), t1 + V(0.14f, 0.0f, -0.3f), t1 + V(0.14f, -0.14f, -0.3f), mane); }
                for (int q = 0; q < 4; q++) s.Frustum(V(0, y + gir, -len * (0.3f + 0.2f * q)), 0.022f, 0, 0.06f, 4, mane);
                break;
            }
            default:
            {
                // horse, pony, elk, ox
                float up = kind == "elk" ? 0.3f : kind == "pony" ? 0.2f : 0.25f;
                var n1 = V(0, y + up, len + 0.07f);
                using var nk = neck();
                if (GrimFig) n1 = GHorseHead(k, kind, col, mane, y, len, up, L);
                else
                {
                s.Rod(V(0, y + 0.03f, len * 0.7f), n1, 0.085f, 0.06f, col, 5);
                s.Rod(n1 + V(0, 0.02f, -0.03f), n1 + V(0, -0.08f, 0.17f), 0.065f, 0.04f, col, 5);
                }
                foreach (float sx in Sides) s.Rod(n1 + V(sx * 0.04f, 0.05f, -0.03f), n1 + V(sx * 0.05f, 0.13f, -0.05f), 0.02f, 0, col, 4);
                if (kind == "ox") foreach (float sx in Sides) s.Rod(n1 + V(sx * 0.05f, 0.04f, 0), n1 + V(sx * 0.17f, 0.12f, 0.04f), 0.022f, 0, Pal.Ivory, 4);
                else if (kind == "elk")
                {
                    foreach (float sx in Sides) { var a = n1 + V(sx * 0.04f, 0.06f, -0.02f); var b = a + V(sx * 0.12f, 0.2f, -0.06f); s.Rod(a, b, 0.018f, 0.014f, Pal.Ivory, 3); s.Rod(b, b + V(sx * 0.04f, 0.16f, 0.02f), 0.014f, 0, Pal.Ivory, 3); s.Rod(b, b + V(sx * 0.12f, 0.06f, 0.06f), 0.012f, 0, Pal.Ivory, 3); s.Rod(a.Lerp(b, 0.5f), a.Lerp(b, 0.5f) + V(sx * 0.02f, 0.1f, 0.09f), 0.012f, 0, Pal.Ivory, 3); }
                    s.Blob(V(0, y - 0.02f, len * 0.75f), V(gir * 0.7f, gir * 0.7f, 0.08f), mane, 5, 3, 0.1f, 6);
                }
                else if (!GrimFig) s.Rod(V(0, y + 0.08f, len * 0.55f), n1 + V(0, 0.07f, -0.05f), kind == "pony" ? 0.05f : 0.035f, mane, 4);
                if (kind == "pony" && !GrimFig) s.Blob(n1 + V(0, 0.07f, 0.02f), V(0.05f, 0.04f, 0.06f), mane, 5, 3, 0.2f, 7);
                if (barded && kind != "elk") s.Box(n1 + V(0, -0.02f, 0.1f), V(0.12f, 0.14f, 0.03f), L.metal);
                nk.Dispose();
                using (tail()) s.Rod(V(0, y + 0.05f, -len * 0.93f), V(0, y - 0.22f, -len - 0.08f), kind == "elk" ? 0.03f : 0.045f, 0.015f, mane, 5);
                break;
            }
        }
        if (barded) { s.BoxB(V(0, y - gir * 0.95f, -0.04f), V(gir * 2.2f, gir * 1.7f, len * 1.25f), team, 0.9f, 1f); s.BoxB(V(0, y - gir * 0.95f, -0.04f), V(gir * 2.28f, 0.035f, len * 1.28f), Pal.Gold); }
        else if (GrimFig)
        {
            // saddle cloth in the realm's colour, a leather saddle, girth strap
            s.Box(V(0, y + gir * 0.9f, -0.02f), V(gir * 2.0f, 0.02f, len * 0.75f), team, 1, 1);
            foreach (float sx in Sides) s.Box(V(sx * gir * 0.98f, y + gir * 0.55f, -0.02f), V(0.012f, gir * 0.7f, len * 0.72f), Pal.Dk(team, 0.85f), 1, 1);
            s.Blob(V(0, y + gir * 1.0f, -0.02f), V(gir * 0.6f, 0.03f, len * 0.42f), Pal.Dk(L.leather, 0.8f), 7, 3, 0, 9, null, true);
            s.Box(V(0, y + gir * 1.06f, len * 0.22f), V(gir * 0.5f, 0.05f, 0.03f), Pal.Dk(L.leather, 0.7f));
        }
        else s.Box(V(0, y + gir * 1.02f, -0.02f), V(gir * 2.1f, 0.03f, len * 0.8f), team);
        return y + gir * 1.05f;
    }
    /// Horseman (light: leather, spear) and knight (plate, lance with pennon, a caparison on the beast), on the race's mount.
    /// (`style`: "" the plain horseman or knight; "outrider" light with a scarf and a short spear; "archer" a bow in place of the
    /// lance; "cataphract" scale-armoured, a round shield and no pennon; "paladin" a white cape and a glow of gold.)
    static void Rider(Kit k, Color team, RaceLook L, bool knight, string style = "", Func<float>? mount = null)
    {
        using var _ = k.At(V(0, 0, 0), 0, 1.02f);
        var s = k.S;
        // (`mount`: a beast of the race's own in place of the shared kit's; it returns how high its back is)
        float back = mount != null ? mount() : Beast(k, knight ? L.warMount : L.mount, team, knight, L);
        Color arm = knight ? L.metal : L.id == "orcs" ? L.skin : L.leather;
        using var __ = k.At(V(0, back - 0.55f, 0));
        float bh = 0.26f * (0.7f + 0.3f * L.tall) * L.torso;
        using var rider = k.Group(Rg.Rider, V(0, 0.5f, 0), back * 0.27f);
        if (GrimFig) GRiderBody(k, team, L, knight, arm, bh);
        else { s.BoxB(V(0, 0.5f, -0.02f), V(0.2f * L.wide, bh, 0.14f), arm, 1.15f, 1f);
        s.Box(V(0, 0.5f + bh * 0.4f, 0.055f), V(0.1f, bh * 0.5f, 0.02f), team); }
        if (!GrimFig) foreach (float sx in Sides) s.Rod(V(sx * 0.1f, 0.54f, 0), V(sx * 0.16f, 0.3f, 0.07f), 0.05f, 0.04f, knight ? L.metalD : L.snout ? L.skin : Pal.DWood);
        float hy = 0.5f + bh + 0.08f * L.head * (GrimFig ? 1.05f : 1);
        using (k.Part(Rg.Head, V(0, 0.5f + bh, L.hunch ? 0.03f : -0.01f))) Head(k, L, V(0, hy, L.hunch ? 0.03f : -0.01f), 0.08f * L.head * (GrimFig ? 0.82f : 1), knight ? "plume" : "cap", team);
        using var cape = k.Part(Rg.Cape, V(0, 0.5f + bh * 0.9f, -0.09f));
        if (knight && !L.wings) s.Box(V(0, 0.5f + bh * 0.3f, -0.1f), V(0.22f, bh * 1.2f, 0.02f), style == "paladin" ? Hex("#f2eee2") : team, 0.8f, 1);
        if (style == "outrider") s.Box(V(0, 0.5f + bh * 0.85f, -0.07f), V(0.2f, 0.05f, 0.08f), team, 1, 1);
        if (style == "paladin") k.G.Disc(V(0, hy, -0.1f), 0.13f, 12, Hex("#ffe9a0"));
        if (L.wings) foreach (float sx in Sides) { Vector3 a = V(sx * 0.04f, 0.5f + bh * 0.8f, -0.08f), b = V(sx * 0.3f, 0.5f + bh + 0.2f, -0.26f), c2 = V(sx * 0.22f, 0.45f, -0.3f); s.Rod(a, b, 0.014f, 0.01f, L.skin, 3); s.Tri2(a, b, c2, knight ? team : Hex("#c2361c")); }
        cape.Dispose();
        if (L.tail) using (k.Part(Rg.Tail, V(0, 0.52f, -0.08f))) s.Rod(V(0, 0.52f, -0.08f), V(0, 0.36f, -0.36f), 0.04f, 0.01f, L.skin, 4);
        float sh = 0.5f + bh - 0.04f;
        using var lance = k.Part(Rg.ArmR, V(0.12f, sh, 0));
        if (style == "archer")
        {
            // a short horn bow held out to the side, and the arrows it looses
            var g = V(0.24f, sh - 0.02f, 0.08f);
            s.Rod(g + V(0, 0.22f, -0.04f), g, 0.012f, Pal.DWood, 4); s.Rod(g, g + V(0, -0.22f, -0.04f), 0.012f, Pal.DWood, 4);
            s.Rod(g + V(0, 0.22f, -0.04f), g + V(0, -0.22f, -0.04f), 0.003f, Pal.Ivory, 3);
            Shoots(k, 2, "arrow", g + V(0, 0, 0.05f), true);
        }
        else
        {
            var a0 = V(0.2f, sh - 0.3f, -0.25f); var b0 = knight ? V(0.2f, sh + 0.58f, 0.2f) : style == "outrider" ? V(0.2f, sh + 0.3f, 0.1f) : V(0.2f, sh + 0.4f, 0.12f);
            s.Rod(a0, b0, 0.016f, L.id == "darkelves" ? Pal.Dark : Pal.LWood, 5);
            using (k.Push(new Transform3D(new Basis(new Quaternion(Vector3.Up, (b0 - a0).Normalized())), b0))) Tip(k, L, V(0, 0, 0), false, team);
            if (knight && style != "cataphract") { var pt = a0.Lerp(b0, 0.93f); s.Tri2(pt, a0.Lerp(b0, 0.78f), a0.Lerp(b0, 0.85f) + V(0, 0.02f, -0.28f), style == "paladin" ? Pal.Gold : team); }
        }
        if (GrimFig) GArm(k, V(0.12f, sh, 0), V(0.2f, sh - 0.1f, -0.1f) + V(0, 0, 0.04f), 0.95f, knight ? L.metalD : arm, knight ? L.metal : L.leather, knight ? L.metalD : L.skin); else s.Rod(V(0.12f, sh, 0), V(0.2f, sh - 0.1f, -0.1f), 0.04f, arm);
        lance.Dispose();
        using var shieldArm = k.Part(Rg.ArmL, V(-0.12f, sh, 0));
        if (GrimFig) GArm(k, V(-0.12f, sh, 0), V(-0.18f, sh - 0.12f, 0.06f), 0.95f, knight ? L.metalD : arm, knight ? L.metal : L.leather, knight ? L.metalD : L.skin); else s.Rod(V(-0.12f, sh, 0), V(-0.18f, sh - 0.12f, 0.06f), 0.04f, arm);
        if (style != "archer" && style != "outrider")
            using (k.Rot(V(-0.2f, sh - 0.12f, 0.05f), 0, 0, 90)) Shield(k, L, knight && style != "cataphract" ? "kite" : "round", team, knight ? 0.95f : 0.75f);
    }
    /// The dwarves' catapult: a bronze bombard with a ram's head, on a gun carriage, and its gunner.
    static void ThunderRam(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GThunderRam(k, team, L); return; }
        var s = k.S; var bronze = Hex("#c08a3a"); var bronzeD = Hex("#8a5f28");
        Crew(k, team, L, V(-0.38f, 0, 0.26f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides) { Wheel(k, V(sx * 0.24f, 0.17f, 0.02f), 0.17f); s.Box(V(sx * 0.15f, 0.2f, -0.12f), V(0.05f, 0.07f, 0.62f), L.wood); }
        s.Box(V(0, 0.2f, -0.4f), V(0.34f, 0.06f, 0.06f), Pal.Dk(L.wood, 0.8f)); s.Rod(V(-0.26f, 0.17f, 0.02f), V(0.26f, 0.17f, 0.02f), 0.025f, Pal.DSteel, 5);
        using (k.Rot(V(0, 0.34f, -0.1f), -62, 0, 0))
        using (k.Pulled(Rg.Pull, V(0, -0.13f, 0)))
        {
            Shoots(k, 7, "ball", V(0, 0.56f, 0), false, null, Mathf.Pi);
            s.Frustum(V(0, -0.22f, 0), 0.105f, 0.085f, 0.72f, 8, bronze, 0, Pal.Dark, 1, 2);
            foreach (float y in new[] { -0.16f, 0.12f, 0.4f }) s.Frustum(V(0, y, 0), 0.115f, 0.115f, 0.045f, 8, y > 0.3f ? team : bronzeD, 0, null, 1, 2);
            s.Blob(V(0, -0.24f, 0), V(0.1f, 0.06f, 0.1f), bronzeD, 6, 3, 0, 2);
            // the ram's head at the muzzle
            foreach (float sx in Sides) { Curl(s, V(sx * 0.1f, 0.46f, 0.02f), sx, 0.085f, Pal.Gold); k.G.Blob(V(sx * 0.06f, 0.5f, -0.075f), V(0.018f, 0.018f, 0.012f), Hex("#ff8a2a"), 4, 2, 0, 3); }
            k.G.Disc(V(0, 0.505f, 0), 0.06f, 6, Hex("#ff9a2e"));
        }
        foreach (var (x, z) in new[] { (0.3f, 0.34f), (0.38f, 0.26f), (0.3f, 0.24f) }) s.Blob(V(x, 0.05f, z), V(0.05f, 0.05f, 0.05f), Pal.Dark, 5, 3, 0, 4);
        s.Blob(V(0.33f, 0.12f, 0.28f), V(0.05f, 0.05f, 0.05f), Hex("#3a3a44"), 5, 3, 0, 5);
        s.Rod(V(0.12f, 0.24f, -0.42f), V(0.12f, 0.8f, -0.42f), 0.01f, Pal.DWood, 3); s.Flag(V(0.12f, 0.8f, -0.42f), V(0.22f, 0, 0.02f), 0.13f, team, false);
    }
}
